[English](PROTOFLUX-BRIGHTNESS-STUDY.md)｜[日本語](PROTOFLUX-BRIGHTNESS-STUDY.ja.md)

# 明るさスライダーの設計と評価

共有する入力から表示を導く作例です。2026年10月3日、オレンジが最初の題材として「明るさスライダー（共有入力）」を選択しました。最初の Flux 実装の配置と単独ユーザー環境でのフィールド応答を確認した後、オレンジから「この場合の Drive は合理的。ただし目的に合う既存 Component も検討する」という評価と、参考実装の ComponentSample0 を受け取りました。Component と Flux を選ぶ判断基準を生成スキルに反映しました。なお、実機操作や複数人での検証がすべて完了したわけではありません。

## 仕様と設計理由

ネイティブ UIX Slider の `Value` を保存状態とします。範囲は 0〜1、初期値は 0.5 です。操作ユーザーがこの非 Drive の同期フィールドを更新し、ProtoFlux は読み取りだけを行います。初期値は `initialFields` に置き、再適用による入力のリセットを避けます。

最初の実装では複数の操作ユーザーを許容し、ホスト限定・操作ロック・独自の優先順位は設けません。競合の処理はネイティブのコントロールと同期に委ねるため、同時操作時の最終値や手元への追従は未検証です。途中参加者にも現在値から表示が再現されることを期待する仕様とします。

入力を `Clamp01_Float` に通し、ライト強度、発光色、表示文字列を導きます。三つの出力は、専用のフィールドを各ユーザー側で Drive します。これらは独立した保存状態にせず、同じフィールドを他のドライバーと共有しません。

| 入力 | ライト強度 | 発光色の RGB | 表示 |
| --- | --- | --- | --- |
| 0 | 0 | 0, 0, 0 | 0 % |
| 0.5 | 2 | 0.5, 0.5, 0.5 | 50 % |
| 1 | 4 | 1, 1, 1 | 100 % |

発光色は Linear、Alpha は 1 です。これは入力と出力の関係を読み取りやすくするための線形の初案であり、知覚的に均等な明るさの変化を保証するものではありません。整数の百分率表示だけが丸められ、強度と色には連続値を使います。

ProtoFlux のイベント入口、状態書き込み、非同期処理はありません。出力 Drive がデータフローの消費側になるため、LocalUpdate は不要です。三つの出力間に順序要件がないため、Sequence も不要です。継続的なローカル評価は行われますが、毎フレーム共有フィールドに書き戻すグラフではありません。[Flux-SDK のデータフローと impulse の説明](https://flux-sdk.samsmucny.com/ProtoGraph/Impulse-Control-Flow.html)を設計の根拠としました。

再入力は現在値の置き換えになるため、古い遅延処理の無効化は該当しません。接続先が消失したときの復旧、NaN／Infinity、保存・再読込は未検証です。再デプロイ時は参照を再確認します。

## ファイルと配置

- [ProtoGraph ソース](../examples/flux/BrightnessSlider.pg)
- [ワールド宣言とフィールド応答テスト](../examples/brightness-slider.json)
- [入出力バインディング](../examples/flux/brightness-slider.flux.json)

評価用の成果物は `orange World` の `Root/ResoLoop_Example_BrightnessSlider` に配置しました。グラフはその子である `ProtoFlux - BrightnessSlider/BrightnessSlider` です。既存のユーザーコンテンツは変更していません。レビュー対象として残しており、撮影用の一時 Slot は撮影処理の finally ブロックで削除済みです。セッション ID や Component ID は再利用せず、保存した state と再観測で対象を解決します。

## 生成グラフ

Flux-SDK 1.9.0（e674229f）、Resonite 2026.9.18.82、ResoniteLink 0.13.1.0、リポジトリの基点 b3a84ae で確認しました。

| ノードの役割 | 数 |
| --- | --- |
| ValueSource float | 1 |
| Clamp01 Float | 1 |
| float 定数 | 3 |
| ValueMul float | 2 |
| Pack ColorX | 1 |
| 文字列定数 | 1 |
| ToString Float | 1 |
| 出力 Drive | 3 |
| 合計 | 13 |

コンパイル結果と配置後の Component 列挙の両方で13ノードを確認しました。SDK の補助 Slot、DynamicVariable、Drive Proxy はこのノード数に含めません。Source の参照先と、三つの Drive Proxy の対象が宣言したフィールドに一致することも再観測で確認しました。LocalUpdate と Sequence は各0です。グラフを実際に展開した際の配線の見やすさは、人間による評価待ちです。

最初の Flux 実装を比較の基点とします。以下の Component 参考実装との構造比較は行いましたが、設定に差があるため、厳密な意味的同等性や性能改善率は主張しません。一般的な LocalUpdate／Sequence の禁止ルールにはしません。

## ComponentSample0との比較

2026年10月3日、ユーザーが作成した `Root/ComponentSample0` を深さ5まで読み取り専用で観測しました。型と member は実機の Reflection でも確認しました。参考実装と共有スライダーへの書き込みは行っていません。

`Drivers` Slot の三つの Component は、すべて Flux 作例と同じスライダーの Value を参照していました。

| Component | 設定と接続 |
| --- | --- |
| LinearMapper1D | SourceMin 0、SourceMax 1、TargetMin 0、TargetMax 4。Target は参考実装の Light.Intensity |
| LinearColorMapper | SourceMin 0、SourceMax 1、TargetMin 黒、TargetMax 白。Target は参考実装の PBS_Metallic.EmissiveColor |
| ValueTextFormatDriver float | Format は `{0:P0}`。Text は参考実装の TextRenderer.Text |

二つの Mapper は Clamp と AllowReverseMapping が true です。Reflection では、Mapper の Target と TextFormatDriver の Text が FieldDrive であることも確認しました。したがって、出力を Drive する判断と、処理を Component／Flux のどちらで表現するかは別の判断です。

| 集計範囲 | Slot 数 | Component 数 |
| --- | --- | --- |
| 参考実装の機能部分 Drivers | 1 | 3 |
| 最初の Flux 実装のモジュール本体と SDK の補助構造 | 18 | 37（うち ProtoFlux ノード13） |

両行とも、入力 UI と出力先のランプ・表示を除外しました。Component 側は作業中の GizmoLink を除外し、Flux 側はノードのビジュアル展開前の完全な観測 `graph-01.json` を使いました。現在のグラフは展開用の UI などが増えており、深さ制限のある観測 `graph-02.json` は総数には使っていません。この比較は構造の差を示すものであり、CPU 負荷や通信量の測定ではありません。

参考実装全体はルートを含めて 5 Slot、11 Component（GizmoLink を除くと10）です。入力は外部の既存スライダーを共用しているため、単体で完結した UI の数とは比較しません。

厳密に同じ出力を比較する場合には、色の設定と表示書式をそろえる必要があります。参考実装では最小値・最大値の色空間が sRGB なのに対し、最初の Flux 実装は Linear です。参考実装は百分率書式を使っており、観測時は `100%` だったのに対し、最初の Flux 実装は明示的に空白を含む `100 %` を生成します。中間色の補間、数値書式の地域設定（カルチャー）、範囲外入力、逆方向のマッピングの挙動は、この読み取りでは検証していません。これらは参考実装の不具合を指摘するものではなく、同等性を評価する際に確認する差分です。

## 採用した判断基準

オレンジの評価では、今回の Drive の選択は合理的でした。一方、目的に合う Component があれば、少ない Slot と Component で直接実現できる利点があります。Component の参照関係は後から読みにくくなることがあり、Component だけに固執して間接的な連鎖を作ると Flux より複雑になります。

生成時には、必要な入出力・状態・イベントを整理し、目的に合う既存 Component を Reflection で確認します。直接的で読みやすく実現できるなら Component を優先します。Flux でしか実現できない処理や、Component では回りくどくなる部分には Flux を使い、必要なら併用します。同じ仕様と同期範囲を保ったうえで、構成量と読みやすさを比較し、選択理由を短く残します。

この方針を `resonite-build`、`resonite-flux`、`resonite-uix` の既存 SKILL.md に反映しました。具体的な Component 候補と比較時の注意点は、UIX の既存 `interaction-and-migration.md` に追加しました。Flux のガイダンスでは、出力 Drive をデータフローの消費側として選べることも明記し、コンパイル結果に残すためだけに LocalUpdate を追加するのを避けるようにしました。

## 検証結果

- `flux check`、`flux build`、`flux validate-manifest`、およびデプロイが成功しました。
- 0／0.5／1 の3ケース、各4項目（ライト強度、発光色、表示、ハンドル AnchorMin）が実機で成功しました。各プローブは元の入力値を復元します。
- プローブ後に、入力 0.5、ライト強度 2、Linear 発光色 RGB 0.5、表示 50 % を確認しました。
- 正面の文字・スライダーと背面カバーを実機の画像で確認しました。
- デプロイ後の `diff` は作成・更新・削除のすべてが0でした。保持される入力値を変更した後の再適用は未実施です。

検証記録はローカルの `artifacts/brightness-study/` に保存しました。`graph-01.json` が配置後の構造と参照、`test-02.json` が発光色も含む12項目の結果、`front.jpg` と `rear.jpg` が撮影結果です。artifacts と state は Git の管理対象外です。

## 人間による評価

- [ ] ドラッグしたとき、端点と中間でランプ・表示・ハンドルが追従しますか。
- [ ] 入力を保持した場合や、何度も往復させた場合に不自然な動作はありませんか。
- [ ] 共有入力から三つの出力への分岐と、各フィールドを占有する Drive の意図は読み取れますか。
- [ ] 強度の上限4、線形の変化、整数の百分率表示は作例として適切ですか。
- [ ] 二人で操作し、値の一致、同時操作時の競合、途中参加時の再現を確認します。
- [ ] 入力変更後の再適用、保存・再読込、参照消失時の扱いを確認します。

Drive と実装手段の選択に関する人間の所見は上記に記録しました。チェック項目の実施結果はまだ明示的に報告されていません。今回は判断ガイダンスを更新しましたが、参考実装との同等性や操作・同期の合否を固定する回帰テストは追加していません。

## 再現手順

リポジトリのルートで実行します。接続先は `resoloop discover --json` でその都度確認し、候補が複数ある場合は対象を選択します。以下の `$studyUrl` には選択した URL を設定します。既存成果物の state が失われている場合は自動で管理対象に取り込まず（adopt せず）、対象を観測してから復旧します。

```powershell
resoloop flux check examples/flux/BrightnessSlider.pg --project examples/flux --json
resoloop flux build examples/flux/BrightnessSlider.pg --project examples/flux --json
resoloop flux validate-manifest examples/flux/brightness-slider.flux.json --json
resoloop diff examples/brightness-slider.json --state .resoloop/state/brightness-slider.json --brief --url $studyUrl --json
# 差分の対象を確認してから適用する。
resoloop apply examples/brightness-slider.json --state .resoloop/state/brightness-slider.json --brief --url $studyUrl --json
resoloop flux deploy-manifest examples/flux/brightness-slider.flux.json --url $studyUrl --json
# 明示的な実機検証。操作中のユーザーがいない状態で行い、元の値の復元を確認する。
resoloop test examples/brightness-slider.json --state .resoloop/state/brightness-slider.json --probe --yes --brief --url $studyUrl --json
```
