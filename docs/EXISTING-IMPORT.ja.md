[English](EXISTING-IMPORT.md)｜[日本語](EXISTING-IMPORT.ja.md)

# 既存コンテンツの import

`import` は、既存のサブツリーを変更せずに登録します。グラフは観測時点の基準であり、実行時のすべての値を復元する要求ではありません。通常の生成コンテンツの manifest は、これまでどおりの検証・所有・タグ付け・ライフサイクルの挙動を保ちます。

## 手順

1. エンドポイントとセッションを確認し、浅い階層表示で対象とする境界を確かめます。import するのは、コンテンツの Slot そのものです。ワールドの `Root` は拒否されます。
2. `resoloop import Root/WorldRoot --output NEW_DIRECTORY --url ws://localhost:PORT --command-timeout 600 --json` を実行します。深さ 4 の要求は、サブツリー全体を観測し終えるまで、参照だけの子のスタブをたどります。既定の上限 50,000 Slot で、大きすぎる取得は止まります。`--max-slots` は、範囲を見直した後にだけ使ってください。コマンドは、書き出す前に構造とセッションをもう一度観測します。
3. 次のファイルはまとめて保管します。

| ファイル | 用途 |
| --- | --- |
| `manifest.json` | `origin: existing`、snapshot のパスとハッシュ、明示した `changes`・`referenceChanges`・`slotChanges`、任意の `editFiles` |
| `snapshot.json` | 変更されない観測済みのグラフ、または共通キーを持つハッシュ付きの `snapshot/*.json` パーツへの schema-3 のインデックス |
| `state.json` | snapshot の識別情報と、最後に適用に成功した値。中断された編集の後も保持されます |
| `report.json` | 件数、観測のみのカテゴリ、外部参照の数、読み取り操作の計測値 |

4. `diff manifest.json --summary --profile --report NEW_PLAN.json --json` を実行します。changes が空なら、ライブの値はそのまま保たれます。未知の型は個別の警告として扱われ、インスタンスを作り出したり省いたりする理由にはなりません。
5. snapshot の中で、所有する Slot と ID によって対象の Component を正確に選びます。フィールドを選ぶ前に、現在の Reflection を確認してください。意図した member だけを編集します。

```json
"changes": {
  "c000042": { "Intensity": 2 }
}
```

これは例示です。実際のキー・member・型は、この bundle と実行環境から取得する必要があります。文字列は `${0}:` も含めてそのままの文字列として扱われます。import では、オーサリング用のテンプレート展開は行われません。大きな観測結果は、生成 manifest の展開予算の対象外です。

6. `diff` を確認してから、`apply manifest.json` を実行します。P0 は、Reflection で得られる直接のフィールドに対応します。P1 では、[シンボルによる外部参照・入れ子の参照の管理](EXISTING-REFERENCES.ja.md)と、[分割 bundle と Slot 属性の明示的な編集](EXISTING-BUNDLES-SLOTS.ja.md)が加わります。apply は書き込みごとに値を読み戻します。収束済みの編集を繰り返しても、書き込みは送られません。2 回目の編集では、前回成功した値が基準になります。

## 安全性と同一性

- import と再 import は、観測・Reflection の API だけを呼び出します。再 import には新しいディレクトリが必要です。snapshot を上書きしたり、保留中の編集を黙って消したりすることはできません。
- import のどの経路も、作成・削除・再作成・移動・アセットの import・生成コンテンツのタグ付けを呼び出しません。import した manifest では、`--yes` を付けても `--adopt` と `--prune` は拒否されます。
- 名前は説明用です。同じ告知されたワールドセッションの中では、新たに取得した ID・名前・親子関係・Component の型で、保存した対応付けを検証します。同名の兄弟は、順序で解決することはありません。対象が見つからない・移動した・名前が変わった場合はそれぞれ別に報告され、関係の無い検証済みの対象は引き続き編集できます。
- `SessionInfo.UniqueSessionId` は接続ごとの値で、根拠としてだけ記録されます。再接続では、公式のディスカバリー告知に含まれるワールドセッション ID を、エンドポイントと照合して使います。告知が無い、または一意に決まらない場合は `IMPORT_WORLD_IDENTITY_UNAVAILABLE` で止まり、別のセッションであれば `IMPORT_SESSION_CHANGED` で止まります。P0 には、ワールドの読み込みをまたいで永続的に照合する仕組みはありません。再起動後は再 import し、保留中の編集を移す前に手で確認してください。別の bundle のキーは互換性がありません。
- 変更を要求していないフィールドは復元されません。現在の値が目的の値と同じなら、何もしません。それ以外の場合は、member の識別情報や型も含めて現在の値が保存済みの基準と一致している必要があり、一致しなければ書き込みの前に `IMPORT_EDIT_CONFLICT` で事前チェックが止まります。apply は書き込みの直前にもう一度確認し、結果を確かめます。これらの操作はアトミックではありません。残る読み取りから書き込みまでの間に起きる同時編集に対処するには、上流での compare-and-set の対応が必要です。
- 基準が進むのは、書き込みの成功を観測した後か、すでに収束している編集の場合だけです。中断の後は、変更されない snapshot と編集のチェックポイントを残してください。同じ目的の編集を再試行すると、応答やチェックポイントが失われた成功済みの書き込みを回復できます。先に意図を変えると競合が起きることがありますが、未知の状態を黙って上書きするよりは望ましい挙動です。
- 未知の Component と、空・event・playback・入れ子・list・reference の member は snapshot に残ります。対応しない編集は `IMPORT_MEMBER_OBSERVATION_ONLY` で失敗し、Component の置き換えは起きません。P0 の直接フィールドに限る制限は上流の API より狭いもので、それ以外の種類の member が上流で書き込めないと主張するものではありません。
- import は、アセットのバックアップでも、持ち運べるアイテムのまとまりでも、ProtoGraph の逆コンパイルでも、完全に再構築できる manifest でもありません。P1 では、Slot のローカル変換・有効化・永続化・タグ・順序オフセットを明示的に編集でき、それぞれ別の基準チェックポイントを持ちます。名前と親子関係は同一性の根拠のままで、この手順では編集できません。import 専用の state は、プリミティブなコマンドが使う生成コンテンツの stable-selector の state としては受け付けられません。

## WorldRoot の検証（2026-10-15、JST）

対象: すでに起動しているセッション **曲射! Curving Bullets**、`Root/WorldRoot`、エンドポイント `ws://localhost:57086/`。実行環境は Resonite `2026.9.18.82`、ResoniteLink `0.13.1.0`、クライアントのパッケージは `YellowDogMan.ResoniteLink` `0.13.1` です。

| 観測項目 | 結果 |
| --- | ---: |
| Slot | 4,532 |
| Component | 8,054 |
| Component の型 | 581 |
| Reflection を使えない型 | 6 |
| 同名の兄弟のグループ | 480 |
| 外部参照 | 1,073 |
| import / 再 import でのワールドを変更する API 呼び出し | 0 / 0 |
| 初回の diff の create / update / rename / delete | 0 / 0 / 0 / 0 |
| 初回の diff の no-op | 12,586 |

2 回の import はどちらも、`session.get`・`slot.get` と Reflection・型の列挙の要求だけを記録しました。snapshot は、Reflection で得られないフィールドを省いたり文字列をテンプレートとして解釈したりせず、公開されたデータをすべて（約 27 MB）保持しました。これらは順番に行った観測であり、動作中のゲームプレイを一括で凍結したものではありません。

ローカルの根拠は、Git で無視される `artifacts/worldroot-p0-import/`・`artifacts/worldroot-p0-reimport/` と、付随する diff レポートにあります。WorldRoot を変更のテストに使ったことはありません。オプトインの `ExistingContentIntegrationTests` は、`ResoLoop_Test_ExistingImport_*` だけを作成し、重複する兄弟を import し、再接続し、Reflection で得られる `Light.Intensity` を 1 つ変更します。そして `component.update` がちょうど 1 回であること、兄弟の値が変わっていないこと、元の名前と Component の数がすべて保たれていることを確かめた後、`finally` で検証済みの自分のテスト用ルートだけを削除します。

オフラインの回帰テストは、no-op と再 import、未知の型、外部参照とリテラルの保持、1 フィールドだけの明示的な編集、3-way の競合、セッションの変化、インスタンスの欠落、対応しない member の種類、ライフサイクル操作の拒否、snapshot の改ざん、中断された書き込みの回復、CLI の解析、上限付きの取得を対象にしています。ビルドとテストのコマンドは `AGENTS.md` のとおりです。ローカルの MSBuild ワーカーのサンドボックスが並列ノードを起動できない場合は `-m:1` を使ってください。

最終検証: ソリューションのビルドは警告・エラー 0 件で成功し、**464 件のオフラインテスト**（import の 16 件を含む）がすべて成功しました。専用のオプトインのライブ import・編集テストも成功し、検証済みルートの後片付けまで完了しました。初回と再実行の import の diff レポートはどちらも `session.get` と `slot.get` の要求だけを含み、changes は 0 件、no-op は 12,586 件でした。機械可読な簡潔な根拠は `artifacts/worldroot-p0-verification.json` にあり、最終ログの全文は `artifacts/p0-final-tests.log` と `artifacts/p0-final-integration.log` にあります。
