[English](SHARED-BUTTON-STUDY.md)｜[日本語](SHARED-BUTTON-STUDY.ja.md)

# 共有ボタンとランプの設計と評価

2026年10月3日、明るさスライダーに続く2番目の作例として作成しました。共有するON／OFF状態、そこから導く表示、押下時だけの音を分け、ProtoFluxを使わずに構成しました。ユーザーからComponentの選択は良いと評価され、Slotの統合とValueMultiDriverへの置き換えを実施しました。改訂後のフィールド応答は検証済みです。実際にボタンを押した操作感・音の聞こえ方・複数人での挙動については、まだ結果が明示されていません。

## 現在の仕様

- 保存する状態は `ValueMultiDriver<bool>.Value` の1つだけです。初期値はfalseで、初回作成時だけ初期化します。ButtonToggleはこのValueを直接反転します。
- 誰でもボタンを押せます。押下したユーザーの操作により、`ButtonToggle` が共有状態を反転します。ホスト限定や独自の操作キューは設けません。同時操作ですべての押下が順番どおりに反映される保証はありません。
- OFFはライト強度0、発光色は黒、表示はOFFです。ONは強度4、発光色は白、表示はONです。表示は専用フィールドをDriveします。
- 押下音は約80 msの短い音です。押下に対するフィードバックであり、状態変更の成功通知ではありません。状態の反転と音の再生の間で、処理順序の保証は要求しません。
- 押し続ける・離す・ホバーするだけでは追加の音を鳴らしません。再度押せば新しい音が鳴る設計で、短時間の連打による音の重なりは許容します。
- 表示は共有状態から再現します。途中参加や状態の読み直しを押下として扱わず、過去の操作音を再生しないことを期待しています。
- 音は操作位置の空間音とし、近くの参加者に聞こえることを期待仕様としています。MinDistance 0.5、MaxDistance 4、SpatialBlend 1です。実際に聞こえるユーザー範囲と途中参加時の挙動は、二人以上で検証します。

クリップが未ロードの場合や音が聞こえない場合でも、音を状態変更の前提にはしません。対象フィールドが消失した場合の復旧は未検証です。同期競合を含む厳密な操作順や、成功後だけに鳴る音が必要になった場合は、権限とイベント処理を含めて設計を見直します。

## 実装手段の判断

| 役割 | 採用したComponent | 理由 |
| --- | --- | --- |
| 入力 | UIX.ButtonとButtonToggle | 共有boolの反転を直接表せます。 |
| 保存状態と値の分配 | ValueMultiDriver bool | Valueを共有状態とし、Drivesで三つの表示ドライバーのStateを制御します。 |
| 強度・色・文字 | BooleanValueDriverを3つ | 同じboolから、型の異なる各出力フィールドへ値を変換して渡します。ValueCopyは不要です。 |
| 押下音 | ButtonAudioClipPlayerとStaticAudioClip | PressedClipsだけに音を設定し、状態変化による再生を避けます。 |

ComponentもFieldDriveを使います。Driveの適否と、処理をComponent／Fluxのどちらで表すかは別々に判断しました。今回は特別な分岐・遅延・処理順序がなく、既存のComponentで各役割に対応できるため、FluxやLocalUpdate、Sequenceを追加する理由はありませんでした。

`ButtonToggle` と `ButtonAudioClipPlayer` は同じボタンSlotに置き、`SendSlotEvents=true` に設定しました。Press以外のクリップ一覧は空です。音の一時Slotは所有ルート内の `Transient press sounds` 以下に生成する設定にしました。音の寿命や後片付けも、実際の押下で確認します。

共有状態と三つの表示ドライバーは目的と寿命が同じため、一つの `Shared state and display drivers` Slotにまとめました。UIレイアウトや音の一時生成先など、別の境界が必要な部分は分離しています。

## Slot統合とValueMultiDriverへの改訂

ユーザーの所見：Componentの使い方は良いものの、状態・ライト・発光・ラベルを別Slotに分ける必要はありません。同じ値を複数のValueCopyでDriveするより、出力先が2か所以上でWriteBackが不要な場合はValueMultiDriverでまとめます。1か所へのコピーやWriteBackが必要な場合はValueCopyが適しています。

実機Reflectionで `ValueMultiDriver<bool>` のValueとDrivesを確認しました。独立したValueFieldと3つのValueCopyを1つのValueMultiDriverに置き換え、Valueを保存状態として兼用しました。ValueMultiDriverにはSource入力がないため、今回はボタンをValueへ直接接続しました。外部の既存値を読み取る設計にする場合は、その値の所有権を保ったままValueへ一度だけ渡す構成にします。

| 対象部分 | 改訂前 | 改訂後 |
| --- | --- | --- |
| Slot | 4 | 1 |
| Component | 7（ValueField 1、ValueCopy 3、表示Driver 3） | 4（ValueMultiDriver 1、表示Driver 3） |

既存の状態SlotはIDを保ったまま改名し、3つの表示Componentを移しました。移動に伴ってComponentが再作成されるため、参照を再接続しました。改訂直前に現在値がfalseであることを再観測し、改訂後にもfalseであることを確認しました。削除対象を確認したうえで、旧3 Slotと旧ValueFieldだけを明示的なpruneで除去しました。Slot名を整理するために安定キーは変更していません。

改訂後もOFF／ONの計8項目が成功しました。ValueMultiDriver.Drivesの3つの参照、各表示Driverの出力先、ボタンのTargetValueを再観測し、差分0を確認しました。実装と判断基準は、resonite-build・resonite-uix、およびUIXの既存リファレンスへ反映しました。

## 配置とファイル

`orange World` の `Root/ResoLoop_Example_SharedButton` に配置しています。前のスライダー作例とユーザーのComponentSample0は変更していません。

- [宣言と検証ケース](../examples/shared-button.json)
- [押下音](../examples/assets/button-click.wav)

音はこの作例用に生成した880 Hzの正弦波（24 kHz・16 bit・モノラル・1920サンプル）です。振幅0.35にsin²の窓をかけた80 msの素材で、再生音量は0.2です。外部の録音素材は使っていません。

最初の実装の実機観測では19 Slot・35 Component（エンジン生成物を含む）、ProtoFluxノードは0でした。最初の実装の管理Componentは34です。今回の変更で3 Slot・3管理Componentを削減し、宣言全体は16 Slot・31管理Componentになります。作業中のGizmoなどは増減するため、現在の生の総数とは区別します。

## 確認できたこと

Resonite 2026.9.18.82／ResoniteLink 0.13.1.0でReflectionを使って型・member・参照を確認し、diff／applyを実行しました。

- OFF／ONの2ケースで各4項目、計8項目が成功しました。ライト強度、発光色、文字表示、および観測時点における音用Slotの子数が0であることを確認しました。
- 各プローブ後に元の共有状態を復元しました。検証後はOFFです。
- 最初の実装ではボタンのTargetValue、三つのValueCopyとDriver、クリップ参照を再観測しました。改訂後はValueMultiDriverと三つのDriverの参照を再確認しました。
- デプロイ後のdiffは作成・更新・削除のいずれも0でした。音アセットを1件インポートしました。
- 正面のOFF表示とボタン、および背面カバーを撮影で確認しました。背面の撮影では手前の既存インスペクターで一部が隠れており、その範囲の見た目は未確認です。撮影用の一時Slotは削除済みです。

フィールドプローブでは押下イベントを発火していません。音用Slotの子数確認も一時点の観測であり、音が一切鳴らないことや実際の押下音を聴いたことの証明にはなりません。ResoniteLinkの公開Reflectionでは今回のButtonの押下を発火できるSyncMethodが得られていないため、操作の確認は人間が行います。

ローカルの検証記録は `artifacts/shared-button-study/` の `structure-01.json`、`test-01.json`、`convergence-01.json`、`front.jpg`、`rear.jpg` で、統合後の検証記録は `consolidated-logic.json`、`test-consolidated.json`、`consolidated-convergence.json` です。stateは `.resoloop/state/shared-button.json` で、いずれもGit管理対象外です。

## 人間による評価

- [ ] 一度押すとON、次に押すとOFFになりますか。
- [ ] 押し続けても反転や音が連発しないでしょうか。離す・ホバーするだけでは鳴らないでしょうか。
- [ ] 一押しに対して音が一度鳴り、連打後に不要な音のSlotが残らないでしょうか。
- [ ] 保存状態、表示用ドライバー、押下音の役割を後から読み取れますか。
- [ ] 別ユーザーにも同じ状態が見え、近くで押下音が聞こえますか。同時操作の挙動をどう評価しますか。
- [ ] 途中参加では表示だけが再現され、過去の音は再生されないでしょうか。
- [ ] 入力変更後の再適用や保存・再読込で状態を保持できますか。

Componentの選択とSlot構成に関する所見は上記に記録しました。操作・音の聞こえ方・同期に関するチェックは、構成への評価だけでは完了扱いにしません。

## 再現手順

接続先はdiscoverで選択し、`$studyUrl` に設定します。リポジトリルートから実行し、diffの対象を確認してからapplyします。既存のstateを保持し、テストは他のユーザーが操作していないときに明示的に実行します。

```powershell
resoloop diff examples/shared-button.json --state .resoloop/state/shared-button.json --brief --url $studyUrl --json
resoloop apply examples/shared-button.json --state .resoloop/state/shared-button.json --brief --url $studyUrl --json
resoloop test examples/shared-button.json --state .resoloop/state/shared-button.json --probe --yes --brief --url $studyUrl --json
```

公開の参考資料：[ButtonToggle](https://wiki.resonite.com/Component%3AButtonToggle)、[ButtonAudioClipPlayer](https://wiki.resonite.com/Component%3AButtonAudioClipPlayer)。実際に設定する型・フィールド・リスト要素は、実機Reflectionの結果を優先しました。
