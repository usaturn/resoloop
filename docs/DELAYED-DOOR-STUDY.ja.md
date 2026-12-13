[English](DELAYED-DOOR-STUDY.md)｜[日本語](DELAYED-DOOR-STUDY.ja.md)

# 遅延して閉じるドアの設計と評価

2026年10月3日、3番目の作例として `orange World` の `Root/ResoLoop_Example_DelayedDoor` に配置しました。最初の実装ではComponentと小さなFluxを組み合わせています。フィールド・時間経過・撮影の確認は済んでおり、実際の押下・通行・複数人での評価を待っています。

## 仕様と状態

- ボタンを押すと右へ開き、最後の押下から3秒で閉じます。開いている間に再操作すると、閉じる期限をその時点から3秒後へ上書きします。
- 共有する状態は `ValueField<double>.Value` の閉じる期限一つだけです。初期値の0は閉じた状態を表します。初回作成時だけ初期化し、通常の再適用では上書きしません。
- 通常操作では、押したユーザーのButtonValueSetが期限を書き込みます。起動時はホストだけが期限を0へ初期化します。誰でも操作可能とし、複数人の同時操作に対する独自の順序保証は設けません。ネットワーク競合の結果は未確認です。
- 各ユーザーは `WorldTimeDouble < CloseAt` から開閉を判定します。閉じる際の共有状態への書き込みや、残り秒数の毎フレーム同期は行いません。
- 戸の位置は閉じた状態の `[0, 1.12, 0]` と開いた状態の `[1.3, 1.12, 0]` を即座に切り替えます。滑らかなアニメーションや挟み込み検知は今回の実装に含めません。
- 戸と枠にBoxColliderを配置し、CharacterColliderを有効にしました。通行を阻むことと、開くと通れることは実際の歩行で確認します。

閉じる期限は現在のワールド時刻に紐づいています。最初の実装では、保存していた閉じる時刻が残ったままワールド時刻だけが0へ戻るため、再開後に長時間開いたままになる不具合がありました。ユーザーの指摘を受け、ホスト限定のOnStartで期限を0へ戻す修正を加えました。途中参加したゲストは共有期限をリセットせず、現在値から表示を決定します。実際のワールド保存・再読込と途中参加は未検証です。

## ワールド開始時の初期化

ユーザーからは、起動時の初期化が通常処理とは別のFluxに分かれている点も良いと評価されました。初期化の発火条件と書き込み対象を独立して追える構成として維持します。

`DelayedDoorReset.pg` の `OnStart(OnlyHost=true)` から、mutable入力経由で既存の `close-at.Value` へ0を書き込みます。追加は5ノードです。通常処理の7ノードと合わせて12ノードで、LocalUpdate・Sequence・Delayは引き続き0です。初期化モジュールは同じlogic Slotの子として追加しており、ユーザーが展開・移動した既存のDelayedDoorモジュールは置き換えていません。

OnStartは厳密な「ワールド開始専用」ではなく、そのノードが各ユーザー側で開始したときに発火するイベントです。OnlyHost=trueを指定することで、ゲストの途中参加によるリセットを防ぎます。ホスト側でこの初期化グラフを新規生成または置き換えた場合にもリセットする仕様としました。ゲストが別ワールドへ持ち込む場合や、途中でホストが交代する場合は別途検証が必要です。

既存のComponent候補にはDynamicValueVariableResetがありますが、今回は直接参照するValueFieldを使っています。初期化だけのためにDynamicVariableSpaceや変数検索を追加するより、OnStartとWriteによる小さなFluxで意図を示す構成を選びました。

実機では、追加前に6646.254398999951だった保存していた閉じる時刻が、初期化グラフの配置後に0へ変わり、CLOSEDになりました。OnStartのOnlyHostがtrue、TriggerがValueWrite、書き込み値がdoubleの0、書き込み先が既存の期限フィールドであることを再観測しました。これは配置時の初期化確認であり、ワールド全体の保存・閉鎖・再起動を実行した証明ではありません。

## 実装手段の選択

| 役割 | 実装 | 判断理由 |
| --- | --- | --- |
| 押下時の期限書き込み | UIX.ButtonとButtonValueSet<double> | 既存のComponentでイベントからの値書き込みを直接表現できます |
| 現在時刻への3秒加算・期限との比較 | DelayedDoor.pg | 2つの数式を簡潔に読めます。Componentだけの計算連鎖を増やす必要がありません |
| 共有期限の保存 | ValueField<double> | 非Driveの共有フィールドを、通常操作では押下時だけ更新します |
| 起動時の期限初期化 | OnStart(OnlyHost=true)とWrite | 保存値とワールド時刻の寿命を揃えつつ、ゲストの途中参加ではリセットしません |
| 開閉boolの2か所への分配 | ValueMultiDriver<bool> | WriteBackが不要なため、複数のValueCopyを使いません |
| 戸の位置・OPEN/CLOSEDの文字 | BooleanValueDriver<float3/string> | 2状態の値を既存のComponentで直接指定できます |

ネイティブのTimer/Delay/Playback系ComponentとFluxの遅延ノードも候補として調べました。この仕様では遅延後の副作用を必要としないため、最新の期限を保持して現在時刻と比較する方式を採用しました。閉じる際のコールバックを登録しないため、古い処理を取り消したり世代番号を管理したりする必要がありません。これは「期限に応じた表示」の作例であり、遅延後に一度だけ処理を実行する用途にはそのまま一般化できません。

`ButtonValueSet.SetValue` を `WorldTimeDouble + 3.0d` でDriveし、押下時にその値を期限フィールドへコピーします。ButtonとButtonValueSetは同じSlotに配置し、SendSlotEvents=trueとしています。単なる保持やホバーでは期限を書き換えない設計です。

期限・ValueMultiDriver・位置Driver・文字Driverは、`Deadline and door drivers` の1 Slot・4 Componentにまとめました。生成したFluxはその子の `DelayedDoor` です。ビルド結果は7ノードで、LocalUpdate・Sequence・Delayは0です。実機の生成モジュールは12 Slot・27 Componentで、SDKの入力・出力・補助構造を含みます。ノード数とComponent総数を同一視しないでください。

## 検証

Resonite 2026.9.18.82、ResoniteLink 0.13.1.0、Flux-SDK 1.9.0でReflection、check、build、deployを実施しました。

- 宣言の2ケース・6項目が成功しました。過去／未来の期限に対して開閉bool、文字、位置DriverのStateを確認し、元の期限へ復元しました。
- 時間経過の10項目が成功しました。ボタンに渡す3秒後の値を期限へ書き込んで開閉すること、旧期限前の上書き、旧期限後の開状態、新期限後の閉状態、実際のSlot位置を確認しました。
- 延長テストでは、CLIの接続往復に余裕を持たせるため10秒後の期限を直接注入しました。作例本体の3秒設定は変更していません。実際の押下イベントを発火させた検証ではありません。
- 期限を0へ復元し、CLOSEDであることを確認しました。宣言差分は作成・更新・削除のすべてが0でした。
- 正面の閉状態と開状態、および背面の戸とパネルカバーを画像で確認しました。撮影用の一時Slotは削除済みです。
- 期限入力、ButtonValueSetのTargetValue/SetValue、ValueMultiDriverの分配先、戸のPositionへの参照を実機で確認しました。

初回の宣言テストでは、CLIのmemberアサーションがSlot memberを扱えず、Position項目が失敗しました。宣言テストでは位置DriverのStateを検証し、実際のPositionは時間経過スクリプト内のSlot検査で別途検証しました。CLI本体は変更していません。

時間経過スクリプトの初回結果だけでは、上書きが旧期限より前に完了したことを保証できませんでした。そのため、旧期限前の明示的な検査を追加し、余裕を広げて再実行しました。採用する検証記録は `timing-02.json` です。

## 評価で確認すること

- [ ] 一押しで開き、約3秒後に閉じますか。
- [ ] 2秒ほど待って再度押すと、最初の押下から3秒の時点では閉じず、最後の押下から3秒で閉じますか。
- [ ] 保持やホバーでは延長せず、押し直したときだけ延長しますか。
- [ ] 開閉時の通行と衝突が期待どおりですか。
- [ ] 別ユーザー・途中参加・同時操作で、期限と見た目がどのように再現されますか。
- [ ] 期限が0以外の状態でワールドを保存し、閉じて再び開くと、期限0・CLOSEDになりますか。
- [ ] 開いている間にゲストが途中参加しても、期限が0へ戻りませんか。
- [ ] ComponentとFluxの境界、期限一つの状態、1 Slotへまとめたドライバーは読みやすいですか。

## ファイルと再現

- [ワールド宣言](../examples/delayed-door.json)
- [Fluxソース](../examples/flux/DelayedDoor.pg)
- [ホスト限定の初期化Flux](../examples/flux/DelayedDoorReset.pg)
- [Flux接続宣言](../examples/flux/delayed-door.flux.json)
- [明示実行する時間経過プローブ](../examples/verify-delayed-door.ps1)

リポジトリルートから実行します。discoverで選択した接続先を `$studyUrl` に設定し、既存のステートを保持します。プローブの実行中は、他のユーザーがこの作例を操作しないようにしてください。

```powershell
resoloop diff examples/delayed-door.json --state .resoloop/state/delayed-door.json --brief --url $studyUrl --json
resoloop apply examples/delayed-door.json --state .resoloop/state/delayed-door.json --brief --url $studyUrl --json
resoloop flux check examples/flux/DelayedDoor.pg --json
resoloop flux deploy-manifest examples/flux/delayed-door.flux.json --url $studyUrl --json
resoloop test examples/delayed-door.json --state .resoloop/state/delayed-door.json --probe --yes --brief --url $studyUrl --json
./examples/verify-delayed-door.ps1 -Url $studyUrl -Probe -Report artifacts/delayed-door-study/new-timing.json
```

プローブは `-Probe` の指定が必須で、対象のRoot名を確認したうえで、finallyで元の期限を復元します。既存のレポートは上書きしません。期限そのものを復元するため、実行中に元の期限が経過した場合は閉じます。

検証記録は `artifacts/delayed-door-study/` 配下の `test-02.json`、`timing-02.json`、`logic-01.json`、`convergence.json`、`front-01.jpg`、`front-open.jpg`、`rear.jpg` です。ステートは `.resoloop/state/delayed-door.json` です。これらの実機記録はGit管理外です。

初期化追加の検証記録は `reset-structure.json`、`test-reset.json`、`timing-reset.json` です。配置時の初期化と、通常の開閉・期限延長は分けて記録します。

参考：[ButtonValueSet](https://wiki.resonite.com/Component%3AButtonValueSet)、[WorldTimeDouble](https://wiki.resonite.com/ProtoFlux%3AWorld_Time_Double)、[Delay](https://wiki.resonite.com/ProtoFlux%3ADelay)、[OnStart](https://wiki.resonite.com/ProtoFlux%3AOnStart)。型・member・接続は実機のReflectionを優先しました。
