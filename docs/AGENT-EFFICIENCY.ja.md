[English](AGENT-EFFICIENCY.md)｜[日本語](AGENT-EFFICIENCY.ja.md)

# UIXエージェント制作の効率化と実測

2026-09-24。要約出力、検証手順、ビジュアルを固定しない機能レシピを実装しました。実装前後のCLIを別ディレクトリへパブリッシュし、独立した2つのサブエージェントに同じ制作課題を実行させました。いずれも `gpt-6-astra`、reasoning effort `low`（Astra軽）を使用しました。

## 実装

- `--brief`: diffとplanでは変更対象と理由を一度だけ表示し、`--summary --brief` では件数のみを表示します。UIX auditでは問題と観測範囲、testでは失敗ケースと未検証ケースを残します。既存の通常JSON形式は維持します。
- `--report NEW_FILE.json`: 省略する前の完全な成功・エラーJSONを保存します。既存ファイルは上書きせず、接続やワールドの変更より前に保存先を確保します。
- 通常はdiffで対象を確認してからapplyへ進みます。diff内部のオフラインおよび実行時のReflection検証とapply直前の検証は維持し、同じ確認のためだけにvalidateの2モードを先行実行しません。スキル、initで生成されるAGENTS、クイックスタートを更新しました。
- `uix recipe list / describe NAME / export NAME --output NEW_FILE.json`: button、boolean-state、scroll-contentを提供します。通常のprototypeやincludeを使い、独自のランタイムやProtoFluxコンパイラは追加しません。initやskills syncでもレシピJSONを配布し、編集済みファイルの保護を適用します。

レシピにはImageやText、色、形、素材、文字、固定寸法、固定の押下アニメーションを含めません。`rect`、`off`、`on` などは利用側が指定する値です。Buttonは押下・ホバー状態を公開し、ColorDriversを空のままにしておくことで、利用側が色などの見た目のフィールドを自由に制御できるようにしています。Boolean状態のバインディングは、任意のbool値の入力元と型付きのターゲットをつなぎます。レシピだけでは画面に表示される完成したUIにはならず、利用側でGraphic、配置、入力やアプリケーションの配線を用意する必要があります。[接続口と例](../skills/codex/resonite-uix/references/recipes.md)を参照してください。

## 制作課題と成果

ワールド内の小さなパネルに、同じ機能で見た目の異なるボタンを2つ作ります。片方は押下時に内側の面が移動し、もう片方は色が変わります。表示とヒット領域を分離し、ラベルと前後の背景を備えます。ボタンを押した状態へフィールドを一時変更して反応を確かめるプローブ、元の値への復元、スクリーンショット撮影、再適用時に変更が出ないことを確認します。

実機環境はResonite 2026.9.18.82 / ResoniteLink 0.13.1.0、ユーザー指定のポート55855です。両エージェントとも独立した `ResoLoop_Test_Efficiency_*` を作成し、finallyで正確なIDと名前を確認して削除したうえで、同名Slotが残っていないことを確認しました。ユーザーの既存コンテンツは変更していません。

| 項目 | 従来手順 | 改善後 |
| --- | ---: | ---: |
| Slot数 | 20 | 20 |
| 管理Component数 | 37 | 39 |
| 連動先フィールドの検証項目数 | 3 | 6（押下・解除） |
| キャプチャ | 通常・押下・背面 | 通常・押下・背面 |
| 再適用時の変更数 | 0 | 0 |
| 使用レシピ | なし | button、boolean-state |

通常・押下・背面の画像とプローブ結果を確認済みです。実際のクリック、複数ユーザー、保存後の再スポーンを実証したという意味ではありません。別の環境変数で有効化する実機回帰テストでは3つのレシピを展開し、配線、2種類の連動先フィールド、復元、スクロール位置の保持、再適用時に変更がないことを確認しました。

## トークン実測

各サブエージェントのローカルのセッションJSONLにある最後の `token_count.info.total_token_usage` を使用しました。modelとeffortも `turn_context` で照合しました。推測値や、CLIのバイト数から換算した値ではありません。

| 指標 | 従来手順 | 改善後 | 減少率 |
| --- | ---: | ---: | ---: |
| 入力トークン（キャッシュ込み累積） | 1,640,038 | 863,389 | 47.4% |
| うちキャッシュ済み入力 | 1,577,984 | 820,352 | 48.0% |
| 未キャッシュ入力トークン | 62,054 | 43,037 | 30.6% |
| 出力トークン | 6,688 | 5,231 | 21.8% |
| total_tokens | 1,646,726 | 868,620 | 47.3% |
| 外側のツール呼び出し | 27 | 15 | 44.4% |
| 記録されたCLI呼び出し | 53 | 38 | 28.3% |
| 記録されたCLI出力バイト数 | 134,487 | 109,127 | 18.9% |

未キャッシュ入力はinput_tokens − cached_input_tokensです。reasoning_output_tokensはそれぞれ226/160で、出力へ重複加算していません。外側のツール呼び出しはセッション中のcustom_tool_callとfunction_callの合計であり、functions.exec内部の複数のCLI呼び出しとは異なります。

同じ改善後のauditでは、詳細レポートが20,832バイト、エージェント向け出力が291バイト（レポートのパスを含む）でした。詳細を捨てずにコンテキストへの流入を抑えられています。

これは独立した制作1回ずつの比較であり、要因別に因果を分離した統計試験ではありません。レイアウト、生成コード、Component数、検証内容は完全には一致していません。従来側には初回パブリッシュ時のrestore失敗と再実行が、改善後には変更前のキー衝突の修正が含まれています。CLIログには初回のhelpなどが一部含まれていませんが、セッションのトークン数にはそれらも含まれます。課金額やアカウント使用上限の減少率とは同一視しないでください。

測定には凍結した改善版のスナップショットを使用しました。その後に追加したbrief時の進捗抑制、失敗時のaudit短縮、initで生成されるAGENTSの整理については、この削減率に効果を加算していません。最終ソースでは、ビルドの警告・エラーが0件、オフラインテストが256件成功、非接続の統合テストハーネスが15件成功し、別途、環境変数で有効化する実機レシピ回帰テストも1件成功しました。変更した2つのスキルの形式検証と、diffの空白文字検査も成功しました。非接続ハーネスの成功件数は、実機テストの成功件数には含めません。

## 再確認用の記録

ローカルの `artifacts/efficiency/`（git対象外）に以下を保存しました。生のセッション全文、画像、個人ログはリポジトリへ追加しません。

- `baseline/report.md`、`optimized/report.md`: マニフェスト、実行ログ、プローブ、キャプチャ、再適用で変更がなかったことやテスト後の片付けの記録を確認できます。
- `session-metrics.json`: 抽出したmodel・effort・トークン数と呼び出し件数。
- `binary-hashes.json`: 比較に使用したCLI/Core DLLのSHA-256。
- `recipe-regression/result.json`、`cleanup.json`: 最終機能レシピの実機回帰テスト。

回帰テストコマンド:

```powershell
dotnet build ResoLoop.slnx
dotnet test ResoLoop.slnx --no-build
$env:RESOLOOP_RUN_INTEGRATION="1"
$env:RESONITE_LINK_URL="ws://localhost:<current-port>"
dotnet test tests/RLoop.IntegrationTests/RLoop.IntegrationTests.csproj --no-build --filter FullyQualifiedName~UixRecipeIntegrationTests
```
