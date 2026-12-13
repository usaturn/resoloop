[English](QUICKSTART.md)｜[日本語](QUICKSTART.ja.md)

# resoloop クイックスタート

このガイドでは、独立したプロジェクトを作成し、Resoniteに最初のSlotとComponentを適用し、必要ならProtoFluxをデプロイするところまで進めます。PowerShellを前提としています。

## 1. resoloopをインストールする

必要な環境は、Windows 10/11、.NET SDK 10、Resonite、対象ワールドで有効なResoniteLinkです。resoloopは.NETグローバルツールとしてインストールします。0.1.0はPreview表記を外した正式版です。ローカルビルドからインストールする場合は、[ローカル検証手順](RELEASING.ja.md#公開前のローカル検証)を使ってください。

~~~powershell
dotnet tool install --global ResoLoop --version 0.2.0
resoloop help
~~~

更新時は `dotnet tool update --global ResoLoop --version 0.2.0` を実行します。

## 2. 自分のプロジェクトを作る

~~~powershell
resoloop init MyResoniteProject
Set-Location MyResoniteProject
~~~

生成される構成は次のとおりです。

~~~text
MyResoniteProject/
├─ AGENTS.md              # AIエージェント向けの基本手順と安全ルール
├─ .resoloop.json         # プロジェクト単位の非機密設定
├─ .resoloop/
│  └─ .gitignore          # apply のチェックポイントや state を Git 管理から除外
├─ .agents/
│  └─ skills/             # このプロジェクト専用の Codex スキル
├─ content/
│  └─ main.json           # Slot と Component の宣言
└─ flux/
   ├─ Main.pg             # ProtoGraph ソース
   ├─ protograph.toml     # Flux-SDK プロジェクト設定
   ├─ resoloop.flux.json  # デプロイ時の依存順と親 Slot の指定
   └─ .gitignore          # Flux のビルド生成物を除外
~~~

`resoloop init` は既存ファイルを上書きしません。同じ内容のファイルはスキップし、内容が異なるファイルがある場合は、ほかのファイルの書き込みを始める前に `INIT_FILE_EXISTS` で停止します。同梱スキルの配布ハッシュもロックファイルに記録されます。

## 3. ResoniteLinkへ接続する

対象ワールドでResoniteLinkを有効にし、画面に表示された現在のWebSocketポートを使います。ポートはセッションごとに変わり得るため、値を推測したりリポジトリに固定したりしないでください。

~~~powershell
$env:RESONITE_LINK_URL="ws://localhost:<current-port>"
resoloop doctor
~~~

`resonite-link-url` と `resonite-connection` が `pass` で、出力の末尾が `ready` ならSlot/Component開発を開始できます。Flux SDK、マネージドデータ、ログパスは任意機能なので、未設定でもコア開発は可能です。Flux-SDKが利用可能な場合、`resonite-managed-data` は最小限のcheck/buildによる動作確認を実行し、明示したパスの解決成功、未設定時の自動検出成功、解決失敗を区別します。

設定の優先順位は、CLIオプション、環境変数、カレントディレクトリから親方向へたどって見つかる `.resoloop.json`、ユーザー設定の順です。現在のポートのようなセッション依存の値には、環境変数または `--url` を推奨します。

## 4. 最初のコンテンツを適用する

初期ファイルにはスキーマv1、管理境界（ownership）、ルートの安定キーが含まれており、`Root` 直下にプロジェクト名を含む `ResoLoop_Test_*` Slotを作成して `FrooxEngine.Grabbable` を追加します。変更前にdiffで対象と理由を確認します。diff自身がオフラインおよびランタイムの検証を実行するため、通常は別途validateを重ねて実行しません。

~~~powershell
resoloop diff content/main.json --brief --json
$apply = resoloop apply content/main.json --json | ConvertFrom-Json
$slotId = $apply.data.slotId

resoloop inspect $slotId --members --json
~~~

`content/main.json` のposition、scale、Componentフィールドなどを編集し、diffの対象と理由を確認してから同じapplyを再実行します。状態は `.resoloop/state/` にチェックポイントとして保存され、変更のない対象にはワールドへの書き込みを行いません。

適用時には作業ルートに `AI_GeneratedContent` が自動で付き、`Source` に実行中のresoloopのバージョンが記録されます。`runtimeRelocatable` の子ルートや、`Grabbable`、`RawDataTool`、`AvatarRoot`、`ObjectRoot` を持つ子ルートも個別にタグ付けされます。

既存の手動配置を保つSlotには `preserveWorldTransform: true`、トランスフォームの一部だけをresoloopの管理対象にして宣言値へ揃える場合は `managedFields: ["scale"]` のように指定できます。親の変更時にワールド位置を保つ場合は `relocationTransform: "world"`、ローカル値を維持する場合は既定の `"local"` を使います。装備中に実行時の親が変わるアイテムルートには、同じSlot上にある管理対象Componentの構成とあわせて `runtimeRelocatable: true` を指定すると、再接続後も一意に再検出でき、移動中のapplyは変更前に停止します。安定キーを変更するときは新しいキーに `migrateFrom: "old-key"` を一時的に追加すると、ワールド上のオブジェクトを作り直さずに状態を移行できます。

~~~powershell
resoloop validate content/main.json --json
resoloop plan content/main.json --json
resoloop apply content/main.json --profile --json
resoloop diff content/main.json --changes-only --json
resoloop inspect $slotId --members --json
~~~

既存の同名ルートを初めて管理対象に取り込む場合、resoloopは `APPLY_OWNERSHIP_UNVERIFIED` で停止します。対象をinspectし、完全一致するルートだと確認した場合だけ、最初のplan/applyに `--adopt` を付けてください。通常の再適用では状態から再解決されるため不要です。

apply中の進捗はstderrに出力されます。stdoutの最終JSONと同様に機械処理する場合は `--ndjson-progress`、非表示にする場合は `--quiet` を使います。`--timeout` は個々のLinkリクエストに、`--command-timeout` はコマンド全体に適用されます。中断後は報告された状態ファイルを保持したまま同じapplyを再実行すると、完了済みの対象を再利用します。

新しいComponentを使う前には、実行中のResoniteから正確な型とmemberを取得します。

~~~powershell
resoloop type search Grabbable --json
resoloop type describe FrooxEngine.Grabbable --json
~~~

型名やmember名を推測せず、`type describe` の結果を `content/main.json` に反映してください。

宣言が大きくなったらinclude、parameter、prototype、repeatで分割します。参照には `$slot:key`、`$component:key`、`$member:key.Member`、`$asset:key` を使います。完全な構文と上限は[DECLARATIVE.md](DECLARATIVE.ja.md)を参照してください。

カメラとテストを宣言した場合は、apply後にCIで比較できる成果物を生成し、宣言どおりの構造か検証できます。

~~~powershell
resoloop scene summary content/main.json --output artifacts/scene.json --json
resoloop capture content/main.json --camera main --output artifacts/main.svg --json
resoloop capture content/main.json --camera main --output artifacts/main.jpg --json
resoloop test content/main.json --json
~~~

`.jpg` / `.png` は専用のInteractiveCameraで撮影したゲーム内画像です。標準の読み取り先はResonite本体と同じPictures/Resoniteで、OneDriveにリダイレクトされた既存の書き出し先も自動検出します。異なる場合は `--screenshots-dir DIR` を指定します。写真の書き出し中は他のカメラで撮影せず、PNGがゲーム側でJPEGに変換される場合は `.jpg` を使ってください。SVGは従来どおりオフラインの空間投影です。インタラクションプローブはマニフェストの `safe: true` と `--probe --yes` の両方があるときだけ実行され、利用できない場合は構造確認のみとして報告されます。

## 5. ProtoFluxを使う（任意）

resoloopのデプロイヤーはFlux-SDK 1.9.0に固定されています。`doctor` が別バージョンを報告した場合は更新します。

~~~powershell
dotnet tool install --global Papaltine.FluxSDK --version 1.9.0
# 導入済みなら:
dotnet tool update --global Papaltine.FluxSDK --version 1.9.0

$env:RESONITE_MANAGED_DATA_PATH="C:\path\to\your\Resonite\managed-data"
resoloop doctor
~~~

次に、生成されたソースを検査、ビルド、デプロイします。

~~~powershell
resoloop flux check flux/Main.pg --project flux --json
resoloop flux build flux/Main.pg --project flux --json
resoloop flux deploy --project flux --module Main --parent $slotId --json
resoloop flux validate-manifest flux/resoloop.flux.json --json
resoloop flux deploy-manifest flux/resoloop.flux.json --json
resoloop flux watch flux/resoloop.flux.json --json
resoloop inspect $slotId --depth 2 --members --json
~~~

`flux deploy` は指定した親の配下にある同名モジュールだけを置換します。`flux validate-manifest` はResoniteに接続せず、ソース、依存関係、ポート、バインディングを検証します。モジュールマニフェストでは複数のモジュールと依存順を宣言でき、ワールドapply状態の `$slot:key` を親にできます。CLIの `--state` はカレントディレクトリ基準、マニフェスト内の `worldState`、`source`、`deployState` はマニフェスト基準です。マニフェスト結果の `parentSlotId` はデプロイ先、`moduleSlotIdBefore` / `moduleSlotIdAfter` はデプロイ前後に親配下を再観測して得たモジュール子 Slot の ID です。watchは成功したビルドだけを再デプロイします。

同型の弾や標的を多数使う場合、各インスタンスに完全なFluxを複製しないでください。テンプレート内は必要最小限のDriverだけにし、状態を名前空間付きのDynamicVariableに置き、上限付きのオブジェクトプール全体を1つのコントローラーモジュールから走査・リセット・再利用します。

宣言から対象を取り除いた場合、まず `resoloop diff content/main.json --deletes-only --json` で管理下にある削除候補だけを確認します。通常のapplyでは削除を行いません。意図した候補だけだと確認した場合に限り、`resoloop apply content/main.json --prune --yes --json` で不要な要素を削除して宣言どおりの状態に揃えます。不要になった親Slotは、配下の管理対象を含めて1回のSlot削除に集約されます。処理の途中で失敗しても自動で元には戻らないため、失敗時は結果に含まれるチェックポイントのファイルを残したまま同じapplyを再実行します。

## 6. AIエージェントと反復する

機械処理では `--json` を標準にすると、成功時は `data`、失敗時は `error.code`、`context`、`suggestions` を安定して利用できます。

`resoloop init` は同梱スキルを個人用スキルではなく、Resoniteコンテンツプロジェクトの `.agents/skills/` に自動的にインストールします。

~~~powershell
resoloop init .
resoloop skills sync --check
~~~

Codexはカレントディレクトリからリポジトリルートまでの `.agents/skills/` を読み込むため、これらのスキルはこのプロジェクト内でのみ利用されます。`skills sync --check` で配布ハッシュとの差分を読み取り専用で確認でき、`skills sync --update` は前回のハッシュと一致する未編集スキルだけを更新します。ユーザーによる編集は `SKILL_SYNC_CONFLICT` として保護されます。`.agents/skills/` とロックファイルをバージョン管理に含めれば、チームで同じワークフローを共有できます。Codexが変更を検出しない場合は再起動してください。

エージェントには、対象のプロジェクトディレクトリ、実現したい内容、変更してよい範囲を伝えます。安全な基本ループは次のとおりです。

1. `doctor` と範囲を制限した `hierarchy` / `find` で現在の状態を観測します。
2. `type search` / `type describe` でランタイムAPIを確認します。
3. Gitで管理しているJSONまたは `.pg` ソースを編集します。
4. JSONは `diff --brief` で検証と変更対象の確認を行います。単独の `validate` はオフライン作業に、`validate --strict` はランタイムの型に関する問題の切り分けに使います。
5. applyまたはFlux deployを実行します。
6. `inspect --members` で結果を再観測し、差分があれば修正します。

## 7. 安全な後片付け

IDはResoniteLinkセッション内だけで有効です。セッションが変わったら、保存していたIDを再利用せず、名前とパスから再取得してください。

~~~powershell
$matches = resoloop find --name ResoLoop_Test_MyResoniteProject --exact --json | ConvertFrom-Json
$matches.data
~~~

結果が1件だけで、削除対象が意図したテストSlotだと確認した場合に限り、そのIDを削除してください。

~~~powershell
$exactId = $matches.data[0].id
resoloop inspect $exactId --json
resoloop slot delete $exactId --yes --json
~~~

`Root`、未確認のID、曖昧なパスに対して削除を実行しないでください。resoloopは `Root` の削除を拒否し、delete/removeには明示的な `--yes` が必要です。

## よくある問題

- `RESONITE_LINK_URL_MISSING`: 現在のポートを `RESONITE_LINK_URL` または `--url` に設定してください。
- `CONNECTION_FAILED`: 対象ワールドでResoniteLinkが有効になっているか、画面上のポートと一致しているか確認してください。
- `COMPONENT_TYPE_NOT_FOUND`: `type search` の完全な型名を使ってください。
- `COMPONENT_MEMBER_NOT_FOUND`: `type describe` で継承memberを含む定義を再取得してください。
- `APPLY_OWNERSHIP_UNVERIFIED`: 既存のルートをinspectし、管理対象に取り込む意図がある場合だけ `--adopt` を使ってください。
- `REQUEST_TIMEOUT` / `COMMAND_TIMEOUT`: stderrの進捗と状態ファイルを確認し、Resoniteの応答性を改善してから同じapplyを再実行してください。
- `FLUX_SDK_NOT_FOUND`: Flux-SDK 1.9.0をインストールするか、`RESOLOOP_FLUX_EXECUTABLE` を設定してください。
- Fluxの型解決エラー: `RESONITE_MANAGED_DATA_PATH` または `--library-path` に実際のResoniteマネージドDLLディレクトリを指定してください。
- 詳細が必要な場合: `--verbose` を付け、必要に応じて `RESONITE_LOG_PATH` を設定して `resoloop logs --tail 200 --json` を使ってください。
