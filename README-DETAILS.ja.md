[English](README-DETAILS.md)｜[日本語](README-DETAILS.ja.md)

# resoloop 詳細資料

人間向けの概要と導入手順は [English README](README.md) / [日本語 README](README_JA.md) を参照してください。この文書には、エージェント向けの操作手順、コマンド仕様、宣言的なapply、取り込み・オフライン解析、Flux-SDK、設計、制約をまとめています。

resoloopは、CodexやClaude CodeなどのAIエージェントがResoniteを

観測 → 実装 → 適用 → 検証 → 解析 → 修正

のループで操作するための非対話CLIです。ResoniteLinkをそのまま扱うのではなく、Slot、Component、member、ランタイム型という安定した概念へ対応付けます。v0.1では、プロジェクトの初期化・診断、接続、階層（Hierarchy）の取得・検索・検査、Slot・ComponentのCRUD、Reflection、再利用可能なJSONによるapply、scene/testの成果物、再適用しても不要な変更が出ない安全な差分適用、Flux-SDKのビルド・ホットデプロイ、ログのtailを実装しています。

## Agent reading guide

- [Reflection metadata and caching](#reflection-metadata-and-caching)
- [Declarative apply and recovery](#declarative-apply)
- [Existing content import](#existing-content-import)
- [Offline bundle analysis](#offline-bundle-analysis)
- [Declaration scaffolding and Canvas framing](#declaration-scaffolding-and-canvas-framing)
- [UIX authoring](#uix-authoring)
- [Flux-SDK](#flux-sdk)
- [Known limitations](#known-limitations)

## Architecture

~~~text
Agent / Codex Skills
        │
        ▼
   RLoop.Cli ───────► RLoop.Flux ─────► flux-sdk / FluxSDK.Core
        │
        ▼
   RLoop.Core (models, workflows, IResoniteClient)
        │
        ▼
   RLoop.ResoniteLink (0.13.1 adapter)
        │
        ▼
   ResoniteLink WebSocket ─────────────► Resonite
~~~

ResoniteLinkへの依存はAdapterに隔離されています。上位層は公式ライブラリの生JSONや型に依存しません。Flux-SDKのコンパイラは再実装せず、CLIと公式のプログラマティックAPIを利用します。

## Requirements

- Windows 10/11
- .NET SDK 10
- 対象のResoniteワールドでResoniteLinkを有効化
- ProtoFlux利用時はFlux-SDK 1.9推奨
- FluxのReflection用のResoniteマネージドDLLディレクトリ

Resonite本体のデコンパイルはビルドや実行の必須要件ではありません。

## Installation

0.1.0はPreview表記を外した正式版です。NuGetから導入できます。ソースからビルドする場合は下記の手順を使用します。

~~~powershell
dotnet tool install --global ResoLoop --version 0.2.0
resoloop --version
~~~

正式版の更新:

~~~powershell
dotnet tool update --global ResoLoop --version 0.2.0
~~~

リリース自動化とnuget.org Trusted Publishingの設定は[docs/RELEASING.md](docs/RELEASING.ja.md)を参照してください。

ソースから検証・パッケージを作成する場合:

~~~powershell
dotnet build ResoLoop.slnx -c Release
dotnet test ResoLoop.slnx -c Release --no-build
dotnet pack src/RLoop.Cli/RLoop.Cli.csproj -c Release --no-build -o artifacts
dotnet tool update --global --source .\artifacts ResoLoop --version 0.2.0
~~~

開発中は次のコマンドでも実行できます。

~~~powershell
dotnet run --project src/RLoop.Cli -- help
~~~

## ResoniteLink configuration

preview.13には[ResoniteLinkセッション探索](docs/DISCOVERY.ja.md)があります。`resoloop discover --json` で候補を取得し、`resoloop status --url auto --json` で一意な候補へ接続できます。複数ある場合は `--session '正確な名前またはID'` で選択します。既定では12秒間UDP通知を受信し、ポート総当たりは行いません。通常のURL設定の優先順位は維持されます。

手動で指定する場合は、Resoniteに表示された現在のポートを設定します。ポートは起動ごとに変わるためハードコードされていません。

~~~powershell
$env:RESONITE_LINK_URL="ws://localhost:12449"
resoloop status --json
~~~

設定の優先順位:

1. CLI引数: --url, --timeout, --command-timeout, --library-path, --texture-transfer
2. 環境変数: RESONITE_LINK_URL, RESOLOOP_TIMEOUT_SECONDS, RESOLOOP_COMMAND_TIMEOUT_SECONDS, RESOLOOP_FLUX_EXECUTABLE, RESONITE_MANAGED_DATA_PATH, RESOLOOP_TEXTURE_TRANSFER
3. カレントディレクトリから親方向へたどって最初に見つかる .resoloop.json
4. %USERPROFILE%\.resoloop\config.json

URLが指定されていない場合はRESONITE_LINK_URL_MISSINGを返します。設定例は[examples/resoloop.example.json](examples/resoloop.example.json)です。

## Quick start

自分のプロジェクトをゼロから開始する手順は[docs/QUICKSTART.md](docs/QUICKSTART.ja.md)にまとめています。今後の実装順は[docs/ROADMAP.md](docs/ROADMAP.ja.md)を参照してください。

~~~powershell
resoloop init MyResoniteProject
Set-Location MyResoniteProject
resoloop skills sync --check
$env:RESONITE_LINK_URL="ws://localhost:<current-port>"
resoloop doctor
resoloop validate content/main.json --json
resoloop plan content/main.json --json
resoloop apply content/main.json --json
~~~

AIエージェントから実行する場合は --json を標準にしてください。

~~~powershell
resoloop status --json
resoloop hierarchy --depth 2 --json
resoloop find --name Cube --json
resoloop inspect Root/MyObject --members --json
resoloop find --name Status --under Root/ResoLoop_Test_Game --direct-children --json
resoloop inspect Root/ResoLoop_Test_Game --component Slider --member SnapPositions --depth 4 --json
resoloop type search Grabbable --json
resoloop type describe FrooxEngine.Grabbable --json
resoloop type describe FrooxEngine.StaticTexture2D --member PreferredProfile --json

$slot = (resoloop slot create --parent Root --name ResoLoop_Test --position 0,1.5,2 --json | ConvertFrom-Json).data.id
$component = (resoloop component add $slot FrooxEngine.Grabbable --set Scalable=true --json | ConvertFrom-Json).data.id
resoloop component set $component Scalable false --json
resoloop inspect $slot --members --json
resoloop slot delete $slot --yes --json
~~~

memberの中身（値）を省いた軽量な観測には `resoloop hierarchy --under Root --depth 1 --include-components --summary --json` を使えます。必要なサブツリーが分かったら、`--under` をそのSlotに絞ります。宣言したSlotのフィールドをネイティブdriverへ接続する場合は `$slot-member:crystal.Rotation`、Componentのフィールドには `$member:componentKey.MemberName` を使い、接続前にdriverの型を確認してください。[宣言形式](docs/DECLARATIVE.ja.md)と[鍛冶屋テストの改善](docs/BLACKSMITH-FEEDBACK.ja.md)を参照してください。

Reflectionでmemberがリストだと確認できた場合、対応済みのフィールド・参照要素はJSON配列で設定できます。たとえばMeshRendererへマテリアルプロバイダーを割り当てる場合:

~~~powershell
resoloop component set $renderer Materials ('["' + $materialProviderId + '"]') --json
~~~

成功時の出力:

~~~json
{"ok":true,"data":{"id":"Reso_...","updated":true}}
~~~

自己修正可能な失敗時の出力（stderr、非ゼロの終了コード）:

~~~json
{"ok":false,"error":{"code":"COMPONENT_TYPE_NOT_FOUND","message":"Component type 'Grabbabl' was not found.","context":{"query":"Grabbabl"},"suggestions":["[FrooxEngine]FrooxEngine.Grabbable"]}}
~~~

終了コードは、2=引数、3=設定、4=接続、5=未検出（not found）、6=検証（validation）、7=操作、8=タイムアウト、9=外部ツール失敗です。

## Command reference

| 領域 | コマンド |
|---|---|
| プロジェクト | init, doctor |
| 接続 | status, ping |
| 観測 | hierarchy, find, inspect, observe |
| 既存コンテンツ | import, bundle summary/tree/find/inspect/refs/extract/collect-dependencies |
| Slot操作 | slot create, slot set, slot delete --yes |
| Component操作 | component list/inspect/add/set/remove |
| Reflection照会 | type search, type describe, type query, type check |
| 宣言的な操作 | validate, plan/diff, apply [--prune --yes], scene summary, capture, test |
| Flux連携 | flux status/check/build/watch/deploy/deploy-manifest |
| 診断 | doctor, logs |

全オプションは `resoloop help`、事故を防ぐための詳細は `resoloop help apply` / `resoloop help diff` で確認できます。hierarchyの既定のdepthは2、findは8です。大規模なワールドでは `find --under` / `--direct-children` や `inspect --component` / `--member` を優先し、depth -1の指定は避けてください。削除には --yes が必須で、Rootの削除は常に拒否されます。statusの `connectionId` はResoniteLink接続ごとの診断情報です。生成コンテンツのチェックポイントは、`worldSessionId` が一致する場合に保存IDを照合し、ワールドが変わった場合や同一性を確認できない場合は保存したパスやComponentの構成情報から再解決します。

## Reflection metadata and caching

Reflectionでは、`type query --request FILE.json --json` を使って必要なmemberとenum候補を一括取得できます。リクエスト形式は `schema describe reflection --json` で確認できます。保存した型定義は、Resonite・ResoniteLinkのバージョンとAdapter/Coreのビルドが一致する限り期限なしで保持され、check・diff・apply・値変換にも利用されます。ローカル接続のポートが変わっても失効しません。`verified: true` にはバージョン一致によって信頼した結果も含まれ、`source: version-cache` と元の観測時刻で見分けられます。`--refresh` は実機から更新、`--cache off` はディスクを読み書きせずに実機へ照会、`--cache-dir DIR` は保存先を指定します。MODやDLLの構成を変えた場合は更新してください。ID・現在値・参照先は毎回実環境から確認します。`type check --manifest FILE.json --brief --json` はstrict検証を実行しますが、diffやapplyの直前に重複して実行する必要はありません。[設計・実測結果](docs/REFLECTION-EFFICIENCY.ja.md)を参照してください。

## Declarative apply

[examples/agent-test.json](examples/agent-test.json)を参照してください。

~~~powershell
resoloop diff examples/agent-test.json --brief --report artifacts/plan-01.json --json
resoloop apply examples/agent-test.json --json
~~~

Material、家具、照明、ReflectionMaterial、TouchButtonを含む入れ子構造の実例は[examples/house-world.json](examples/house-world.json)です。

~~~powershell
resoloop apply examples/house-world.json --json
~~~

スキーマv1では、トップレベルに `schemaVersion: "1"`、`ownership.key`、ルートの `slot.key` が必要です。ownershipごとのstateは既定でプロジェクト内の `.resoloop/state/<ownership>.json` に保存され、途中経過もチェックポイントとして記録されます。このディレクトリは `resoloop init` が生成するignore設定により、バージョン管理から除外されます。

`children` でSlot階層を宣言できます。SlotとComponentに明示した `key` は、名前変更、親の変更、セッション変更後の再解決に使われます。明示した `key` を持つSlotの親変更はIDを維持する `relocate` として、明示した `key` を持つComponentの親Slot変更は新規作成・参照の張り替え・旧Component削除として計画・適用（plan/apply）されます。ResoniteLinkはリスト要素を削除できないため、`fields` 直下に宣言したリストmemberの要素数が実機より少ない既存Componentと、宣言の `type` が変わったキーのComponentも、同じSlot上での新規作成・参照の張り替え・旧Component削除（plan上は `recreate`）として扱います。syncObject内などの入れ子のリストはこの作り直しの対象外で、短く宣言しても要素数が宣言どおりに揃う保証はありません。同じSlotに同じ型のComponentを複数宣言する場合は、それぞれにキーが必要です。`identityFields` には不変な管理対象memberを指定でき、管理対象どうしの参照関係もstateへ保存されるため、同型のComponentが後から挿入されても再接続時に別インスタンスへ誤って結び付けず、正しい対象を再解決できます。`fields` はapplyのたびに宣言どおりの値へ揃えるフィールド、`initialFields` はComponentの新規作成時だけ設定して実行時データを上書きしないフィールドです（リストmemberの要素数を減らす再applyや `type` を変える再applyではComponentを作り直すため、初期値に戻ります）。`managedFields` はresoloopが宣言値へ揃えるposition/rotation/scaleの範囲を限定し、`preserveWorldTransform` は既存Slotの現在のローカルトランスフォーム値を保持します。親変更時は `relocationTransform: "local"` が既定で、`"world"` を指定すると旧ワールドトランスフォームから新しいローカルトランスフォームを計算して以後保持します。装備などで実行時に親が変わるアイテムのルートには、識別用の管理Componentの構成と `runtimeRelocatable: true` を宣言できます。保存パスが見つからない場合は、対象を一意に特定できるときだけ再解決し、移動中のplan/applyは変更前に停止します。planのrelocate理由にも選択したポリシーが表示されます。キーを変更するときは `migrateFrom` を使うことで、ワールド上のオブジェクトを作り直さずにstateを移行できます。フィールドから `$slot:key`、`$component:key`、`$member:key.MemberName`、`$asset:key` を参照でき、前方参照も利用できます。旧来の `$ref:key` も互換性があります。vector、quaternion、colorはJSON配列またはオブジェクトが標準形式で、従来のカンマ区切り文字列も互換入力として受理されます。

`inspect`、`slot`、`component`、`item audit` でもstableセレクターを使用できます。例: `resoloop component inspect '$component:controller' --state .resoloop/state/item.json --json`。生のIDは接続単位で有効ですが、stableセレクターはstateに保存されたパス、型、識別情報、参照関係から現在のIDへ再解決されます。

preview.10より後のソースでは、チェックポイントのスキーマ2にSlot名の配列を保存し、`/`・`\`・前後の空白を含む名前をそのまま保持します。PowerShellでの厳密な指定例は `resoloop slot inspect 'path:["Root","A/B"," Label "]' --json` です。同名の兄弟は初回の検証で拒否されます。旧stateは次回保存時に移行されますが、旧版のCLIはスキーマ2を読み込めません。宣言スキーマは `"1"` のままです。UIXの参照切り替え、チェックポイント競合、画像の市松模様の調査については[test14改善記録](docs/UIX-TEST14-FEEDBACK.ja.md)を参照してください。

include、parameter/variable、prototype/instance、repeat、asset、camera、assertionの仕様は[docs/DECLARATIVE.md](docs/DECLARATIVE.ja.md)にまとめています。houseのサンプル宣言は3ファイルへ分割し、22個のボックスと4本のテーブル脚をプロトタイプ化しました。展開結果の69 Slot・148 Componentを維持したまま、宣言サイズは46,178バイトから42,430バイトへ8.1%削減されています。

`validate` は接続なしでスキーマ・値の形状・キー・参照を検査し、`validate --strict` は接続先の実行時Reflectionを使ってComponentとmemberを検査します。`plan` はワールドを変更せずにcreate/update/no-opを列挙します。既存のルートを初めて管理対象へ取り込む場合は、inspectとplanで対象が完全一致することを確認してから一度だけ `--adopt` を付けます。stateがある通常の再適用では不要です。

`initialFields` に書いたstableセレクターも、チェックポイントのComponent照合条件になります。実行中に別のComponentが参照先を変える場合は、駆動元の結線だけを宣言してください。駆動元と確認された設定と、その受け側の参照が同じ宣言にある場合、strict検証、diff、applyは変更前に停止します。旧チェックポイントの参照条件を外すときは、diffで既存のComponentを再利用できることを確認してからapplyしてください。`observe` とFluxバインディングは、applyで更新したチェックポイントを使います。

~~~powershell
resoloop plan content/main.json --json
resoloop diff content/main.json --changes-only --json
resoloop diff content/main.json --deletes-only --json
resoloop apply content/main.json --profile --json
resoloop diff content/main.json --json
resoloop scene summary content/main.json --output artifacts/scene.json --json
resoloop capture content/main.json --camera main --output artifacts/main.svg --json
resoloop capture content/main.json --camera main --output artifacts/main.jpg --json
resoloop test content/main.json --json
~~~

applyの最終JSONはstdout、進捗はstderrへ分離されます。plan/diffのJSONは常に全変更を `changes` 配列へ分離し、`--changes-only` / `--creates-only` / `--deletes-only` / `--summary` は `operations` の表示量だけを絞ります。`--prune --yes` は不要になった親Slot配下を1回の親削除へ集約します。機械処理できる進捗が必要な場合は `--ndjson-progress`、表示を抑える場合は `--quiet` を使います。`--timeout` は各ResoniteLinkリクエストのタイムアウト、`--command-timeout` はコマンド全体のタイムアウト期限です。Ctrl+Cや期限超過で中断した場合はstateファイルと完了件数が報告され、同じapplyで再開できます。

### Generated-content labels

resoloopが生成する作業ルートには `FrooxEngine.AI_GeneratedContent` を自動で付与し、`Source` に実行中のツール名とバージョン（例: `[resoloop 0.1.0]`）を記録します。宣言ツリー内の持ち運び・装備用ルートにも同じタグを付与します。

### Saved assets and Component recovery

ワールドの保存・再読込後は、stateの `assetFields` に記録した `$asset:` 宣言が一致する場合、import済みアセットの `resdb:///` URLを保持します。記録のない旧stateで対応関係を確認できない場合は、変更前に `APPLY_ASSET_MIGRATION_UNVERIFIED` で停止します。アセットの実体を確認し、マニフェストのアセットのsourceに検証済みの保存先URI（例: `"source": "resdb:///…"`）を明示してから `diff` を再実行してください。変更済みの宣言だけで対応を推測したり、stateを削除して検査を回避したりしないでください。フィールドへ書き込む前に、古いアセット対応の記録を無効化します。書き込みが中断した場合はチェックポイントを保持し、同じマニフェストで再実行してください。

ワールドセッションが一致するとき、またはワールドセッションが不明でも観測したSlot IDが変わっていないときに、保存していたComponent IDが消えて同じ型の別Componentが残っていると、plan/applyは変更前に `STABLE_COMPONENT_AMBIGUOUS` で停止します。型や位置だけでその候補を採用することはありません。チェックポイントを残したまま、失われた対応関係を確認してください。意図して削除した場合は、stateをバックアップしたうえで、古いと確認できたComponentのキーだけを削除してください。これにより、applyで新しい管理Componentを作成できるようになります。

再読込後に参照からComponentを探し直すとき、`diff` と `apply` は現在の展開済み宣言にも残っているstableセレクターのmemberを照合に使います。参照先は前回のチェックポイントに保存した値で照合します。照合条件を減らした結果、残っている同型Componentを一意に特定できない場合は、変更前に `STABLE_COMPONENT_AMBIGUOUS` で停止します。更新した宣言を安全にapplyした後、そのチェックポイントを使って `observe` やFluxバインディングの参照を解決してください。

### List shrink and recreation

ResoniteLinkはリストの要素を削除できません。`fields` 直下の `MeshRenderer.Materials` などのリストmemberを実機より短く宣言すると、`diff` は `recreate` を示し、applyは同じSlot上でComponentを作り直します。宣言の `type` を変えたキーも、Componentの型はその場で変えられないため同様に作り直します。syncObject内などの入れ子のリストは作り直しの対象外であり、短く宣言しても宣言どおりの要素数になる保証はありません。作り直しでは、宣言したフィールドで新しいComponentを作成してリストを確認し、管理Componentの参照を張り替えてから、旧Componentを `--prune` なしで削除します。新しいComponentでは、`initialFields` は宣言の初期値に、宣言していないmemberは型の既定値に戻ります。applyが読み取った範囲で、管理Componentの宣言済み参照以外から旧Componentが参照されている場合は、変更前に `APPLY_LIST_SHRINK_REFERENCED` で停止します。また、実行環境側で置換先のリストが宣言より長いまま残る場合は、旧Componentを削除する前に `APPLY_LIST_SHRINK_NOT_CONVERGED` で停止し、安全に取り消せる置換先だけを削除します。既に参照されている置換先や、旧Componentが消えている場合は、置換先とチェックポイントを残します。中断した作り直しを同じセッションで再開できない場合は、変更前に `APPLY_RECREATE_INTERRUPTED` で停止します。エラーごとの `recovery` と `suggestions` に従い、原因を直さないまま再実行するのは避けてください。apply前の `resoloop test` は、`diff` が `recreate` を計画した場合でも、現在存在するComponentを検査します。

## Existing content import

```powershell
resoloop import Root/WorldRoot --output artifacts/worldroot-import --url ws://localhost:PORT --command-timeout 600 --json
resoloop diff artifacts/worldroot-import/manifest.json --summary --profile --report artifacts/import-plan.json --json
# Optional: split a large observation into hashed groups sharing the same keys/state.
resoloop import Root/WorldRoot --output artifacts/worldroot-split --split-slots 256 --url ws://localhost:PORT --command-timeout 600 --json
```

`import` は指定したサブツリーそのもの、Reflection、取得した外部依存のIDを読み取ります。書き出すのは、変数展開を使わないリテラル形式の `origin: existing` マニフェスト、観測したすべてのSlot・Component・memberと各型の対応状況を含む変更不可の `snapshot.json`、編集の基準値を記録する `state.json`、制限事項を記録する `report.json` です。名前（同名の兄弟を含む）、トランスフォーム、実行時の値、未知のComponent、外部参照、既存のタグは保持されます。importが `AI_GeneratedContent` を付与することはありません。再importには新しいディレクトリが必要で、以前の編集や観測を上書きすることはありません。4つのファイルはまとめて保管してください。これは観測と管理のためのバンドルであり、持ち運べるワールドやアセットのバックアップではありません。

初期状態の `existing.changes` は空です。**ランタイムが管理する値が変化しても、diffは変更0件と報告します**。編集するには、`snapshot.json` で対象のComponentキーと基準値を特定し、現在のReflectionを確認したうえで、必要なフィールドだけを `manifest.json` に追加します。例: `"changes": { "c000042": { "Intensity": 2 } }`（例のキーとmemberは確認済みの対象に置き換えてください）。`apply` の前に `diff` を実行し、1フィールドの更新内容を確認してください。編集に成功するとローカルの基準値が更新されます。ワールド側で同時に編集されていた場合は `IMPORT_EDIT_CONFLICT` になります。書き込みが中断した場合は同じ宣言で再試行でき、applyは書き込んだ値を1つずつ再検査します。検査と書き込みはアトミックではありません。

P1では参照関係と外部依存も `snapshot.references` に記録します。`existing.referenceChanges[REFERENCE_KEY]` で、importした `component`、`slot`、`member`、`slotMember`、`external` のいずれかを参照先に選びます（`null` で切断）。たとえば `"referenceChanges": { "r000003": { "kind": "member", "key": "c000012", "path": [{"member":"Values"},{"index":1}] } }` は入れ子のmemberを選び、`{"kind":"external","key":"e000002"}` は取得済みの依存を所有も編集もせずに選びます。例のキーとパスは、このバンドルで確認した観測値に置き換えてください。パスはリテラルのmember名、インデックス、辞書のキーで指定し、ドット区切りの文字列として解析することはありません。新しく割り当てるには、Reflectionで型の互換性が確かめられている必要があります。書き込みは直接参照、SyncObjectの一部、長さを変えない参照リストに対応します。リスト要素のIDと順序は検証され、関係のない参照は保持されます。競合した場合は変更前に停止します。中身を取得できていない外部の参照先はそのまま維持できますが、新しく割り当てることはできません。詳しくは[参照の管理と検証](docs/EXISTING-REFERENCES.ja.md)を参照してください。

`Position`、`Rotation`、`Scale`、`IsActive`、`IsPersistent`、`Tag`、`OrderOffset` を明示的に編集するには `existing.slotChanges` を使います。例: `"slotChanges": { "s000042": { "Tag": "${0}:literal", "IsActive": false } }`。トランスフォームはローカル座標で、Rotationは正規化したクォータニオンです。Tagに空文字列を指定すると消去されます（実行時に未設定のTagはnullの場合があります）。基準値・現在値・目標値を確認したうえで、指定した属性だけを送信し、指定していない属性の実行時の値はそのまま保持します。NameとParentの変更は、このimport手順では引き続き非対応です。

`--split-slots 256` は、スキーマ3のスナップショットインデックスと、`snapshot/` 内のハッシュ名ファイルを書き出します。キーはすべてのパートで1つの名前空間を共有するため、IDをコピーしなくても前方参照を解決できます。任意の `existing.editFiles` には相対パスのJSONファイルを列挙します。各ファイルには `schemaVersion: 1`、一致する `ownershipKey` と `snapshotSha256`、必要に応じて `changes`・`referenceChanges`・`slotChanges` を含めます。重複した編集は互いに上書きせず、エラーになります。各パートはリテラル形式で記述されており、1つのimportに結び付いてその単一のstateを使います（独立したimportではありません）。ディレクトリ全体をまとめて保管してください。例と検証は[分割バンドルとSlotの編集](docs/EXISTING-BUNDLES-SLOTS.ja.md)を参照してください。

未対応のコンテナ、イベント、未知の型は観測のみの扱いです。既存コンテンツのimportでは、コンテンツの作成、作り直し、prune、移動、自動タグ付けはできません。一致するワールドセッションの通知（UDP探索）、現在のセッションで有効なインスタンスID、親子関係、型が必要です。セッションが変わった場合は `IMPORT_SESSION_CHANGED` で停止します。対応付けが見つからない場合や曖昧な場合は報告され、影響を受ける対象への編集は停止します。同名の別オブジェクトや並び順による代替の照合は行いません。ワールドを再起動した後は再importし、保留中の編集を移す前に内容を確認してください。異なるバンドルの間でキーを使い回すことはできません。P0と単一ファイルのP1のスナップショットは引き続き読み込めます。importしたstateはこの手順専用であり、基本コマンドのstableセレクターで使う生成コンテンツ用の `--state` ファイルではありません。

[既存コンテンツのimport仕様と検証](docs/EXISTING-IMPORT.ja.md)と[ResoniteLinkへのIssue下書き](docs/RESONITELINK-IMPORT-ISSUES.ja.md)も参照してください。

## Offline bundle analysis

importしたコンテンツは `resoloop bundle summary|tree|find|inspect|refs` を使ってオフラインで調査できます。たとえば、`resoloop bundle find artifacts/worldroot-split --text EnemySpacing --json` は保存したmemberの名前と値を検索し、`resoloop bundle refs artifacts/worldroot-split --key c000123 --direction in --json` は記録された被参照（入ってくる参照）をたどります（例のキーは置き換えてください）。`bundle collect-dependencies` は編集の所有範囲を広げずに、範囲を限定した外部の観測を保存します。`bundle extract` は取得済みデータに基づく分析用の抜粋を書き出します。制限、セッション要件、例については[オフライン分析と依存の取得](docs/BUNDLE-ANALYSIS.ja.md)を参照してください。これらのコマンドはバージョン0.1.0に含まれています。

## Declaration scaffolding and Canvas framing

新しい宣言は、オフラインで生成した構造の雛形から始められます。必要なスキーマの節だけを確認してください。出力例はパーサーの定義（DTO）から自動生成されます。プロバイダーの雛形には見た目の設定を含みません。

~~~powershell
resoloop manifest scaffold --key panel --output content/panel.json --json
resoloop schema describe camera --json
resoloop manifest scaffold --kind provider --key front-material --type '[FrooxEngine]FrooxEngine.UI_UnlitMaterial' --output content/front.node.json --json
resoloop validate content/panel.json --json
# After appending the provider node, designing and applying the panel:
resoloop capture content/panel.json --frame '$slot:canvas' --view front --output artifacts/front.jpg --json
resoloop capture content/panel.json --frame '$slot:canvas' --view rear --output artifacts/rear.jpg --json
~~~

`--frame` には、ワールド上に存在する平面Canvasを1つだけ含むSlotそのものを指定します。計算にはそのコライダーと祖先のトランスフォームを使います。コンテンツのスケールは保持されます。はみ出した子、曲面の形状、反転したスケール、遮蔽がある場合はカメラを明示してください。`validate`/`diff` は、同じSlotにある同じ型のComponentについて、同一性を判別できない可能性がある場合、安全側に倒して警告を出します。新しいコンテンツでは、名前を付けたプロバイダーを分けることでこの曖昧さを避けられます。仕様と検証は[作成支援](docs/AUTHORING-ASSISTANCE.ja.md)を参照してください。

## Blender modeling

`resoloop blender find`、`blender run SCRIPT.py`、`blender export FILE.blend` を使って、バックグラウンドPythonによるモデル制作からResoniteへのimportまで進められます。BlenderはPATHに登録されていなくても検出でき、事前に起動しておく必要はありません。同梱の `resonite-blender` スキルは、造形、VR向けのリソース設計、静的メッシュのUV・法線・テクスチャ・マテリアルのimportを扱います。Blenderが未インストールの場合はユーザーの許可を確認し、CLIが勝手にインストールすることはありません。

exportは、レビュー可能なapply用バンドルを新しい出力ディレクトリへ生成します。この時点ではレンダリングもワールドの変更も行いません。

~~~powershell
resoloop blender find --json
resoloop blender run modeling/model.py --arg=artifacts/prop.blend --json
resoloop blender export artifacts/prop.blend --output content/prop-v1 --name Prop --parent VERIFIED_PARENT --json
# 部品ごとの階層・ピボットと、直接接続した PBR 用データ画像を保持する場合
resoloop blender export artifacts/prop.blend --output content/prop-v2 --name Prop --parent VERIFIED_PARENT --preserve-hierarchy --pack-pbr --json
resoloop validate content/prop-v1/model.apply.json --strict --json
resoloop diff content/prop-v1/model.apply.json --state .resoloop/state/prop.json --json
resoloop apply content/prop-v1/model.apply.json --state .resoloop/state/prop.json --json
~~~

`modeling/model.py` は自分のプロジェクトの制作スクリプトに、`VERIFIED_PARENT` は現在のワールドで確認した親Slotに置き換えてください。`--preserve-hierarchy` は部品の階層とピボットを保持し、`--pack-pbr` は対応する直接接続のPBRデータ画像をResonite向けにパッキングします。検出パスの上書き、テクスチャのパッキング、対応シェーダー、テスト手順と制約は[Blenderワークフロー](docs/BLENDER.ja.md)を参照してください。

UVを持つn-gonと、生成・編集された画像バッファの現在のピクセルに対応しています。Blender 5でも、接線計算後にUV座標とレンダリング対象（render-active）を先頭にしたUVチャンネル順を保持します。未修正版でUVが破損したバンドルは自動修復されないため、元の `.blend` から新しい出力ディレクトリへ再exportしてください。テクスチャのカラープロファイルは、`resoloop type describe FrooxEngine.StaticTexture2D --member PreferredProfile --json` で実行環境のenumを確認します。item auditが返す外部参照候補と未使用のallow指定も確認してください。[制作テストの改善と検証](docs/BLENDER-FEEDBACK.ja.md)に記録があります。

Resoniteはテクスチャと音声のファイルをResonite自身のホスト上で開きます（メッシュはCLIが内容を送ります）。Windows上のResoniteに対してWSL2のDev Containerや別PCからapplyすると、CLI側のパスをResoniteが開けず、新規テクスチャの取り込みが `REQUEST_TIMEOUT`（Resoniteは約50秒後に失敗を返すため）または `ASSET_IMPORT_FAILED` で停止します。この構成では `--texture-transfer data`（環境変数 `RESOLOOP_TEXTURE_TRANSFER`、`.resoloop.json` の `textureTransfer`）を使うと、CLIが画像をデコードしてピクセルデータを送信します。既定は `file` です。読み取れない形式はワールドを変更する前に `ASSET_TEXTURE_UNDECODABLE` で停止します。音声は `data` 指定でもファイルとして取り込むため、plan/diffが `ASSET_AUDIO_FILE_TRANSFER` を警告します。対応形式、エラー、実機での比較は[テクスチャの転送方式](docs/TEXTURE-TRANSFER.ja.md)にまとめています。

新しいexportはプロバイダーを名前付きSlotへ分け、中断したapplyからの復旧に備えます。既存のルート直下のプロバイダー配置を保つには `--legacy-root-providers` を使用できます。strict検証、入れ子のSyncObjectの差分、Slotフィールドの観測、geometry / partial / pivots によるバウンディングボックス（bounds）の根拠の区別は後述の観測・検証手順に従います。[時計塔・戦車テストの改善](docs/CLOCKTOWER-FEEDBACK.ja.md)も参照してください。

制作では、まず要求される見た目を満たしてから、不要な重複などを省いてリソース量を調整します。モデル単体の合否判定にはセッション全体のFPSを使わず、そのモデル自体のジオメトリ、マテリアル、画像などを評価します。制作のためにBlenderで最終レンダリングを実行することは必須ではありません。

## UIX authoring

同梱の `resonite-uix` スキルは、共有Assets、Layoutの計測値、フィッティング、スクロール、入力状態、階層移行を扱います。既存のUIX Slotは移動先のComponentを準備してからrelocateし、新しいComponentキーはprune予定のIDを再利用しません。スキルのリファレンス配布と利用者編集の保護については、後述のCodex Skillsを参照してください。

~~~powershell
resoloop uix audit '$slot:panel' --state .resoloop/state/panel.json --depth 6 --max-slots 128 --json
resoloop validate examples/uix-responsive.json --strict --json
~~~

UIX auditは読み取り専用の部分的な構造観測です。レイアウト計算後の実サイズは取得できず unknown のままで、テクスチャ・マテリアル設定やButtonのカラーdriverが確認できても、画像の読み込みや描画の成功までは保証しません。`--strict` は警告も失敗として扱います。[レスポンシブ例](examples/uix-responsive.json)では、共有フォント、等幅カード、複数のフィールドを一時的に変更して挙動を確認し、元の値へ復元するプローブを示しています。`set-members` と明示的な展開上限については[宣言形式](docs/DECLARATIVE.ja.md)、検証済みの挙動と残る課題については[UIXフィードバック](docs/UIX-FEEDBACK.ja.md)を参照してください。

スキーマ2での正確なSlot名の保持、同名兄弟や不正アセットの事前検証、ライフサイクル変更後の参照再検証、チェックポイントにおける単一writerとreaderの共存、画像が市松模様になる原因を圧縮設定だけに決めつけずに切り分けた調査結果は、[test14改善記録](docs/UIX-TEST14-FEEDBACK.ja.md)にまとめています。

### 構造レシピと要約出力

`uix recipe list`、`uix recipe describe NAME`、`uix recipe export NAME --output NEW_FILE.json` は接続不要で実行できます。button・boolean-state・scroll-content・value-state・text-input・toggle・choice・sliderを通常のプロトタイプとして配布しています。色、形、文字、寸法、押下表現は固定せず、引数と接続口を通じて利用側の任意の構成と接続できます。choiceのselected出力からタブ、bool状態から開閉パネルも構成できます。詳しくは[接続例と制約](skills/codex/resonite-uix/references/recipes.md)と[検証雛形](skills/codex/resonite-uix/references/control-verification.md)を参照してください。ドロップダウンのフォーカス、外側クリック、キーボード操作には追加の実装が必要です。

`--brief` を付けたdiff/planは変更対象と理由を1回だけ出力し、`--summary --brief` では件数のみを出力します。UIX auditはSlot観測の全件列挙を省き、問題点・探索の打ち切り・partial（部分確認）状態の情報は残します。testは失敗したケースまたは構造確認のみのケースを表示します。applyの進捗表示は抑制しますが、`--ndjson-progress` を明示した場合はそのまま有効です。未対応の結果型は従来のデータを返します。

`--report NEW_FILE.json` は省略する前の完全な成功・エラーJSONを保存します。既存ファイルがある場合は拒否し、接続や変更を行う前に出力先を確保します。brief/report利用時は `--json` を付けなくてもJSON形式で出力されます。通常のJSON形式は変更しません。既存の `--summary` 単独では従来どおりchanges配列が残ります。

diff/planはオフライン検証と実行時Reflection検証を内部で実行します。通常の変更ループでは、validateの両モードを事前に重ねて実行する必要はありません。単独のvalidateはオフライン作業や診断用に維持しており、apply直前の再検証も維持します。要約表示を使っても、検証・観測の範囲や削除時の `--yes` 要件は変わりません。

### Direct recipes and batched observation

~~~powershell
resoloop uix recipe list --json
resoloop uix recipe describe button --json
resoloop uix recipe describe text-input --json
resoloop uix recipe export button --output content/recipes/button.json --json
resoloop diff content/main.json --brief --report artifacts/plan-01.json --json
resoloop apply content/main.json --brief --json
resoloop uix audit '$slot:panel' --state .resoloop/state/panel.json --brief --report artifacts/audit-01.json --json
~~~

新しいコンテンツでは、`{"$recipe":"button","$with":{"key":"accept","rect":{}}}` を `children` に直接宣言します。includeやexportは不要です。生成されるキーには `uix-button--accept` が接頭辞として付きます。書き出したプロトタイプは、固定して編集できる配線用として引き続き利用でき、既存のキーは変わりません。引数と接続口は[構造レシピ](skills/codex/resonite-uix/references/recipes.md)を参照してください。レシピの書き出しとレポートには新しいファイル名が必要です。`--brief` は出力する詳細情報を絞るだけで、検証内容は減らしません。diffはオフラインと実行時の検査を既に実行しており、applyは現在のワールドに対して改めて事前確認を行います。単独のvalidateは、オフラインでの作成や診断に引き続き使えます。完全なレポートは既存のJSON形式を保ちます。

既知の管理フィールドは `resoloop observe '$member:state.Value' '$member:toggle.TargetValue' --state STATE --json` でまとめて読み取れます。この読み取り専用コマンドはセレクターを64個まで受け付け、型付きの値と参照IDを返します。指定したフィールドが1つでも見つからない場合は失敗します。再接続後は通常のstableな再解決を使います。複数のComponentにまたがる値は順に観測したものであり、同一時点のスナップショットではありません。

## Flux-SDK

処理を実装する前に、目的に合う既存ComponentをReflectionで確認します。直接的で読みやすく実現できるならComponentを優先し、Componentでは実現できない処理や回りくどい構成になる部分にはFluxを使います。併用も可能です。Slot数・Component数に加え、同期範囲、出力の制御権、後からの読みやすさを比較します。[明るさスライダーの比較と評価](docs/PROTOFLUX-BRIGHTNESS-STUDY.ja.md)に具体例を記録しています。

[遅延して閉じるドア](docs/DELAYED-DOOR-STUDY.ja.md)は、押下時の期限書き込みと表示にComponent、時刻の加算・比較に7ノード、ホスト限定の起動時初期化に5ノードのFluxを使う併用例です。再操作では期限を上書きし、古い閉鎖処理を残しません。保存していた閉じる時刻とワールド時刻の寿命を揃えるため、起動時に期限を0へ戻します。実機で時間経過を確かめたプローブ結果と、未確認の操作・同期・保存後の再読込を分けて記録しています。

[慣性マーカー](docs/INERTIAL-MARKER-STUDY.ja.md)は、LocalUpdateで継続計算する対照例です。操作設定を共有し、各ユーザーのStoreで速度・位置を積分してローカル表示をDriveします。操作・表示はComponent、運動計算とホスト限定の初期化は別々のFluxにしています。

[使用者が計算する共有版](docs/SHARED-INERTIAL-MARKER-STUDY.ja.md)では、STARTを押した使用者をUpdateに指定し、位置・速度を共有フィールドへWriteします。同じ動きでも目的に応じて計算の担当者と状態の保存場所が変わる比較例です。操作は誰でも可能で、ユーザーから複数人試験で問題なしとの評価を受けました。参加・退出や保存再読込など個別条件の実施範囲は評価記録で区別しています。

[処理順序が重要な試行カウンター](docs/ORDERED-ATTEMPT-STUDY.ja.md)は、条件付きWriteを試した後、成功・スキップ・失敗のいずれでも試行を記録する対照例です。2つの処理をつなぐSequenceを1個だけ使い、記録やリセットが依存するWriteは `bind _uniqueName = (Target <- value).OnWritten;` で接続します。6ケースの実機プローブと、実際のボタン操作による評価を分けて記録しています。

~~~powershell
dotnet tool install --global Papaltine.FluxSDK --version 1.11.0
$env:RESONITE_MANAGED_DATA_PATH="D:\Users\star_\AppData\Local\RESO Launcher\profiles\profile1\Game"

resoloop flux check examples/flux/ResoLoopHello.pg --project examples/flux --json
resoloop flux node search DynamicImpulse --json
resoloop flux node describe DynamicImpulseTrigger --json
resoloop flux build examples/flux/ResoLoopHello.pg --project examples/flux --json
resoloop flux deploy --project examples/flux --module ResoLoopHello --parent ResoLoop_Test --json
resoloop flux validate-manifest examples/flux/resoloop.flux.json --json
resoloop flux deploy-manifest examples/flux/resoloop.flux.json --json
resoloop flux watch examples/flux/resoloop.flux.json --json
~~~

`.pg` に対するbuild/check/watchは既存のFlux-SDK CLIをラップしています。`flux node search/describe` はFlux-SDKの通常のメタデータ出力を、同名ノードも完全な識別子ごとに区別して保持するバージョン付きカタログへキャッシュします（1.9.0の `froox-docs --json` は同名キーで失敗するため使用しません）。`flux validate-manifest` は接続せずにJSONの形状、ソース、依存関係、モジュールポートとバインディングの一対一対応を検査します。JSONモジュールマニフェストに対するwatchは、依存順に成功したビルドだけを再デプロイします。`$slot:key` で指定した親は、ワールドのstateから現在のセッション向けに検証・再解決されます。モジュールの `bindings` では、Fluxの入力名を `mode: "source"`、出力名を `mode: "drive"` として `$slot:key` / `$component:key` / `$member:key.MemberName` へ接続できます。driveはmemberターゲットだけを受け付けます。明示したCLIの `--state` はカレントディレクトリ基準、マニフェスト内の `worldState`、`source`、`deployState` はマニフェスト基準です。Fluxの `int`/`int32`/`System.Int32`、`bool`/`System.Boolean` などのスカラー型エイリアスは同じ型として照合します。IDはワールドstateのComponentインデックス、管理member、`identityFields` を使って再解決されます。ソースのシグネチャにある未結線ポート、方向・型の不一致、Flux-SDK 1.9.xのinterface型グローバル入力はbuild/deploy前に、ビルド成功後にノードが0個だった場合はdeploy前に構造化エラーになります。deployはFlux-SDK 1.11のLoader.Deployを利用し、デプロイ先の `parentSlotId`、デプロイ前後に親配下を再観測して得たモジュール子 Slot の ID（`moduleSlotIdBefore` / `moduleSlotIdAfter`）、解決済みバインディング、チェックポイント復旧情報を返します。`doctor` は最小限のcheck/buildによる動作確認を実行し、明示したmanaged-dataのパスまたは自動探索が実際に成功するか確認します。

Flux-SDK 1.11は宣言名に `.pg` を付けたSlotを作成します（例: `ResoLoopHello.pg`）。同じ親に1.9形式の `ResoLoopHello` が残っている場合、二重に実行されるのを防ぐためデプロイ前に停止します。既存のSlotと配線を確認し、古いモジュールを移行してから再実行してください。

`resoloop doctor --library-path DIR --json` でDLLの探索先を指定できます。`resonite-managed-data` のプローブが失敗したら、メッセージに出たDLLと探索先を確認してください。SDKの全出力が必要な場合は、同じSDK・環境・実効パスで実在する小さな `.pg` に対して `resoloop flux check <file.pg> --json` を実行し、失敗時の `error.context.stdout` と `error.context.stderr` を確認します。`doctor --project DIR` を使った場合は、DIRに移動するか、実効の `--library-path` を絶対パスで渡してください。

#### Flux managed data and catalog

`flux node search` と `flux node describe` は、`--library-path DIR` または設定で明示したディレクトリについて、SDKバージョン、実パスへ解決したディレクトリ、およびその直下にある `.dll` の名前・リンク先の解決結果・サイズ・最終更新日時（UTC）を使ってキャッシュを識別します。拡張子の大文字・小文字は問いません。これらの値が変わるファイルの置換・追加・削除やリンク先の変更があった場合は再生成します。生成した結果は、DLLの状態が引き続き一致しているときに保存します。`FLUX_NODE_CATALOG_INPUTS_CHANGED` が出たら、DLLの更新が終わってから同じコマンドを再実行してください。

パス・サイズ・更新日時が変わらないファイルの差し替えや、SDKが設定ディレクトリ外から読み込むDLLは、このフィンガープリントで検知できないことがあります。再生成するには `resoloop flux node search QUERY --library-path DIR --refresh` を使います。SDKが自動探索したDLLのパスと一覧は取得できないため、自動探索時とフィンガープリントを確定できないときは毎回生成し、永続キャッシュのパスは表示しません。

`doctor` の `flux-node-comparison` は任意の警告項目です。接続先のResoniteのバージョンは `resonite-connection` に表示し、ローカルの項目には設定したDLLパス、読み取り可能な `Build.version`、代表DLLの属性を表示します。DLLとバージョンファイルは別々にコピーできるため、表示された値からDLLの新旧や互換性は判定できません。接続先から同じ範囲の完全なノード一覧を取得できる保証がないため、比較結果は理由を添えた「未判定」になります。

弾、標的、エフェクトなど多数の同型オブジェクトでは、各テンプレートに完全なFluxグラフを複製せず、テンプレート側は必要最小限のDriverやアダプターだけに留めます。インスタンスの状態は `Projectile/Active` のような型付き・名前空間付きのDynamicVariableへ置き、上限付きのオブジェクトプールを1つのコントローラーモジュールから走査・確保・更新・完全リセット・再利用します。これにより、プール数を増やしてもProtoFluxのモジュール数とデプロイコストが比例して増えません。[PooledProjectiles.pg](examples/flux/PooledProjectiles.pg)と[マニフェスト](examples/flux/pooled-projectiles.flux.json)が最小構成の例です。

`flux deploy-manifest` の再実行では、ソースおよび依存のハッシュと各バインディングの名前・方向・実際の接続先を確認し、一致すればワールド再読込後もモジュールを保持します。IDが同じでも配線を観測し、入れ替わった接続や曖昧な構造をno-opにはしません。`moduleSlotIdBefore` / `moduleSlotIdAfter` と各モジュールの `reason` で結果を確認してください。0.2.0のバインディング付きstateからは一度再デプロイが必要です。一致を検証できない構造も再デプロイ対象になるため、保持したい実行時状態がある場合は退避してから実行してください。[判定と互換性の詳細](docs/DECLARATIVE.ja.md)を参照してください。

保存・配布するGrabbableは、保存前に外部へ漏れる参照がないかを監査できます。

`AudioClipPlayer.playback` などのSyncPlayback memberは型情報を保持するため、`in Rain: SyncPlayback element` へ `$member:player.playback` で接続できます。PlaybackノードがIPlayableを要求する場合は、Reflectionで実装を確認したうえで `ObjectCast<SyncPlayback,IPlayable>` を使います。

~~~powershell
resoloop item audit Root/ResoLoop_Test_Teleporter --strict --json
resoloop tool audit '$slot:tool-root' --state .resoloop/state/tool.json --depth 16 --json
~~~

`item audit` はルート以下のSlot・Component・memberのIDを内部の対象としてまとめて収集し、外部参照を必須ワールド要素（required world element）、Flux外部参照（Flux external）、実行時コンテキスト（runtime context）、明示許可へ分類します。保存後に切れる参照は `ITEM_NOT_PORTABLE`、実行時コンテキストは警告になります。意図した依存だけを `--allow-external` で許可し、Fluxモジュールとバインディング先もGrabbableのルート内へ置いてください。

エンジン既定のシェーダー・フォント・マテリアルのようにセッションIDが変わる意図的な外部依存は、監査結果を確認したうえで `--allow-external-role TextRenderer:Font` のような正確な `Component:MemberPath` で許可できます。これはエンジン既定かどうかを型だけで推測せず、確認済みの参照箇所を安定して許可する仕組みです。

ロールの指定は単純型名、`Namespace.Type`、`[Assembly]Namespace.Type`、正確なComponent IDに対応します。型指定では一致する全Component、ID指定ではそのセッションの1個だけが対象になります。`externalRoleCandidates` から対象を確認済みの完全修飾ロールを選び、`unmatchedExternalRoles` / `ITEM_ALLOW_ROLE_UNUSED` で無効な指定がないか確認してください。未使用の指定は警告となり、strict監査に失敗します。外部シェーダーの自動許可は行いません。

enumなどの非Component型はアセンブリ名が必要な場合があります。`type describe COMPONENT --member FIELD --json` はReflectionのvalueTypeを使用し、Nullableを解除して型定義とenum値を返します。例は `FrooxEngine.StaticTexture2D --member PreferredProfile` です。アセンブリ名や数値を推測する必要はありません。

`tool audit` はRawDataTool.TipReference、左右のGripPoseReference.HandSide、および各ポーズのローカルZ+と先端（tip）方向の内積を検査します。ジオメトリの検査に合格しても、Primaryアクションの実行時動作確認（スモークチェック）は別途必要です。

## Codex Skills

skills/codexには次のワークフロースキルがあります。

- resonite-build: 観測から編集・Reflection・検証・修正までの統合ループ
- resonite-uix: 共有Assets、Layout、入力・状態保持、UIX階層移行と見た目の検証
- resonite-debug: 読み取り優先の診断
- resonite-inspect: コンテキストを浪費しない観測
- resonite-blender: Blenderの検出・バックグラウンドPythonによる制作・VR向けリソース設計・メッシュ/UV/テクスチャ/マテリアルのimport。[制作手順とCLI例](docs/BLENDER.ja.md)
- resonite-flux: ProtoGraphのcheck/build/deploy

`resoloop init` はResoniteコンテンツプロジェクト限定のスキルとして、対象プロジェクトの `.agents/skills/` へこれらを自動的にインストールします。

~~~powershell
resoloop init .
resoloop skills sync --check
# 更新が必要で、利用者の編集と競合しないことを確認したあと
resoloop skills sync --update
~~~

`resoloop init` はスキルの内容と配布ハッシュを `.agents/skills/.resoloop-bundled.json` へ記録します。`skills sync --check` は読み取り専用で差分を検査し、`--update` は現在の内容が前回配布時のハッシュと一致する未編集のスキルだけを更新します。利用者が編集したファイルや、ロック情報のない未知の内容がある場合は、一切更新せずに `SKILL_SYNC_CONFLICT` で停止します。Codexはカレントディレクトリからリポジトリルートまでの `.agents/skills/` を読み込むため、これらのスキルは対象プロジェクト内でのみ利用されます。CLIコマンドは基本操作（プリミティブ）、スキルはワークフローという位置付けです。

同梱スキルはリファレンスもファイル単位でハッシュ追跡します。ロックスキーマ2の `files` へ移行し、スキーマ1の `skills` も読み込めます。利用者がリファレンスを編集した場合も更新前の全件確認で保護され、欠損しているファイルは復旧します。

## Plugins

プラグインは、1つのプロジェクトにコマンド、スキル、UIXレシピ、必要な外部ツールの有無や動作を確認する機能を追加するパッケージです。プラグインに対応したResoLoopでは、`resoloop help` に `plugin install` の行が表示されます。行がない場合は、ソースからビルドしてください。

| 機能 | コマンド |
|---|---|
| 導入・一覧・削除 | `plugin install SOURCE [--ref GIT_REF]`、`plugin list`、`plugin remove NAME --yes`（`data/` も削除） |
| プラグインのコマンド | `resoloop [--project DIR] COMMAND [ARGUMENTS...]`（コマンド名より後ろの引数はプラグインへそのまま渡す） |
| スキルの配布 | `init`、`skills sync` が `.agents/skills/<skill>/` へコピー（結果はテキスト出力に出ないため、`--json` の `plugins` を確認） |
| UIXレシピ | `uix recipe list/describe/export`、宣言の `$recipe` が `PLUGIN:RECIPE` を受け付ける |
| 外部ツールの確認 | `doctor --project DIR` が指定先の接続設定を使い、プラグインが必要とする外部ツールの確認結果を `plugin:<plugin-name>:<tool-name>` として報告 |

詳しくは[プラグインのガイド](https://github.com/orange3134/resoloop/blob/main/docs/PLUGINS.ja.md)と[最小サンプル](https://github.com/orange3134/resoloop/tree/main/examples/plugins/hello)を参照してください。

## Tests

~~~powershell
dotnet test tests/RLoop.Tests/RLoop.Tests.csproj

$env:RESOLOOP_RUN_INTEGRATION="1"
$env:RESONITE_LINK_URL="ws://localhost:12449"
dotnet test tests/RLoop.IntegrationTests/RLoop.IntegrationTests.csproj --filter Category=Integration
~~~

結合テストは一意なResoLoop_Test_Integration_* Slotだけを作成し、finallyでクリーンアップします。既存のユーザーコンテンツは操作しません。

## Logs and troubleshooting

resoloop logsはResonite内部の非公開APIに依存せず、設定されたファイルまたはディレクトリ内の最新.logをtailします。

~~~powershell
$env:RESONITE_LOG_PATH="C:\path\to\Resonite\Logs"
resoloop logs --tail 200 --json
~~~

- CONNECTION_FAILED: ResoniteLinkがワールドで有効か、画面上のポートとURLが一致しているか確認
- COMPONENT_TYPE_NOT_FOUND: type searchの完全な結果を使用
- オープンジェネリック: `resoloop type specialize '[FrooxEngine]FrooxEngine.DynamicValueVariable<>' string` でクローズドジェネリックを生成
- COMPONENT_MEMBER_NOT_FOUND: type describeでフラット化されたmemberを確認
- VALUE_CONVERSION_FAILED: vector/quaternion/colorはJSON配列・オブジェクトを優先し、エラーの対象型と受理例を確認
- FLUX_SDK_NOT_FOUND: flux-sdkをグローバルツールとして導入、またはRESOLOOP_FLUX_EXECUTABLEを設定
- Fluxの型エラー: RESONITE_MANAGED_DATA_PATHまたは --library-path を確認

## In-game screenshots

`capture FILE.json --camera BOOKMARK --output capture.jpg` はブックマークのワールド座標・注視点・縦画角・解像度を使って撮影します。マニフェストを自動でapplyする操作ではないため、必要なコンテンツを先にapplyしてください。Reflectionで `InteractiveCamera.Capture()` を確認し、専用の `ResoLoop_Test_Capture_*` Slotにカメラを生成します。撮影後は失敗時も含めてそのSlotだけを削除します。既存のカメラは変更しません。

~~~powershell
resoloop capture content/main.json --camera main --output artifacts/main.jpg --url ws://localhost:<current-port> --json
resoloop capture content/main.json --camera main --output artifacts/main.png --screenshots-dir 'C:\Users\YOUR_NAME\Pictures\Resonite' --width 1280 --height 720 --capture-timeout 60 --json
~~~

標準の読み取り先は、Resonite本体と同じWindows標準のピクチャ（Pictures）フォルダ配下の `Resonite` です。OneDriveのフォルダリダイレクト設定がプロセス間で食い違う場合は、OneDrive直下のローカライズされたPictures候補も調べ、既存写真が最も新しい `Resonite` フォルダを自動選択します。保存先が別PCや共有先にある場合のみ、ローカルから読み取れるその写真フォルダを `--screenshots-dir` で指定してください。新規フォルダの場合はResoniteの初回書き出しを待ちます。元の写真は残し、完成した画像だけを `--output` へコピーします。PNGがJPEGに変換される設定では `.jpg` を使うか、ResoniteのKeep Original Screenshot Formatを有効にしてください。形式や解像度が異なる場合はエラーになります。

OneDriveなどで保存先が異なる環境では、環境変数 `RESOLOOP_SCREENSHOTS_DIR` または `.resoloop.json` / `%USERPROFILE%\.resoloop\config.json` の `screenshotsDirectory` に保存先を設定できます。優先順位はCLI → 環境変数 → プロジェクト設定 → ユーザー設定です。[examples/capture.json](examples/capture.json)は原点付近を撮影する最小例です。

同じ写真フォルダを使うresoloopの同時撮影は拒否されます。撮影中は他のカメラや手動の写真撮影を避けてください。公開APIには撮影リクエストと保存ファイルを対応付けるIDがないため、撮影前後の新規ファイルの差分で検出し、複数候補があれば `CAPTURE_AMBIGUOUS` を返します。画像が届かない場合は `CAPTURE_EXPORT_TIMEOUT`（終了コード8）となります。対象ワールドが表示中か、レンダラーが動作しているか、保存先が正しいか確認してください。`--capture-timeout` は書き出し待ち時間、`--command-timeout` は接続・準備を含めた全体の上限です。

成功時は `screenshotAvailable: true`、`format: jpeg` または `png` を返します。付随する `.scene.json` はマニフェストに基づく要約です。オフライン比較には従来の `--output capture.svg` を使えます。

`ownership` には一時カメラSlotの `parentId` / `slotId` / `slotName` と `cleanupCompleted` を返します。現在はRoot配下に作成し、正確なIDと名前を確認してからクリーンアップします。`scene summary` の `bounds.kind` は `geometry` / `partial` / `pivots` で根拠を区別し、ローカルのメッシュアセットの頂点から外形を取得します。これは親のトランスフォーム適用後の静止時の外接直方体（AABB）であり、動作中の移動範囲や衝突形状ではありません。

Slotの `--position` / `--scale` / `--rotation` はJSON配列・オブジェクトと従来のカンマ区切り形式に対応し、有限値を要求します。例: `resoloop slot update VERIFIED_SLOT --position '[1,2,3]'`。inspectにはSlot自身の `members` とIDも含まれ、item auditはその所有ルート内のPosition・Rotationフィールドなどを内部参照として扱います。

strict検証はアダプターの書き込み変換を実行し、Nullable enumを含む不正値をアセットのimport前に検出します。入れ子のSyncObjectは指定された子だけを再帰的に比較し、省略された既定値は差分にせず、宣言値のずれ（ドリフト）を検出します。古いチェックポイントに対してマニフェスト側へ identityFields を足すだけでは、既存の識別情報は補完されません。候補と所有範囲を確認してから復旧してください。新しいBlender exportはプロバイダーを名前付きSlotへ分け、旧来のルート配置を保つには `--legacy-root-providers` を指定できます。

撮影の実機テストは `RESOLOOP_RUN_INTEGRATION=1` と `RESOLOOP_RUN_CAPTURE_INTEGRATION=1` の両方を設定して実行します。`RESONITE_LINK_URL` と必要に応じて `RESOLOOP_SCREENSHOTS_DIR` を指定し、`dotnet test tests/RLoop.IntegrationTests --filter FullyQualifiedName~CaptureIntegrationTests` を実行してください。専用Slotは削除されますが、ゲームが保存した写真は写真フォルダに残ります。

## Known limitations

- ResoniteLink 0.13.1自体がBeta版であり、破壊的変更が入る可能性があります。
- applyはスキーマv1のJSONのみに対応しています。各操作はアトミックではなくロールバックできませんが、操作単位のチェックポイントと再実行手順を返します。
- リスト更新は公開API上、member全体の置き換え（whole-member replacement）として行われます。`diff` は追加・削除される要素を表示してから一括更新します。SyncObject要素は子memberを含む構造値へ正規化して比較します。
- `capture --output capture.jpg` / `.png` は専用のInteractiveCameraでゲーム内画像を撮影し、ローカルの写真書き出しを読み取ります。Resoniteのレンダラーと写真保存先へのアクセスが必要です。`.svg` は引き続きオフライン投影で、`screenshotAvailable: false` です。
- logsはLinkプロトコルからのストリームではなく、明示されたローカルのログファイルのtailです。
- 実行時プローブには `safe: true` と `--probe --yes` の二重許可が必要です。公開されているReflectionのSyncMethodを呼ぶ `method` プローブに加え、フィールドを一時変更して変化後のアサーションを繰り返し確認し、`finally` で元の値へ戻して復元を確認する `set-member` プローブを利用できます。公開されないインタラクションは構造確認のみとなり、test結果の `verification` は `partial` になります。`partial` を実機インタラクション確認済みとして扱わないでください。
- ResoniteLink 0.13.1は、UIXの `SyncDelegate` memberをComponentの定義・更新モデルへ公開せず、Dynamic Impulseヘルパーと `CallInput.Trigger` も呼び出し可能なSyncMethodとして公開しません。resoloopは生のメッセージやmember名を推測せず、これらのインタラクションを構造確認のみ（structural-only）として報告します。
- Flux-SDK 1.9.xのinterface型グローバル入力（実機で確認した `IButton global` など）は、deploy前に `FLUX_INTERFACE_GLOBAL_UNSUPPORTED` で拒否します。具象Componentの `element` 入力からモジュール内でグローバル化するか、Dynamic Impulseブリッジを使用してください。`Slot element` 入力の配線は正常動作を確認しています。

## Related measurements

- [UIXエージェントの効率](docs/AGENT-EFFICIENCY.ja.md) — 実装と、変更前後のトークン使用量の計測
- [コントロールレシピの効率](docs/CONTROL-RECIPE-EFFICIENCY.ja.md) — 拡張したコントロールと、別に行った変更前後のベンチマーク
- [作成支援の効率](docs/AUTHORING-EFFICIENCY.ja.md) — 宣言、マテリアル参照、撮影の支援をバージョンごとに2回ずつ計測
- [観測のまとめ取りと直接レシピ](docs/OBSERVATION-RECIPE-EFFICIENCY.ja.md) — 追加実装、固定手順の再生、独立した制作作業の比較

## License and upstream notes

ResoniteLinkはMIT、Flux-SDKのプログラマティック統合部分はAGPL-3.0-or-laterです。この構成はFlux-SDKへリンクするため、resoloopの配布条件もAGPL-3.0-or-laterとしています。公開インターフェースを中心に実装しており、非公開のResoniteソースやデコンパイル結果は同梱していません。
