[English](TEXTURE-TRANSFER.md)｜[日本語](TEXTURE-TRANSFER.ja.md)

# テクスチャの転送方式（textureTransfer）

ResoniteはテクスチャとオーディオのアセットをResonite自身のホスト上でファイルとして開きます（`ImportTexture2DFile`）。メッシュはCLIが内容を送るため影響を受けません。CLIとResoniteがファイルシステムを共有しない構成（WindowsのResoniteとWSL2上のDev Container、または別PC）では、CLI側のパス（例: `/workspaces/...`）をResoniteが開けず、新規テクスチャを含むapplyが失敗します。Resoniteはパスを開けない場合の失敗を約50秒後に返すため、既定の要求タイムアウト（30秒）では`REQUEST_TIMEOUT`になります。

`textureTransfer`を`data`にすると、CLIが画像をデコードし、RGBA 8bitの画素を`ImportTexture2DRawData`で送ります。Resoniteからパスを読み取れるかどうかに左右されません。

## 設定

| 指定 | 値 |
| --- | --- |
| CLI | `--texture-transfer file\|data` |
| 環境変数 | `RESOLOOP_TEXTURE_TRANSFER` |
| `.resoloop.json`、`~/.resoloop/config.json` | `"textureTransfer": "data"` |

既定は`file`です。優先順位はほかの設定と同じ（CLI > 環境変数 > `.resoloop.json` > ユーザー設定）で、`--verbose`の`configSources`に設定元が表示されます。`file`・`data`以外の値を指定すると`INVALID_TEXTURE_TRANSFER`で停止します（CLIの値は終了コード2、環境変数・設定ファイルの値は3）。

~~~bash
resoloop diff content/prop-v1/model.apply.json --state .resoloop/state/prop.json --texture-transfer data --json
resoloop apply content/prop-v1/model.apply.json --state .resoloop/state/prop.json --texture-transfer data --json
~~~

## `data`の動作

- 対象は、kindが`texture`（`texture2d`）で、このapplyで取り込む（plan/diffの`create`）アセットです。`resdb:`などのURIを持つアセットや、取り込み済みで変更のないアセットは従来どおりです。
- PNG・JPEG・BMP・TGA・GIF（先頭フレーム）・PSDに加え、静止画のWebP（可逆・非可逆、アルファ付き）、単一ページの8ビットRGB/RGBA TIFF、SDRのAVIF（アルファ付き）を読み込めます。追加形式はファイルの内容から識別します。TIFFは画素形式（PhotometricInterpretation）がRGBの画像に対応し、圧縮方式は同梱デコーダーが扱える範囲です。JPEG圧縮TIFFでも画素形式がYCbCrのものは対象外です。
- 画素は上の行からRGBA8で送り、アルファがない画像は不透明になります。16ビットPNGおよび対応している高ビット深度のSDR AVIFは、8ビットに変換します。JPEGのEXIFの向きは従来どおり反映しません。転送時の色プロファイルはsRGBです。ICCプロファイルや広色域の保持、独自の色補正は行いません。
- plan/diffとapplyは、新規または変更された画像の形式とメタデータを取り込み前に検査します。対象外の画像がある場合は、ワールドを変更する前に`ASSET_TEXTURE_UNDECODABLE`（終了コード6）で停止し、`context`にアセットキー（`asset`）、パス（`source`）、理由（`reason`）が入ります。理由は、未対応形式が`unknown-format`、WebP/AVIFのアニメーションが`animation`、複数ページTIFFが`multi-page`、対象外のTIFF画素形式が`unsupported-tiff`、Radiance HDRやPQ/HLGと識別されたAVIFが`hdr`です。追加形式のメタデータを読み取れないときは`invalid-header`、同梱デコーダーが起動できないときは`decoder-unavailable`です。
- 画素データの破損は取り込み時のデコードで判明することがあります（`decode-failed`）。画像は1枚ずつデコードします。必要なフレームを8ビットPNGに書き出すか、Resoniteから同じファイルを開ける場合は`file`を使えます。
- オーディオは`data`でもファイルパスで取り込みます。新規に取り込むオーディオがあると、plan/diffが警告`ASSET_AUDIO_FILE_TRANSFER`を出します（別ホストのResoniteでは失敗する可能性があります）。
- 取り込み済みかどうかは、従来どおりCLI側で計算した画像ファイルのSHA-256（stateの`sourceHash`）で判定します。`file`と`data`を切り替えても、変更のない画像は取り込み直しません。

## `file` 失敗時の案内

`file`でのテクスチャ取り込みが`REQUEST_TIMEOUT`、またはパスが見つからないことによる`ASSET_IMPORT_FAILED`（Resoniteのエラーに`DirectoryNotFoundException`または`FileNotFoundException`が含まれる場合）で失敗すると、`suggestions`の先頭に`--texture-transfer data`の案内が入り、`context`にアセットキー（`asset`）とCLI側のパス（`source`）が含まれます。エラーコードと終了コードは変わりません。同じapplyを繰り返さず、構成を確認してください。

## 実機での比較（2026-10-26）

Resonite 2026.9.18.82 / ResoniteLink 0.13.1（Windows 11）に、WSL2上のDev Container内のCLIから接続して比較しました。`file`ではResoniteから読み取れるパス（`\\wsl.localhost\...`）を直接渡しました。256×256の単色ブロックを並べた画像を、`StaticTexture2D`（`Uncompressed=true`）とUIXのImageで画面いっぱいに表示して撮影し、同じ画像を`file`で取り込んで撮影した画像と画素を比較しました。同じ`file`画像を2回撮影した際の差（撮影ノイズ）を基準にしています。

| 画像 | 設定 | `data`と`file`の差 |
| --- | --- | --- |
| sRGBのカラーPNG | 既定 | ノイズと同じ（平均0.13、ノイズ0.13） |
| アルファ付きPNG（255/192/128/64） | 既定 | ノイズと同じ |
| ノーマルマップPNG | `IsNormalMap=true` | ノイズと同じ |
| データ用のグレー階調PNG | `PreferredProfile=Linear` | ノイズと同じ |
| パレットPNG、グレースケールPNG | 既定 | ノイズと同じ |
| 16bit RGB PNG | 既定 | 平均0.30（ノイズ0.13）。8bitへの丸めによる差 |
| EXIFの向き6のJPEG | 既定 | ノイズと同じ。EXIFの向きに合わせて回転した画素を送ると大きく異なる（平均99.9）ため、Resoniteの`file`は向きを反映しません |
| 64×64のノイズ（RGB・RGBA）、`FilterMode=Point`で拡大 | 既定 | ノイズと同じ（平均0.86、ノイズ0.85） |

- `colorProfile`: 同じ画素を未指定・`sRGB`・`Linear`で送ると、3つとも同じアセットURL（内容のハッシュ）になり、見た目は`file`と同じでした。このバージョンでは取り込んだアセットに影響しないため、画像ファイルと同じ`sRGB`を明示して送ります。色空間の扱いは従来どおり`StaticTexture2D`の`PreferredProfile`で決まります。
- 保存形式: `data`で取り込んだアセットは`local://…/….webp`、`file`で取り込んだPNGは`local://…/….png`として返りました。拡大したノイズでも画素は`file`と同じに表示され、劣化は見られませんでした。
- サイズ（ノイズを含む画像。同じPC上、WSL2経由）:

| サイズ | デコード | `data`の取り込み | `file`の取り込み |
| --- | --- | --- | --- |
| 2048²（画素16 MiB） | 0.23秒 | 2.7秒 | 0.74秒 |
| 4096²（画素64 MiB） | 0.77秒 | 12.4秒 | 5.8秒 |

どちらも既定の要求タイムアウト（30秒）に収まり、WebSocketの送信で失敗しませんでした。`data`は画素を1枚ずつデコードして送るため、CLIが一度に保持するのは1枚分の画素だけです。所要時間は画素量の増加以上に伸びるため（4倍で約4.6倍）、8192²の画像や別PCへの遅い回線では30秒を超えることがあります。`data`での取り込みが`REQUEST_TIMEOUT`になると、`context`にアセットキー（`asset`）とパス（`source`）が入り、`suggestions`の先頭に`--timeout`（`RESOLOOP_TIMEOUT_SECONDS`）を延ばす案内が画素サイズとともに含まれます。

## 実機での受け入れ確認（2026-10-26）

WSL2上のDev Container内のCLIから、WindowsのResonite（同じバージョン）の新しいワールドへ、Blenderから書き出した実際のバンドル（メッシュ10、テクスチャ14）をapplyしました。

| 手順 | 結果 |
| --- | --- |
| `file`（既定）でapply | 30秒で`REQUEST_TIMEOUT`（終了コード8）。Slot・Componentの作成は0件。`suggestions`の先頭に`--texture-transfer data`の案内 |
| `--texture-transfer data`でapply | 成功（約20秒）。アセット24件を取り込み、Slot 49・Component 58を作成。テクスチャは正しく表示されました |
| もう一度diff（`data`・`file`の両方） | 変更0件（no-op 131件） |
| ワールドを保存し、保存したワールドを開き直してdiff | 変更0件。アセット24件はすべて「保存でresdbに移ったURL」と判定。テクスチャの`StaticTexture2D.URL`は`local://…/….webp`から`resdb:///….webp`に変わり、表示も同じ |
| 開き直した後のapply | 書き込み0件で成功し、stateに`resdb:///`のURLを記録。もう一度diffして変更0件 |

開き直した直後のapplyは、`STABLE_COMPONENT_AMBIGUOUS`（`reason: saved-id-not-found`、変更なし）で1回停止しました。stateに記録されていた接続ID（開き直す前のワールドの`4`）と、開き直したワールドで5回目に接続した際の接続ID（`4`）が偶然一致し、同じセッションと判定されたためです。ResoniteLinkの接続IDはワールドごとに0から採番されます。接続を1回挟むとIDがずれ、上記のとおり成功しました。これは転送方式とは無関係な既存の挙動です。
