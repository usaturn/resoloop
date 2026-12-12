[English](BUNDLE-ANALYSIS.md)｜[日本語](BUNDLE-ANALYSIS.ja.md)

# bundle のオフライン解析と依存先の取得

import した観測結果を使うと、Resonite を何度も読みに行かずに移植の調査ができます。`bundle` コマンドは import したディレクトリか、その `manifest.json` を受け付けます。元のスナップショットと、索引に載っているすべてのパーツを照合します。schema 1/2 の単一スナップショットと、schema 3 の分割 bundle に対応しています。依頼された編集や checkpoint のベースラインを観測結果に重ねることはしません。

## オフラインの照会

```powershell
resoloop bundle summary content/worldroot --json
resoloop bundle tree content/worldroot --depth 3 --limit 50 --json
resoloop bundle find content/worldroot --type MeshRenderer --json
resoloop bundle find content/worldroot --text EnemySpacing --json
resoloop bundle find content/worldroot --name Gun --json
# Replace these example keys with exact keys returned by find/tree.
resoloop bundle inspect content/worldroot --key c000123 --member Enabled --json
resoloop bundle refs content/worldroot --key c000123 --direction both --depth 2 --json
resoloop bundle refs content/worldroot --key c000123 --member-path '[{"member":"Values"},{"index":0}]' --direction in --json
```

これらのコマンドは Resonite のクライアントを作らず、接続もしません。過去の観測結果を読むのに、起動中のワールド、一致する現在のセッション、discovery は必要ありません。`--name` は Slot 名で、`--type` は Component の型名の部分文字列で絞り込みます。`--text` は member の名前・キーと観測した値を、大文字と小文字を区別せずに文字どおり検索します。テキストの一致は member のパスと値を返し、動的変数の紐付けを黙って推測することはしません。`--under` は tree/find/extract の範囲を、所有する Slot のキーに完全一致するものに限ります。名前を並べたパスは説明のためのもので、一意な指定には使えません。重複した名前や、文字としてのスラッシュを含む名前も、キーで区別されます。

`inspect` は entity のヘッダーに続けて、トップレベルの member を 1 つずつと、取得した型の capability を出力します。`--member` はトップレベルの名前を文字どおり 1 つ選びます。`--member-path` は import した参照と同じ構造の member/index/key のステップを受け付けるので、大きなリストの一部だけを読めます。false・0・明示的な null の値は射影の後も残り、entity の状態が不明な場合は null になります。`enabled` member は残り、Slot のローカルな `isActive` も残ります。これらは観測したローカルの値であり、推測した実際の表示状態や、現在の実行時の状態ではありません。

`refs` は構造上の参照をどちらの向きにもたどります。Slot の member の参照先や、入れ子の member パスも含みます。入ってくる向きの照会では、取得したどの member が特定の値を参照しているかが分かります。循環は 1 回だけたどります。深さは参照をたどった回数で数えます。解析には Slot の `Parent` の参照も含むので、参照の数は import の報告にある Component だけの数より多くなります。これは ProtoFlux の解釈ではなく、実行時に実行されることの証明でもありません。不明な参照先、識別子だけの外部の記録、明示的な null の参照は、それぞれ別の状態で示します。

すべての entity・member・edge は、ソースファイル、JSON Pointer、スナップショットの SHA-256、観測時刻、由来（`snapshot` か `dependency`）を持ちます。検索結果は解釈すべき証拠であり、実行すべき指示ではありません。Pointer は JSON Pointer のエスケープを使って member 名を文字どおり残します。使えない型でも Component の capability は残します。Reflection が無くても、観測したインスタンスを捨てることはありません。

`tree`・`find`・`inspect`・`refs` は `--offset 0 --limit 50 --max-bytes 65536` を使います。`nextOffset` が無くなるまでたどってください。結果には全体の行数、省いた行数、上限に達した理由が入ります。バイト数の上限は、項目をシリアライズした JSON を数え、小さな出力の外枠は含めません。1 行だけで上限を超える場合は、値を黙って切り詰めずに `BUNDLE_ROW_TOO_LARGE` で失敗します。member やパスで絞り込むか、上限を明示的に引き上げてください。上限は、照会の 1 ページにつき最大 2,000 行、16 MiB です。今の loader は bundle 全体を検証して読み込みます。ページ分けで抑えられるのは出力であり、読み込みのメモリではありません。ページの間でスナップショットと選んだ sidecar を変えないでください。

## 外部の観測結果を集める

```powershell
resoloop discover --json
# Import afresh after a world restart. Use the newly observed session/URL.
resoloop import Root/WorldRoot --output content/worldroot --split-slots 256 --url ws://localhost:PORT --command-timeout 600 --json
resoloop bundle collect-dependencies content/worldroot --depth 3 --max-objects 2000 --max-bytes 16777216 --seconds 120 --url ws://localhost:PORT --command-timeout 300 --json
resoloop bundle summary content/worldroot --json
```

接続するのは `collect-dependencies` だけです。元のワールドがアナウンスしていたセッションが必要で、依存先の ID を読む前に、import したルートを照合します。セッションが変わっていれば、取得結果の公開を拒否します。たどる対象は、公開されている Component の member、Slot の属性、まだ取得していない Component の型定義です。入れ子の参照はすべて対象になり、マテリアルやテクスチャの member 名を決め打ちした一覧には限りません。循環や重複した参照先は、1 回の取得につき 1 回だけ取得します。Root は除外します。Slot の親・子孫・付いている Component は自動ではたどりません。親以外の member の参照を明示的にたどることはできます。読める Component/Slot が無い外部の member ID は、中身の分からない（opaque）ままにし、ワールド全体から所有者を探すことはしません。

収集は読み取りだけです。create/update/remove/call/import-asset の API は使わず、編集の所有範囲も広げず、manifest・スナップショット・state にも書き込みません。別のファイル `dependencies.capture.json` に保存し、元のスナップショットのハッシュとワールドのセッションに結び付けます。オフラインの照会は、このファイルがあれば自動で読み込みます。`--output NEW_FILE.json` を使うと別の取得結果を残せます。解析に使うものは `--dependencies FILE` で選びます。別のスナップショットやセッションの取得結果を上書きしたり、混ぜたりしないでください。収集をやり直すときは、新しい出力ファイル名が必要です。キャッシュした観測結果が今も正しいとは見なさず、依存先を観測し直します。

記録は `captured`・`opaque`・`read-error`・`excluded-root`・`depth-limit`・`time-limit`・`byte-limit` を区別します。オブジェクト数・深さ・バイト数・時間の上限と `stopReason` を保存します。オブジェクト数やバイト数の上限で省いた参照先には、取得した記録が無いことがあります。それでも参照の inspect や抜粋の `unresolved` の一覧には、その境界が表れます。参照先を読めなかったことは、それが存在しないことの証明ではありません。バイト数の上限は最終的なファイルに適用します。超えた場合は、まず型定義を、次に payload を取り除いて、省いた payload に印を付けます。それでも必要ならメタデータの記録を減らします。たどる時間の上限には、最初と最後のセッションの照合は含みません。`--command-timeout` はコマンド全体の上限です。取り消した場合やセッションの照合に失敗した場合は、取得結果を公開しません。

元のスナップショットと、後で取得した依存先の観測結果は、別々の時刻を持ちます。どちらもアトミックなスナップショット（一時点の状態を途中の変化なしにまとめて取ったもの）ではありません。収集の間に driver が値を変えることがあります。公開した取得結果は過去の証拠であり、アセットのバックアップでも、移植に必要なものがすべてそろっている証明でもありません。アセットの URL のフィールドは保存しますが、アセットのバイト列、ダウンロード、メッシュの変換、意味の解釈、プラットフォームのアダプターはこの機能の範囲外です。

## 範囲を限った解析用の抜粋を作る

```powershell
resoloop bundle extract content/worldroot --under s000123 --include-dependencies --depth 2 --max-objects 2000 --max-bytes 16777216 --output artifacts/gun-excerpt.json --json
```

抜粋には、選んだサブツリー、必要な祖先、指定した場合は指定した深さまでの出ていく向きの参照の依存先が入ります。親へのリンクをたどって、無関係なワールドの枝の依存先に入ることはありません。参照されている Component の祖先は文脈として入りますが、その祖先のほかの子孫や Component は入りません。公開されている member のデータと状態のフラグはすべて残します。選んだ範囲の外へ出る参照や、収集していない・opaque な依存先を指す参照は、`unresolved` に一覧で示します。深さの境界に達しても、依存先をすべて閉じたとは主張しません。オブジェクト数やバイト数の上限を超えると、ファイルを作る前に失敗します。出力は新規作成だけを行い、`kind: analysis-excerpt` と明示します。apply の manifest ではありません。ソースの Pointer は元の観測結果を指すので、元の観測結果も抜粋と一緒に残してください。

## 検証

オフラインのテストでは、単一・分割の読み込み、文字どおりの文字列・null・false・0、由来の記録、member の逆参照、ページ分け、循環する外部の参照、所有範囲の分離、セッションの不一致、上限、タイムアウト、抜粋、CLI の振り分けを、接続できる endpoint が無い状態で確かめます。実機の検証では、利用者が明示的に選んだ WorldRoot を観測にだけ使います。元のスナップショットと state は保たれ、依存先を収集した後も空の diff はゼロのままでなければなりません。

Release ビルドは警告・エラーなしで完了し、オフラインのテスト 521 件がすべて通りました。このうち 13 件は新しい bundle 解析のケースです。プロジェクトの初期化と、同梱スキルの同期も通りました。

2026-10-17 の実機の証拠: discovery は開き直した **曲射! Curving Bullets** のセッションを `ws://localhost:22625/` で選びました（セッションごとの値で、使い回せる設定ではありません）。新たに行った分割 import では、4,532 個の Slot と 8,054 個の Component が残りました。深さ 3 の依存先の取得では、外部の Component/Slot の payload を 167 個保存し、Root を除外し、opaque な参照先を 1 つ残しました。記録した取得のリクエスト 179 件は、すべて読み取りでした。取得後の diff では、create・update・rename・delete はゼロで、記録したリクエスト 631 件は読み取りでした。スナップショットのパーツはすべて元のハッシュと一致したままで、編集のベースラインも空のままでした。

接続できない endpoint を指定したオフラインの検証では、`EnemySpacing` を見つけ、保存した値 `0.5` を読み、入ってくる向きの入れ子の member の参照をたどりました。銃のサブツリーの抜粋には、1,073 個の entity、1,386 本の参照の edge、未解決の境界の参照 2 本が入りました。ソースの JSON Pointer 1,386 個はすべて、保存した正しい参照の member に解決できました。証拠のファイルはローカルにあり、Git で無視する成果物です: `artifacts/bundle-live-20261017/`、`artifacts/bundle-live-diff.json`、`artifacts/bundle-verification.json`。配布用のパッケージには同梱しません。

2 つ目のワールド **Sticker Studio** は、2026-10-17 に利用者が選んだ `ws://localhost:24079/` で検証しました。その `Root/WorldRoot` の import には 49.4 秒かかり、3,585 個の Slot、8,652 個の Component、兄弟で名前が重複するグループ 296 個、型 485 個が入りました。Reflection の定義が使えない型はありませんでした。依存先の取得は 31.3 秒で完了し、payload 817 個に加えて、除外した Root 1 つと、入れ子の User の member が参照する opaque な参照先 1 つを残しました。収集の上限には達しませんでした。その後の diff は 20.0 秒で完了し、create・update・rename・delete はゼロでした。記録したリクエストはすべて読み取りで、元の bundle のファイル 20 個と空の編集のベースラインは変わりませんでした。

接続できない endpoint を指定したオフラインのコマンドでは、Sticker の名前の一致を 753 件見つけ、保存したテクスチャの URL を inspect し、そのテクスチャへの入ってくる向きの参照を 6 本見つけました。Visual のサブツリーだけで 848 個の Slot と 2,488 個の Component があり、依存先を含めなくても、抜粋の既定のオブジェクト数の上限 2,000 を超えます。参照の深さを減らしても、選んだサブツリーは小さくなりません。`--max-objects` を 5,000 に上げると、深さ 3 で抜粋できました。entity は 4,043 個で、そのうち 706 個は依存先の観測結果です。参照の edge は 3,845 本で、そのソースの Pointer はすべて確かめられました。抜粋の未解決の edge 25 本は、明示的に、除外した Root か opaque な参照先を指しています。本体のコードの変更は必要ありませんでした。ローカルの証拠は `artifacts/world24079-import-20261017/` と `artifacts/world24079-verification.json` に残してあります。どちらも、実機のアトミックなスナップショットだとは主張していません。
