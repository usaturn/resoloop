[English](RELEASING.md)｜[日本語](RELEASING.ja.md)

# ResoLoop リリースガイド

ResoLoop はフレームワーク依存の .NET グローバルツールとして配布します。インストールとオプションの Flux-SDK ワークフローで `dotnet tool` コマンドを使うため、利用者には .NET 10 SDK が必要です。

## 公開前のローカル検証

バージョン `0.2.0` では、ファイルシステムを共有しない CLI と Resonite のインスタンス向けに、テクスチャのピクセル転送機能をオプションとして追加しました。`--texture-transfer data`、`RESOLOOP_TEXTURE_TRANSFER=data`、または設定の `"textureTransfer": "data"` を指定します。既定値は引き続き `file` で、既存のソースハッシュによる再利用は変わりません。

マージした実装では、警告・エラーなしで Release ビルドが成功し、530 件すべての単体テストに合格しました。2026-10-27 に ResoniteLink 0.13.1 で実施したライブ検証では、両方の転送モード、変更なしの再適用、モード切り替え後に差分が出ないことを確認しました。テスト用に作成した一時的な Slot のみを削除し、残っていないことを確認しています。対応形式、8 ビットへの変換、音声の制限、以前実施した見た目の比較については、[テクスチャ転送](TEXTURE-TRANSFER.ja.md) を参照してください。

リポジトリのルートでビルドとテストを行い、検証済みのソースをコミットしてからパッケージを作成し、ローカルフィードからインストール済みのツールを更新します。

~~~powershell
dotnet build ResoLoop.slnx -c Release
dotnet test ResoLoop.slnx -c Release --no-build
# Commit the validated source before packaging so package metadata identifies it.
dotnet build ResoLoop.slnx -c Release --no-restore
dotnet pack src/RLoop.Cli/RLoop.Cli.csproj -c Release --no-build -o artifacts/local-feed
dotnet tool update --global ResoLoop --source ./artifacts/local-feed --version 0.2.0
resoloop --version
~~~

`--source` はこの更新に限り設定済みの NuGet フィードを置き換えるため、ローカルのパッケージが使われます。これらのコマンドは、パッケージの公開、Git コミットのプッシュ、GitHub Release の作成を行いません。既存のプロジェクトでは、`resoloop skills sync PROJECT --check` で同梱スキルの更新内容を確認してから、同期するかどうかを判断できます。

## 自動チェック

`.github/workflows/ci.yml` は、`main` へのプッシュおよびすべてのプルリクエストに対して Windows 上で実行されます。このワークフローでは、リストア、ビルド、オフラインテスト、ツールのパッケージ作成を実行します。続いて、作成したパッケージを隔離したツールパスにインストールし、一時的なプロジェクトの初期化、同梱スキルの確認、生成された apply ドキュメントの検証を行います。

## nuget.org の Trusted Publishing

リリースワークフローでは、GitHub OIDC と有効期間の短い NuGet API キーを使います。保存済みの有効期間の長い API キーは使いません。

GitHub リポジトリは非公開のままでも構いません。配布するツールは AGPL-3.0-or-later のため、すべての NuGet パッケージの `source/` 以下に、対応するプロジェクトのソースとビルド用ファイルを含めます。リリースワークフローは公開前にこれらのエントリを検証するため、パッケージを受け取った利用者は非公開リポジトリにアクセスしなくても、リリースされたバージョンを確認・変更・再ビルドできます。

次の値をそのまま指定して、nuget.org の Trusted Publishing ポリシーを作成します。

- Owner: `ResoLoop` の所有者となる nuget.org のユーザーまたは組織
- Repository owner: `orange3134`
- Repository: `resoloop`
- Workflow file: `release.yml`
- Environment: `release`
- Package scope: 既存パッケージの場合は完全一致の `ResoLoop`

初回の公開時は、まだ存在しないパッケージ ID を nuget.org が完全一致で解決できません。範囲を絞った一時的な glob パターン `ResoLoop*` でポリシーを作成し、非公開リポジトリの有効化期間内に最初のバージョンを公開したあと、恒久ポリシーに切り替わったらすぐに完全一致の `ResoLoop` へ変更します。unlist/relist は無効のままにします。

GitHub リポジトリに Actions 変数 `NUGET_USER` を作成し、値にはメールアドレスではなく nuget.org のプロフィール名を設定します。非公開リポジトリの場合は、nuget.org に表示される一時的な有効化期間内に初回の公開を完了してください。

## 公開後に変更できないリリースの発行

ワールドでのローカル検証が完了し、公開を明確に決定した後に限り、リリースコミットをプッシュし、そのコミットで CI が成功したことを確認します。そのうえで、`0.2.0` のような新しい安定版の SemVer バージョンを指定して `.github/workflows/release.yml` を実行します。このワークフローでは、対象コミットの再ビルドとテスト、インストールしたツールのスモークテスト、同梱された対応ソースの検証を行ったうえで、同じバージョンを上書きできないパッケージとして nuget.org に公開し、通常の GitHub Release を作成します。

~~~powershell
gh workflow run release.yml --repo orange3134/resoloop -f version=0.2.0
~~~

一度 nuget.org に登録されたバージョンは決して再利用しないでください。パッケージの内容を変更したときは新しいバージョンを使います。パッケージの公開には成功したものの GitHub Release の作成に失敗した場合は、パッケージを再公開せず、GitHub Release だけを別途修復します。

## 利用者側での確認

公開後:

~~~powershell
dotnet tool install --global ResoLoop --version 0.2.0
resoloop --version
resoloop init MyResoniteProject
~~~
