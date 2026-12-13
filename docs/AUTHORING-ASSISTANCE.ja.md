[English](AUTHORING-ASSISTANCE.md)｜[日本語](AUTHORING-ASSISTANCE.ja.md)

# 宣言・素材参照・撮影の調査負担を減らす

2026-09-25。コントロールレシピの比較で観測した宣言形式の推測、同一Slot上の複数素材プロバイダー、撮影用の位置・縮尺調整を対象とした追加改善です。

## 宣言を生成し、必要な項目だけ照会する

```powershell
resoloop manifest scaffold --key panel --output content/panel.json --json
resoloop schema list --json
resoloop schema describe camera --json
resoloop schema describe probe --json
```

scaffoldはownership、名前付きroot、空のcomponents、カメラのブックマークを生成します。Canvasや色・形・素材は指定しません。既存ファイルは上書きしません。プロジェクト全体の初期化が必要な場合は、従来のinitを使います。initのcameraの例も同じ型に基づいています。

schema describeは実際のパーサー用データ定義（DTO）のコンストラクターから項目名・型・既定値を生成し、同じ定義から出力例をJSON化します。対象はdocument/node/slot/component/camera/test/assertion/probeです。これは展開後の宣言の仕様であり、JSON Schema規格の出力ではありません。include/prototypes/parametersなどは先に展開します。Componentのfieldsや型名の正しさは実行時のReflectionで検証します。

失敗した宣言のJSONパスは従来どおり返します。schemaVersionの数値指定、camerasの配列指定、camera.rotation/lookAt、children直下のkeyなどについては、その箇所の有効な記述例と部分照会への案内を返します。cameraの未指定ベクトル、同一のposition/target、非有限値もバリデーションで扱います。

## 素材の接続を作成前に診断する

```powershell
resoloop manifest scaffold --kind provider --key front-material --type '[FrooxEngine]FrooxEngine.UI_UnlitMaterial' --output content/front.node.json --json
```

これはchildrenへ追加するための1件のノード定義を出力します。Slotのkey/nameとComponentのkey/typeだけを用意し、fieldsは空です。利用側が観測済みの素材設定を記入し、`$component:front-material`で参照します。このプロバイダー定義を単独のドキュメントとしてapplyしたり、rootへそのままincludeしたりしないでください。

validate/diffに`APPLY_COMPONENT_IDENTITY_RISK`警告を追加しました。同じSlot内の同型Componentについて、宣言に不変かつ互いに異なるidentityFieldsが指定されていない場合、該当キー（先頭8件まで）と対処方法を返します。planのwarningsは通常出力、brief、summary、完全なreportで確認できます。この警告は適用を禁止するものではなく、実行時の参照関係で区別できる配置も対象に含め、安全側に倒して警告を出す診断です。

新規プロバイダーは別々の名前付きSlotに置くと識別しやすくなります。既存の曖昧なチェックポイントに対して、マニフェストへidentityFieldsを追加するだけでは過去の識別値は補完されません。実際の候補と所有権を確認したうえでの明示的な復旧が必要です。自動で管理対象へ取り込んだり、並び順から推測したり、既存素材を移動・削除したりすることはありません。

## 平面Canvasを実測して撮影する

```powershell
resoloop capture content/panel.json --frame '$slot:canvas' --view front --output artifacts/front.jpg --json
resoloop capture content/panel.json --frame '$slot:canvas' --view rear --output artifacts/rear.jpg --json
```

対象は適用済みでなければならず、選択したSlot上にCanvasがちょうど1つ必要です。子孫からは自動探索しません。安定セレクターはマニフェストの既定のstateを使用し、別のstateを使う場合は`--state FILE`で指定します。`--camera`と`--frame`は同時に指定できません。frameにはoutputが必須で、.svgには対応していません。

ReflectionでCanvas.ColliderとBoxCollider.Size/Offsetを確認し、同じSlot上の参照先から矩形を読み取ります。親階層は最大64 Slotsまで読み取り、Root座標での四隅を計算します。画像の縦横比と縦画角から距離を計算し、任意の余白`--margin 1.1`を加えます。`--fov 60`、`--width`、`--height`も指定できます。正面はCanvasのローカルの-Z側、背面はその反対側です。カメラは従来どおりワールドの上方向を使うため、Canvas自体の傾きは画像にも残ります。

戻り値のframingには、境界の参照元、ローカル寸法・中心、Root座標での四隅、計算したcameraを記録します。対象の位置・回転・縮尺・寸法は変更しません。撮影用の一時Slotだけを作成し、従来のfinallyによるクリーンアップを使います。

対象範囲はCanvasの平面コライダーです。はみ出す子要素、曲面、鏡映・ゼロスケール、遮蔽物、自動撮影中に動く対象は保証しません。未対応または不明な境界では、明示的なcameraを使います。撮影した画像の目視確認は引き続き必要です。

## 検証と効率の扱い

オフラインでは、scaffoldの展開とバリデーション、既存ファイルの保護、schemaの例の解析、局所的な修正案、識別リスクと一意な識別、strictなplan/briefへの警告伝播、そして回転・非一様スケール・オフセットを含む四隅が画角内に収まることを検証します。

環境変数で有効化する実機試験では、一意なResoLoop_Test_CanvasFrame_*配下に、回転と非一様スケールを持つ親と600×400のCanvasを作成しました。正面・背面のゲーム内スクリーンショットを撮影し、四隅と前面文字・背面カバーを目視で確認しました。対象の姿勢が維持されること、再適用で変更がゼロになること、撮影用Slotと試験用rootが削除されることを確認しました。検証記録はgit管理対象外の`artifacts/authoring-assistance/live/`に保存します。

最終ビルドは警告・エラーともに0でした。オフラインテスト275件と通常の統合テストハーネス17件が成功しました（通常実行では環境変数で有効化するテスト本体は実行しません）。別途、環境変数でCanvasFramingIntegrationTestsを有効にした実機テスト1件も成功しました。CLI経由のscaffold/schema/provider/validate/diff/apply/frame capture/reapplyも成功し、再適用では6 Slots・11 Componentsを保持したまま変更0となり、検証用rootの削除後に存在しないことも確認しました。両スキルのquick_validateとgit diff --checkも成功しました。

前回の比較で固定したCLIと新しいCLIに同じ4つの入力を与え、オフライン診断の前後を再現しました：

| 入力 | 旧版 | 今回 |
| --- | --- | --- |
| 数値のschemaVersion | 変換エラー、修正案なし | 文字列`"1"`とdocument照会を提示 |
| 配列のcameras | 辞書への変換エラー、修正案なし | ブックマーク辞書の有効な例を提示 |
| camera.lookAt | 無関係な`count`を候補として提示 | `target`を使う有効な例を提示 |
| 同一Slot上の同型プロバイダー2個 | 警告なしでバリデーション成功 | 成功を維持し、該当キーと識別リスクを警告 |

再現手順・結果は`artifacts/authoring-assistance/compare-diagnostics.ps1`と`diagnostic-replay/comparison.json`に、CLI実機の手順・結果は同ディレクトリの`cli-smoke.ps1`と`cli-*`に保存しました。この比較は固定入力に対する診断内容の比較であり、エージェントによる自律制作時間の比較ではありません。

これは前回の失敗要因に対する機能検証です。エージェントの入出力トークンやアカウント使用量の削減率を測ったものではありません。前回の[Astra比較](CONTROL-RECIPE-EFFICIENCY.ja.md)は変更せず、今回の自動化だけから使用量削減率を推定しません。

後続の独立エージェントによる各2回の測定は、[宣言・素材参照・自動撮影の効率比較](AUTHORING-EFFICIENCY.ja.md)に分けて記録しています。
