[English](DISCOVERY.md)｜[日本語](DISCOVERY.ja.md)

# ResoniteLinkセッション探索

preview.13からNuGet配布版でも利用できます。公式の`YellowDogMan.ResoniteLink` 0.13.1に含まれる`LinkSessionListener`をアダプター内で使用し、UnitySDKと同じセッション通知を受信します。依存バージョンの更新やポートの総当たりは不要です。

```powershell
resoloop discover --json
resoloop status --url auto --json
resoloop status --url auto --session 'orange World' --json
resoloop status --url auto --session 'S-...' --discovery-seconds 20 --json
```

`discover`はUDP 12512を既定で12秒間待ち受け、`durationSeconds`、`count`、`sessions`を返します。各候補は`sessionId`、`sessionName`、`url`、`lastSeenUtc`を持ちます。待機時間は`--discovery-seconds`で1～60秒を指定できます。公式の通知間隔は10秒のため、待機時間が短く0件になっても起動していないとは限りません。待機時間の終了時点で存在する候補を返し、最初の通知だけで接続先を決めません。閉鎖通知、更新、期限切れの処理は公式リスナーに従い、アダプターでも不正なポートと古い通知を除外します。

`--url auto`は既存のWebSocket接続を使うコマンド（status、doctor、inspect、apply、live capture、Flux deployなど）で共通に使えます。探索結果から接続先を一意に選択してから接続し、以後そのURLを使用します。`--session`は`--url auto`と組み合わせて使い、IDまたは名前と大文字・小文字を区別した完全一致で照合します。同名の候補が複数ある場合はIDで選びます。探索だけでは接続の可否やワールドの内容を検証しないため、実際の接続確認と対象の確認は引き続き必要です。

環境変数`RESONITE_LINK_URL=auto`または設定の`"resoniteLinkUrl": "auto"`でも有効にできます。既存のCLI > 環境変数 > プロジェクト > ユーザーの優先順位を保ち、通常のURL指定が失敗しても別のセッションへ切り替えません。探索結果は自動的に設定へ保存されません。URLが未設定の場合は、エラーの案内から探索を選べます。

同梱スキルを使うAIは、有効な接続先が未設定の場合、ユーザーにポートを尋ねる前に自分で`discover`を実行します。候補が1件なら追加の確認なしで接続します。複数ある場合はユーザーがすでに選んだセッションを優先し、未選択なら名前とURLを示して選んでもらいます。0件なら待機時間20秒で1回再試行し、それでも見つからなければResoniteLinkの有効化かURLの提供を依頼します。選択したURLは後続のコマンドへ明示的に渡し、毎回の再探索や接続先の切り替わりを防ぎます。これはAIの作業手順であり、URL未指定のCLI自体が自動接続するように仕様を変更するものではありません。

| 状態 | 結果 |
| --- | --- |
| `discover`が0件 | 成功、空の一覧。待機時間やResoniteLinkの有効化を確認してください |
| autoで0件／指定と一致しない | `RESONITE_DISCOVERY_NOT_FOUND` |
| autoで複数一致 | `RESONITE_DISCOVERY_AMBIGUOUS`、候補一覧付き |
| UDPを待ち受けできない | `RESONITE_DISCOVERY_UNAVAILABLE` |
| 通常URLと`--session`を併用 | `DISCOVERY_SELECTOR_REQUIRES_AUTO` |
| Ctrl+C／コマンドの実行期限切れ | リスナーを破棄し、既存の`CANCELLED`／`COMMAND_TIMEOUT`を返します |

このPCのLANアドレスから届いた通知でも、接続URLは`localhost`にします。実機ではLANアドレスへのWebSocket接続がHTTP 400になり、UnitySDKと同じくlocalhostを指定することで接続できました。別のPCからの通知は、送信元アドレスと通知内の`linkPort`を組み合わせます（UDPの送信元ポートは流用しません）。LAN越しの利用には通知の到達と接続の許可が必要で、リモート接続の実機検証は未実施です。

探索で得られる`sessionId`は、通知に含まれるワールドセッションIDです。`status`の`connectionId`はWebSocket接続ごとの診断情報です。ワールドを再読み込みしたら再探索し、以前のSlotやComponentの生のIDを手動で流用しないでください。

生成コンテンツのapplyでは、接続先URLに一意に対応するワールドセッションIDを取得できた場合、チェックポイントの`worldSessionId`に保存します。前回と現在の両方のIDが一致すれば、CLIを起動し直しても、現在のSlotやComponentに対して保存済みのIDを照合します。旧チェックポイントでIDが欠落している場合、UDPを利用できない場合、または接続先に対応する通知が一意に見つからない場合は、保存済みのパスや管理Componentの構成を使って照合します。[宣言適用とチェックポイント](DECLARATIVE.ja.md)を参照してください。

実装根拠:

- [公式LinkSessionListener（0.13.1の固定コミット）](https://github.com/Yellow-Dog-Man/ResoniteLink/blob/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/LinkSessionListener.cs)
- [公式通知モデル](https://github.com/Yellow-Dog-Man/ResoniteLink/blob/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/Models/ResoniteLinkSession.cs)
- ユーザー指定のUnitySDK `Assets/ResoniteSDK/Editor/Managers/ResoniteLinkWindow.cs`のAutoDiscoveryとConnectPressed。参照のみで、SDKは変更していません。

実機を使う回帰テストは、`RESOLOOP_RUN_INTEGRATION=1` を明示的に指定したときだけ実行されます。複数セッションがある場合は`RESOLOOP_DISCOVERY_SESSION`でIDまたは名前を明示して`SessionDiscoveryIntegrationTests`を実行します。通知の受信とセッション情報の取得だけを行い、ワールドは変更しません。

2026-09-19の実機確認: Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0の「orange World」を発見し、手動でのポート指定なしで`ws://localhost:64696/`への接続に成功しました。コマンドの実行期限切れにより探索が中断された後も、新しい探索と接続に成功しました。
