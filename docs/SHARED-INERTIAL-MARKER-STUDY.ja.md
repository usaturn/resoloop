[English](SHARED-INERTIAL-MARKER-STUDY.md)｜[日本語](SHARED-INERTIAL-MARKER-STUDY.ja.md)

# 使用者が計算する共有慣性マーカー

2026年10月3日に、`Root/ResoLoop_Example_SharedInertialMarker`（位置 `[10, 1.5, 2]`）に配置しました。既存のローカル版 `[8, 1.5, 2]` は変更していません。元の5候補のうち、4番目の作例の比較版です。

ユーザーは「ローカルで動かすべきものなら前作の実装は正解」と評価し、使用者が計算して結果を全員に同期する版を提案しました。計算式・移動範囲・操作を揃えたうえで、実行者と状態の置き場所を比較します。

## 目的による違い

| 観点 | ローカル版 | 使用者が計算する共有版 |
| --- | --- | --- |
| 目的 | 各ユーザーの表示用シミュレーション | 1人が計算した結果を皆で観察する |
| 計算の起点 | 各ユーザーのLocalUpdate | Operatorを指定したUpdate、SkipIfNull=true |
| 位置・速度 | ユーザーごとのStore | 非Driveの同期フィールドへ使用者がWrite |
| 表示 | 自分の計算結果からDrive | 受信した共有値からComponentでDrive |
| 操作 | 誰でも共有設定を操作 | 誰でも操作・停止。計算担当はSTARTを押した人 |
| 途中参加 | 原点・速度0から自分の運動を開始 | 現在の共有位置・速度を受信して表示する設計 |
| 通信 | 操作設定を同期 | 操作設定と計算結果を同期 |

共有版でも、受信した状態を表示する部分はDriveで構いません。違いは、積分した結果を全員分別々に生成するか、指定した使用者のWriteで共有状態として確定するかにあります。

## 実装

未使用時にSTARTが押されると、押したクライアントのLocalUserをReferenceField<User>.Referenceへ保存し、成功後にRunningをtrueにします。この処理はButtonEventsが担います。誰がSTOP / RESETを押しても、Running=falseにし、位置と速度を0にして使用者参照を空にします。加速度は保持します。ZERO FORCEは、惰性と減衰を観察するために加速度だけを0にします。

ユーザーの指摘を受け、ボタン側のIsLocalUserによる拒否と、ボタン・スライダーの使用者限定Enabled制御を削除しました。計算担当者を1人にすることと、操作できる人を限定することは別の仕様です。今回は誰でも触れるアイテムとし、加速度の変更・ZERO FORCE・STOPを誰でも使えるようにしています。null判定にはIsNull<User>を使います。

UpdateのUpdatingUserをOperatorからDriveし、SkipIfNull=trueに固定しました。空の場合に計算が暗黙的にホストへ移るのを防ぎます。更新処理内でもRunningとIsLocalUser(Operator)を確認しています。これは[Updateの仕様](https://wiki.resonite.com/ProtoFlux%3AUpdate)に基づく選択であり、運動計算をホストに固定したものではありません。

位置はValueMultiDriver<float3>.Valueに、速度はValueField<float>.ValueにWriteします。位置用のMultiDriverがmarker.PositionをDriveし、速度はValueTextFormatDriver<float>で表示します。Runningをラベルと発光へ分配するMultiDriverも維持しました。関連する状態・表示制御は1 Slot・8 Componentです。周辺宣言は26 Slot・48 Componentで、実行時の自動追加分は含めていません。

運動にはローカル版と同じ計算式を用い、dt上限は0.05秒、速度上限は±1.5、範囲は±0.7、反射係数は0.65です。計算途中のdt・次速度・次位置はLocalで確定させ、最後に共有フィールドへ書き込みます。通常Fluxは83ノード、初期化・退出処理は別Fluxの24ノードです。生成補助構造を含む実機上の数は、それぞれ88 Slot・125 Componentと29 Slot・54 Componentです。

## Writeの成功を条件にした接続

単独のWriteをimpulse内に並べるとSequenceになるため、依存する後続のWriteをOnWrittenへ接続しました。Flux-SDKでは次のように書けます。[公式のbind説明](https://flux-sdk.samsmucny.com/ProtoGraph/Impulse-Control-Flow.html)にある継続先（continuation）の明示を、代入式へ適用します。

```text
impulse {
    bind _claimed = (Operator <- LocalUser).OnWritten;
    Running <- true;
}
```

停止・初期化・積分・反射・結果確定において依存関係のあるWriteも同様に接続しました。実機では、両モジュールのSequenceが0であること、後続のあるWriteがOnWrittenへ接続されていること、そしてOnFailが未接続であることを確認しました。失敗時はその後続を実行しません。ただし、既に成功したWriteを巻き戻すトランザクションではありません。

Sequence自体を禁止する方針ではありません。前の処理の成否にかかわらず次のまとまった処理を実行する仕様であれば有用です。条件付き処理の後に試行回数を増やすケースなどでは、成功時だけつなぐと意味が変わってしまいます。単なるノード数削減のために両者を置き換えてはいけません。

## 初期化と使用者の交代

SharedInertialMarkerResetのOnStart(OnlyHost=true)で、使用者を空、Running=falseにし、加速度・位置・速度を0に戻します。ゲストの途中参加ではリセットされない設計です。ホスト側で初期化グラフの新規配置または置き換えを行った場合にもリセットされます。

UserLeftもOnlyHost=trueです。Running中に退出者がOperatorと一致した場合、または使用者参照が既に空として解決されている場合に、同じ初期化を行います。観客が退出しても継続し、使用者が退出した場合は引き継がずに停止する意図です。ホスト自身の退出やホスト移譲を含む実際の退出動作は未確認です。

使用者の交代は、停止してから次の人がSTARTを押す方式です。強制取得や速度を維持したままの交代は実装していません。同時にSTARTが押された場合は同期参照の競合解決に依存しており、同期が落ち着く前に一時的な複数書き込みが起きないことを保証するものではありません。厳密な排他取得が目的なら、ホストによる取得要求の調停などを追加します。

## 同期の範囲

使用者の更新ごとに位置と速度へ書き込みます。実際のネットワーク送信頻度は測定しておらず、「毎フレーム必ず1パケット」とは扱いません。この2つのフィールドはアトミックなスナップショットではありません。観客用の補間・予測・送信頻度制限は含めておらず、観客側には通信遅延が生じます。人数や個数が増える用途では、更新頻度と補間を別途設計します。

## 検証

Resonite 2026.9.18.82、ResoniteLink 0.13.1.0、Flux-SDK 1.9.0でReflection、check、build、deployを実施しました。

- 単一使用者プローブの12項目が成功しました。使用者なしでは計算されないこと、使用者指定後の共有位置・速度の変化、使用者名、惰性、減衰、反転、および4回の範囲確認を観測しました。
- 今回の修正後も12項目が成功しました（`artifacts/shared-inertial-marker-study/review-motion-02.json`）。反転確認は弱い逆向き加速度で行い、その後の境界確認では強い加速度に戻します。CLIの観測待ち中に境界で再反射して反転の判定と混ざるのを避けるためです。
- 計算停止後に位置0.25・速度0.12を書き込んだところ、2回の観測で値が保持されました。marker Slotもx=0.25になり、ローカル積分のDriveに上書きされないことを確認しました。
- 検証では、一時的なホスト限定OnStartからホストをOperatorへ設定しました。実際のSTART押下ではありません。一時Slotは、finally内で名前と親を再確認したうえで削除し、共有状態を復元しました。
- 位置0.3、速度0.2、加速度1を設定し、初期化モジュールの再配置ですべて0に戻ることを確認しました。保存・再読み込みの確認ではありません。
- UpdatingUserの参照経路、SkipIfNull=true、およびOnStartとUserLeftのOnlyHost=trueを再観測しました。
- 両版の前面比較と共有版の背面を撮影して確認し、撮影用Slotを削除しました。宣言差分は0です。

2026年10月3日、ユーザーから「複数人で試しましたが、問題ありませんでした」との評価を受けました。OnWrittenでつなぐ書き方についても納得できるとの評価があり、依存する処理の基本方針として採用しました。個別の参加・退出、同時START、保存・再読み込みなど、実施手順が明示されていないケースまで検証済みとは扱いません。エージェントによる単一ユーザープローブと、人間による複数人評価は区別して記録します。

OnWrittenの動作は独立した一時グラフでも検証しました。書き込み先のないWriteではOnFailが発火し、OnWrittenに接続した後続処理は実行されませんでした。一方、有効なLocalへ書き込んだ成功側では後続処理が実行されました。検証用Slotは、finally内で名前と親を再確認したうえで削除しました。検証記録は `artifacts/shared-inertial-marker-study/continuation-probe/result.json` にあります。実機構造は `review-structure.json` に、更新前の配置と配線は `before-review.json` に保存しました。

## 現バージョンの互換性

`null<User>` の配置はReferenceをFieldへ変換できず失敗し、4個のValue Null Slotが空になりました。参照をクリアするWriteの値に限り、一度も書き込まない既定値nullのStore<User>を使います。null判定ではこれと比較せず、IsNullを使います。運動状態をローカルStoreへ戻したものではありません。

UIX.Buttonはelement入力からObjectCast<Button,IButton>を経て、asDrivenGlobalでButtonEventsへ渡します。入出力型と実機参照を確認しました。ResoniteLinkから取得したUserの生IDを直接Referenceへ設定するプローブも失敗したため、検証では限定した一時FluxからLocalUserを書き込みました。CLI本体は変更していません。

## 再現

接続先はdiscoverで選び、既存のstateを保持します。プローブは未使用かつ停止状態で、他のユーザーが操作していない間に実行します。再配置の前に、ユーザーが展開したグラフを確認します。

```powershell
resoloop diff examples/shared-inertial-marker.json --state .resoloop/state/shared-inertial-marker.json --brief --url $studyUrl --json
resoloop apply examples/shared-inertial-marker.json --state .resoloop/state/shared-inertial-marker.json --brief --url $studyUrl --json
resoloop flux validate-manifest examples/flux/shared-inertial-marker.flux.json --json
resoloop flux deploy-manifest examples/flux/shared-inertial-marker.flux.json --url $studyUrl --json
./examples/verify-shared-inertial-marker.ps1 -Url $studyUrl -Probe -Report artifacts/shared-inertial-marker-study/new-motion.json
```

成功時の検証記録はGit管理外の `artifacts/shared-inertial-marker-study/motion-02.json`、`deploy-02.json`、`deploy-03.json`、`startup-reset.json`、`structure-final.json`、`convergence.json`、`comparison.jpg`、`rear.jpg` にあります。元の作例は[ローカル慣性マーカー](INERTIAL-MARKER-STUDY.ja.md)です。
