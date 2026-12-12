[English](EXISTING-BUNDLES-SLOTS.md)｜[日本語](EXISTING-BUNDLES-SLOTS.ja.md)

# 既存コンテンツのバンドル分割と Slot 属性（P1）

## 観測は分割し、管理境界は 1 つにする

```powershell
resoloop import Root/WorldRoot --output artifacts/worldroot-split --split-slots 256 --url ws://localhost:PORT --command-timeout 600 --json
resoloop diff artifacts/worldroot-split/manifest.json --summary --profile --report artifacts/split-plan.json --json
```

`--split-slots N` は、観測した Slot を最大 N 個ずつ、その Component と参照元の参照辺とあわせて各 `snapshot/part-*.json` にまとめます。`snapshot/dependencies.json` には型の capability と外部依存の定義が入ります。schema-3 の `snapshot.json` インデックスには、共通の所有・セッション・ルートの識別情報、part の相対パス、SHA-256 ハッシュが入ります。manifest はこのインデックスのハッシュを持ちます。このオプションを省略する（または 0 を指定する）と、schema-2 の単一 snapshot 形式のままになります。以前の schema-1/2 の観測と state も引き続き読み込めます。

ローダーはすべての part を検証して名前空間全体を統合し、その後で参照元の所有者と参照先を解決します。参照は、生の ID を写さずに、データファイルをまたいで前方を指したり循環したりできます。Slot・Component・参照・外部のキーは元の意味を保ちます。manifest は 1 つ、取り込んだ所有境界も 1 つ、checkpoint も 1 つです。分割しても、無関係なオブジェクトを取り込んだり、別々に取得したワールドを統合したりはしません。独立した import の間でキーを移すことはできません。

ハッシュ付きの part と checkpoint を含め、ディレクトリ全体をまとめて保管してください。競合を回避するために観測の part を編集したり、ハッシュを計算し直したりしてはいけません。ファイルの欠落、ハッシュの変化、キーの重複、未知の所有者・参照先、不正なパスは、ワールドを変更する前に停止します。パスはインデックス・manifest のディレクトリからの相対パスで、そのディレクトリの外へ出たり、symlink・junction をたどったりできません。ファイル一覧は 4,096 パス、入力 512 MiB が上限です。生成 manifest のテンプレート展開の上限は、これらのそのままの観測には適用しません。グループは Slot の数で分け、固定のバイト数では分けません。極端に大きい 1 つの Slot は 1 つのグループのままです。現在のローダーは検証のためにすべての part を読み込み、ストリーミングや任意サイズの import は保証していません。

## 明示的な編集の分割

メインの manifest の `existing.editFiles` に相対パスを追加します。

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

例のキーとハッシュは、すべてその import で確認したエントリに置き換えてください。編集の part には `changes`・`referenceChanges`・`slotChanges` を任意に組み合わせて書けます。メインのファイルと part ファイルの編集は、個々の属性・フィールドの単位で統合されます。1 つのオブジェクトの別々のフィールドを、別々のファイルに書いても構いません。同じフィールド・属性・参照への重複した編集は、値が同じでも失敗します。後のファイルが優先される規則はありません。part 内の JSON プロパティの重複は拒否します。part からさらにファイルを読み込むことはできず、再帰的な include やテンプレートはありません。`${0}:literal` はそのままの文字列として扱います。メインの manifest を apply すると、書き込みの前にすべてのファイルにわたって preflight を行い、その後 state の checkpoint を 1 つ進めます。編集の part 単体は apply 用の manifest ではありません。

## Slot 属性

| 属性 | 値 | 範囲 |
| --- | --- | --- |
| `Position`, `Scale` | 3 つの有限の数値。配列または x/y/z のオブジェクト | ローカルの transform |
| `Rotation` | 4 つの有限の数値。配列または x/y/z/w のオブジェクト | 正規化したローカルの quaternion |
| `IsActive`, `IsPersistent` | JSON の真偽値 | アクティブ・永続化の明示的な設定 |
| `Tag` | そのままの JSON 文字列 | 空文字列で消去。観測時に未設定の Tag は null の場合がある |
| `OrderOffset` | 符号付き 64 ビット整数 | Slot の並び順のオフセット |

属性名は完全一致で、大文字と小文字を区別します。`Name` と `Parent` は引き続き同一性の根拠として使い、この手順では Slot の名前変更や移動は行いません。生の Slot ID と外部依存のキーは `slotChanges` のキーに使えません。transform を変えると、子孫のワールド空間での見た目が変わることがあります。位置をグローバル座標へ自動で変換することはありません。

固定した公式の Slot モデルと `AddUpdateSlotData` は部分更新を定めており、省略したフィールドは変更されません。ResoLoop は、稼働中の Slot の同一性、祖先、フィールドのインスタンス ID・型を確認し、取得した内容全体を復元するのではなく、要求された属性を 1 回の更新につき 1 つずつ送ります。書き込みのたびに読み戻します。要求していない属性と実行時の値は保持されます。ベースライン・現在値・希望値を比較して競合を検出し、preflight で競合が 1 つでも見つかれば、フィールド・参照・Slot の書き込みをすべて止めます。成功した書き込みと、すでに収束している変更内容は `state.slotBaselines` を進めます。応答が失われた場合は、同じ変更内容を繰り返せば回復できます。変更なしの判定では、transform は単精度の許容誤差で比較し、未設定の Tag と空の Tag は同じものとして扱います。変更不可の観測は決して変わりません。

これらは順に行う書き込みで、一括では行いません。最後に読み取ってから更新するまでの間に、実行時のドライバーがフィールドを変える可能性は残ります。条件付き更新には [上流への API の要望](RESONITELINK-IMPORT-ISSUES.ja.md) が必要です。対応していないフィールドは観測のままとし、作り直しのきっかけにはしません。

## 検証

2026-10-15 に稼働中の WorldRoot を取得したデータには、Slot が 4,532 個、Component が 8,054 個、参照辺が 10,442 本あります。`--split-slots 256` を指定すると **19 個のデータファイル**（Slot グループ 18 個と依存ファイル 1 個）ができ、合計は約 29.7 MB、最大の part は約 2.24 MB です。**異なる Slot グループのファイル間の参照は 857 本**です。最初の diff は作成・更新・名前変更・削除がいずれも 0 件で、変更なしが 12,586 件です。import は読み取りの API だけを使います。

`artifacts/worldroot-p1-split-import/` には分割したバンドル一式が入っています。`manifest.retention.json` はさらに `retain-references.json` と `retain-slots.json` を読み込み、1,949 本の参照（ファイルをまたぐもの、外部のもの、入れ子の参照先をすべて含め、重複を除いたもの）と、WorldRoot 自身の 7 つの属性すべてを明示的に保持します。この保持用の manifest は読み取り専用の diff にだけ使い、WorldRoot には一度も apply しません。根拠と最終確認は `artifacts/worldroot-p1-split-verification.json` にまとめています。

明示的に保持した diff も変更は 0 件で、読み取りの要求は 4,480 件、変更の API の呼び出しはありません。最初の import は読み取りの要求を 2,267 件使い、その空の diff は 631 件使います。Slot の ID・名前・親と、Component の ID・型・所有 Slot は、すべて以前の P1 の取得と一致します。取り込んだ state のフィールド・参照・Slot のベースラインは空のままです。6 つの型の不明な Reflection と、中身の分からない外部依存 1 件は、再構築も破棄もせずに引き続き別に報告します。

オプトインの `ExistingBundleSlotIntegrationTests` は、一意な `ResoLoop_Test_SplitSlots_*` サンドボックスを使います。Component の参照は、別のファイルにある子 Slot のフィールドを指します。別々の編集ファイルで、その参照と、サンドボックスが所有する Slot の 7 つの属性を変更します。部分更新の正確な回数、インスタンス ID・名前・親が変わらないこと、子の構造が保たれること、その後の diff が 0 件であること、apply を繰り返しても変更が無いことを確認します。後片付けでは `finally` でそのテスト用のルートだけを確認して削除します。オフラインのテストは、解析、ファイル・ハッシュ・同一性の検証、重複した編集、そのままの文字列、前方参照、旧形式、Slot の競合、手を付けない実行時の状態、不正な値、失われた応答を対象にしています。

検証: solution のビルドは警告・エラー 0 件で成功し、オフラインのテスト一式は **508 件**すべて成功します。データ part の書き込みで排他的な作成とサイズ・件数の上限を確定させた後も、**関連する 66 件のテスト**はすべて再び成功します。稼働中のサンドボックスのテストは、`slot.update` をちょうど 7 回、`component.update` を 1 回呼んで成功し、その後の apply の繰り返しでは書き込みが 0 件で、後片付けも確認できています。ログは `artifacts/p1-rest-final-build.log`、`artifacts/p1-rest-final-tests.log`、`artifacts/p1-rest-final-focused.log`、`artifacts/p1-rest-integration-final.log` です。

最終コードでの再 import（`artifacts/worldroot-p1-split-reimport/`）でも 19 個の part ができ、元の Slot・Component の対応をすべて保ち、変更の API は呼ばず、最初の diff は変更 0 件です。そのレポートは `artifacts/worldroot-p1-split-reimport-diff.json` です。どちらの import でも編集のベースラインの 3 つの辞書はすべて空のままで、apply したのはサンドボックスだけです。
