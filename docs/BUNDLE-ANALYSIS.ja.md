[English](BUNDLE-ANALYSIS.md)｜[日本語](BUNDLE-ANALYSIS.ja.md)

# bundle のオフライン解析と依存先の取得

インポートした観測結果を使うと、Resonite から何度も読み取らずに移植の調査ができます。`bundle` コマンドは、インポートしたディレクトリまたはその `manifest.json` を受け付けます。元のスナップショットと、インデックスに含まれるすべてのパーツを検証します。スキーマ 1/2 の単一スナップショットと、スキーマ 3 の分割バンドルに対応しています。要求された編集やチェックポイントのベースラインを、観測結果に重ね合わせることはありません。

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

これらのコマンドは Resonite クライアントを作成せず、接続も行いません。過去の観測結果を読み取るのに、起動中のワールドや一致する現在のセッション、ディスカバリーは必要ありません。`--name` は Slot 名で、`--type` は Component の型名の部分文字列で絞り込みます。`--text` は、member 名・キーそのままの文字列と観測された値を、大文字と小文字を区別せずに検索します。テキスト検索の一致結果では member のパスと値を返し、動的変数の紐付けを暗黙に推測することはありません。`--under` は、tree/find/extract の範囲を、所有対象の Slot キーと完全一致するものに限定します。名前を並べたパスはあくまで説明用であり、一意な指定には使えません。重複する名前や、文字としてスラッシュを含む名前も、キーによって区別されます。

`inspect` はエンティティのヘッダーに続けて、個々のトップレベル member と、取得済みの型のケイパビリティを出力します。`--member` は、トップレベルの名前をそのままの文字列で 1 つ指定します。`--member-path` はインポートした参照と同じ構造の member/index/key ステップを受け付けるため、大きなリストの一部だけを読み取れます。false・0・明示的な null の値は射影後も保持され、エンティティの状態が不明な場合は null になります。`enabled` member および Slot のローカルな `isActive` も保持されます。これらは観測されたローカルな値であり、推測された実効的な表示状態や、現在の実行時状態ではありません。

`refs` は、Slot の member の参照先や入れ子の member パスも含め、構造上の参照を双方向にたどります。被参照（入力方向）の照会では、取得済みのどの member が特定の値を参照しているかが分かります。循環参照は 1 回だけたどります。深さは参照をたどった回数で数えます。解析には Slot の `Parent` 参照も含まれるため、参照数はインポートレポートに記載される Component のみの件数より多くなります。これは ProtoFlux の解釈ではなく、実行時に動作することの証明でもありません。不明な参照先、識別子のみの外部レコード、明示的な null 参照は、それぞれ別のステータスで示されます。

すべてのエンティティ・member・エッジは、ソースファイル、JSON Pointer、スナップショットの SHA-256、観測時刻、由来（`snapshot` または `dependency`）を持ちます。検索結果は解釈するための証拠であり、実行すべき指示ではありません。ポインターでは JSON Pointer のエスケープを使い、member 名をそのままの文字列で保持します。利用できない型についても Component のケイパビリティは保持されます。Reflection が欠けていても、観測されたインスタンスが破棄されることはありません。

`tree`・`find`・`inspect`・`refs` は `--offset 0 --limit 50 --max-bytes 65536` を使います。`nextOffset` がなくなるまでたどってください。結果には総行数、省略された行数、上限に達した理由が含まれます。バイト数の上限はシリアライズされた項目の JSON のみを計測対象とし、小さな出力の外枠は含みません。1 行だけで上限を超える場合は、値を暗黙に切り詰めず `BUNDLE_ROW_TOO_LARGE` で失敗します。member やパスで絞り込むか、上限を明示的に引き上げてください。上限は、照会の 1 ページあたり最大 2,000 行、16 MiB です。現在のローダーはバンドル全体を検証して読み込みます。ページ分割で抑えられるのは出力であり、読み込み時のメモリ使用量ではありません。ページをまたいで照会する間は、スナップショットと選択したサイドカーを変更しないでください。

## 外部の観測結果を集める

```powershell
resoloop discover --json
# Import afresh after a world restart. Use the newly observed session/URL.
resoloop import Root/WorldRoot --output content/worldroot --split-slots 256 --url ws://localhost:PORT --command-timeout 600 --json
resoloop bundle collect-dependencies content/worldroot --depth 3 --max-objects 2000 --max-bytes 16777216 --seconds 120 --url ws://localhost:PORT --command-timeout 300 --json
resoloop bundle summary content/worldroot --json
```

接続を行うのは `collect-dependencies` だけです。元のワールドがアナウンスしていたセッションが必要であり、依存先の ID を読み取る前に、インポートしたルートを検証します。セッションが変わっていた場合、取得結果の公開を拒否します。探索では、公開されている Component の member、Slot の属性、未取得の Component 型定義を読み取ります。入れ子の参照はすべて対象となり、マテリアルやテクスチャの member 名を決め打ちした一覧に限定されません。循環参照や重複する参照先は、1 回の取得につき 1 回だけ取得します。Root は除外します。Slot の親・子孫・付与された Component は自動的にはたどりませんが、親以外の明示的な member 参照はたどれます。読み取れる Component/Slot が存在しない外部の member ID は、中身が不明（opaque）なまま扱い、ワールド全体から所有者を検索することはしません。

収集は読み取り専用です。create/update/remove/call/import-asset の各 API は使わず、編集の所有範囲も広げません。マニフェスト・スナップショット・ステートにも書き込みません。取得結果は別ファイル `dependencies.capture.json` に保存され、元のスナップショットのハッシュとワールドセッションに紐付けられます。オフライン照会では、このファイルが存在すると自動的に読み込みます。`--output NEW_FILE.json` を使うと別の取得結果を分けて保存でき、解析に使うファイルは `--dependencies FILE` で指定します。異なるスナップショットやセッションの取得結果を上書きしたり、マージしたりしてはなりません。収集を再実行するときは、新しい出力ファイル名が必要です。キャッシュされた観測結果が現在も有効であるとは見なさず、依存先を改めて観測します。

レコードでは `captured`・`opaque`・`read-error`・`excluded-root`・`depth-limit`・`time-limit`・`byte-limit` を区別します。オブジェクト数・深さ・バイト数・時間の上限と `stopReason` を保存します。オブジェクト数やバイト数の上限によって省略された参照先には、取得済みのレコードが存在しない場合があります。それでも、参照の検査や抜粋の `unresolved` 一覧には、その境界が表れます。参照先を読み取れなかったことは、対象が存在しないことの証明にはなりません。バイト数の上限は最終的な出力ファイルに適用されます。上限を超えた場合は、まず型定義を取り除き、次にペイロードを取り除いて省略したペイロードに印を付けます。それでも収まらない場合は、必要に応じてメタデータレコードを削減します。探索時間の上限には、最初と最後のセッション検証の時間は含まれません。`--command-timeout` はコマンド全体の上限です。処理がキャンセルされた場合やセッション検証に失敗した場合は、取得結果を公開しません。

元のスナップショットと、後から取得した依存先の観測結果は、それぞれ別々のタイムスタンプを持ちます。どちらもアトミックなスナップショット（一時点の状態を途中の変化なしにまとめて取得したもの）ではありません。収集の間にドライバーが値を変更することがあります。公開された取得結果は過去の証拠であり、アセットのバックアップでも、完全に移植可能であることの証明でもありません。アセットの URL フィールドは保存しますが、アセットのバイト列、ダウンロード、メッシュ変換、意味の解釈、プラットフォームアダプターは、この機能の対象外です。

## 範囲を限った解析用の抜粋を作る

```powershell
resoloop bundle extract content/worldroot --under s000123 --include-dependencies --depth 2 --max-objects 2000 --max-bytes 16777216 --output artifacts/gun-excerpt.json --json
```

抜粋には、選択したサブツリー、必要な祖先、およびオプション指定時には指定した深さまでの出力方向の参照による依存先が含まれます。親リンクをたどって、無関係なワールドの枝まで依存先探索が広がることはありません。参照されている Component の祖先は文脈として含まれますが、その祖先の他の子孫や Component は含まれません。公開されている member のデータと状態フラグはすべて保持されます。選択範囲の外を指す参照や、未収集または opaque な依存先を指す参照は、`unresolved` に一覧で示されます。深さの境界に達しても、依存先をすべて網羅したとは主張しません。オブジェクト数やバイト数の上限を超えた場合は、ファイルを作成する前に失敗します。出力は新規作成のみを行い、`kind: analysis-excerpt` と明示されます。apply 用のマニフェストではありません。ソースのポインターは元の観測結果を指しているため、元の観測結果も抜粋とあわせて残してください。

## 検証

オフラインテストでは、接続可能なエンドポイントがない状態で、単一・分割の読み込み、リテラル文字列・null・false・0、由来の記録、member の逆参照、ページ分割、循環する外部参照、所有範囲の分離、セッションの不一致、上限、タイムアウト、抜粋、CLI のルーティングを検証します。実機検証では、利用者が明示的に選択した WorldRoot を観測のみに使用します。元のスナップショットとステートは保持され、依存先の収集後も空の diff はゼロのままでなければなりません。

Release ビルドは警告・エラーなしで完了し、オフラインテスト 521 件がすべて通りました。このうち 13 件は新しいバンドル解析のテストケースです。プロジェクトの初期化と、同梱スキルの同期も成功しました。

2026-10-17 の実機検証の証拠: ディスカバリーにより、開き直した **曲射! Curving Bullets** のセッション（`ws://localhost:22625/`）が選択されました（セッションごとの値であり、再利用できる設定ではありません）。新たに行った分割インポートでは、4,532 個の Slot と 8,054 個の Component が保持されました。深さ 3 での依存先取得では、外部 Component/Slot のペイロード 167 個を保存し、Root を除外し、opaque な参照先を 1 つ保持しました。記録された取得リクエスト 179 件は、すべて読み取りでした。取得後の diff では、create・update・rename・delete がすべてゼロで、記録されたリクエスト 631 件はすべて読み取りでした。スナップショットのパーツはすべて元のハッシュと一致したままで、編集のベースラインも空のままでした。

接続できないエンドポイントを指定したオフライン検証では、`EnemySpacing` を検出し、保存されていた値 `0.5` を読み取り、入れ子になった member からの被参照をたどりました。銃のサブツリーの抜粋には、1,073 個のエンティティ、1,386 本の参照エッジ、2 本の未解決の境界参照が含まれました。1,386 個のソース JSON Pointer はすべて、保存されていた正しい参照 member に解決できました。証拠ファイルはローカルの Git 無視対象の成果物です: `artifacts/bundle-live-20261017/`、`artifacts/bundle-live-diff.json`、`artifacts/bundle-verification.json`。配布用パッケージには同梱されません。

2 つ目のワールド **Sticker Studio** は、2026-10-17 に利用者が選択した `ws://localhost:24079/` で検証しました。その `Root/WorldRoot` のインポートには 49.4 秒かかり、3,585 個の Slot、8,652 個の Component、兄弟間で名前が重複する 296 個のグループ、485 個の型が含まれていました。Reflection 定義が利用できない型はありませんでした。依存先の取得は 31.3 秒で完了し、817 個のペイロードに加えて、除外された Root 1 つと、入れ子の User member が参照する opaque な参照先 1 つを保持しました。収集の上限には達しませんでした。その後の diff は 20.0 秒で完了し、create・update・rename・delete はすべてゼロでした。記録されたリクエストはすべて読み取りで、元のバンドルファイル 20 個と空の編集ベースラインは変化しませんでした。

接続できないエンドポイントを指定したオフラインコマンドでは、Sticker の名前一致を 753 件検出し、保存されていたテクスチャの URL を確認し、そのテクスチャへの被参照を 6 本見つけました。Visual のサブツリーだけで 848 個の Slot と 2,488 個の Component があり、依存先を含めなくても抜粋の既定のオブジェクト数上限 2,000 を超えます。参照の深さを減らしても、選択したサブツリー自体は小さくなりません。`--max-objects` を 5,000 に引き上げると、深さ 3 で抜粋できました。エンティティは 4,043 個で、そのうち 706 個は依存先の観測結果です。参照エッジは 3,845 本で、そのソースポインターはすべて検証できました。抜粋に含まれる未解決のエッジ 25 本は、いずれも除外された Root または opaque な参照先を明示的に指しています。本体コードの変更は必要ありませんでした。ローカルの証拠は `artifacts/world24079-import-20261017/` と `artifacts/world24079-verification.json` に保存してあります。どちらも、実機のアトミックなスナップショットであるとは主張していません。
