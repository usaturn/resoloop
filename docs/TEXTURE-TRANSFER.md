[English](TEXTURE-TRANSFER.md)｜[日本語](TEXTURE-TRANSFER.ja.md)

# Texture transfer method (textureTransfer)

Resonite opens texture and audio assets as files on Resonite's own host (`ImportTexture2DFile`). Meshes are not affected because the CLI sends their contents. In setups where the CLI and Resonite do not share a file system (Resonite on Windows with a Dev Container on WSL2, or a separate PC), Resonite cannot open the CLI-side path (for example `/workspaces/...`), and an apply that includes a new texture fails. Resonite reports the failure for a path it cannot open after about 50 seconds, so with the default request timeout (30 seconds) the result is `REQUEST_TIMEOUT`.

When `textureTransfer` is set to `data`, the CLI decodes the image and sends the RGBA 8-bit pixels with `ImportTexture2DRawData`. This does not depend on whether Resonite can read the path.

## Configuration

| Where | Value |
| --- | --- |
| CLI | `--texture-transfer file\|data` |
| Environment variable | `RESOLOOP_TEXTURE_TRANSFER` |
| `.resoloop.json`, `~/.resoloop/config.json` | `"textureTransfer": "data"` |

The default is `file`. The precedence is the same as for other settings (CLI > environment variable > `.resoloop.json` > user settings), and `configSources` in `--verbose` shows where the value came from. A value other than `file` or `data` stops with `INVALID_TEXTURE_TRANSFER` (exit code 2 for a CLI value, 3 for an environment variable or configuration file value).

~~~bash
resoloop diff content/prop-v1/model.apply.json --state .resoloop/state/prop.json --texture-transfer data --json
resoloop apply content/prop-v1/model.apply.json --state .resoloop/state/prop.json --texture-transfer data --json
~~~

## How `data` works

- It applies to assets whose kind is `texture` (`texture2d`) and that this apply imports (`create` in plan/diff). Assets with URIs such as `resdb:` and assets that are already imported and unchanged behave as before
- In addition to PNG, JPEG, BMP, TGA, GIF (first frame) and PSD, it can read still WebP (lossless, lossy, with alpha), single-page 8-bit RGB/RGBA TIFF, and SDR AVIF (with alpha). The added formats are identified from the file contents. TIFF is supported for images whose pixel format (PhotometricInterpretation) is RGB, with compression methods within what the bundled decoder can handle. JPEG-compressed TIFF whose pixel format is YCbCr is not supported.
- Pixels are sent as RGBA8 starting from the top row, and images without alpha become opaque. 16-bit PNG and supported high-bit-depth SDR AVIF are converted to 8 bits. As before, the EXIF orientation of JPEG is not applied. The color profile during transfer is sRGB. ICC profiles and wide color gamut are not preserved, and no custom color correction is performed.
- plan/diff and apply check the format and metadata of new and changed images before importing them. An unsupported image stops with `ASSET_TEXTURE_UNDECODABLE` (exit code 6) before the world is changed, and `context` contains the asset key (`asset`), the path (`source`) and the reason (`reason`). The reason is `unknown-format` for an unsupported format, `animation` for a WebP/AVIF animation, `multi-page` for a multi-page TIFF, `unsupported-tiff` for an unsupported TIFF pixel format, and `hdr` for Radiance HDR or an AVIF identified as PQ/HLG. When the metadata of an added format cannot be read, it is `invalid-header`, and when the bundled decoder cannot start, it is `decoder-unavailable`.
- Corrupted pixel data may be discovered during decoding at import time (`decode-failed`). Images are decoded one at a time. You can export the needed frame to an 8-bit PNG, or use `file` if Resonite can open the same file.
- Audio is imported by file path even with `data`. When there is newly imported audio, plan/diff emits the warning `ASSET_AUDIO_FILE_TRANSFER` (it can fail with Resonite on a different host)
- Whether an asset is already imported is determined, as before, by the SHA-256 of the image file computed on the CLI side (`sourceHash` in state). Switching between `file` and `data` does not re-import unchanged images

## Guidance on `file` failures

When a texture import with `file` fails with `REQUEST_TIMEOUT`, or with `ASSET_IMPORT_FAILED` for a path that cannot be found (the Resonite error contains `DirectoryNotFoundException` or `FileNotFoundException`), the first entry of `suggestions` contains guidance for `--texture-transfer data`, and `context` contains the asset key (`asset`) and the CLI path (`source`). The error code and exit code do not change. Do not repeat the same apply; check your setup.

## Comparison on real hardware (2026-10-26)

We compared by connecting from the CLI in a Dev Container on WSL2 to Resonite 2026.9.18.82 / ResoniteLink 0.13.1 (Windows 11). For `file`, we passed a path readable from Resonite (`\\wsl.localhost\...`) directly. An image of 256×256 flat-color blocks was displayed full-screen with `StaticTexture2D` (`Uncompressed=true`) and a UIX Image, captured, and its pixels were compared with a `file` capture of the same image. The baseline is the difference between two captures of the same `file` image (capture noise).

| Image | Settings | Difference between `data` and `file` |
| --- | --- | --- |
| sRGB color PNG | Default | Same as noise (mean 0.13, noise 0.13) |
| PNG with alpha (255/192/128/64) | Default | Same as noise |
| Normal map PNG | `IsNormalMap=true` | Same as noise |
| Gray step PNG for data | `PreferredProfile=Linear` | Same as noise |
| Palette PNG, grayscale PNG | Default | Same as noise |
| 16bit RGB PNG | Default | Mean 0.30 (noise 0.13). Difference from rounding to 8bit |
| JPEG with EXIF orientation 6 | Default | Same as noise. Sending pixels rotated by the EXIF orientation differs greatly (mean 99.9), so Resonite's `file` does not apply the orientation |
| 64×64 noise (RGB, RGBA), magnified with `FilterMode=Point` | Default | Same as noise (mean 0.86, noise 0.85) |

- `colorProfile`: Sending the same pixels unspecified, as `sRGB` and as `Linear` produced the same asset URL (content hash) for all three, and the appearance was the same as `file`. Because it does not affect the imported asset in this version, we send `sRGB` explicitly, the same as the image file. Color space handling is determined, as before, by `PreferredProfile` of `StaticTexture2D`
- Storage format: Assets imported with `data` came back as `local://…/….webp`, and PNG with `file` as `local://…/….png`. Even with magnified noise, the pixels displayed the same as `file`, and no degradation was seen
- Size (images containing noise; on the same PC, via WSL2):

| Size | Decode | `data` import | `file` import |
| --- | --- | --- | --- |
| 2048² (16 MiB of pixels) | 0.23 s | 2.7 s | 0.74 s |
| 4096² (64 MiB of pixels) | 0.77 s | 12.4 s | 5.8 s |

Both fit within the default request timeout (30 seconds) and did not fail on WebSocket send. Because `data` decodes and sends pixels one image at a time, the CLI holds only one image's pixels at a time. The time grows faster than the amount of pixels (about 4.6 times for 4 times), so 8192² images or slow links to a separate PC may exceed 30 seconds. When a `data` import results in `REQUEST_TIMEOUT`, `context` contains the asset key (`asset`) and the path (`source`), and the first entry of `suggestions` contains guidance to extend `--timeout` (`RESOLOOP_TIMEOUT_SECONDS`), together with the pixel size.

## Acceptance on real hardware (2026-10-26)

From the CLI in a Dev Container on WSL2, we applied a real bundle exported from Blender (mesh 10, texture 14) to a new world in Resonite on Windows (same version).

| Step | Result |
| --- | --- |
| apply with `file` (default) | `REQUEST_TIMEOUT` after 30 seconds (exit code 8). 0 Slots and Components created. Guidance for `--texture-transfer data` at the top of `suggestions` |
| apply with `--texture-transfer data` | Succeeded (about 20 seconds). Imported 24 assets and created 49 Slots and 58 Components. Textures displayed correctly |
| diff again (with both `data` and `file`) | 0 changes (131 no-ops) |
| Save the world, reopen the saved world, and diff | 0 changes. All 24 assets were judged as "URL moved to resdb by saving". The texture's `StaticTexture2D.URL` changed from `local://…/….webp` to `resdb:///….webp`, and the display was the same |
| apply after reopening | Succeeded with 0 writes, and recorded the `resdb:///` URLs in state. diff again showed 0 changes |

The apply right after reopening stopped once with `STABLE_COMPONENT_AMBIGUOUS` (`reason: saved-id-not-found`, no changes). The connection ID recorded in state (`4` in the world before reopening) happened to match the connection ID of the fifth connection in the reopened world (`4`), so it was judged to be the same session. ResoniteLink connection IDs count from 0 per world. After inserting one more connection, the IDs shifted and it succeeded as described above. This is existing behavior unrelated to the transfer method.
