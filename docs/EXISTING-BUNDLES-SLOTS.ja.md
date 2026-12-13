[English](EXISTING-BUNDLES-SLOTS.md)｜[日本語](EXISTING-BUNDLES-SLOTS.ja.md)

# 既存コンテンツのバンドル分割と Slot 属性（P1）

## 観測は分割し、管理境界は 1 つにする

```powershell
resoloop import Root/WorldRoot --output artifacts/worldroot-split --split-slots 256 --url ws://localhost:PORT --command-timeout 600 --json
resoloop diff artifacts/worldroot-split/manifest.json --summary --profile --report artifacts/split-plan.json --json
```

`--split-slots N` は、観測した Slot を最大 N 個ずつ、それぞれの Component およびそこを起点とする参照エッジとあわせて各 `snapshot/part-*.json` にまとめます。`snapshot/dependencies.json` には、各型の対応状況と外部依存の定義が格納されます。schema-3 の `snapshot.json` インデックスには、共通の所有・セッション・ルートの識別情報、各パートの相対パス、SHA-256 ハッシュが含まれます。マニフェストはこのインデックスのハッシュを保持します。このオプションを省略する（または 0 を指定する）と、schema-2 の単一スナップショット形式のままになります。以前の schema-1/2 の観測データとステートも引き続き読み込めます。

ローダーはすべてのパートを検証して名前空間全体を統合したうえで、参照元の所有者と参照先を解決します。参照は、生の ID をコピーすることなく、データファイルをまたいで前方参照や循環参照を行えます。Slot・Component・参照・外部の各キーは元の意味を保ちます。マニフェスト、取り込んだ所有境界、チェックポイントはいずれも 1 つです。分割しても、無関係なオブジェクトを取り込んだり、別々に取得したワールドを統合したりはしません。独立した import 間でキーを移行することはできません。

ハッシュ付きのパートとチェックポイントを含め、ディレクトリ全体をまとめて保管してください。競合を回避するために観測パートを編集したり、ハッシュを計算し直したりしてはいけません。ファイルの欠落、ハッシュの変化、キーの重複、未知の所有者・参照先、不正なパスを検出した場合は、ワールドを変更する前に処理を停止します。パスはインデックスやマニフェストがあるディレクトリからの相対パスとし、そのディレクトリの外を参照したり、シンボリックリンクやジャンクションをたどったりすることはできません。ファイル一覧の上限は 4,096 パス、入力サイズの上限は 512 MiB です。生成マニフェスト向けのテンプレート展開の上限は、こうしたそのまま記録された観測データには適用されません。グループは固定のバイト数ではなく Slot 数で分けます。極端に大きい単一の Slot は 1 つのグループのままになります。現在のローダーは検証のためにすべてのパートを読み込みます。ストリーミング処理や任意サイズの import は保証していません。

## 明示的な編集の分割

メインのマニフェストの `existing.editFiles` に相対パスを追加します。

```json
"existing": {
  "snapshot": "snapshot.json",
  "sha256": "HASH_FROM_IMPORT",
  "changes": {},
  "referenceChanges": {},
  "slotChanges": {},
  "editFiles": ["edits/wiring.json", "edits/attributes.json"]
}
```

`edits/wiring.json` の例:

```json
{
  "schemaVersion": 1,
  "ownershipKey": "OWNERSHIP_KEY_FROM_MANIFEST",
  "snapshotSha256": "HASH_FROM_IMPORT",
  "referenceChanges": {
    "r000003": {
      "kind": "member", "key": "c000012",
      "path": [{"member":"Values"},{"index":1}]
    }
  }
}
```

`edits/attributes.json` の例:

```json
{
  "schemaVersion": 1,
  "ownershipKey": "OWNERSHIP_KEY_FROM_MANIFEST",
  "snapshotSha256": "HASH_FROM_IMPORT",
  "slotChanges": {
    "s000042": { "Tag": "${0}:literal", "IsActive": false, "OrderOffset": 10 }
  }
}
```

例にあるキーとハッシュは、すべてその import で確認したエントリに置き換えてください。編集パートには `changes`・`referenceChanges`・`slotChanges` を任意に組み合わせて記述できます。メインファイルとパートファイルの編集内容は、個々の属性・フィールド単位で統合されます。1 つのオブジェクトの異なるフィールドを、別々のファイルに分けて記述しても構いません。同じフィールド・属性・参照に対する編集が重複している場合は、値が同じであっても失敗します。後のファイルが優先される規則はありません。パート内の重複した JSON プロパティは拒否されます。パートからさらに別のファイルを読み込むことはできず、再帰的なインクルードやテンプレートはありません。`${0}:literal` はそのままの文字列として扱われます。メインのマニフェストを apply すると、書き込む前にすべての編集ファイルを確認し、処理後に単一のステートファイルのチェックポイントを更新します。編集パート単体は apply 用のマニフェストではありません。

## Slot 属性

| 属性 | 値 | 適用範囲 |
| --- | --- | --- |
| `Position`, `Scale` | 有限の数値 3 つ（配列、または x/y/z のオブジェクト） | ローカルのトランスフォーム |
| `Rotation` | 有限の数値 4 つ（配列、または x/y/z/w のオブジェクト） | 正規化したローカルのクォータニオン |
| `IsActive`, `IsPersistent` | JSON の真偽値 | アクティブ・永続化の明示的な設定 |
| `Tag` | そのままの JSON 文字列 | 空文字列で消去（観測時に未設定の Tag は null になる場合あり） |
| `OrderOffset` | 符号付き 64 ビット整数 | Slot の並び順のオフセット |

属性名は完全一致で、大文字と小文字を区別します。`Name` と `Parent` は引き続き同一性の根拠として扱い、この手順では Slot の名前変更や移動は行いません。生の Slot ID や外部依存のキーは、`slotChanges` のキーとして使用できません。トランスフォームを変更すると、子孫のワールド空間での見た目に影響することがあります。位置をグローバル座標へ自動変換することはありません。

固定された公式の Slot モデルと `AddUpdateSlotData` の仕様では部分更新が定義されており、省略したフィールドは変更されません。ResoLoop は稼働中の Slot の同一性、祖先、およびフィールドのインスタンス ID と型を検証したうえで、取得した内容全体を復元するのではなく、指定された属性を 1 回の更新につき 1 つずつ送信します。各書き込みの後に読み戻しを行います。指定されていない属性や実行時の値はそのまま保持されます。基準値・現在値・目標値を比較して競合を検出し、事前確認で競合が 1 件でも見つかった場合は、フィールド・参照・Slot の書き込みをすべて中止します。書き込みに成功した変更内容と、すでに目標値と一致している変更内容については、`state.slotBaselines` を更新します。応答が失われた場合でも、同じ変更内容を繰り返し実行すれば回復できます。変更なしの判定では、トランスフォームは単精度の許容誤差で比較し、未設定の Tag と空の Tag は同等に扱います。不変の観測データが変更されることは決してありません。

これらの書き込みは順次実行され、アトミックではありません。最終読み取りから更新までの間に、実行時のドライバーがフィールドの値を変更する可能性は残ります。条件付き更新には [上流への API の要望](RESONITELINK-IMPORT-ISSUES.ja.md) が必要です。未対応のフィールドは観測された状態のまま保たれ、再作成を引き起こすことはありません。

## 検証

2026-10-15 に稼働中の WorldRoot から取得したデータには、Slot が 4,532 個、Component が 8,054 個、参照エッジが 10,442 本含まれています。`--split-slots 256` を指定すると **19 個のデータファイル**（Slot グループ 18 個と依存関係ファイル 1 個）が生成され、合計サイズは約 29.7 MB、最大のパートは約 2.24 MB です。**異なる Slot グループのファイル間の参照は 857 本**です。初回の diff では、作成・更新・名前変更・削除がいずれも 0 件で、変更なしが 12,586 件です。import では読み取り用の API のみを使用します。

`artifacts/worldroot-p1-split-import/` には分割されたバンドル一式が格納されています。`manifest.retention.json` はさらに `retain-references.json` と `retain-slots.json` を読み込み、1,949 本の参照（ファイル間・外部・入れ子の参照先をすべて含み、重複を除いたもの）と、WorldRoot 自身の 7 つの属性すべてを明示的に保持します。この保持用マニフェストは読み取り専用の diff にのみ使用し、WorldRoot には一度も apply しません。検証記録と最終確認は `artifacts/worldroot-p1-split-verification.json` にまとめています。

明示的に保持した設定での diff でも変更は 0 件で、読み取りリクエストは 4,480 件、変更系 API の呼び出しはありません。初回の import での読み取りリクエストは 2,267 件、その空の diff では 631 件です。Slot の ID・名前・親、および Component の ID・型・所有 Slot は、すべて以前の P1 取得結果と一致します。取り込んだステートのフィールド・参照・Slot のベースラインはいずれも空のままです。6 つの型の不明な Reflection と、読み取れない外部依存 1 件は、再構築も破棄もせず引き続き個別に報告されます。

環境変数で有効化する `ExistingBundleSlotIntegrationTests` では、一意な `ResoLoop_Test_SplitSlots_*` サンドボックスを使用します。Component の参照は、別ファイルにある子 Slot のフィールドを指します。別々の編集ファイルで、その参照とサンドボックスが所有する Slot の 7 つの属性を変更します。検証では、部分更新の回数が正確であること、インスタンス ID・名前・親が変わらないこと、子構造が保たれること、その後の diff が 0 件であること、apply を繰り返しても変更が発生しないことを確認します。後処理では、`finally` 内でそのテスト用ルートのみを検証したうえで削除します。オフラインテストでは、解析、ファイル・ハッシュ・同一性の検証、重複編集、リテラル文字列、前方参照、旧形式、Slot の競合、変更対象外の実行時状態、不正な値、応答の欠落を対象にしています。

検証: ソリューションのビルドは警告・エラー 0 件で成功し、オフラインテスト一式は **508 件**すべて成功します。データパートの書き込みにおける排他作成およびサイズ・件数の上限を確定した後も、**関連する 66 件のテスト**はすべて再び成功します。稼働中のサンドボックステストは、`slot.update` をちょうど 7 回、`component.update` を 1 回呼び出して成功し、その後の再 apply では書き込みが 0 件となり、後処理も確認できています。ログは `artifacts/p1-rest-final-build.log`、`artifacts/p1-rest-final-tests.log`、`artifacts/p1-rest-final-focused.log`、`artifacts/p1-rest-integration-final.log` です。

最終コードでの再 import（`artifacts/worldroot-p1-split-reimport/`）でも 19 個のパートが生成され、元の Slot・Component の対応関係をすべて維持し、変更系 API を呼び出さず、初回の diff は変更 0 件です。そのレポートは `artifacts/worldroot-p1-split-reimport-diff.json` です。どちらの import でも 3 つの編集ベースライン辞書はいずれも空のままで、apply したのはサンドボックスのみです。
