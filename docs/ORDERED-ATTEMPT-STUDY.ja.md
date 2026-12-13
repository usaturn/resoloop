[English](ORDERED-ATTEMPT-STUDY.md)｜[日本語](ORDERED-ATTEMPT-STUDY.ja.md)

# 順序が必要な試行カウンター

2026年10月3日。5候補の最後となる、用途上Sequenceを使う理由がある対照例です。`Root/ResoLoop_Example_OrderedAttempt`の位置`[12, 1.5, 2]`に配置しました。共有慣性マーカーの隣で比較できます。

## 仕様

モードを選び、TRYを押して条件付きWriteを試します。その同期処理が戻った後、成否によらず試行回数を1増やし、今回の結果を表示します。

| モード | 書き込み | 試行回数 | 結果表示 |
| --- | --- | --- | --- |
| SKIP | 条件が偽のため実行しない | +1 | SKIPPED |
| SUCCESS | ValueIncrementで共有値を+1 | +1 | WRITTEN |
| FAIL | Variable未接続のWriteを実行し、実際にOnFailを発火させる | +1 | WRITE FAILED |

RESET COUNTSは共有値と試行回数を0に、結果をREADYに戻します。モードは維持し、リセット操作自体は試行回数に含めません。初期モードはSUCCESSです。

誰でも操作でき、ButtonEventsは押した人のコンテキストで動きます。モード・値・回数・結果は同期フィールドです。今回の結果の中間値だけをLocal<string>に置きます。非同期処理、Update、LocalUpdateは使いません。

回数と値は保存して残す累計のため、ワールド起動時にはリセットしません。初期値はinitialFieldsに置き、再度applyしても実行中の値を消しません。時刻原点に依存する遅延ドアとは、初期化の目的が異なります。

1回の同期実行に対して記録を1回行う例であり、複数端末からの同時押下を厳密に合算する分散カウンターではありません。競合する読み取り・加算・書き込みについて、ホストでの裁定は行っていません。逐次のボタン操作で制御フローを評価します。

## ComponentとFluxの分担

モード選択には既存のchoiceレシピ、選択色にはBooleanValueDriverと単一宛先のValueCopy、数値表示にはValueTextFormatDriverを使います。関連する値と表示ドライバーはlogic Slotの4 Componentにまとめました。選択状態は選択欄のSlotに配置し、同型Componentの識別も明確にしました。

ButtonValueSet/Shift/ActionTriggerなどの候補を調査しましたが、条件分岐、Writeの成功・失敗、それらに依存しない共通の記録処理を読む目的にはFluxのほうが直接的です。Componentだけの連鎖には置き換えませんでした。

宣言は25 Slot・65 Componentです。ValueIncrementへの変更でFluxは46から42ノードになり、生成補助構造を含む実機モジュールは47 Slot・78 Componentです。UIの前後素材、各コントロール、表示のレイアウトは、それぞれ別のSlotに分ける意味があります。これらの構成量は性能測定ではありません。

## Sequenceを残す理由

```text
_run = impulse {
    _attempt;
    _record;
};
```

この2つのまとまった処理の間だけにSequenceを使います。`_attempt`はSKIP・OnWritten・OnFailの各経路でLocalの結果を決めます。同期処理のため、Sequenceの次の出力が呼ばれる時点で結果が確定しています。`_record`はその結果を読み取るため、順序が必要です。

```text
_record = impulse {
    bind _counted = ValueIncrement<FrooxEngine.ProtoFlux.FrooxEngineContext,int>(Variable=Attempts).OnWritten;
    Summary <- _result;
};
```

記録処理の内部では、回数のValueIncrementが成功してから結果を保存します。リセット処理の内部もOnWrittenでつないでいます。回数の更新自体が失敗した場合まで必ず記録できるという意味ではなく、失敗時は後続の処理が止まります。巻き戻しはしません。

成功するWriteのOnWrittenだけに`_record`をつなぐと、SKIPとFAILを数えなくなり、別の仕様になります。すべての分岐の末尾に共通の記録処理をつなぐ実装も可能ですが、ここでは「試す」「必ず記録する」の2つの役割をSequenceでまとめました。Sequenceが唯一の解法だという主張ではありません。

これは同期処理に限定した例です。非同期処理の完了待ちをSequenceで代用しないでください。[Flux-SDKの制御フロー](https://flux-sdk.samsmucny.com/ProtoGraph/Impulse-Control-Flow.html)を参照してください。

## 検証と残る評価

Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0 / Flux-SDK 1.9.0でReflection、check、build、deployを実施しました。

- 実機グラフはSequenceが1個、Callsが2本です。最初が条件分岐、次が回数のValueIncrementです。記録とリセットの内部はOnWrittenで接続されており、更新ノードは0です。
- ValueIncrementへの変更後も同じ6ケースが成功しました。float版とint版の2ノードについて、それぞれのVariableとOnWritten/OnFailの接続を確認しました。配置済みパネルの設定と累計値は保持され、ユーザーが移動したモジュールSlotの位置も再配置後に復元されました。
- 専用のResoLoop_Test_OrderedAttempt_* Slotで、本番ソースの処理本体をそのまま使い、ボタンの入口だけをホスト限定のOnStartに置き換えて6ケースを検証しました。成功→スキップ→失敗→成功→失敗の後、回数5・値2になりました。リセット後は回数0・値0・READYです。全ケースが成功しました。
- 書き込み先が未接続で失敗した場合でも値は変わらず、OnFailの結果が記録されました。Sequenceの後半が先に実行されると今回のLocalの結果を記録できないため、結果表示も検証しました。
- ソースハッシュが同じ場合、deploy-manifestは再配置を省略します。テストではケース名のコメントを変え、各ケースでOnStartが新規インスタンス上で実行されるようにしました。
- 前面の文字、選択色、数値表示、背面カバーを実機撮影で確認しました。試験・撮影用Slotは名前と親を確認したうえで削除済みです。宣言の差分は0、警告は0です。

2026年10月3日、ユーザーはこの作例を「これは問題ない」と評価しました。改善候補として、+1は加算結果をWriteするよりもValueIncrementを使えるとの指摘を受けました。成功経路の共有値と記録経路の試行回数をValueIncrementに変更しました。意図的な失敗を起こす未接続Writeは対照例として残しています。複数人での同時操作や保存・再読み込みなど、個別の実施条件が明示されていない項目まで確認済みとは扱いません。

最初の実装はSUCCESS・READY・回数0・値0で配置しました。更新時には操作設定と累計値を保持します。評価時はRESET COUNTSの後、SUCCESS→TRY、SKIP→TRY、FAIL→TRYの順に操作すると、回数3・値1・WRITE FAILEDになることを確認できます。

## SDK上の注意

ValueIncrementもVariableのコンテキストに合わせる必要があります。今回のmutable入力には`ValueIncrement<FrooxEngine.ProtoFlux.FrooxEngineContext,float>`および同様のint版を使い、OnWritten/OnFail/Variableを実機Reflectionで確認しました。通常のLocal/Storeに使うExecutionContext版とは区別してください。

`ValueWrite<float>(Variable=Target, ...)`はコンパイルできましたが、mutable入力のValueSourceが要求されるExecutionContextのIVariableに適合せず、実機への参照接続で失敗しました。`switch (Target <- Target + 1.0)`と書くことでSDKがFrooxEngineContext版のWriteを選択し、配置と動作確認に成功しました。意図的な未接続Writeだけは`ValueWrite<float>`を使います。失敗した配置の内容を確認してから、同じ管理対象モジュールを再配置しました。

## 再現と検証記録

```powershell
resoloop diff examples/ordered-attempt.json --state .resoloop/state/ordered-attempt.json --brief --url $studyUrl --json
resoloop apply examples/ordered-attempt.json --state .resoloop/state/ordered-attempt.json --brief --url $studyUrl --json
resoloop flux validate-manifest examples/flux/ordered-attempt.flux.json --json
resoloop flux deploy-manifest examples/flux/ordered-attempt.flux.json --url $studyUrl --json
./examples/verify-ordered-attempt.ps1 -Url $studyUrl -Probe -Report artifacts/ordered-attempt-study/new-verification.json
```

検証は独立したコピーを使い、配置済みパネルの状態を変更しません。保存先には新しいレポート名を選んでください。Git管理外の検証記録は`artifacts/ordered-attempt-study/verification-03.json`、`structure.json`、`deploy-02.json`、`convergence-02.json`、`front.jpg`、`rear.jpg`です。

ValueIncrement版の検証記録は同じディレクトリの`increment-verification.json`、`increment-structure.json`、`increment-deploy.json`、`before-increment-values.json`、`after-increment-values.json`です。元の展開済みグラフは`before-increment.json`に記録しました。

ソースは[OrderedAttempt.pg](../examples/flux/OrderedAttempt.pg)、[周辺宣言](../examples/ordered-attempt.json)、[Fluxマニフェスト](../examples/flux/ordered-attempt.flux.json)、[検証スクリプト](../examples/verify-ordered-attempt.ps1)です。
