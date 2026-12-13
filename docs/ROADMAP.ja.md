[English](ROADMAP.md)｜[日本語](ROADMAP.ja.md)

# resoloop development roadmap

このロードマップは、小さな家ワールドとブロック崩しを`resoloop apply`とFluxデプロイで実際に構築した結果を基準にしています。優先順位は、同じ宣言をもう一度適用しても変更が出なくなること、安全に再実行できること、結果を自動検証できること、反復時の観測量、表現力の順です。

## 2026-09-14 UIXテスト13の改善計画

詳細と検証記録は[UIX-FEEDBACK.ja.md](UIX-FEEDBACK.ja.md)を参照してください。スキル配布とP0修正、および以下のP1基盤をソースツリーへ実装しました。パッケージの公開は未実施です。

- [x] UIX専用スキルに、保存単位ごとの共有Assets、LayoutElement / UseZeroMetrics、ContentSizeFitter、IgnoreLayout、押下処理とLayoutの分離、入力および状態の保持、スクロール端の検証を収録します。リファレンスも配布し、ハッシュで同期します。
- [x] 新旧Componentキーの再利用とpruneの衝突を最小のテストケースで再現し、変更前にIDの二重割り当てと使用中IDの削除を防ぎます。
- [x] Imageの親変更後に描画が消える問題を専用の実機テストで再現し、親のRectTransform/Layoutの準備後に移動するようapplyの順序を修正します。IDの維持、再applyでの変更0件、中断後の再開を確認します。
- [x] 1つの所有境界内でincludeを使えるよう、展開後のJSONノード数の明示的な上限設定、境界検査、処理時間とメモリ割り当て量の計測を追加します。
- [x] 上限付きの`uix audit`、複数フィールドを退避・復元する`set-members`プローブ、共有Assets・幅・長文・スクロール末尾のライブサンプルを追加します。
- [ ] TextやMaskを含む階層移行、入力および選択状態の保持、実クリックやキーボード入力を含む代表的なコントロールの検証を拡充します。
- [ ] 複数applyマニフェスト間の依存ステートとエクスポートされた安定キーによる、共有プロバイダー参照を追加します。
- [ ] 部品の依存抽出、区切り文字を含むSlot名、フォント取り込みを改善し、単体保存と複数ユーザーでの確認へ進みます。

## 2026-09-06 シューティングレンジ制作フィードバック

- [x] Fluxバインディングで`int` / `int32` / `System.Int32`や`bool` / `System.Boolean`などのスカラー型の別名を同値として扱います。
- [x] CLIで明示した`--state`はカレントディレクトリ基準、マニフェスト内の`worldState`はマニフェスト基準で解決します。
- [x] ライブ接続前にマニフェストJSON、ソース、依存関係、ポート、バインディングの過不足を検査する`flux validate-manifest`を追加します。
- [x] applyのchildren SlotラッパーとComponent参照フィールドについて、誤ったJSON構造に対して文脈に応じた修正提案を返します。
- [x] テスト結果に`verified` / `partial` / `failed`を追加し、構造検証のみの場合は`partial`として明示します。
- [x] 装備可能なPrimaryアクション用ツールでは、RawDataTool、TipReference、左右のGripPose、実機でのスモークチェックを優先するようスキルを更新します。
- [x] 多数の同型の弾・標的・エフェクトについて、テンプレートごとのローカルFluxを最小限に抑え、名前空間付きDynamicVariableと単一のコントローラーモジュールで上限付きプール全体を制御するスキルとサンプルを追加します。
- [x] 装備に伴う実行時の親移動後も、再接続時に管理対象Slotを一意に再解決できる`runtimeRelocatable`ポリシーを追加します。ワールド全体を対象とするフォールバックは、Slot名が一致しかつ管理対象Componentの構成情報が一意に一致する場合だけ採用し、移動中のplan/applyは変更前に停止します。
- [x] `tool audit`でRawDataTool.TipReference、左右のHandSide、GripPoseのローカルZ+と銃口方向の内積を比較します。
- [x] エンジン標準のシェーダー・フォント・マテリアルなど意図した外部依存を、生のセッションIDではなく監査結果の安定した`Component:MemberPath`ロールで明示許可できるポータブルアイテム監査を追加します。
- [x] `RangeLoopInt`がビルド成功後に実行時の読み込みで失敗した実測ペア（Resonite 2026.9.2.1275 / Flux-SDK 1.9.0+e674...）を最小の再現テストで固定し、マニフェストのデプロイ前に行うバージョン付きの事前確認へ反映します。他のバージョンへは推測で拡張しません。

## 2026-08-31 実アイテム開発フィードバックの改善計画

インスタントカメラ、テレポーターガン、チーム分けUIXパネルを、インストール済みのresoloopスキルだけを使って実際に構築・修正した結果を反映しています。3事例の合計は約194分、993コマンド、136件の失敗でした。主な探索先はComponent/Member/SyncMethod、Fluxノード、interface型のグローバルバインディング、宣言値の表現、再接続後の安定Component、UIX固有の描画制約でした。

### P0: 宣言した値と操作時の動作を再適用後も維持する

- [x] ベクトル、クォータニオン、color/colorX、nullable、ネストされた値を型付きの標準JSON形式へ正規化し、厳密検証・書き込み・diff・テストで同じ比較規則を使います。互換入力として配列、オブジェクト、従来のカンマ区切り文字列を受け入れ、2回目のapplyで変更0件・更新候補0件になるようにします。
- [x] 不正な形式または未対応の値を変更前に検出し、`VALUE_CONVERSION_FAILED`に対象の型と受理可能な例を含めます。
- [x] `tests[].assertions`が欠落している場合にNullReferenceExceptionにせず、`APPLY_TEST_ASSERTIONS_MISSING`として報告します。
- [x] `$component:key`自体の存在確認と、子Slot数・実行前後の増分・Component型フィルターを指定できるアサーションを追加します。
- [x] メソッドプローブの`arguments`をスキーマ、使用例、ヘルプに明記し、未知のプロパティに対しては近い正式名を提案します。
- [ ] **上流API待ち:** 公開SyncMethodを対象としたWorldDelegateバインディングについて、宣言・diff・apply・再読み取りができるようにします。
- [ ] **上流API待ち:** 1回限りの実行で、`safe: true`・`--probe --yes`・任意の値または参照ペイロードに対応した`dynamic-impulse`プローブを追加します。

ResoniteLink 0.13.1の`ComponentDefinition`および更新モデルはUIX Buttonの`Pressed`などの`SyncDelegate` memberを公開しないため、WorldDelegateの対象メソッドを検証済みmemberとして読み書きできません。また、`DynamicImpulseHelper.TriggerDynamicImpulse`と`CallInput.Trigger`はCLR上ではpublicであってもResoniteLinkから呼べる`SyncMethodDefinition`として公開されておらず、汎用のイベント送信APIも存在しません。したがって、現行の公開APIだけでは安全な宣言・差分比較・再読み取り・1回限りの発火を構成できません。生メッセージ、非公開member名、デコンパイル由来の呼び出しは実装へ持ち込まず、ResoniteLinkがSyncDelegateの更新、汎用イベント、または該当トリガーの呼び出し可能なSyncMethodを公開した時点で再開します。

### P0: stable identity、relocation、runtime state

- [x] 安定キー付きSlotの親変更を`relocate`としてplanに表示します。固定バージョンの上流でParent更新を検証し、直接親を付け替えられる場合はIDを維持します。できない場合は、新規作成、管理対象参照とFluxの再配線、旧対象の削除をチェックポイント付きで実施します。
- [x] 安定キー付きComponentを別Slotへ移した場合を`recreate-and-rebind`として扱い、旧Componentがステートから失われる前に参照更新と削除を完了します。
- [x] 再配置時にローカルトランスフォームとワールドトランスフォームのどちらを維持するかを`relocationTransform`で宣言し、planに表示します。`world`を指定した場合はRootからの旧Slotと新親の行列を使ってローカルトランスフォームを再計算し、2回目のapplyでもその値を保持します。
- [x] Componentに`initialFields`を追加し、新規作成時だけ初期値を設定します。adopt、再apply、既存の実行時データへは再適用しません。
- [x] セッション変更後のComponent再解決に管理対象どうしの参照関係を加えます。Componentインデックス、管理対象member、任意の`identityFields`と組み合わせ、複数候補が残る場合は誤って接続せず`STABLE_COMPONENT_AMBIGUOUS`を返します。
- [x] apply・test・inspect・componentの各プリミティブで共通の安定セレクター構文を利用し、CLIプリミティブが`--state`から`$slot:key`と`$component:key`を現在のIDへ再解決するようにします。

### P0: portable item closure

- [x] Grabbable付きの保存ルートについて、サブツリー内のComponent、Fluxモジュール、Fluxバインディング、実行時ターゲットの参照がすべて内部で完結しているかを検査する`item audit`を追加します。
- [x] 外部参照を必須のワールド要素、アドレス指定可能なアセット、実行時コンテキスト、明示許可に分類し、保存後に切れる参照だけを対処可能なエラーにします。
- [x] Fluxモジュール本体またはバインディング先がポータブルルートの外にある場合、デプロイおよび検証の前に警告または厳密エラーを返します。
- [x] テレポーターガンのテストケースで、Main/Runtimeが外側にある状態を不合格、Grabbable配下へ移した状態を合格とします。

### P0: Flux discoveryとdeploy preflight

- [x] 固定バージョンのFlux-SDKの公開メタデータからノード名、カテゴリ、ジェネリック型、入力、出力を索引化する`flux node search/describe`を追加します。コンパイラは再実装しません。
- [x] ノードカタログをFlux-SDKおよびライブラリの識別子ごとにキャッシュし、同名ノードは完全な実行時識別子で保持してキー重複を回避します。
- [x] 空でないソースが0ノードへ最適化された場合は、`FLUX_EMPTY_MODULE`とともにエントリーポイントを保持する提案を返します。
- [x] ソースヘッダーで宣言したモジュールの入出力型と解決済みのワールド側ターゲット型をデプロイ前に照合します。未結線、型不一致、書き込み不能なドライブを構造化エラーにします。
- [x] Flux-SDK 1.9.0のinterface型global入力に関する既知の問題をデプロイ前に検出し、element入力とモジュール内でのglobal化、またはDynamic Impulseブリッジを提案して途中状態のまま失敗するのを防ぎます。

### P1: scene/UIX/item lintとverification coverage

- [x] `uix audit`で、有効なImageとTextが同一Slotに配置されている状態を`UIX_GRAPHIC_CONFLICT`として検出します。
- [ ] ワールド空間UIXの最背面Imageについて、UI Unlitの`ZWrite=On`、`OffsetFactor=1`、`OffsetUnits=100`を検査します。
- [ ] 実行時ドライバー、DynamicVariable、またはFlux出力が更新するフィールドを通常の`fields`でも管理している場合に警告します。
- [ ] 冗長な両面描画、同一平面上のレンダラー重なり、操作用コライダーの遮蔽、サイズ0または未参照のコライダー、InteractiveCameraのローカルZ+遮蔽を静的検査で検出します。
- [ ] `rotationEuler`をQuaternionの代替入力として追加し、左右のGripPoseを個別に確認するワークフローをスキルに追加します。
- [ ] スキーマ、再適用で変更が出ないこと、参照配線、実行時インタラクション、見た目、ポータビリティ、実行時状態の保持をそれぞれ個別の検証項目として返し、総合状態を`verified` / `partial` / `failed`で表します。
- [ ] 実行時クローンやテンプレートの変更が既存インスタンスへ自動伝播しないことを検出・説明し、データを保持するマイグレーションを将来の専用ワークフローとして設計します。

### Skills、fixture、完了条件

- [x] `resonite-build`にカメラZ+、片面/両面描画、UIX Graphicの分離、ワールド空間の背景マテリアル、Grabbableの保存境界、GripPose、`initialFields`、実行時クローンのマイグレーションを追加します。
- [x] `resonite-flux`に0ノード最適化、interface型のglobal入力、element入力とモジュール内でのglobal化、Dynamic Impulseブリッジ、ポータブルルート内へのモジュール配置を追加します。
- [x] 同梱スキルの配布ハッシュをロックし、未編集の旧スキルだけを安全に更新する`skills sync --check/--update`を追加します。利用者が編集した内容やロックのない未知の内容は、いずれの更新も行う前に`SKILL_SYNC_CONFLICT`として保護します。
- [x] 3事例から、壊れた版と修正版の最小オフラインテストケースを作成します。カメラのクォータニオン、テレポーターの内部参照の完結性、UIXのinterface型global/elementバインディングを機械的に判定します。
- [x] ライブテストは一意な`ResoLoop_Test_*`だけを作成し、該当IDをfinallyでクリーンアップします。Rootや既存コンテンツは変更しません。
- [x] **現行APIでのP0完了条件:** テレポーターアイテムの内部参照の完結性、再接続後の安定解決、実行時データの保持、3事例のオフラインテストケース、apply/デプロイ用テストケースでの2回目実行時の変更0件を確認します。
- [ ] **上流API解除後の追加完了条件:** カメラの実ボタンによる撮影とUIXのDynamic Impulseを実行時インタラクションとして確認します。それまでは構造検証のみの範囲として総合結果から区別します。

2026-08-31実装結果: オフライン単体テスト87件と統合テストハーネス5件が成功し、`localhost:22599`でもライブ統合テスト5件が成功しました。一意なテストルートでSlotのParent更新時のID維持、所有ルートの再配置と古い子要素のprune、2回目applyでの変更0件、厳密モードのアイテム監査を確認しました。Flux-SDK 1.9.0の`froox-docs --json`が同名の`ToLower`で例外を起こす問題も再現し、通常のメタデータパーサーで回避しました。未完了のインタラクション2項目が残っているのは、ResoniteLink 0.13.1がUIXの`SyncDelegate`を定義・更新モデルに公開せず、Dynamic Impulseヘルパーと`CallInput.Trigger`も呼び出し可能なSyncMethodとして公開しないためです。生プロトコルは推測せず、現状は構造検証のみであることをスキルとKnown limitationsに明記しました。

2026-09-02実装結果: 現行の公開APIで進められるP0項目を完了しました。オフライン単体テスト105件と統合テストハーネス5件が成功し、`localhost:21876`のResonite 2026.9.1.1216 / ResoniteLink 0.13.1.0でもライブ統合テスト5件が成功しました。実機では、ワールドトランスフォームを維持する所有ルートの再配置、古い子要素のprune、安定Slot/Componentセレクター、2回目applyでの変更0件を確認しました。残る未完了項目は、上流API待ちのWorldDelegate、Dynamic Impulse、`CallInput.Trigger`、Flux-SDKの`IButton global`、カメラの実ボタン撮影、UIXの実行時Impulseだけです。

## 2026-08-28 ブロック崩しフィードバックの改善計画

### 今回実装

- [x] SyncObjectを要素に持つListを子member込みの構造値へ正規化し、宣言値と一致する場合に不要な差分が出ないようにします。実ワールドの`Slider.SnapPositions`で偽の差分が消えることを確認しました。
- [x] plan/diffのJSONに`changes`を常に含め、`--changes-only`、`--creates-only`、`--deletes-only`、`--summary`を追加します。
- [x] `find --under` / `--direct-children` / `--exclude-reference-only`と、`inspect --component` / `--member` / `--components-only`を追加します。
- [x] Flux-SDKの位置情報付き診断メッセージを配列化し、stdout/stderrのチャネル、parse/type/cascadeの分類、`primaryDiagnostics`を返します。
- [x] statusのIDを`connectionId`として返し、安定したワールド識別子ではないことを明示します。
- [x] アセンブリ修飾されたopen genericからclosed generic名を生成する`type specialize`と、事故に関係するサブコマンドのヘルプを追加します。

### 次期P0の進捗

Fluxマニフェストバインディング:

- [x] 固定バージョンのFlux-SDK 1.9.0の公開`DeployTarget.InputMap` / `OutputMap`と、生成されるSlot・Componentの構造を確認します。
- [x] モジュールの`in` / `out`名を`source` / `drive`として宣言し、`$slot:key`、`$component:key`、`$member:key.MemberName`へ接続するマニフェストスキーマを追加します。global/elementの生成方式はProtoGraphの宣言に従います。
- [x] ワールドステートのキー・パス・型ごとの出現順（type ordinal）から接続先IDを再解決し、Flux-SDKのInputMap/OutputMapへ渡します。解決先IDが変わった場合もハッシュを更新して再デプロイします。
- [x] 未解決のバインディング、マニフェストと解決結果の不一致、member以外を対象にしたドライブを、デプロイ前に構造化エラーとして拒否します。
- [x] オフラインのAPI仕様テストに加え、専用の`ResoLoop_Test*`実機テストで`Slot element`の正常なデプロイとグローバル参照のターゲット配線を確認します。
- [ ] **上流API待ち:** Flux-SDK 1.9.0が`IButton global`の参照配線後に返す`Invalid component type`を解消し、PhysicalButtonへのグローバルバインディングをモジュール全体の成功として完了できるようにします。現状では公開SDK内で生成されるグローバル参照ComponentがResonite側の型検証に失敗し、resoloopから生成型を差し替える公開拡張点もありません。当面は、`PhysicalButton element`として受け取ってモジュール内でglobal化する事前確認済みの回避策を維持します。
- [x] Flux入出力の宣言型とワールド側ターゲットの型互換性、および未結線状態をデプロイ前に検証し、問題があれば構造化エラーにします。デプロイ後はモジュールとバインディング先を再観測して検証します。

安全なインタラクションプローブ:

- [x] `safe: true`とCLIの`--probe --yes`を必須にし、許可されていないプローブを拒否します。
- [x] フィールドを一時変更している間に期待した条件（アサーション）が満たされるかを繰り返し確認し、成功・失敗・キャンセルのいずれでも必ず元の値へ戻して再読み取りで確認する`set-member`プローブを追加します。
- [x] オフラインで成功時およびアサーション失敗時の復元を検証し、専用の実機テストでも一時変更と復元を確認します。
- [ ] **上流API待ち:** Dynamic Impulseと値・参照付きのDynamic Impulseを、1回限り・明示的な許可付きで送信するプローブを追加します。ResoniteLink 0.13.1にはDynamic Impulse送信用のメッセージ/イベントAPIが公開されておらず、汎用のSyncMethod呼び出しにも対象操作が公開されていません。
- [ ] **上流API待ち:** ProtoFluxのCallInputをReflectionで対応可否を確認したうえで、安全に1回だけ起動するプローブを追加します。ResoniteLink 0.13.1のReflectionでは`CallInput.Trigger`が呼び出し可能なSyncMethodとして列挙されないため、公開APIだけでは起動できません。

### 次の実装候補

- [x] Fluxデプロイの返却値と実際の子モジュールを分離し、`parentSlotId`、`moduleSlotIdBefore`、`moduleSlotIdAfter`を再観測結果から返します。
- [x] `managedFields`と`preserveWorldTransform`により、既存Slotのトランスフォーム管理範囲を宣言できるようにします。
- [x] SlotおよびComponentの安定キーを`migrateFrom`で移行し、ワールド上のオブジェクトを作り直さずにステートを更新します。
- [x] 不要になった親Slot配下のpruneを1回の親Slot削除に集約し、配下のステートをまとめてチェックポイントに記録します。
- [x] doctorにおいて、ビルドプローブにより「managed-data未設定」と「Flux-SDKの自動検出成功/解決不能」を区別します。

Fluxバインディングとインタラクションプローブは、型名・member名・メッセージを推測するとワールドを壊しかねない領域です。そのため、固定バージョンの上流確認、オフラインのAPI仕様テスト、専用の`ResoLoop_Test*`実機テストの順で進めます。

## 実践で確認できたこと

- ネストされたSlot、Component、List、`colorX`、Component/Member参照を含む宣言から、69 Slot・148 Component規模のワールドを構築できました。
- 同じ宣言の再適用で宣言どおりの状態へ揃える基本動作と、同名Slotの曖昧性を拒否する安全策が機能しました。
- 鏡のButtonToggleについて、対象ComponentとMember参照が正しく接続されていることを構造上確認できました。
- 旧実装では初回適用に十数分を要しました。P0実装後の同じサンプル（house-world）では9.45秒になり、変更なしの再適用は1.83秒・Linkリクエスト10件・ワールド変更0件になりました（2026-08-26、同一のローカル環境）。
- applyは進捗表示、事前plan、リクエストおよびコマンドのタイムアウト、チェックポイントからの再開を備え、長い処理の現在位置と停止後の状態を報告できます。
- 安定キーとステートファイルにより、複数の同型Componentの扱い、明示キーを持つSlotのリネーム、別の接続セッションからの再解決が可能になりました。
- P1実装後、houseのサンプル宣言をincludeで3ファイルへ分割し、22個のボックスと4本のテーブル脚をプロトタイプ化しました。69 Slot・148 Componentを維持したまま、宣言量は46,178バイトから42,430バイトへ8.1%減少しました。
- ResoniteLink 0.13.1にはスクリーンショットAPIやイベントストリームAPIがないため、見た目は再現性のあるカメラ空間SVGで確認し、インタラクションは公開SyncMethodがある場合だけプローブして、それ以外は構造検証のみとして機械判定する方針にしました。

## P0: 実用的な反復ループ

### 1. applyの高速化と計測

- [x] Linkリクエスト数、処理時間、キャッシュヒット数を計測できる`--profile`を追加します。
- [x] Component定義、Slotスナップショット、参照解決結果をapply単位でキャッシュします。
- [x] 公開APIで可能な範囲でField更新と読み戻しを集約し、不要な再取得を省きます。
- [x] house-worldのサンプルを性能回帰テストにし、同一環境で初回applyを現状比5倍以上に高速化します。
- [x] 変更がない2回目のapplyでは書き込みを行わず、リクエスト数と所要時間を記録します。

完了条件: どの処理に時間を使ったかをJSONで説明でき、house-worldの反復が分単位ではなく実用的な待ち時間に収まることです。

### 2. timeout、cancel、進捗表示

- [x] 接続時だけでなく、各Linkリクエストとコマンド全体にタイムアウトを適用します。
- [x] Ctrl+Cを安全に伝播し、完了済みの対象と未処理の対象を報告します。
- [x] `apply`の検証・作成・更新・参照解決の進捗を、件数と対象パス付きでstderrへ逐次表示します。
- [x] `--json`利用時はstdoutの最終結果を壊さず、必要に応じてNDJSON形式の進捗出力を選択できるようにします。

完了条件: ハングが無期限に続かず、利用者が現在位置・残量・停止後の状態を判断できることです。

### 3. mutation前のvalidateとplan

- [x] `resoloop validate <file>`で、接続せずにスキーマ、値の形式、キー重複、未解決参照を検出します。
- [x] 接続先のReflection結果も利用する厳密検証モードを追加します。
- [x] `resoloop plan <file>`で、変更前に作成・更新・変更なし（no-op）・エラーの一覧を表示します。
- [x] 前方参照を許可し、すべての参照を解決できてから変更を開始します。
- [x] スキーマバージョンを必須にし、互換性のない入力を明示的に拒否します。

完了条件: 型の誤り、参照ミス、曖昧な対象による失敗が、原則としてワールドを変更する前に判明することです。

### 4. 永続identity、再開、所有境界

- [x] SlotおよびComponentの安定キーをステートファイルに保存し、セッションをまたいで保持します。
- [x] 複数の同型Componentをキーと型ごとの出現順（type ordinal）で一意に更新できるようにします。
- [x] セッション変更を検出し、古いIDを拒否したうえでキー・パス・型ごとの出現順から再解決します。
- [x] 中断後に完了済みの操作を再利用して再開できるチェックポイントを追加します。
- [x] resoloopが所有するルート境界を宣言し、未確認の既存ルートは明示的な`--adopt`なしには更新しません。

完了条件: 同じ宣言を別セッションから安全に再適用でき、途中失敗後も重複生成せずに再開できることです。

## P1: 検証可能なコンテンツ開発

### 5. 見た目と空間の検証

- [x] 明示的なカメラ、解像度、保存先を指定できる`resoloop capture`を公開APIで実装します。InteractiveCamera.Captureとローカル写真書き出しによるJPEG/PNG撮影に対応します。再現性のあるオフライン向けSVG投影も維持します。
- [x] Slot群のワールド境界、配置、欠落マテリアル、無効参照を検査するシーンサマリーを追加します。
- [x] カメラブックマークと代表的なビューをマニフェストで宣言できるようにします。
- [x] キャプチャしたSVGとシーンサマリーJSONを、成果物としてCIから比較できる形式にします。

### 6. ギミックの動作検証

- [x] FieldやReferenceを読み取るアサーションと、変更前後を監視する`resoloop test`の仕様を作成します。
- [x] 公開APIで安全に実行できる場合のみ、Button押下などのインタラクションプローブを追加します。
- [x] 鏡の例をテストケース化し、ButtonToggleのターゲットとmemberの配線、およびプローブ利用時のオン/オフ結果を検証します。
- [x] 実行時イベントを呼び出せない環境では、検証範囲が構造検証のみであることを明確に報告します。

### 7. 差分を安全に適用し、再適用時の変更をなくす

- [x] `resoloop diff`で作成・更新・リネーム・削除の候補と理由をJSONで出力します。
- [x] 安定キーによるリネームを実装し、削除して作り直す挙動を避けます。
- [x] 削除は所有境界内だけを対象とし、プレビューと明示的な`--prune --yes`を必須にします。
- [x] 失敗時のロールバック可否を操作単位で示し、アトミックでない場合は復旧手順を出力します。

## P1: 宣言形式の表現力

### 8. 再利用とファイル分割

- [x] include、parameter、variableを追加し、共通のマテリアルや寸法を一元化します。
- [x] prefab/prototypeとinstance、および配列・格子向けのrepeatを追加します。
- [x] `$slot:key`、Component、Member、アセットを統一的に扱う参照構文を設計します。
- [x] 循環include、キー衝突、展開後のサイズに上限を設けます。
- [x] house-world.jsonを複数ファイルと再利用部品で書き直し、宣言量を8.1%削減します。

### 9. 型とassetの対応範囲

- [x] 対応済みスカラー・参照要素を持つListの一括書き込み
- [x] `colorX`と名前付き浮動小数点値のJSON処理
- [x] Listの要素差分プレビューと一括更新、およびDictionary・SyncObjectの読み書き
- [x] ジェネリックComponentの型指定とReflectionによる検証
- [x] アセットURI、enumフラグ、nullable、ネストされた値の境界テスト
- [x] マテリアルURI、テクスチャ、オーディオ、メッシュなどのアセットのインポート・参照ライフサイクル

## P1: ProtoFlux反復開発

- [x] `flux watch`で成功したビルドだけを、検証済みの親へ安全に再デプロイします。
- [x] モジュールマニフェスト、複数モジュール、依存順序を扱います。
- [x] デプロイ前後の構造差分と、失敗時の復旧方針を表示します。
- [x] Flux-SDKのバージョン互換性テストと代表的なグラフのテストケースを追加します。
- [x] ワールド宣言の安定キーとProtoFlux参照を統合します。

## P2: 導入、配布、運用

### 10. versioned release

- [x] 公開後に同じバージョンを上書きできないdotnet toolパッケージを発行します。初回プレビューとして`ResoLoop 0.1.0-preview.1`をnuget.orgへ公開しました。
- [x] Windows CIでビルド、オフラインテスト、パッケージインストールのスモークテストを実行します。
- [ ] 明示的に有効化して実行するライブテストジョブを用意し、必ず専用の`ResoLoop_Test*`配下だけを扱うようにします。
- [ ] `resoloop init`のテンプレートとCLI・スキーマのバージョン互換性を診断します。
- [ ] 変更履歴、アップグレードガイド、署名方針を整備します。GitHub OIDCによるNuGet Trusted PublishingとGitHubプレリリース作成の自動化は実装済みです。

2026-09-02実装結果: `dotnet tool install --global ResoLoop --version 0.1.0-preview.1`で配布するフレームワーク依存の.NET 10ツールをnuget.orgへ発行しました。Windows CIでは、ビルド、オフライン単体テスト106件、統合テストハーネス5件、パッケージ化、隔離されたツールパスへのインストール、`init`、同梱スキルのチェック、生成されたマニフェストの検証を実行しています。リリースにはGitHub OIDCによる短期のNuGet APIキーを使用し、長期シークレットは保存しません。非公開リポジトリを維持しつつAGPLの対応ソースを各nupkgの`source/`へ同梱し、ワークフローで必須のソースおよびビルドファイルを検査しています。Trusted Publisherは恒久的なGitHubリポジトリIDに固定し、パッケージIDが`ResoLoop`に完全一致するものだけを許可しています。

### 11. 診断と観測性

- [ ] `doctor --json`に自動化向けの厳密な終了コードを追加します。
- [ ] Resoniteのログパスを安全に検出し、設定・バージョン・直近のエラーを診断バンドルにまとめます。
- [ ] Linkのイベントおよびログのストリーミングを、利用可能な公開APIだけで評価します。
- [ ] リクエストID、対象キー・パス、経過時間を相関付けられる構造化ログを追加します。
- [ ] ResoniteLink BetaおよびFlux-SDKの更新時に検証するアダプターのAPI仕様テストを追加します。

## 実装順

1. 計測を先に導入し、リクエストのキャッシュと不要な読み戻しの削減でapply時間を短縮します。
2. タイムアウト、キャンセル、進捗表示を導入し、長い処理を制御できるようにします。
3. validateとplanを実装し、変更前に入力全体を確定します。
4. 安定した識別子、チェックポイント、所有境界を導入して安全な再適用を完成させます。
5. スクリーンショット、シーンアサーション、インタラクションプローブで結果の検証ループを閉じます。
6. 再利用構文、型とアセット、ProtoFlux、配布基盤を順次広げます。

旧house-world由来のP0/P1は完了しています。ブロック崩し由来の次期P0では、安定したFluxバインディング基盤、バインディングの型互換性と未結線の事前確認、interface型globalの事前拒否、元の値へ戻す`set-member`プローブ、実際の子モジュールIDの再観測、トランスフォーム管理ポリシー、安定キーの移行、親Slotのprune集約、managed-dataのビルドプローブまで完了しました。Dynamic ImpulseとCallInputの実発火は、ResoniteLink 0.13.1が呼び出し可能なSyncMethodや汎用イベントAPIを公開していないため上流API待ちです。ResoniteLinkにトランザクション、フレームバッファー、汎用イベントAPIがない制約は、非アトミックなチェックポイント復旧、再現性のあるSVG、構造検証のみの機能範囲として明示しています。引き続き、resoloopが管理する専用の`ResoLoop_Test*` Slotから導入し、`validate --strict`と`diff --changes-only`を先に実行する運用を推奨します。
