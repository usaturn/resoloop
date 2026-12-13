[English](INERTIAL-MARKER-STUDY.md)｜[日本語](INERTIAL-MARKER-STUDY.ja.md)

# 継続更新する慣性マーカーの設計と評価

2026年10月3日、5つの候補のうち4番目の試作を `orange World` の `Root/ResoLoop_Example_InertialMarker` に配置しました。位置は `[8, 1.5, 2]` です。継続更新の必要性を単体で読み取れるよう、当初のPooledProjectiles候補から生成・破棄を取り除き、加速度・減衰・端での反射を備えた1個のマーカーに絞りました。人間によるグラフと操作感の評価はこれからです。

## 操作と状態

ユーザーは、ローカルで動かす目的ならこの実装は正解と評価しました。目的による違いを示すため、操作するユーザーが同じ運動を計算して全員へ同期する[共有版](SHARED-INERTIAL-MARKER-STUDY.ja.md)を隣に追加しました。

STARTで動作を開始し、スライダーで左右の加速度を変えます。ZERO FORCEは加速度だけを0にするため、その後も惰性で動きながら減速します。STOP / RESETは位置と速度を0に戻します。停止してもスライダーの値は保持されます。

共有状態はRunningとAccelerationの2つです。位置・速度・前回のRunningはユーザーごとのStoreに保持します。出力をDriveして表示するため、毎フレームの共有フィールドへの書き込みは行いません。途中参加者は、原点・速度0の状態から現在の操作設定を適用します。全員の軌跡が一致する必要がある物理シミュレーションや、共有ゲームの判定には使いません。

[LocalUpdate](https://wiki.resonite.com/ProtoFlux%3ALocalUpdate)は各ユーザーの更新ごとに発火します。この作例は各ユーザーが自身の表示用状態を更新する設計のため、ホスト限定にはしていません。[Store](https://wiki.resonite.com/ProtoFlux%3AStore)の更新を出力側で再評価させるため、ContinuouslyChangingValueRelayを挟んでいます。

## ComponentとFluxの選択

操作はButtonToggle、ButtonValueSet<float>、Sliderで、数値表示はValueTextFormatDriver<float>です。Runningをラベルと発光色へ配るValueMultiDriver<bool>と2個のBooleanValueDriverは、同じlogic Slotに置いています。関連する制御・表示用のComponentは1 Slot・7 Componentにまとめています。

一定速度や往復運動ならPanner1D、目標値への補間ならSmoothValueが候補になります。今回は途中で変わる加速度と、それ以前から持ち越す速度、減衰、境界での反射を扱うため、計算と分岐をFluxにまとめました。これは「動くものには必ずLocalUpdateを使う必要がある」という意味ではありません。

Position出力はValueMultiDriver<float3>のValueを経由してmarker.PositionをDriveします。ここだけは単一の対象です。現在のFluxマニフェストのバインディング検証がSlotメンバーへの直接出力を受け付けないため、出力の受け口と対象参照を1 Componentで持つアダプターにしています。CLI自体は変更していません。

## 更新と初期化

InertialMarkerは67ノードです。LocalUpdateは1個で、Running中だけ運動を計算します。停止への遷移時にStoreをクリアし、その後は条件判定だけを行います。ローカルの更新順を表すSequenceは5個あり、速度の計算、位置の計算、反射、状態の確定を順に実行します。

- dtを0〜0.05秒に制限します。長時間止まっていた場合も、その経過分をまとめて進めずに切り捨てます。
- `v = clamp((v + a * dt) * (1 - 0.6 * dt), -1.5, 1.5)`、`x = x + v * dt`。
- xが±0.7を超えると端に戻し、速度を反転して0.65倍にします。
- 境界に向かって加速し続けると小さな反射を繰り返します。静止摩擦や接触の解決処理は持たない簡易モデルであり、厳密な物理演算ではありません。
- 1個の固定マーカーのみを使い、更新中にSlotの生成・破棄は行いません。モジュールを無効にすると停止し、再有効化すると同じローカル状態から続く設計です。停止ボタンは明示的なリセットです。

別のInertialMarkerResetは9ノードです。OnStart(OnlyHost=true)で共有状態をRunning=false、Acceleration=0に初期化します。初回配置やホスト側でのこの初期化グラフの置き換えもリセット境界になります。ゲストの途中参加では共有操作をリセットしない設計です。前作で初期化を別Fluxに分けた構成がユーザーから評価されたため、今回も通常処理と分けています。

生成された通常モジュールは72 Slot・91 Component、初期化は14 Slot・26 Componentです。周辺UI・形状・ネイティブ制御の宣言は26 Slot・48 Componentです。生成モジュールの数は補助構造を含み、ノード数とは区別します。周辺宣言の数には、実行時に自動追加されるComponentを含みません。

## 検証と限界

Resonite 2026.9.18.82、ResoniteLink 0.13.1.0、Flux-SDK 1.9.0でReflection、check、build、deployを実施しました。

- 時間経過プローブ16項目が成功しました。正方向の加速、加速度0での惰性、速度低下、負方向への切り替え、10回の範囲・速度上限確認、停止時の位置・速度・表示、実際のmarker Slotの原点復帰を確認しました。
- 慣性の初回プローブでは、観測前に端で反射してしまい「正の速度」という条件を満たしませんでした。加速度を0.04に弱めて境界と減衰を分離した再検証が成功しました。実装は変更していません。
- 負の加速度で左端に到達した後、x=-0.7と0.019前後の正の速度を観測し、境界での速度反転を確認しました。反射係数の数値精度や全フレームでの範囲を保証する測定ではありません。
- マニフェストの停止ケース2項目が成功しました。宣言との差分は、作成・更新・削除のすべてで0でした。
- 前面・背面を撮影して可読性と背面カバーを確認しました。撮影用の一時Slotは削除済みです。
- 終了時はRunning=false、Acceleration=0、位置・速度0に復元しました。

入力はCLIから既存の操作フィールドへ書き込みました。実際のクリック・ドラッグ、複数人での操作と途中参加、ワールドの保存・再読み込み、無効化と再有効化は未検証です。単一ユーザーの観測を同期動作の証明とはみなしません。

## 再現

discoverで接続先を選び、既存のステートを保持します。プローブ中は他の人がこの作例を操作しないようにする必要があります。再デプロイの前には、展開・配置された既存のグラフを確認します。

```powershell
resoloop diff examples/inertial-marker.json --state .resoloop/state/inertial-marker.json --brief --url $studyUrl --json
resoloop apply examples/inertial-marker.json --state .resoloop/state/inertial-marker.json --brief --url $studyUrl --json
resoloop flux validate-manifest examples/flux/inertial-marker.flux.json --json
resoloop flux deploy-manifest examples/flux/inertial-marker.flux.json --url $studyUrl --json
resoloop test examples/inertial-marker.json --state .resoloop/state/inertial-marker.json --probe --yes --brief --url $studyUrl --json
./examples/verify-inertial-marker.ps1 -Url $studyUrl -Probe -Report artifacts/inertial-marker-study/new-motion.json
```

検証記録はGit管理外の `artifacts/inertial-marker-study/` にあり、成功した時間経過プローブは `motion-02.json` です。次の候補は、条件付き書き込みの成否にかかわらず試行回数を増やす「処理順序が必要な対照例」です。
