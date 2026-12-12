[English](RELEASING.md)｜[日本語](RELEASING.ja.md)

# ResoLoop リリースガイド

ResoLoop は、framework-dependent な .NET グローバルツールとして配布します。インストールと、任意の Flux-SDK ワークフローでは `dotnet tool` コマンドを使うため、利用者には .NET 10 SDK が必要です。

## 公開前のローカル検証

バージョン `0.2.0` では、ファイルシステムを共有しない CLI と Resonite のインスタンスのために、テクスチャのピクセルを転送する機能を任意で使えるようにしました。`--texture-transfer data`、`RESOLOOP_TEXTURE_TRANSFER=data`、または設定の `"textureTransfer": "data"` を使います。既定値は引き続き `file` で、既存のソースハッシュによる再利用は変わりません。

マージした実装は、警告・エラーなしの Release ビルドと、530 件すべての単体テストに合格しました。2026-10-27 に ResoniteLink 0.13.1 で実施したライブ検証では、両方の転送モード、変化のない再 apply、モード切り替え後に差分が出ないことを確認しました。テスト用に作った一時的な Slot はそれだけを削除し、無くなったことを確認しています。対応形式、8 ビットへの変換、音声の制限、以前の見た目の比較は [テクスチャ転送](TEXTURE-TRANSFER.ja.md) を参照してください。

リポジトリのルートでビルドとテストを行い、検証したソースを commit してから、パッケージを作成し、ローカルフィードからインストール済みのツールを更新します。

~~~powershell
dotnet build ResoLoop.slnx -c Release
dotnet test ResoLoop.slnx -c Release --no-build
# Commit the validated source before packaging so package metadata identifies it.
dotnet build ResoLoop.slnx -c Release --no-restore
dotnet pack src/RLoop.Cli/RLoop.Cli.csproj -c Release --no-build -o artifacts/local-feed
dotnet tool update --global ResoLoop --source ./artifacts/local-feed --version 0.2.0
resoloop --version
~~~

`--source` はこの更新に限り、設定済みの NuGet フィードを置き換えるため、ローカルのパッケージが使われます。これらのコマンドは、パッケージの公開、Git の commit の push、GitHub Release の作成を行いません。既存のプロジェクトでは、同梱スキルの更新を `resoloop skills sync PROJECT --check` で確認してから、同期するかどうかを決められます。

## 自動チェック

`.github/workflows/ci.yml` は、`main` への push と、すべての pull request で Windows 上で実行されます。restore、ビルド、オフラインのテスト、ツールのパッケージ作成を行い、作成したパッケージを隔離したツールパスへインストールし、一時的なプロジェクトを初期化して、同梱スキルを確認し、生成された apply ドキュメントを検証します。

## nuget.org の Trusted Publishing

リリースのワークフローは、GitHub OIDC と有効期間の短い NuGet API キーを使います。保存した有効期間の長い API キーは使いません。

GitHub リポジトリは非公開のままでも構いません。配布するツールは AGPL-3.0-or-later のため、すべての NuGet パッケージに、対応するプロジェクトのソースとビルド用ファイルを `source/` 以下に含めます。リリースのワークフローは公開前にこれらのエントリを検証するため、パッケージの受け取り手は非公開のリポジトリにアクセスしなくても、リリースされたバージョンを確認・変更・再ビルドできます。

nuget.org の Trusted Publishing のポリシーを、次の値のとおりに作成します。

- Owner: `ResoLoop` を所有することになる nuget.org のユーザーまたは組織
- Repository owner: `orange3134`
- Repository: `resoloop`
- Workflow file: `release.yml`
- Environment: `release`
- Package scope: 既存のパッケージには完全一致の `ResoLoop`

初回の公開では、まだ存在しないパッケージ ID を nuget.org が完全一致で解決できません。範囲を狭めた一時的な glob `ResoLoop*` でポリシーを作成し、非公開リポジトリの有効化期間内に最初のバージョンを公開したら、恒久的になったポリシーをすぐに完全一致の `ResoLoop` へ編集します。unlist/relist は無効のままにします。

GitHub リポジトリに、Actions の変数 `NUGET_USER` を作成し、nuget.org のプロフィール名を設定します。メールアドレスではありません。非公開リポジトリの場合は、nuget.org に表示される一時的な有効化期間内に初回の公開を完了してください。

## イミュータブルなリリースの公開

ワールドでのローカル検証が済み、公開することをはっきり決めた後に限り、リリースの commit を push し、その commit で CI が成功したことを確認します。そのうえで、`0.2.0` のような新しい安定版の SemVer バージョンを指定して `.github/workflows/release.yml` を実行します。このワークフローは、その commit を再ビルドしてテストし、インストールしたツールのスモークテストを行い、同梱した対応するソースを検証してから、イミュータブルなパッケージを nuget.org に公開し、通常の GitHub Release を作成します。

~~~powershell
gh workflow run release.yml --repo orange3134/resoloop -f version=0.2.0
~~~

nuget.org に到達したバージョンは再利用しないでください。パッケージの内容を変えたときは新しいバージョンを使います。パッケージの公開に成功したが GitHub Release の作成に失敗した場合は、パッケージを公開し直さずに、GitHub Release だけを別途修復します。

## 利用者側での確認

公開後:

~~~powershell
dotnet tool install --global ResoLoop --version 0.2.0
resoloop --version
resoloop init MyResoniteProject
~~~
