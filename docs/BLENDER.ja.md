[English](BLENDER.md)｜[日本語](BLENDER.ja.md)

# Blender → Resonite

Blenderが得意な形状をバックグラウンドでのPython処理で制作し、既存のvalidate/diff/applyフローへ接続します。新規プロジェクトでは `resoloop init` が `resonite-blender` も配置します。既存プロジェクトでは同じビルドの `skills sync --check` で差分を確認してから `skills sync --update` を実行します。ユーザーが編集したスキルは上書きしません。

## 検出と実行

`resoloop blender find --json` は次の順で実在する実行ファイルを探し、`--version` を実行します。

1. `--blender-executable` → `RESOLOOP_BLENDER_EXECUTABLE` → プロジェクトの `blenderExecutable` → ユーザー設定。
2. PATH。
3. Program Files / Program Files (x86) / LocalAppData/ProgramsのBlender Foundation配下のバージョン別フォルダ、およびBlenderフォルダ。各ルート内はバージョンの降順。
4. Windows App Paths / UninstallのInstallLocation（HKCU/HKLM、32/64bit）。

全ドライブの再帰検索やPATHの変更は行いません。Steamの別ライブラリ、ポータブル版、独自フォルダは明示的に指定してください。明示的に指定したパスが不正な場合は、別バージョンへフォールバックせず `BLENDER_PATH_INVALID` を返します。見つからない場合は `BLENDER_NOT_FOUND` を返します。インストールが必要な場合はエージェントがユーザーの許可を確認します。

~~~powershell
resoloop blender find --blender-executable 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe' --json
resoloop blender run examples/blender/build_prop.py --arg=artifacts/blender/prop.blend --json
resoloop blender export artifacts/blender/prop.blend --output content/prop-v1 --name Prop --parent VERIFIED_PARENT --json
~~~

この例の制作スクリプトはリポジトリに含まれます。グローバルツールから使う場合は、自分のプロジェクトのスクリプトを指定します。`blender run` は `--blend FILE.blend` でファイルを先に読み込み、`--arg=VALUE` を繰り返してPythonへ値を渡せます。実行順は `--background --factory-startup --disable-autoexec [FILE] --python-exit-code 1 --python SCRIPT -- ARGS` です。明示的に指定したPythonスクリプトは通常のファイル操作権限を持ちます。Python例外や非ゼロ終了時は `BLENDER_FAILED`、起動失敗時は `BLENDER_START_FAILED` になります。`--json` 指定時はBlenderのログを結果に格納し、JSON出力へ混入させません。`--command-timeout` やキャンセル時はプロセスツリーを停止します。

## 出力と対応範囲

新しい出力ディレクトリを指定します。既存のディレクトリを指定した場合は `BLENDER_OUTPUT_EXISTS` で停止します。`model.apply.json`、`*.mesh.json`、PNGテクスチャ、`report.json` を生成します。`.blend` は変更せず、レンダリングも行いません。失敗したバンドルは適用せず、新しい出力先でやり直してください。

UV付きn-gonは一時メッシュで三角形化してから接線を計算するため、回避用のTriangulateモディファイアの追加は不要です。UV・コーナー法線・色・材質の対応を保持します。Blender 5では接線計算によりUVレイヤーの参照が無効になる場合があるため、計算前に各レイヤー名とレンダリング対象（render-active）のUVレイヤーを先頭にした順序を記録し、計算後に名前でレイヤーを再取得します。UV座標とチャンネル順を保持します。未修正版でUVが破損したバンドルはJSONを直接修正せず、元の `.blend` から新しい出力ディレクトリへ再エクスポートしてください。画像は `Image.copy()` を使わず、現在のピクセルバッファをPNGへ保存します。バッファが欠損している場合のみ、画像に記録されている保存先からの回復を試み、警告を出します。失われた未保存ピクセルは復元できず、エラーに画像名・パス・対処方法を表示します。

制作時は画像を保存し、必要に応じて色空間を維持したままリロード／パックしてから `.blend` を保存し、開き直して画像を確認してください。Non-Colorは法線マップやデータマップのピクセルを書き込む前に設定します。出力後にapplyへ材質や画像を追加した場合、`report.json` は自動更新されないため、最終納品レポートでリソース量を再集計します。

| データ | 処理 |
| --- | --- |
| メッシュ | 可視の静的Mesh。評価済みモディファイアを三角形化し、名前から安定したキーを作成 |
| 座標 | ワールド変換とシーンの単位スケールを焼き込み、(x,y,z) → (x,z,y)（単位: メートル）へ変換。法線・接線・表裏を整合 |
| UV／法線 | コーナー単位の継ぎ目・ハードエッジを保持。render-active UVを0番とし、残りも保存 |
| 色／接線 | アクティブな頂点カラー、接線と符号を保存。頂点カラー表示用シェーダーは別途設定 |
| マテリアル | 使用マテリアル順のサブメッシュとレンダラーのMaterialsを対応付け。共通のマテリアル／画像はプロバイダーを共有 |
| PBS_Metallic | 不透明なPrincipledのベースカラー・メタリック・ラフネス定数、直接接続したアルベド／エミッション画像、タンジェント空間の法線画像。Normal MapノードでUV名を明示する場合は、それを使用する各出力メッシュの唯一のUVと同じ名前が必要。空欄なら複数UVのメッシュでもアクティブUVを使用 |
| 制限 | リグ、シェイプキー、アニメーション、Geometry Nodes／インスタンス、任意のシェーダーグラフは自動変換しない。静的コピー・実体化・ベイクを明示的に行う |

`--collection NAME` で対象を限定できます。階層は平坦化し、各メッシュへワールド変換を焼き込みます。共有原点はBlender側で意図的に設定してください。シェーダーグラフの非対応入力、マッピング変換、透過などは暗黙に破棄せずエラーにします。細かな条件とVR制作方針は [resonite-blender SKILL.md](../skills/codex/resonite-blender/SKILL.md) にあります。

`--preserve-hierarchy` を指定すると、ローカルメッシュ座標・原点・親子トランスフォームを保持します。非表示の親もトランスフォーム用Slotとして必要な範囲で保持し、せん断変形（シアー）やスケール0などの特異なトランスフォームにはBlender側で事前に変換を適用しておく必要があります。アニメーション自体はエクスポートしません。新規出力の画像／材質は `Blender_Providers` 以下の個別Slotに配置し、結線途中の再接続でも名前とパスで識別します。従来のバンドルを改訂する場合は `--legacy-root-providers` で旧配置を維持し、配置モードを変更する場合は必ずdiffで確認してください。

~~~powershell
resoloop blender export artifacts/prop.blend --output content/prop-v2 --name Prop --parent VERIFIED_PARENT --preserve-hierarchy --pack-pbr --json
~~~

`--pack-pbr` はMetallic／Roughnessへ直結したNon-Colorの静止画像（グレースケールのColorまたはAlpha、同寸法、アクティブUV、Flat/Repeat/Linearサンプリング）に限定したパッキングです。R=metallic、G=1、B=0、A=1−roughnessのPNGを生成し、`PreferredProfile=Linear` を明示します。未接続の入力には定数を使い、任意のグラフのベイクや自動リサンプリングは行いません。未使用の編集用画像はパックに加えてフェイクユーザー等で保持し、blendファイルを開き直して確認してください。

## インポート

ResoniteLink 0.13.1は全シーンのGLB/FBX読み込みAPIではなく、メッシュと画像のアセットAPIを提供します。メッシュでは保存されたImportMeshJSONを検査し、均一な静的属性のデータをアダプター内で `ImportMeshRawData` に変換して送信します。これにより、実機でJSON APIのUV入力が `UV channel 0 is already configured with 0 dimensions` となる問題を回避し、送信サイズも削減します。ボーンやブレンドシェイプなど、損失なく変換できないデータには従来のJSON経路を残しています。

画像は既定ではResoniteホスト側からファイルを読み取る `ImportTexture2DFile` を使用するため、通常は同じPC上で実行します。別PCやコンテナ外のResoniteへ接続する場合は、`--texture-transfer data` でCLIがデコードしたピクセルを `ImportTexture2DRawData` で送るか、CLIのハッシュ計算とResoniteのインポートの両方から同じ絶対パスで読める共有先を使うか、CLIもホスト側で実行してください。[テクスチャの転送方式](TEXTURE-TRANSFER.ja.md)を参照してください。メッシュのアセットURLだけでは表示されず、StaticMesh／StaticTexture2D／マテリアル／MeshRendererの接続も必要です。バンドルのapplyがこの接続を記述します。Blenderの線形ソケット色はCLIのcolorXタプルが使用するsRGB値へ変換し、sRGB画像には二重のガンマ変換を行いません。

~~~powershell
resoloop type describe FrooxEngine.StaticMesh --json
resoloop type describe FrooxEngine.StaticTexture2D --json
resoloop type describe FrooxEngine.StaticTexture2D --member PreferredProfile --json
resoloop type describe FrooxEngine.PBS_Metallic --json
resoloop type describe FrooxEngine.MeshRenderer --json
resoloop validate content/prop-v1/model.apply.json --json
resoloop validate content/prop-v1/model.apply.json --strict --json
resoloop diff content/prop-v1/model.apply.json --state .resoloop/state/prop.json --changes-only --json
resoloop apply content/prop-v1/model.apply.json --state .resoloop/state/prop.json --json
resoloop inspect '$slot:root' --state .resoloop/state/prop.json --depth 2 --members --json
~~~

改訂時も所有権と名前を保ち、同じstateを指定します。ソースハッシュに基づき、変更されたアセットだけをインポートします。返された `local://` / `resdb://` はそのまま扱い、永続保存や配布の完了とは区別してください。見た目はResoniteの小さなキャプチャで確認します。UVの確認には非対称な色配置を使い、面の向き・シェーディング・物理サイズも確認します。

ラフネス画像やORMを使う場合は、基本のPBS_Metallic用にR=metallic、G=occlusionまたはheight、A=1−roughnessへ組み直し、Reflectionで確認したプロバイダー／memberへapplyで接続します。データマップの線形プロファイル、カラー画像のsRGB、OpenGL法線の扱いを区別します。別のマテリアル型には異なるチャンネル規約がある場合があります。[Resonite channel packing](https://wiki.resonite.com/Channel_Packing)、[PBS_Metallic](https://wiki.resonite.com/PBS_Metallic) を参照してください。

enumは上記の `--member PreferredProfile` でアセンブリ込みの型と値を取得します。外部参照の監査では `externalRoleCandidates` を確認し、参照先を調べてから完全修飾の `Type:MemberPath` またはセッション限定の `ComponentID:MemberPath` を明示的に許可します。`unmatchedExternalRoles` は指定の誤りの手掛かりです。全ての `_shader` を無条件に許可しないでください。

見た目は遠景のシルエット、中景の構造と素材差、近景の摩耗や木目の3段階で確認します。曲面のスムーズ法線と意図的なハードエッジを使い分け、三角形数と属性分割後の頂点数を両方確認してください。[海賊船テストの改善計画と検証記録](BLENDER-FEEDBACK.ja.md)も参照できます。

制作方針は、要求される造形・素材の完成度を先に満たしてから負荷を調整する順序です。大型の主役モデルを小物向けの低いリソース上限へ無理に寄せず、近景に効く機構や継手などには十分なジオメトリを使えます。材質数や画像寸法も一律には最小化しません。エクスポート時の数値警告は上限や削減命令ではありません。不可視・重複の無駄を省き、距離・同時配置数・実測負荷に照らして見た目を保った最適化を行います。[戦車テストの評価と改善計画](TANK-FEEDBACK.ja.md)に指示変更の理由とCLI改善の優先順位をまとめています。

## 検証

通常の `dotnet test ResoLoop.slnx --no-build` はBlenderやResoniteを起動しません。実機での往復テストは次のように環境変数で有効化して実行します。Blenderが見つからない場合はテストが失敗し、自動でインストールすることはありません。

ResoniteなしのBlender実機回帰テストは `resoloop blender run tests/blender/test_export.py --arg=src/RLoop.ResoniteLink/blender_export.py --json` で実行します。三角形・四角形・n-gonの接線計算後のUV座標、複数UVのrender-active順、UVシーム両側のコーナー座標、元メッシュのUVが変わらないことを検査します。頂点カラー、鏡映・非一様スケール、法線と面の整合、法線PNG、非対応シェーダーでの失敗も検査します。Normal Mapについては、GLB取り込み後の単一UV名でのエクスポート、UV名を明示した場合の非対応入力の拒否、共有材質を使う各出力メッシュでのUV名の検証を確認します。Python例外とキャンセルのプロセステストは `RESOLOOP_RUN_BLENDER_TESTS=1` を指定して `dotnet test tests/RLoop.Tests --no-build --filter FullyQualifiedName~BackgroundProcessReportsPythonFailureAndCancels` で実行できます。

加えて、n-gonの接線生成時に元メッシュが変わらないこと、生成画像／dirty画像の最新ピクセル保持、保存したblendファイルの開き直し、欠損画像の診断を検査します。画像バッファの扱いは[Blender Image API](https://docs.blender.org/api/5.2/bpy.types.Image.html)と実行環境のRNAで確認しています。

~~~powershell
$env:RESOLOOP_RUN_INTEGRATION='1'
$env:RESOLOOP_RUN_BLENDER_TESTS='1'
$env:RESONITE_LINK_URL='ws://localhost:<current-port>'
# 任意: 実際の見た目を 640x480 で撮影して確認（Resonite 側の写真フォルダにも保存されます）
$env:RESOLOOP_BLENDER_CAPTURE_FILE=Join-Path (Get-Location) 'artifacts/blender-check.jpg'
dotnet test tests/RLoop.IntegrationTests --no-build --filter FullyQualifiedName~BlenderIntegrationTests
~~~

専用の `ResoLoop_Test_Blender_*` Slot以下だけにインポートし、finallyブロックで同一Slotを再確認して削除します。モデル単体の評価にセッションFPSは使用せず、未完了の検証項目にも含めません。人数、他のアイテム、ワールド内で進行する編集や処理の影響を分離できないためです。三角形数・展開頂点・メッシュ／材質／描画セクション・画像寸法と概算容量・追加したライトや駆動Componentなど、そのモデル自体のリソース量を記録します。これらは実測フレーム時間や実測ドローコール値ではありません。実機での見た目・構造・必要な動作の確認は引き続き行います。

API根拠: [pinned ResoniteLink source](https://github.com/Yellow-Dog-Man/ResoniteLink/tree/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/Models/Assets/Mesh)、[Blender command-line arguments](https://docs.blender.org/manual/en/latest/advanced/command_line/arguments.html)。Blenderのバージョン依存APIは実行環境のRNAと `--help` でも確認します。
