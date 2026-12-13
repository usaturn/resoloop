[English](PLUGINS.md)｜[日本語](PLUGINS.ja.md)

# ResoLoop のプラグイン

プラグインは、1つの ResoLoop プロジェクトにコマンド、スキル、UIX レシピ、必要な外部ツールの有無や動作を確認する機能を追加するパッケージです。このガイドは、プラグインを導入する人（[利用者向け](#利用者向け)）と作成する人（[作者向け](#作者向け)）に向けて書かれています。現在のコードの動作を説明したものであり、今後の予定は含みません。

## 概要

プラグインは次の4つの機能のうち、任意の組み合わせを提供できます。どれも必須ではなく、マニフェストだけのパッケージも有効です。

| 機能 | できること | マニフェストのフィールド |
| --- | --- | --- |
| 外部コマンド | `resoloop [--project DIR] COMMAND [ARGUMENTS...]` で、プラグインが宣言したプログラムを実行します。`COMMAND` より後ろはすべて、そのプログラムへそのまま渡されます。 | `commands` |
| スキルの配布 | `resoloop init` と `resoloop skills sync` が、プラグインのスキルディレクトリを `<project>/.agents/skills/<skill>/` へコピーします。 | `skills` |
| UIX レシピ | `resoloop uix recipe list`、`describe`、`export` と、宣言ファイルの `$recipe` キーが `<plugin-name>:<recipe-name>` を受け付けます。 | `recipes` |
| 外部ツールの確認 | `resoloop doctor` が、プラグインに必要な外部ツールが `PATH` にあるか、バージョンを確認するコマンドが動作するかを調べ、`plugin:<plugin-name>:<tool-name>` として報告します。 | `tools` |

最初に知っておくべき点は次のとおりです。

- **使っている ResoLoop がプラグインに対応しているかを確認してください。** NuGet で公開されている ResoLoop 0.2.0 にはプラグイン機能がありません。ソースからビルドしたプラグイン対応版でも、`resoloop version` は `0.2.0` と表示されることがあります。両者を見分けるには `resoloop help` を使ってください。プラグイン対応ビルドでのみ、`plugin install` の行が表示されます。その行がない場合は、ソースからビルドしてください（`dotnet build ResoLoop.slnx`）。
- **プラグインは1つのプロジェクトに属します。** プロジェクトは `.resoloop.json` があるディレクトリです（`resoloop init` で作成されます）。プラグインは `<project>/.resoloop/plugins/<name>/` に導入され、グローバルには導入されません。
- **導入してもプラグインのコードは実行されません。** 導入ではファイルのコピー（または Git オブジェクトからの書き出し）、マニフェストの検証、SHA-256 ハッシュの記録だけを行います。導入後にプラグインのマニフェストが指定したプログラムを起動するのは、プラグインコマンドの実行と `resoloop doctor` の2つです。`doctor` はマニフェストで宣言されたツールを実行します（[doctor](#doctor) を参照）。どちらも、プラグインパッケージ内のコードを実行する可能性があります。
- **プラグインコマンドと `doctor` の外部ツールの確認は、利用者の権限で実行されます。** プラグインは署名されておらず、サンドボックス内でも動作しません。自分で作成したものではないプラグインを導入する前に、[安全と制限](#安全と制限)を読んでください。
- **プラグインコマンドは Linux と Windows でのみ動作します。** このガイドのコマンドと出力は Linux で実行したものです。規則や上限に関する記述はコードで確認し、可能なものは Linux で実際に実行して確かめています。Windows では実行していません。

4つの機能をすべて使う最小サンプルが [`examples/plugins/hello/`](../examples/plugins/hello/) にあります。次のクイックスタートで、この例を導入します。

## クイックスタート

> ソースからビルドした ResoLoop 0.2.0 で確認（Linux）。この注記と下のプレースホルダー規則は、クイックスタートだけでなく、このガイドのすべての出力例に適用されます。クイックスタートの出力は、記載した順にコマンドを実行して得たものです。環境によって変わる値は表のとおりに置き換えてあり、それ以外は編集していません。`…` だけの行は省略された行を表します。JSON 出力では、パスに含まれる非 ASCII 文字が `\uXXXX` 形式でエスケープされるため、`作業 ワールド` のようなパスは入力したとおりには表示されません。

| 表記 | 表すもの |
| --- | --- |
| `<project>` | ResoLoop プロジェクトの絶対パス（`$PROJECT`） |
| `<source>` | プラグインの導入元ディレクトリの絶対パス（`$SOURCE`） |
| `<source-url>` | プラグインの Git コピーの `file://` URL（パーセントエンコード済み） |
| `<sha>` | 完全な Git コミット SHA（16進数 40 文字） |
| `<sha256>` | SHA-256 ダイジェスト（16進数 64 文字） |
| `<uv-path>` | `PATH` で見つかった `uv` の絶対パス |
| `<uv-version-line>` | `uv --version` が出力する最初の行 |
| `<python-version>`、`<python-path>` | `uv` が選択した Python |
| `<host-argv>` | ResoLoop を起動する文字列の JSON 配列。ResoLoop の起動方法によって変わり、インストール済みのツールまたは apphost なら要素は1つ、`dotnet resoloop.dll` なら2つになります。 |

前提条件は次のとおりです。

- プラグインに対応した `resoloop` が `PATH` にあること。ソースをチェックアウトしてビルドする場合（`dotnet build ResoLoop.slnx`）は、`exec dotnet "<checkout>/src/RLoop.Cli/bin/Debug/net11.0/resoloop.dll" "$@"` と書いた `resoloop` という名前のラッパースクリプトを用意すれば十分です。
- `git` が `PATH` にあること。導入処理は常に `git` を使用し、ローカルディレクトリの分類にも使います。
- `uv` が `PATH` にあること。例のコマンドは `uv` 経由で動作します。`uv` は Python 3.10 以降を探し、見つからなければダウンロードすることがあります。
- `jq` は任意です。以下のコマンドでは、JSON 出力からフィールドを取り出すためだけに `jq` を使います。

コマンドではシェル変数を使用し、すべての参照箇所を引用符で囲んでいるため、空白や非 ASCII 文字を含むパスでも動作します。

**1. プロジェクトを作ります。** 既存のプロジェクトを使うか、新しく作ります。

```bash
PROJECT="$HOME/worlds/my world"
resoloop init "$PROJECT"
```

```output
initialized <project>
  created   .resoloop.json
  created   content/main.json
…
```

**2. 例を作業用ディレクトリへコピーします。** 例は ResoLoop リポジトリ内にあり、`plugin install` が受け付ける Git ディレクトリは作業ツリーのルートだけなので、このリポジトリのサブディレクトリは `PLUGIN_SOURCE_INVALID` で拒否されます。どの Git リポジトリにも属さず、プロジェクトとも重ならないディレクトリへコピーしてください。

```bash
RESOLOOP_REPO=/path/to/resoloop     # your checkout of the ResoLoop repository
SOURCE="$(mktemp -d)/hello"
cp -r "$RESOLOOP_REPO/examples/plugins/hello" "$SOURCE"
```

コピーを別の Git リポジトリ内に置く必要がある場合は、コピー先で `git init` を実行し、そのディレクトリ（コピー自身のルート）を渡してください。

**3. 導入します。**

```bash
resoloop plugin install "$SOURCE" --project "$PROJECT"
```

```output
installed hello 1.0.0
  <project>/.resoloop/plugins/hello
```

**4. 導入済みのプラグインの一覧を表示します。**

```bash
resoloop plugin list --project "$PROJECT"
```

```output
hello  1.0.0
```

**5. プラグインコマンドを実行します。** このコマンドは受け取った引数を1行に1つずつすべて出力し（空の引数は空行になります）、そのあとに `RESOLOOP_PLUGIN_*` 変数を出力します。

```bash
resoloop --project "$PROJECT" hello one "two words" "" -- --project=x "日本語 引数"
```

```output
one
two words

--
--project=x
日本語 引数
RESOLOOP_PLUGIN_NAME=hello
RESOLOOP_PLUGIN_COMMAND=hello
RESOLOOP_PLUGIN_ROOT=<project>/.resoloop/plugins/hello/package
RESOLOOP_PLUGIN_DATA=<project>/.resoloop/plugins/hello/data
RESOLOOP_PLUGIN_PROJECT_ROOT=<project>
RESOLOOP_PLUGIN_HOST_ARGV=<host-argv>
RESOLOOP_PLUGIN_HOST_VERSION=0.2.0
```

コマンド名より前に置けるのは `--project` だけです。上の例では、`--`、`--project=x`、空文字列がそのままプラグインへ渡されています。初回の実行では、`uv` が次のような進捗行も stderr に出力します。`uv` はほかの行を出力することもあります（たとえば `VIRTUAL_ENV` が設定されていると警告が出ますが、ResoLoop が `UV_PROJECT_ENVIRONMENT` を設定するため影響はありません）。上の出力は stdout の内容であり、変わりません。

```output
Using CPython <python-version> interpreter at: <python-path>
Creating virtual environment at: .resoloop/plugins/hello/data/.venv
```

**6. プラグインのスキルを配布します。** 初回の同期前は、プラグインのスキルファイルが `.agents/skills/` に存在しないため、`--check` が失敗します。

```bash
resoloop skills sync "$PROJECT" --check
```

```output
SKILL_SYNC_REQUIRED: Bundled skills or their lock need synchronization.
  next: Review the reported paths, then run resoloop skills sync --update.
```

このメッセージは同梱スキルについてのみ言及していますが、ここで同期が必要なのはプラグイン側のファイルです。`--json` を付けると、失敗した `--check` は **stderr** にエラーオブジェクトを出力し、stdout には何も出力しません。プラグインの結果は `error.context.report.plugins` に入ります（`2>&1 >/dev/null` は stderr をパイプへ送り、stdout を捨てます）。

```bash
resoloop skills sync "$PROJECT" --check --json 2>&1 >/dev/null | jq -c .error.context.report.plugins
```

```output
{"mode":"check","synchronized":false,"updated":[],"files":[{"plugin":"hello","skill":"hello-guide","path":".agents/skills/hello-guide/SKILL.md","status":"missing","packageHash":"<sha256>"}],"retained":[]}
```

`status` が `missing` になっており、プラグインのスキルファイルがまだ書き込まれていないことを示しています。では書き込みます。

```bash
resoloop skills sync "$PROJECT" --update
```

```output
skills update: synchronized=True
  current              .agents/skills/resonite-build/SKILL.md
…
```

テキスト出力に表示されるのは同梱スキルだけです。コマンドが成功した場合、プラグインの結果は JSON 出力の `plugins` キー（`data.plugins`）に入ります。上のように失敗した場合は、`error.context.report.plugins` に出力されます。

```bash
resoloop skills sync "$PROJECT" --check --json | jq -c .data.plugins
```

```output
{"mode":"check","synchronized":true,"updated":[],"files":[{"plugin":"hello","skill":"hello-guide","path":".agents/skills/hello-guide/SKILL.md","status":"current","packageHash":"<sha256>","installedHash":"<sha256>","recordedHash":"<sha256>","recordedPlugin":"hello"}],"retained":[]}
```

（ここで `jq` は1つのキーを取り出すためだけに使っています。）配布されたファイルは、パッケージ内のファイルとバイト単位で同一です。

```bash
cmp "$PROJECT/.agents/skills/hello-guide/SKILL.md" "$SOURCE/skills/hello-guide/SKILL.md" && echo identical
```

```output
identical
```

**7. プラグインの UIX レシピを確認します。** プラグインのレシピには `<plugin-name>:<recipe-name>` という名前が付きます。

```bash
resoloop uix recipe describe hello:hello-card --project "$PROJECT"
```

```output
{
  "name": "hello:hello-card",
  "prototype": "hello.card",
  "purpose": "A Slot with a RectTransform and a Text that says hello.",
  "parameters": {
    "key": "Unique stable key prefix (also the default Slot name)."
  },
  "ports": {},
  "requirements": []
}
```

**8. doctor を実行します。** doctor は本体の検査とあわせて、プラグインが宣言したツール（ここでは `uv`）を検査します。

```bash
resoloop doctor --project "$PROJECT"
```

```output
…
[pass] plugin:hello:uv: <uv-path> <uv-version-line>
…
```

本体の項目と最後の `ready` の行は環境によって変わります（ResoniteLink の URL が未設定だと `resonite-link-url` が失敗し、doctor は `not ready: resolve required checks above` と出力して終了します）。いずれの場合も終了コードは 0 です。`plugin:*` の項目は本体とは別に確認してください。詳しくは [doctor](#doctor) を参照してください。

**9. プラグインを削除します。** `plugin remove` は、プラグインの `data/` ディレクトリも削除するため、`--yes` が必要です。

```bash
resoloop plugin remove hello --project "$PROJECT"
```

```output
CONFIRMATION_REQUIRED: Removing a plugin requires explicit confirmation.
```

```bash
resoloop plugin remove hello --yes --project "$PROJECT"
```

```output
removed hello
```

導入ディレクトリは削除されますが、`.agents/skills/` に配布されたスキルは残り、保持対象（`retained`）として記録されます。

```bash
resoloop plugin list --project "$PROJECT"
ls "$PROJECT/.agents/skills/hello-guide"
resoloop skills sync "$PROJECT" --check --json | jq -c .data.plugins.retained
```

```output
No plugins installed in <project>
SKILL.md
[{"plugin":"hello","path":".agents/skills/hello-guide/SKILL.md","recordedHash":"<sha256>"}]
```

**10. Git URL から導入します（任意）。** Git の導入元には URL と `--ref` が必要です。例の Git コピーを作成し、`file://` URL から導入します（`git commit` には `user.name` と `user.email` の設定が必要です）。

```bash
GITSRC="$(mktemp -d)/hello"
cp -r "$SOURCE" "$GITSRC"
git -C "$GITSRC" init -q -b main
git -C "$GITSRC" add .
git -C "$GITSRC" commit -q -m "hello plugin"
resoloop plugin install "file://$GITSRC" --ref main --project "$PROJECT" --json
```

```output
{"ok":true,"data":{"name":"hello","version":"1.0.0","installDirectory":"<project>/.resoloop/plugins/hello","source":{"kind":"git","location":"<source-url>","ref":"main"},"commit":"<sha>"}}
```

`commit` は `--ref` の解決先となったコミットです。使い方は[導入元の確かめ方](#導入元の確かめ方)を参照してください。

## 利用者向け

### プロジェクトの決め方

- `--project DIR` はプロジェクトのディレクトリを指定します。そのディレクトリには `.resoloop.json` が必要で、存在しない場合は `PLUGIN_PROJECT_NOT_FOUND` で終了します。例外は `doctor` で、エラー終了せずに失敗した `plugins` 項目を1つ出力し（`[fail] plugins: PLUGIN_PROJECT_NOT_FOUND: …`）、終了コード 0 のまま終了します（[doctor](#doctor) を参照）。
- `--project` を省略した場合、`plugin install`、`plugin list`、`plugin remove`、プラグインコマンド、`doctor`、`uix recipe` は、カレントディレクトリから親ディレクトリ方向へ `.resoloop.json` を探索します。見つからない場合、`plugin install`、`plugin list`、`plugin remove` は `PLUGIN_PROJECT_NOT_FOUND` で失敗し、プラグインコマンド名は未知のコマンドとして扱われます（`UNKNOWN_COMMAND`。`--project DIR` を指定してください）。一方、`doctor` と `uix recipe` は失敗しません。`doctor` はプラグインの項目を出力せず、`uix recipe` は本体のレシピだけを認識します。
- `init [DIRECTORY]` と `skills sync [DIRECTORY]` は指定したディレクトリ（既定はカレントディレクトリ）をそのまま使い、親ディレクトリへは探索しません。そのディレクトリがプロジェクトのルートでない場合、何も表示されないまま、プラグインのスキルは配布されません。
- プラグインのレシピを使う宣言ファイル（`validate`、`diff`、`apply` など）では、そのファイルのあるディレクトリから親ディレクトリ方向へプロジェクトを探索します。`--project` は参照されません。
- プラグインコマンドでは、`--project` はコマンド名より前に1回だけ指定できます（`--project DIR` または `--project=DIR`）。

### 導入

```output
  resoloop plugin install SOURCE [--ref GIT_REF] [--project DIR] [--json]
```

`SOURCE` には次の2種類を指定できます。

**ローカルディレクトリ。** Git の作業ツリーのルートか、どの Git リポジトリにも属さないディレクトリのどちらかでなければなりません。

- Git の作業ツリーでは、追跡中のファイルと、無視されていない未追跡のファイルを導入します（`git ls-files --cached --others --exclude-standard`）。無視されているファイル（たとえば `.venv/`）は導入されません。
- Git 管理外のディレクトリではすべてのファイルを導入します。その中のどこかに `.git` があると、スキップされずに拒否されます。
- Git の作業ツリーのサブディレクトリは `PLUGIN_SOURCE_INVALID` で拒否されます（`A local Git source must be the working tree root.`）。ベアリポジトリも同様です。パッケージをリポジトリ外へコピーするか、コピー先で `git init` を実行してください。
- 導入元のディレクトリとプロジェクトのディレクトリは、一方がもう一方を含んではいけません（`PLUGIN_SOURCE_INVALID`: `Plugin source and project directories must not overlap.`）。`file://` URL でも同様です。
- `--ref` はディレクトリ指定とは併用できません。
- コピーはその時点のファイルのスナップショットです。記録には導入元のディレクトリが残りますが、リビジョンは記録されません（`commit` は `null` です）。

**Git URL（`--ref` 付き）。**

- 受け付ける URL の形式は `http://`、`https://`、`ssh://`、`git://`、`file://` の URL と、scp 形式の `[user@]host:path` です。どの形式でも `--ref` が必要で、`file://` も例外ではありません（`PLUGIN_GIT_REF_REQUIRED`）。
- URL に資格情報を含めないでください。`http`、`https`、`git`、`file` の URL ではユーザー情報が、`ssh` の URL ではパスワードが拒否されます。クエリ文字列とフラグメントも拒否されます。認証は ResoLoop の外で設定してください（SSH エージェント、資格情報ヘルパー）。導入処理が入力を求めることはありません。
- `--ref` にはブランチ、タグ、`HEAD`、完全な ref 名、またはコミット SHA を指定できます。短い名前が複数の ref に一致して異なるコミットを指す場合、導入は `PLUGIN_SOURCE_INVALID` で失敗し、完全な ref 名の指定を求めます。リビジョンを正確に固定するには、完全なコミット SHA を使ってください。
- 導入処理はフックを無効にしてリポジトリをステージングディレクトリへベアクローンし、解決したコミットのファイルを Git オブジェクトから書き出します。作業ツリーをチェックアウトすることも、パッケージのコードを実行することもありません。書き出すのは通常ファイル（モード 100644 または 100755）だけで、シンボリックリンク、サブモジュール、`.git` 要素を含むパスは拒否されます。
- ResoLoop は ref の解決先となったコミットを記録します。その後、ブランチの更新に追従することはありません。
- Git の操作はそれぞれ 120 秒で打ち切られます。

どの導入元でも、導入処理は `.resoloop/plugins/` 配下のステージングディレクトリで同じ手順を実行します。ファイルのコピーまたは書き出し、マニフェストの読み取りと検証、ResoLoop バージョンの確認、名前の確認、`install.json` の書き込み、結果の検証を行い、最後に1回のリネームで配置を確定します。導入に失敗した場合に削除されるのは、その処理自身のステージングディレクトリだけです。既存の導入内容を変更することはありません。

### 保存先

```
<project>/.resoloop/plugins/
├── .gitignore            （"*" を記載。plugins/ 配下を Git 管理から除外）
├── .lock                 （導入・削除・利用を直列化するロックファイル）
└── <name>/
    ├── install.json      （導入記録: 導入元、commit、installedAt、ファイルのハッシュ）
    ├── package/          （プラグイン本体。使う前に毎回ハッシュで検証）
    └── data/             （プラグイン専用の永続作業ディレクトリ。ハッシュ検証の対象外）
```

`install.json` には `schemaVersion`、`name`、`version`、`source`（`kind` は `directory` または `git`、ほかに `location` と `ref`）、`commit`、`installedAt`（UTC）、`resoloopVersion`、`files`（`package/` 内の全ファイルの SHA-256）が記録されます。Git の導入元の `source.location` に資格情報が含まれることはありません。`plugins/.gitignore` がすでに存在し、内容が異なる場合、導入は `PLUGIN_IGNORE_CONFLICT` で停止し、既存のファイルには手を付けません。

### 一覧

```output
  resoloop plugin list [--project DIR] [--json]
```

`plugin list` は導入済みのすべてのプラグインを検証し、1行ずつ出力します。検証に失敗したプラグインも問題内容とともに一覧に表示され、終了コードは 0 のままです。

```output
hello  PROBLEM PLUGIN_MODIFIED: Package content differs from the install record.
```

`--json` を付けると `{"ok":true,"data":[{"name":"hello","ok":true,"version":"1.0.0"}]}` を出力します。壊れたプラグインは `"ok":false` となり、`code`、`message`、`suggestions` を持つ `problem` オブジェクトが付加されます。プラグインが何も導入されていない場合のテキスト出力は `No plugins installed in <project>` です。`plugin list` はコミットを表示しません（[導入元の確かめ方](#導入元の確かめ方)を参照）。

### 更新と削除

```output
  resoloop plugin remove NAME --yes [--project DIR] [--json]   (also deletes the plugin's data/ directory)
```

- **上書き更新には対応していません。** すでに導入済みの名前で導入しようとすると、`PLUGIN_ALREADY_INSTALLED` で失敗します。更新するには、プラグインを削除してから導入し直してください。
- **`plugin remove` は `<project>/.resoloop/plugins/<name>/` を `data/` ごとすべて削除します。** プラグインがそこに保存したもの（キャッシュ、仮想環境、保存した結果）はすべて失われます。必要なものは事前にコピーしてください。
- 削除する場合は `--yes` を指定します。省略するか `--yes=false` を指定すると、`CONFIRMATION_REQUIRED`（終了コード 6）を返し、プラグインとデータを保持します。
- 記録やパッケージが壊れているプラグインでも削除できます。ただし、プラグインのディレクトリまたは `package` 自体がリンクになっている場合、`plugin remove` は `PLUGIN_PATH_UNSAFE` で削除を拒否するため、先にリンクを通常のディレクトリに置き換えてください。
- `data/` 内のリンクはリンク自体のみが削除され、リンク先には手を付けません。
- **配布済みのスキルは `.agents/skills/<skill>/` に残ります。** ResoLoop は一度コピーしたファイルを削除しません。`skills sync --json` では、それらが `plugins.retained` に一覧表示されます。

### プラグインコマンドの実行

```output
  resoloop [--project DIR] PLUGIN_COMMAND [ARGUMENTS...]   (arguments after the command name go to the plugin unchanged)
```

- `plugin list` や `resoloop help` ではプラグインのコマンド名は表示されません。コマンド名は `<project>/.resoloop/plugins/<name>/package/resoloop-plugin.json` の `commands[].name` に定義されており、プラグイン自身のスキルやドキュメントに記載されていることもあります。
- コマンド名より前に置けるのは `--project` だけです。それ以外の最初のトークンがコマンド名として解釈され、`--json`、`--`、空文字列、`--project=x` を含め、後ろの引数はすべて変更されずにプラグインへ渡されます。ResoLoop はプラグインコマンドに対して JSON 出力へ切り替える処理を行わないため、`--json` を提供するプラグインは自身で実装します。
- 本体のコマンド名が常に優先されます。本体のコマンドにも、導入済みプラグインが宣言したコマンドにも該当しない名前は、`UNKNOWN_COMMAND`（終了コード 2）で失敗します。
- プラグインコマンドは Resonite に接続しません。
- プログラムの stdout と stderr はそのまま出力され、プログラムの終了コードが ResoLoop の終了コードになります。Linux では、シグナルによって終了したプログラムの終了コードは `128` にシグナル番号を加えた値になります。ResoLoop 自身のエラー（`CODE: message`）は stderr に出力されます。
- 制限時間を超えて動作したコマンドは停止され、ResoLoop は `PLUGIN_COMMAND_TIMEOUT`（終了コード 8）で終了します。制限時間はマニフェストにあるコマンドの `timeoutSeconds` で決まります。未指定の場合は `commandTimeoutSeconds` が使われ、環境変数 `RESOLOOP_COMMAND_TIMEOUT_SECONDS`、プロジェクトの `.resoloop.json` の `commandTimeoutSeconds`、`~/.resoloop/config.json` の `commandTimeoutSeconds` の順に参照され、いずれも未設定であれば 900 秒になります。コマンド名より後ろのオプションはプラグイン側に渡されるため、`--command-timeout` オプションは適用されません。
- Ctrl+C、SIGTERM、SIGHUP、SIGQUIT を受け取ると、コマンドのプロセスグループ（Linux）またはジョブ（Windows）を停止し、`PLUGIN_COMMAND_CANCELLED`（終了コード 7）で終了します。コマンド終了時にも同じグループまたはジョブを停止するため、コマンドがそこに残したプロセスも停止されます。ただし、グループを抜けたプロセスは停止されません。Linux では、`setsid` や `setpgid` を呼んだ子プロセスはそのまま残ります。これは後始末であり、隔離ではありません（[コマンド](#コマンド)の「プロセスツリー」の項目を参照）。
- プロジェクトのプラグインは呼び出しのたびに検証されます。導入済みのプラグインの**どれか1つ**でも検証に失敗すると、そのプロジェクトでは**すべての**プラグインコマンド、あらゆるプラグインに対する `plugin install`、スキルの配布、プラグインレシピの参照が、最初に見つかった問題のエラーコードで拒否されます（たとえば `PLUGIN_MODIFIED: Installed plugins failed verification.`、終了コード 6）。一方、`plugin list`、`plugin remove`、`doctor` は引き続き動作し、どのプラグインが壊れているかを確認できます（`doctor` では失敗した `plugin:<plugin-name>` 項目として表示されます）。壊れたプラグインは削除するか、導入し直してください。
- プラグインコマンドの実行中、ResoLoop はそのプロジェクトのプラグインロックを保持します。同じプロジェクトに対して、`plugin install`、`plugin list`、`plugin remove`、`init`、`skills sync`、`uix recipe list`、プラグインレシピに対する `describe` と `export`、プラグインレシピを使う宣言ファイルの検証、あるいは別のプラグインコマンドを実行すると、待機せず即座に `PLUGIN_PROJECT_BUSY`（終了コード 7）で失敗します。`doctor` もプラグイン領域を読めませんが、エラー終了はせず、`[fail] plugins: PLUGIN_PROJECT_BUSY: …` の項目を1つ出力して終了コード 0 で終了します（[doctor](#doctor) を参照）。

### スキル

```output
  resoloop init [DIRECTORY] [--json]
…
  resoloop skills sync [DIRECTORY] (--check | --update) [--json]
```

`init` と `skills sync` は、検証済みプラグインのスキルディレクトリ（マニフェストの `skills[].path` 配下の全ファイル）を `<project>/.agents/skills/<skill>/` にコピーします。`.agents/skills/.resoloop-plugins.json` には、コピーしたファイルごとに所有元のプラグイン名と SHA-256 が記録されます。各ファイルの状態は次のとおりです。

| 状態 | 意味 | `--update`（と `init`）での扱い |
| --- | --- | --- |
| `missing` | ファイルがまだ存在しません。 | 作成されます。 |
| `current` | ファイルがパッケージ内のファイルと記録の両方に一致しています。 | 何もしません。 |
| `update-available` | パッケージ側が変更されており、利用者側のコピーは ResoLoop が配布した内容のままです。 | `skills sync --update` が上書きします。`init` は既存のファイルを上書きしないため、競合として報告します。 |
| `record-update-required` | ファイルはパッケージ内のファイルと一致していますが、記録がないか、記録の内容が異なります。 | 記録が書き直されます。 |
| `modified-conflict` | 配布後に利用者がファイルを編集しました。 | 拒否されます。 |
| `untracked-conflict` | 同じ名前の別のファイルが存在し、ResoLoop によって配布されたものではありません。 | 拒否されます。 |
| `owner-conflict` | 記録上、別のプラグインがそのファイルを所有しています。 | 拒否されます。 |
| `unsafe-path-conflict` | 配布先がリンクや特殊ファイルであるか、別のファイルやディレクトリが経路を妨げています。 | 拒否されます。 |

いずれかの競合が検出された場合、ファイルを書き込む前に `skills sync` は `SKILL_SYNC_CONFLICT` で停止し（`init` の場合は `INIT_FILE_EXISTS`）、何も書き込みません。ResoLoop が利用者の編集したスキルを上書きすることはありません。また、記録のエントリが削除されることもありません。削除されたプラグインのファイルや宣言されなくなったファイルは `plugins.retained` に報告され、そのまま残ります。

プラグインの結果は `init` と `skills sync` のテキスト出力には表示されません。確認するには `--json` を使ってください。コマンドが成功したときは `data.plugins` を参照します。ここには `mode`、`synchronized`、`updated`、`files`（配布ファイルごとに1エントリあり、`plugin`、`skill`、`path`、`status` およびハッシュを含みます）、`retained` が入ります。プロジェクトにプラグインのスキルも記録も存在しない場合、`data.plugins` は出力されません。

`skills sync --check` が `SKILL_SYNC_REQUIRED` で失敗した場合は、stdout に何も出力されないため `data.plugins` は存在しません。同じオブジェクトが **stderr** に出力されるエラーの `error.context.report.plugins` に入ります。

```bash
resoloop skills sync "$PROJECT" --check --json 2>&1 >/dev/null | jq -c .error.context.report.plugins
```

`SKILL_SYNC_REQUIRED` のメッセージ（`Bundled skills or their lock need synchronization.`）は同梱スキルを想定した文面になっています。クイックスタートの手順 6 のようにプラグインのスキルだけが同期待ちの場合でも、同じメッセージが出力されます。どのファイルが同期待ちかは、`--json` 出力（stderr）の `error.context.report.plugins` で確認してください。

### UIX レシピ

```output
  resoloop uix recipe list [--project DIR]
  resoloop uix recipe describe NAME [--project DIR]   (plugin recipes: PLUGIN:RECIPE)
  resoloop uix recipe export NAME --output NEW_FILE.json [--project DIR] (offline structural prototypes; no visual defaults)
```

- プラグインレシピの名前は `<plugin-name>:<recipe-name>` です。`uix recipe list` は本体のレシピに続けてプラグインレシピを表示します。`:` を含まない名前は常に本体のレシピです。
- `describe` は `name`、`prototype`、`purpose`、`parameters`、`ports`、`requirements` を出力します。`export` はレシピのプロトタイプを**新しい**ファイルに書き出し（既存のファイルを上書きすることはありません）、`name`、`output`、`prototype` を出力します。

  ```bash
  resoloop uix recipe export hello:hello-card --output "$PROJECT/content/recipes/hello-card.json" --project "$PROJECT"
  ```

  ```output
  {
    "name": "hello:hello-card",
    "output": "<project>/content/recipes/hello-card.json",
    "prototype": "hello.card"
  }
  ```

- 宣言ファイルでは、`$recipe` と `$with` を使ってレシピを直接利用できます。

  ```json
  {
    "schemaVersion": "1",
    "ownership": { "key": "hello-example" },
    "slot": { "key": "root", "name": "ResoLoop_Test_Hello", "parent": "Root" },
    "children": [
      { "$recipe": "hello:hello-card", "$with": { "key": "greeting" } }
    ]
  }
  ```

  プロジェクト内に（たとえば `content/hello.json` として）保存し、オフラインで検証します。

  ```bash
  resoloop validate "$PROJECT/content/hello.json"
  ```

  ```output
  {
    "valid": true,
    "schemaVersion": "1",
    "slots": 2,
    "components": 2,
    "references": 0,
    "strict": false,
    "issues": []
  }
  ```

  `validate --strict` には ResoniteLink への接続も必要です（URL が未設定だと `RESONITE_LINK_URL_MISSING`、終了コード 3 で失敗します）。
- `$with` には、レシピが宣言したパラメーターを過不足なく指定する必要があります（不足や未知のパラメーターがあると `APPLY_RECIPE_PARAMETERS` になります）。`$with.key` に使えるのは ASCII の英字、数字、`-`、`_` だけです（`APPLY_RECIPE_KEY_INVALID`）。インスタンスの Slot と Component のキーには接頭辞 `uix-plugin--<plugin-name>--<recipe-name>--` が付くため、上の例の `greeting` は `uix-plugin--hello--hello-card--greeting` になります。`$recipe` は `$prototype` や `$instance` と併用できません。`$recipe` と同じオブジェクトに記述したほかのフィールドは、レシピ側の定義を上書きします。
- 未知のレシピ名は `UIX_RECIPE_NOT_FOUND`（終了コード 5）で失敗します。未導入プラグインのレシピを指定した場合は `PLUGIN_NOT_INSTALLED`（終了コード 5）で失敗しますが、これはプロジェクトが見つかった場合に限られます。プロジェクト外で `--project` を指定せずに実行すると、`uix recipe` は本体のレシピだけを認識するため、`uix recipe describe hello:hello-card` は `UIX_RECIPE_NOT_FOUND`（`next: Run resoloop uix recipe list --json.`）になります。プロジェクト内で実行するか、`--project` を指定してください。`.resoloop.json` がないディレクトリを `--project` に指定した場合は `PLUGIN_PROJECT_NOT_FOUND` で失敗します。

### doctor

```output
  resoloop doctor [--url ws://localhost:PORT] [--project DIR] [--library-path DIR] [--json]
```

- プラグインが使う外部ツールを確認するのは `doctor` を実行したときだけです。ほかの操作が外部ツールの確認を実行することはなく、`doctor` がツールを自動で導入したり修復したりすることもありません。
- `doctor --project DIR` は、接続とツールの診断に指定したプロジェクトの設定を使います。CLI 引数と環境変数の優先順位は通常どおりです。パッケージの検証から最後のプラグインツールの検査が終わるまで、そのプロジェクトのプラグインロックを保持します。
- プラグインのマニフェストに宣言された各ツールについて、`executable` を `PATH` の絶対パスエントリから探し、`versionArgs` が空でなければその引数を付けてプロジェクトディレクトリ内で実行します（制限時間 30 秒、出力上限 64 KiB）。検証に失敗したプラグインは、問題のエラーコードが付いた失敗項目 `plugin:<plugin-name>` 1件として表示されます。
- **doctor はプラグイン領域の問題をチェック項目として報告し、コマンド自体はエラー終了しません。** doctor がプロジェクトのプラグインをまったく読み込めない場合、エラーコードとメッセージを付けた必須項目 `plugins`（プラグイン名なし）を1つ追加し、終了コードは 0 のままになります。必須項目が失敗するため、`ready` は false になります。これに該当するのはプラグイン領域の読み取り時に起きるエラーで、同じプロジェクトの別操作（たとえば実行中のプラグインコマンド）がプラグインロックを保持している間の `PLUGIN_PROJECT_BUSY`、プロジェクトではないディレクトリを `--project DIR` で明示したときの `PLUGIN_PROJECT_NOT_FOUND`、および `PLUGIN_PATH_UNSAFE` です。たとえば、同じプロジェクトのプラグインコマンドが実行中の場合は次のようになります。

  ```output
  …
  [fail] plugins: PLUGIN_PROJECT_BUSY: Another operation is using this project's plugins.
  not ready: resolve required checks above
  ```

  `--project` の指定がなく、カレントディレクトリから親ディレクトリ方向へ探索してもプロジェクトが見つからない場合、doctor はプラグインの項目を一切追加しません。これらの状態を検出するために、0 以外の終了コードをあてにしないでください。
- 各ツールの項目は `plugin:<plugin-name>:<tool-name>` という名前になります。

  | 状態 | 条件 |
  | --- | --- |
  | `pass` | ツールが見つかり、バージョン確認コマンドが終了コード 0 で終了した場合。メッセージは `<path> <first line of output>` です（`<first line of output>` は stdout の最初の行、stdout が空の場合は stderr の最初の行）。`versionArgs` が空のとき、またはバージョン確認コマンドが何も出力しなかったときは `<path>` のみになります。 |
  | `fail` | ツールが `required`（既定）であり、見つからない、0 以外で終了した、または時間内に完了しなかった場合。 |
  | `warning` | `"required": false` と宣言されたツールで、上記と同じ問題が起きた場合。 |

  `next:` の行にはツールの `hint` が表示されます。`hint` が未指定の場合は `Install <executable> and make it available on PATH.` になります。
- `--json` を付けると、各項目が `{"name","status","required","message"}`（`suggestion` がある場合はそれも含む）の形式で出力されます。例のプラグインでは次のようになります。

  ```bash
  resoloop doctor --project "$PROJECT" --json | jq -c '.data.checks[] | select(.name == "plugin:hello:uv")'
  ```

  ```output
  {"name":"plugin:hello:uv","status":"pass","required":true,"message":"<uv-path> <uv-version-line>"}
  ```
- **結果の読み方。** `ready` が true になるのは、本体の項目を含め、必須の項目がすべて成功（`pass`）したときだけです。doctor は `ready` が false でも終了コード 0 で終了するため、終了コードだけでは成否を判断できません。プラグインのツールについては、それぞれの `plugin:*` 項目で判断してください。ResoniteLink の URL が未設定であるなど本体の項目が失敗すると `ready` は false になりますが、それ自体はプラグインのツールの状態を示すものではありません。また、`warning` が `ready` の結果を変えることはありません。
- ツールが不足している場合は次のようになります。例の `tools` に1項目を追加した一時コピーを作成し、テスト用のプロジェクト（`$SCRATCH`。`resoloop init` で作成し、`hello` をまだ導入していないもの）へ導入します。追加した項目は元の例の一部ではありません。

  ```bash
  MISSING="$(mktemp -d)/hello"
  cp -r "$SOURCE" "$MISSING"
  jq '.tools += [{"name": "missing-tool", "executable": "resoloop-hello-missing-tool", "versionArgs": ["--version"], "required": true}]' \
    "$SOURCE/resoloop-plugin.json" > "$MISSING/resoloop-plugin.json"
  resoloop plugin install "$MISSING" --project "$SCRATCH"
  resoloop doctor --project "$SCRATCH"
  ```

  ```output
  …
  [pass] plugin:hello:uv: <uv-path> <uv-version-line>
  [fail] plugin:hello:missing-tool: 'resoloop-hello-missing-tool' was not found in an absolute PATH entry.
    next: Install resoloop-hello-missing-tool and make it available on PATH.
  not ready: resolve required checks above
  ```

## 作者向け

### パッケージの構成

パッケージは、ルートに `resoloop-plugin.json` があるディレクトリです。例は次のとおりです。

```
hello/
├── resoloop-plugin.json     プラグインのマニフェスト
├── pyproject.toml           パッケージ化しない uv プロジェクト定義（依存なし、ビルド対象なし）
├── uv.lock                  `uv lock` で生成したロックファイル（実行時は `--locked` を指定）
├── hello.py                 コマンド本体（受け取った引数と RESOLOOP_PLUGIN_* 環境変数を出力）
├── skills/hello-guide/SKILL.md
└── recipes/hello-card.json
```

Git を導入元とする場合、リポジトリのルートがパッケージのルートになるため、`resoloop-plugin.json` はリポジトリのルートに配置しなければなりません。選択したコミットのツリーに含まれるファイルはすべてパッケージの一部になります。

### manifest

`resoloop-plugin.json` は 256 KiB 以下の UTF-8 JSON ファイルです。未知のプロパティや重複したプロパティはエラーになります。検証処理はすべての問題を収集し、まとめて `PLUGIN_MANIFEST_INVALID` として報告します。エラーの `context.errors` に、`$.commands[0].program: Required property.` のような項目が入ります（確認するには `--json` を使います）。

最上位のフィールドは次のとおりです。

| フィールド | 型 | 必須 | 規則 |
| --- | --- | --- | --- |
| `schemaVersion` | 整数 | はい | `1` でなければなりません。ほかの値は `PLUGIN_SCHEMA_UNSUPPORTED` になります。 |
| `name` | 文字列 | はい | [名前](#名前)。 |
| `version` | 文字列 | はい | SemVer 2.0 形式のバージョン。 |
| `resoloop` | オブジェクト | はい | [対応する ResoLoop のバージョン](#対応する-resoloop-のバージョン)を参照。 |
| `description` | 文字列 | いいえ | 1〜500 文字。 |
| `commands` | 配列 | いいえ | 50 項目まで。 |
| `skills` | 配列 | いいえ | 50 項目まで。 |
| `recipes` | 配列 | いいえ | 50 項目まで。 |
| `tools` | 配列 | いいえ | 20 項目まで。 |

`commands[]` のフィールドは次のとおりです。

| フィールド | 型 | 必須 | 規則 |
| --- | --- | --- | --- |
| `name` | 文字列 | はい | [名前](#名前)。導入済みのすべてのプラグインの間で一意である必要があります。 |
| `description` | 文字列 | はい | 1〜500 文字。 |
| `program` | 文字列 | はい | パス区切りを含まないコマンド名（`[A-Za-z0-9._+-]+`。`PATH` の絶対パスエントリから探索します）または `./path/in/the/package`。 |
| `args` | 文字列の配列 | いいえ | 利用者の引数の前に渡されます。`${pluginRoot}` と `${pluginData}` は置換されます。それ以外の `${...}` や、閉じていない `${` は無効です。 |
| `timeoutSeconds` | 整数 | いいえ | 1〜86400。未指定の場合の制限時間は `commandTimeoutSeconds`（既定 900）です。 |

`skills[]` には `name`（名前、必須）と `path`（必須）があります。`path` は `SKILL.md` を含むパッケージ内の相対ディレクトリです。

`recipes[]` のフィールドは次のとおりです。

| フィールド | 型 | 必須 | 規則 |
| --- | --- | --- | --- |
| `name` | 文字列 | はい | [名前](#名前)。 |
| `path` | 文字列 | はい | パッケージからの相対パスで指定する JSON ファイル。最上位に `prototypes` オブジェクトを持ちます。 |
| `prototype` | 文字列 | はい | 1〜100 文字。`prototypes` 内のオブジェクトでなければなりません。 |
| `purpose` | 文字列 | はい | 1〜500 文字。 |
| `parameters` | 文字列を値とするオブジェクト | はい | パラメーター名と説明の対応。`key` を含める必要があります。 |
| `ports` | 文字列を値とするオブジェクト | いいえ | ポート名と説明の対応。 |
| `requirements` | 文字列の配列 | いいえ | 利用者への注意書き。 |

`tools[]` のフィールドは次のとおりです。

| フィールド | 型 | 必須 | 規則 |
| --- | --- | --- | --- |
| `name` | 文字列 | はい | [名前](#名前)。 |
| `executable` | 文字列 | はい | 区切り文字を含まないコマンド名（`[A-Za-z0-9._+-]+`）。 |
| `versionArgs` | 文字列の配列 | いいえ | ツールにバージョンを出力させる引数。空または省略した場合、doctor はツールが存在するかだけを確認します。 |
| `required` | 真偽値 | いいえ | 既定は `true`。 |
| `hint` | 文字列 | いいえ | 1〜500 文字。検査が失敗したときに `next:` として表示されます。 |

#### 名前

プラグイン、コマンド、スキル、レシピ、ツールの名前には共通の規則が適用されます。2〜40 文字で、英小文字から始まり、以降は英小文字と数字を使い、各部分の区切りには単独のハイフンを使います（`[a-z][a-z0-9]*(-[a-z0-9]+)*`）。名前はそれぞれの配列内で、大文字・小文字を区別せずに一意でなければなりません。次の場合は `PLUGIN_NAME_CONFLICT` で拒否されます。

- 本体のコマンド名または同梱スキル名と一致するプラグイン名
- 本体のコマンド名、または導入済みの別プラグインのコマンド名と一致するコマンド名（本体のコマンド名には `apply`、`doctor`、`init`、`plugin`、`skills`、`uix`、`validate` や `resoloop help` に表示されるその他の名前が含まれます）
- `resonite-` で始まるスキル名、同梱スキル名と一致するスキル名、または導入済みの別プラグインのスキル名と一致するスキル名
- 本体のレシピ（`button`、`boolean-state`、`scroll-content`、`value-state`、`text-input`、`toggle`、`choice`、`slider`）と一致するレシピ名。それ以外のプラグインレシピは、プラグイン名で名前空間が分けられます。

#### パス

パッケージ内の相対パス（マニフェスト内のパスおよびパッケージ内の全ファイル）は、すべてプラットフォーム間で移植可能な形式でなければなりません。区切り文字は `/` を使用します。空の要素、`.`、`..`、および `.` や空白で終わる要素は使えません。`\ : < > " | ? *` や制御文字、Windows のデバイス名（`CON`、`PRN`、`AUX`、`NUL`、`CONIN$`、`CONOUT$`、`COM1` から `COM9`、`LPT1` から `LPT9`）も使用できません。大文字・小文字だけが異なる2つのパスを混在させることもできません。パッケージにはリンクや特殊ファイル（FIFO、ソケット、デバイス）を含めてはいけません。パッケージの上限は最大 10,000 ファイル、合計 200 MiB です。

#### 対応する ResoLoop のバージョン

```json
"resoloop": { "minVersion": "0.2.0" }
```

`minVersion` は必須です。`maxVersionExclusive` は任意で、`minVersion` より大きい値を指定しなければなりません。将来のバージョンでプラグインが動かなくなることが分かっている場合以外は、指定しないでください。この上限は指定した値自体を含みません。上限が実行中の ResoLoop のバージョンと一致するとそのバージョン自体が除外されるため、現在のバージョンを上限に指定したプラグインは導入できません。バージョンは SemVer 2.0 に従って比較されます（`0.2.0-beta.1` は `0.2.0` より古く、`+` 以降のビルドメタデータは順序の比較では無視されます）。この確認は導入時とプラグインの検証のたびに行われるため、ResoLoop のバージョンが対象範囲を外れるとプラグインは動作しなくなります（`PLUGIN_INCOMPATIBLE_VERSION`）。

### コマンド

ResoLoop はコマンドを次のように起動します。

- **シェルを経由しません。** プログラムは直接起動されます。パス区切りを含まないコマンド名の `program` は、`PATH` の絶対パスエントリから探索されます（相対パスや空のエントリはスキップされます）。`./path` 形式のプログラムは `package/` 内の通常ファイルでなければならず、Linux では実行権限ビットが必要です（Git ではモード 100755。ローカルコピーでは元のモードが維持されます）。Windows では `.exe` ファイルのみが起動されるため、スクリプトを実行したい場合は `PATH` 上のインタープリターを呼び出し、スクリプトのパスを `${pluginRoot}` 経由で渡してください。
- **引数の組み立て。** `args` 内の `${pluginRoot}`（`package/` の絶対パス）と `${pluginData}`（`data/` の絶対パス）を1回だけ置換したあと（置換結果に含まれる `${...}` は再展開しません）、利用者の引数が入力されたそのままの形で後ろに追加されます。
- **作業ディレクトリはプロジェクトのルートです。**
- **環境変数。** 継承した環境変数から `RESOLOOP_PLUGIN_*` 変数をすべて除き、次を追加します。

  | 変数 | 値 |
  | --- | --- |
  | `RESOLOOP_PLUGIN_NAME` | プラグインの名前。 |
  | `RESOLOOP_PLUGIN_COMMAND` | コマンドの名前。 |
  | `RESOLOOP_PLUGIN_ROOT` | `package/` の絶対パス。読み取り専用として扱ってください。 |
  | `RESOLOOP_PLUGIN_DATA` | `data/` の絶対パス。書き込み可能で呼び出しをまたいで保持され、`plugin remove` で削除されます。 |
  | `RESOLOOP_PLUGIN_PROJECT_ROOT` | プロジェクトのルート（作業ディレクトリと同じ）。 |
  | `RESOLOOP_PLUGIN_HOST_ARGV` | 文字列の JSON 配列。この ResoLoop を起動したときの argv で、プラグインの中から ResoLoop を再度呼び出すために使います。値は ResoLoop の起動方法によって変わります。 |
  | `RESOLOOP_PLUGIN_HOST_VERSION` | 実行中の ResoLoop のバージョン（たとえば `0.2.0`）。 |
  | `PYTHONPYCACHEPREFIX` | `<data>/.cache/python` |
  | `UV_PROJECT_ENVIRONMENT` | `<data>/.venv` |
- **ストリームと終了コード。** stdout と stderr はそのまま利用者へ出力されます。stdin はリダイレクトされている場合はそのまま渡され、端末に接続されている場合は空の入力になります。終了コードは変更されずに返されます。キャンセルされたコマンドや制限時間を超えたコマンドが成功扱いになることはありません。停止処理中にプログラムが 0 で終了しても、ResoLoop は `PLUGIN_COMMAND_CANCELLED` または `PLUGIN_COMMAND_TIMEOUT` を報告します。
- **`--json` はプラグイン側で実装します。** ResoLoop は `--json` をほかの引数と同様にそのまま渡し、解析しません。コマンドに JSON を出力させたい場合はプラグイン側で実装してください。例のプラグインでは実装しており、以下のように引数の順序が保たれ、値は文字列として出力されます。

  ```bash
  resoloop --project "$PROJECT" hello --json "two words" "" -- --project=x
  ```

  ```output
  {"argv": ["--json", "two words", "", "--", "--project=x"], "env": {"RESOLOOP_PLUGIN_NAME": "hello", "RESOLOOP_PLUGIN_COMMAND": "hello", "RESOLOOP_PLUGIN_ROOT": "<project>/.resoloop/plugins/hello/package", "RESOLOOP_PLUGIN_DATA": "<project>/.resoloop/plugins/hello/data", "RESOLOOP_PLUGIN_PROJECT_ROOT": "<project>", "RESOLOOP_PLUGIN_HOST_ARGV": "<host-argv>", "RESOLOOP_PLUGIN_HOST_VERSION": "0.2.0"}}
  ```

  （JSON では、`RESOLOOP_PLUGIN_HOST_ARGV` は JSON 配列をもう一度文字列としてエンコードしたものです。）
- **プロセスツリー。** コマンドは独自のプロセスグループ（Linux）またはジョブ（Windows）の中で実行されます。コマンドがどのような形で終了しても、そのグループまたはジョブに残っているプロセスはすべて停止されるため、バックグラウンドプロセスに依存しないでください。ただし、これは後始末であり、完全な保証ではありません。グループを抜けたプロセスは停止されません。Linux では、`setsid` や `setpgid` を呼んだ子プロセスが独自のグループを持つため、コマンド終了後も動作し続けます。
- **プラグインからの ResoLoop 呼び出し。** コマンドの実行中、ResoLoop はプロジェクトのプラグインロックを保持します。プラグイン領域を必要とする再呼び出し（`plugin` サブコマンド、別のプラグインコマンド、`init`、`skills sync`、`uix recipe list`、プラグインレシピの操作、プラグインレシピを使う宣言ファイル）は、`PLUGIN_PROJECT_BUSY` で失敗します。一方、`doctor` はエラー終了せず終了コード 0 で終わり、問題を `[fail] plugins: PLUGIN_PROJECT_BUSY: …` 項目として報告するため、プラグインから `doctor` を呼び出す場合は終了コードではなくその項目（`--json`）を確認する必要があります。

#### `package/` を変えない

`package/` は使用前に毎回ハッシュ検証が行われ、ファイルが1つでも変更されているとプラグインは使用できなくなります（`PLUGIN_MODIFIED`）。そのため、コマンドは `RESOLOOP_PLUGIN_ROOT` に書き込んではいけません。仮想環境、`__pycache__`、ビルド出力をそこに置かず、代わりに `RESOLOOP_PLUGIN_DATA` へ書き込んでください。ほかのランタイムを使う場合も、キャッシュやビルド出力先を `data/` に向けてください。

例のプラグインでは、Python と uv を使って次のように構成しています。

```json
"program": "uv",
"args": ["run", "--project", "${pluginRoot}", "--locked", "python", "${pluginRoot}/hello.py"]
```

- ResoLoop が `UV_PROJECT_ENVIRONMENT` を `<data>/.venv` に設定するため、uv は仮想環境を `data/` に作成します。また `PYTHONPYCACHEPREFIX` を `<data>/.cache/python` に設定するため、バイトコードも `data/` に出力されます。
- `pyproject.toml` では `[tool.uv] package = false` を宣言し、仮想プロジェクトとしています。uv はパッケージをインストールせずビルドも行わないため、`package/` 内にファイルが生成されません（パッケージをビルドすると `*.egg-info` のような成果物が残ります）。
- `--locked` を付けると、`uv.lock` が古い場合に uv は書き換えずに失敗します。`pyproject.toml` を編集したら、導入元のディレクトリで `uv lock` を実行し、`uv.lock` をコミットしてください。
- 導入元のディレクトリ内で `uv run` や `uv sync` を実行しないでください。そこに `.venv` が作成されてしまいます。仮想環境にはリンクが含まれるため（`.venv/bin/python` はシンボリックリンクです）、Git 管理外のディレクトリから導入しようとするとリンクが拒否され、コピーされずに `PLUGIN_SOURCE_INVALID: Package contains a link.` で失敗します。Git の導入元では無視されたファイルは導入されないため、Git を使う場合は `.gitignore` に `.venv/` を記載してください。あるいは、検証用のコピーで動作確認してください。

ResoLoop はプラグインの依存関係を自動で導入しません。利用者が何を導入する必要があるか（ここでは `uv`）はプラグイン自身のドキュメントに記載し、`tools` に宣言して `doctor` で検査できるようにしてください。

### スキル

```json
"skills": [{ "name": "hello-guide", "path": "skills/hello-guide" }]
```

`skills/hello-guide/SKILL.md` が存在しなければなりません。`path` 配下のすべてのファイルが相対パスを保ったまま `.agents/skills/hello-guide/` へ配布されます。`SKILL.md` には、利用するエージェントが期待するフロントマター（例のように `name` と `description`）を記述し、`name` にはマニフェストのエントリ名を使ってください。予約されているスキル名については、[名前](#名前)を参照してください。

### レシピ

```json
"recipes": [{
  "name": "hello-card",
  "path": "recipes/hello-card.json",
  "prototype": "hello.card",
  "purpose": "A Slot with a RectTransform and a Text that says hello.",
  "parameters": { "key": "Unique stable key prefix (also the default Slot name)." }
}]
```

- JSON ファイルの構造はエクスポートしたレシピと同じで、最上位の `prototypes` オブジェクトの各エントリがプロトタイプになります。宣言ファイルでレシピが使われる際、`${key}` および宣言されたほかのすべてのパラメーターが置換されます。
- 呼び出し側が指定する必要のある値はすべてマニフェストの `parameters` に宣言し、`key` も含めてください。呼び出し側は `$with` でこれらのパラメーターを過不足なく指定する必要があります。
- 実行中の Resonite で確認した Component 型名のみを使ってください（たとえば `resoloop type query` で確認します）。推測してはいけません。例では `FrooxEngine.UIX.RectTransform` と `FrooxEngine.UIX.Text` を使っています。
- レシピは、`uix recipe describe`、`uix recipe export`、およびそのレシピを使う宣言ファイルに対する `validate` によってオフラインで検証できます。生成されるキーの接頭辞は `uix-plugin--<plugin-name>--<recipe-name>--<caller-key>` です。

### tools

```json
"tools": [{ "name": "uv", "executable": "uv", "versionArgs": ["--version"], "required": true, "hint": "Install uv from https://docs.astral.sh/uv/ and make sure it is on PATH." }]
```

コマンドが必要とする外部プログラムはすべて宣言してください。利用者に導入方法を案内する `hint` も付けます。一部のコマンドでしか必要としないツールには `"required": false` を指定しておくと、そのツールが不足していても `ready` が失敗にならず、警告として表示されます。

### 作ったプラグインを試す

ResoLoop リポジトリの外にある独自のディレクトリで開発してください。テスト用のプロジェクト（一時ディレクトリで `resoloop init` を実行したもの）へ導入し、コマンドを実行したうえで削除する手順で試します。プラグイン名はプロジェクト単位で管理されるため、変更のたびに `plugin remove NAME --yes` と再度の `plugin install` が必要です。

## 安全と制限

### 信頼

信頼できる導入元のプラグインだけを導入し、事前にコード（マニフェストの `commands` と `tools` を含む）を確認してください。導入処理自体は何も実行しませんが、プラグインコマンドの実行と `resoloop doctor` の2つはプログラムを実行します。`doctor` は、プラグインコマンドを1度も実行していなくても、各ツールの `executable` に `versionArgs` を付けてプロジェクトディレクトリ内で実行します。

- プラグインコマンドと外部ツールの確認は利用者の権限で実行されます。利用者が読み書きできるすべてのファイルにアクセスでき、ネットワーク通信やプロセス起動も行えます。
- プラグインコマンドは利用者の環境変数（古い `RESOLOOP_PLUGIN_*` 変数を除く）を継承するため、環境変数に含まれるトークンや資格情報も引き継がれます。外部ツールの確認も利用者の環境で実行されます。
- ResoLoop はプラグインの署名、スキャン、サンドボックス化を行いません。

### 導入元の確かめ方

- Git の導入元では、レビューしたコミットの完全な SHA を `--ref` に指定してください。そのうえで、実際に導入された SHA とレビューした SHA を比較します。導入直後は `plugin install --json` の `commit` に SHA が出力され、あとからは記録の `commit` を確認できます。

  ```bash
  jq -r .commit "$PROJECT/.resoloop/plugins/hello/install.json"
  git -C "$GITSRC" rev-parse HEAD
  ```

  ```output
  <sha>
  <sha>
  ```

  どちらの行も期待する SHA と一致しなければなりません。`plugin list` が表示するのは導入状態と検証上の問題であり、コミットではありません。
- ローカルディレクトリからの導入では導入元のパスだけが記録され、`commit` は `null` になります。内容の一致が重要な場合は、ご自身でファイルを比較してください。

### 記録との照合

各プラグインの `install.json` には、`package/` 内の全ファイルの SHA-256 が記録されています。プラグインが使用される前（`plugin list`、コマンド実行、スキル配布、レシピ参照、`doctor`）に、ResoLoop はパッケージ全体を再読み込みして記録と照合します。ファイルの変更・追加・欠落、リンクへの置き換え、またはマニフェストの名前やバージョンの不一致があると、そのプラグインは使用されません。たとえば次のようになります。

```bash
echo "# edited" >> "$PROJECT/.resoloop/plugins/hello/package/hello.py"
resoloop plugin list --project "$PROJECT"
resoloop --project "$PROJECT" hello
```

```output
hello  PROBLEM PLUGIN_MODIFIED: Package content differs from the install record.
PLUGIN_MODIFIED: Installed plugins failed verification.
```

（2行目は stderr に出力され、コマンドは終了コード 6 で終了します。）壊れたプラグインが自動的に修復されることはありません。一度削除してから導入し直してください（`plugin remove NAME --yes` は壊れたプラグインでも動作しますが、プラグインのディレクトリや `package` 自体がリンクになっている場合は除きます。詳しくは[更新と削除](#更新と削除)を参照してください）。

照合の対象に**含まれない**のは `data/` とファイルのパーミッションです（検証ではファイル一覧と各ファイル内容のハッシュを比較します）。

### 信頼とハッシュとサンドボックスの違い

- **ハッシュは意図しない差分を検出します。** 誤って編集・切り詰め・途中まで書き込まれたパッケージや、記録を更新せずに改ざんされたパッケージを検出します。
- **ハッシュは署名ではありません。** ハッシュが示すのはファイルが導入時点のものと一致していることだけであり、誰がプラグインを作成したかは証明しません。
- **ハッシュはサンドボックスではありません。** 検証済みのプラグインであっても、利用者が持つすべての権限で動作します。
- **`install.json` を書き換えられる相手への防御にはなりません。** 利用者の権限を持つ者は `package/` と `install.json` の両方を変更でき、その場合は検証を通過してしまいます。同じアカウント権限を持つ悪意ある操作者に対する完全な防御は対象外です。
- コマンド終了後にプロセスグループやジョブを停止する処理は後始末であり、隔離ではありません。グループを抜けたプロセス（Linux では、たとえば `setsid` を使った場合）は動作し続けます。

### 現行の利用条件

これらは現在の実装における条件です。コードで確認し、可能なものは Linux で実行して確かめています。管理領域のリンクに関する規則と Windows の規則はコードを読んで確認したものであり、Windows では実行していません。

- Git の導入元は作業ツリーのルートでなければなりません。Git 作業ツリーのサブディレクトリやベアリポジトリは `PLUGIN_SOURCE_INVALID` になります。入れ子のリポジトリを含む Git 導入元も同様です。Git 導入元の無視されたファイルは導入されません。
- Git 管理外の導入元は全体がコピーされます。その中に `.git`、リンク、特殊ファイルがあると拒否されます。
- 導入元のパスはリンクを解決して扱われます。ローカルの導入元パスはディレクトリへのリンクでもかまいません。ResoLoop は実体ディレクトリへ解決したうえで、その実体が Git のルートかどうかやコピー対象ファイルを判定します。記録される `source.location` も実体のパスになります。`--project` も同様です。
- ResoLoop が書き込む場所やコピーする場所ではリンクが拒否されます。コピー対象となるパッケージ内のリンクは、Git で追跡されているかどうかにかかわらず拒否されます（Git 導入元の無視されたリンクはコピーされないため影響しません）。`.resoloop`、`plugins`、プラグインのディレクトリ、`package`、`data` のいずれかがリンクの場合は拒否され（`PLUGIN_PATH_UNSAFE`。なお検証では、`package` 自体がリンクの場合も `package/` 内でリンクが見つかった場合も `PLUGIN_MODIFIED` として報告されます）、導入・削除・コマンド実行はそのリンクをたどりません。通常のディレクトリを使ってください。
- 導入元とプロジェクトは重なってはなりません。いずれももう一方を含んではいけません（`file://` URL でも同様です）。
- `--ref` は `file://` を含むすべての Git URL で必須であり、ディレクトリ指定では拒否されます。
- スキルの配布は指定した1つのディレクトリだけを見ます。`init DIRECTORY` と `skills sync DIRECTORY` は、そのディレクトリ直下の `.resoloop.json` のみを使用します。一方、導入、一覧、削除、コマンド、doctor、レシピはカレントディレクトリから親ディレクトリ方向へ探索します。
- 失敗した導入処理は自動的に片付けられます。削除されるのはその導入のステージングディレクトリだけです。既存の導入物、記録、`data/` は変更されません。すでにファイルやディレクトリが存在する配置先を上書きすることはなく、ほかの導入処理のステージングディレクトリにも手を付けません。
- プラグインコマンドは Linux と Windows でのみ動作します。Windows では `.exe` のプログラムだけが起動されます（`.cmd` や `.bat` は起動されません）。

### 上限

| 項目 | 上限 |
| --- | --- |
| パッケージのファイル数 | 10,000 |
| パッケージのサイズ | 200 MiB |
| マニフェストのサイズ | 256 KiB |
| マニフェストの項目数 | コマンド 50 件、スキル 50 件、レシピ 50 件、ツール 20 件 |
| テキストフィールド | `description`、`purpose`、`hint` は 500 文字。`prototype` は 100 文字。 |
| `install.json`、スキルの記録 | 各 8 MiB（スキルの記録がこれを超える場合は `PLUGIN_SKILL_RECORD_TOO_LARGE`） |
| Git の操作 | 各 120 秒 |
| コマンドの制限時間 | `timeoutSeconds`（1〜86400）。未指定の場合は `commandTimeoutSeconds`（既定 900） |
| doctor の外部ツールの確認 | 30 秒、出力 64 KiB、最初の出力行のみ表示（最大 200 文字） |

### 操作は1つずつ

導入、削除、一覧表示、検証、およびすべてのプラグインコマンドは、プロジェクトのプラグインロック（`.resoloop/plugins/.lock`）を取得します。別の操作がすでにロックを保持している場合は、即座に `PLUGIN_PROJECT_BUSY`（終了コード 7）で失敗します。実行中のプラグインコマンドは、実行完了までロックを保持し続けます。例外は `doctor` で、失敗せず、失敗した `plugins` 項目を `PLUGIN_PROJECT_BUSY` とともに出力して終了コード 0 で終了します。このロックは協調ロックであり、ResoLoop 自身の操作を直列化しますが、ほかのプログラムは対象外です。

## エラー

エラーは stderr に `CODE: message` の形式で出力され、`next:` の行が続きます。`--json` を付けると、stderr に `{"ok":false,"error":{"code","message","context","suggestions"}}` の形式で出力されます。

| コード | 終了コード | 意味と対処 |
| --- | --- | --- |
| `PLUGIN_PROJECT_NOT_FOUND` | 3 | `--project` で指定したディレクトリに `.resoloop.json` がないか、カレントディレクトリから親ディレクトリ方向へ探索しても見つかりません。`resoloop init DIR` を実行するか、`--project` を指定してください。`--project` がないときにこのエラーになるのは `plugin install`、`plugin list`、`plugin remove` だけで、`uix recipe` と `doctor` はプラグインなしで続行します。`doctor --project DIR` は、これを失敗した `plugins` 項目として報告し、終了コード 0 で終了します。 |
| `PLUGIN_SOURCE_NOT_FOUND` | 5 | `SOURCE` が既存のディレクトリでも URL でもありません。パスを確認してください。 |
| `PLUGIN_SOURCE_INVALID` | 6 | 指定した導入元からはインストールできません。原因は、Git のサブディレクトリ、ベアリポジトリ、入れ子のリポジトリや `.git`、リンクや特殊ファイル、プロジェクトとの重なり、ディレクトリ指定と `--ref` の併用、不正または曖昧な ref、拒否された URL（資格情報、クエリ、フラグメント、未対応スキーム）、通常ファイルではない Git エントリ、またはファイル数・サイズの上限超過のいずれかです。メッセージを確認し、[現行の利用条件](#現行の利用条件)を参照してください。 |
| `PLUGIN_MANIFEST_NOT_FOUND` | 6 | `resoloop-plugin.json` がパッケージのルートに見つかりません。Git の場合はリポジトリのルートに配置する必要があります。 |
| `PLUGIN_MANIFEST_INVALID` | 6 | マニフェスト、またはマニフェストが参照するファイルが不正です。各 `$.path: message` は `context.errors`（`--json`）で確認してください。 |
| `PLUGIN_SCHEMA_UNSUPPORTED` | 6 | `schemaVersion` が `1` ではありません。マニフェストのそれ以外の部分が有効な場合に報告されます。 |
| `PLUGIN_INCOMPATIBLE_VERSION` | 6 | 実行中の ResoLoop が、プラグインの `minVersion` と `maxVersionExclusive` の範囲外です。互換性のある ResoLoop またはプラグインのバージョンを使用してください。 |
| `PLUGIN_NAME_CONFLICT` | 6 | プラグイン、コマンド、スキル、レシピのいずれかの名前が予約済みであるか、導入済みの別プラグインで既に使用されています。マニフェストで名前を変更するか、もう一方のプラグインを削除してください。 |
| `PLUGIN_ALREADY_INSTALLED` | 6 | その名前のプラグインは既に導入されています。先に削除してください。 |
| `PLUGIN_GIT_REF_REQUIRED` | 2 | Git URL が `--ref` なしで指定されました。`--ref` を付けてください（完全なコミット SHA の指定が最も確実です）。 |
| `PLUGIN_GIT_REF_NOT_FOUND` | 5 | 指定した ref がリポジトリに存在しません。 |
| `PLUGIN_GIT_FAILED` | 9 | `git` が失敗したかタイムアウトしました（クローン、ネットワーク、認証、`git` の未導入）。メッセージは意図的に汎用的な文面にしてあり、URL は含みません。`git` コマンドで直接クローンできるか試してください。 |
| `PLUGIN_MODIFIED` | 6 | パッケージが `install.json` と一致しなくなりました。プラグインを削除して導入し直してください。この状態のプラグインがある間は、そのプロジェクトのプラグインコマンド、あらゆるプラグインの `plugin install`、スキルの配布、プラグインレシピの実行が拒否されます。 |
| `PLUGIN_RECORD_INVALID` | 6 | `install.json` が読み取れない、形式が不正、またはマニフェストと矛盾しています。プラグインを削除して導入し直してください。 |
| `PLUGIN_PATH_UNSAFE` | 6 | ResoLoop が管理するパス（`.resoloop`、`plugins`、プラグインのディレクトリ、`package`、`data`）の中に、リンク、特殊ファイル、またはディレクトリ以外のものが存在します。通常のディレクトリに置き換えてください。 |
| `PLUGIN_IGNORE_CONFLICT` | 6 | `.resoloop/plugins/.gitignore` が存在しますが、管理対象の内容（`*`）と一致しません。別の場所へ退避してください。 |
| `PLUGIN_REMOVE_REFUSED` | 6 | `plugin remove` がディレクトリを安全に削除できませんでした。パーミッションを確認してから再試行してください。 |
| `CONFIRMATION_REQUIRED` | 6 | `--yes` を付けずに `plugin remove` を実行しました。対象を確認したうえで `--yes` を付けてください。 |
| `PLUGIN_NOT_INSTALLED` | 5 | その名前のプラグインが導入されていません（またはレシピが未導入のプラグインを参照しています）。`plugin list` で確認してください。 |
| `PLUGIN_NAME_INVALID` | 2 | `plugin remove` に指定したプラグイン名が名前の規則に従っていません。 |
| `PLUGIN_PROJECT_BUSY` | 7 | 別の操作（多くは実行中のプラグインコマンド）がプロジェクトのプラグインロックを保持しています。その終了を待ってから再実行してください。`doctor` は終了コード 7 にはならず、`[fail] plugins: PLUGIN_PROJECT_BUSY: …` を出力して終了コード 0 で終了します。 |
| `PLUGIN_COMMAND_START_FAILED` | 9 | プログラムを起動できませんでした。`PATH` の絶対パスエントリに見つからない、パッケージ内のファイルが存在しない・通常ファイルでない・実行権限がない、Windows の `.exe` 規則に違反している、引数に NUL が含まれている、または ResoLoop が自身の再呼び出し方法を判断できなかった、のいずれかです。プログラムを導入するか、マニフェストやファイルのパーミッションを修正してください。 |
| `PLUGIN_COMMAND_TIMEOUT` | 8 | コマンドが制限時間を超えたため停止されました。マニフェストの `timeoutSeconds` または `commandTimeoutSeconds` の値を大きくしてください。 |
| `PLUGIN_COMMAND_CANCELLED` | 7 | コマンドが中断され（Ctrl+C または終了シグナル）、そのプロセスツリーが停止されました。 |
| `PLUGIN_COMMAND_STOP_FAILED` | 7 | コマンドのプロセスツリーが停止したことを ResoLoop が確認できませんでした。再実行する前に、残存しているプロセスがないか確認してください。 |
| `UNKNOWN_COMMAND` | 2 | 指定した名前は、本体のコマンドでも、選択されたプロジェクトに導入済みのプラグインコマンドでもありません。 |
| `SKILL_SYNC_REQUIRED` | 6 | `skills sync --check` で書き込むべきファイルが検出されました。`skills sync --update` を実行してください。プラグインのスキルだけが同期待ちの場合も、メッセージには同梱スキルへの言及が含まれます。`--json` では、同期待ちのファイルが stderr の `error.context.report.plugins` に出力されます。 |
| `SKILL_SYNC_CONFLICT` | 6 | 配布済みのスキルが編集されている、所有者が未記録である、別のプラグインが所有している、またはパスが安全ではありません。何も書き込まれていません。`context.pluginConflicts` を確認してください。 |
| `UIX_RECIPE_NOT_FOUND` | 5 | 該当するレシピが存在しません。`uix recipe list` を実行してください。プロジェクトが見つからない場合（プロジェクト外で `--project` が未指定だと、本体のレシピのみが認識されます）は、`hello:hello-card` のようなプラグインレシピでもこのエラーになります。プロジェクト内で実行するか、`--project` を指定してください。 |

このほかにも、次のプラグインエラーコードが発生することがあります。`PLUGIN_SKILL_RECORD_INVALID`（スキルの記録 `.agents/skills/.resoloop-plugins.json` が壊れています。ResoLoop は壊れた記録を空として扱わないため、バージョン管理から復元してください）、`PLUGIN_SKILL_WRITE_FAILED`（スキルファイルを書き込めませんでした。パーミッションを修正し、`skills sync --update` を再実行してください）、`PLUGIN_SKILL_RECORD_TOO_LARGE` です。
