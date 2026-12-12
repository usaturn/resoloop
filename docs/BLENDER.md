[English](BLENDER.md)｜[日本語](BLENDER.ja.md)

# Blender → Resonite

Build the shapes Blender is good at with background Python processing, and connect them to the existing validate/diff/apply flow. In a new project, `resoloop init` also installs `resonite-blender`. In an existing project, check the differences with `skills sync --check` from the same build, then run `skills sync --update`. Skills the user has edited are not overwritten.

## Detection and execution

`resoloop blender find --json` looks for an existing executable in the following order and runs `--version`.

1. `--blender-executable` → `RESOLOOP_BLENDER_EXECUTABLE` → the project's `blenderExecutable` → user settings.
2. PATH.
3. Version-specific folders under Blender Foundation in Program Files / Program Files (x86) / LocalAppData/Programs, and Blender folders. Within each root, versions are searched in descending order.
4. Windows App Paths / Uninstall InstallLocation (HKCU/HKLM, 32/64-bit).

It does not recursively search all drives or modify PATH. Specify separate Steam libraries, portable builds, and custom folders explicitly. If an explicit path is invalid, it returns `BLENDER_PATH_INVALID` without falling back to another version. If nothing is found, it returns `BLENDER_NOT_FOUND`. If an installation is needed, the agent asks the user for permission.

~~~powershell
resoloop blender find --blender-executable 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe' --json
resoloop blender run examples/blender/build_prop.py --arg=artifacts/blender/prop.blend --json
resoloop blender export artifacts/blender/prop.blend --output content/prop-v1 --name Prop --parent VERIFIED_PARENT --json
~~~

The authoring script in this example is included in the repository. When using the global tool, specify a script from your own project. `blender run` can load a file first with `--blend FILE.blend`, and can pass values to Python by repeating `--arg=VALUE`. The execution order is `--background --factory-startup --disable-autoexec [FILE] --python-exit-code 1 --python SCRIPT -- ARGS`. Explicitly specified Python has normal file-operation permissions. A Python exception / non-zero exit is `BLENDER_FAILED`, and a startup failure is `BLENDER_START_FAILED`. With `--json`, Blender logs are stored in the result and are not mixed into the JSON output. `--command-timeout` / cancellation stops the process tree.

## Output and supported scope

Specify a new output directory. An existing directory stops with `BLENDER_OUTPUT_EXISTS`. It generates `model.apply.json`, `*.mesh.json`, PNG textures, and `report.json`. It does not modify the `.blend` and does not render. Do not apply a failed bundle; redo it with a new output destination.

N-gons with UVs are triangulated on a temporary mesh before tangents are computed, so there is no need to add a Triangulate modifier as a workaround. The correspondence of UVs, corner normals, colors, and materials is preserved. In Blender 5, tangent computation can invalidate references to UV layers, so before computing, the order with the names and the render-active layer first is recorded, and after computing, the layers are re-acquired by name. UV coordinates and channel order are preserved. For a bundle whose UVs were corrupted by an unfixed version, do not edit the JSON directly; re-export from the original `.blend` to a new output directory. Images are saved to PNG from the current pixel buffer without using `Image.copy()`. Only when the buffer is missing does it try to recover from the save location recorded by the image, and it issues a warning. Lost unsaved pixels cannot be restored, and the error shows the image name, path, and remedy.

When authoring, save the images, reload/pack them while keeping the color space as needed, then save the `.blend`, and check the images by reopening it. Set Non-Color before writing normal / data map pixels. If you add materials or images to the apply after output, `report.json` is not updated automatically, so recount the resource usage in the final delivery report.

| Data | Processing |
| --- | --- |
| Mesh | Visible static Mesh. Triangulates evaluated modifiers and creates stable keys from names |
| Coordinates | Bakes in world transform and scene unit scale, (x,y,z) → (x,z,y) metres. Keeps normals, tangents, and front/back faces consistent |
| UV / normals | Preserves per-corner seams and hard edges. Render-active UV becomes index 0; the rest are also saved |
| Color / tangents | Saves the active vertex color, and tangents with their sign. A shader for displaying vertex colors is set up separately |
| Material | Matches submeshes in used-material order with the renderer's Materials. Common materials/images use shared providers |
| PBS_Metallic | Opaque Principled base color, metallic, roughness constants, directly connected albedo/emission images, tangent-space normal images. If a Normal Map node specifies a UV name explicitly, it must match the name of the single UV of each output mesh that uses it. If left blank, the active UV is used even for meshes with multiple UVs |
| Limitations | Rigs, shape keys, animation, Geometry Nodes/instances, and arbitrary shader graphs are not converted automatically. Make static copies, realize, or bake explicitly |

`--collection NAME` limits the target. The hierarchy is flattened and the world transform is baked into each mesh. Set the shared origin intentionally on the Blender side. Unsupported inputs in the shader graph, mapping transforms, transparency, and the like are not silently discarded but become errors. Detailed conditions and the VR authoring policy are in [resonite-blender SKILL.md](../skills/codex/resonite-blender/SKILL.md).

With `--preserve-hierarchy`, local mesh coordinates, origins, and parent-child transforms are preserved. Hidden parents are also kept as transform Slots to the extent needed, and shear or singular transforms require explicit static processing. Animation itself is not exported. Images/materials in new output are placed in individual Slots under `Blender_Providers`, and are identified by name and path even when reconnected mid-wiring. For revisions to older bundles, `--legacy-root-providers` keeps the old layout; always check placement mode changes with diff.

~~~powershell
resoloop blender export artifacts/prop.blend --output content/prop-v2 --name Prop --parent VERIFIED_PARENT --preserve-hierarchy --pack-pbr --json
~~~

`--pack-pbr` is packing limited to Non-Color still images directly connected to Metallic / Roughness (grayscale Color or Alpha, same dimensions, active UV, Flat/Repeat/Linear sampling). It generates a PNG with R=metallic, G=1, B=0, A=1−roughness, and sets `PreferredProfile=Linear` explicitly. Unconnected inputs use constants; it does not bake arbitrary graphs or resample automatically. Keep unused editing images, in addition to the pack, with a fake user or similar, and check by reopening the blend.

## Import

ResoniteLink 0.13.1 provides asset APIs for meshes and images, not a GLB/FBX import API for whole scenes. For meshes, the stored ImportMeshJSON is inspected, and data with uniform static attributes is converted to `ImportMeshRawData` inside the adapter before sending. This works around the problem where UV input through the JSON API results in `UV channel 0 is already configured with 0 dimensions` on a real instance, and also reduces the send size. The previous JSON path is kept for data that cannot be converted losslessly, such as bones and blendshapes.

By default, images use `ImportTexture2DFile`, which reads the file from the Resonite host side, so normally run on the same PC. When connecting to Resonite on another PC or outside a container, either use `--texture-transfer data` to send pixels decoded by the CLI with `ImportTexture2DRawData`, use a shared location readable at the same absolute path by both the CLI's hash computation and Resonite's import, or run the CLI on the host side too. See [Texture transfer modes](TEXTURE-TRANSFER.md). A mesh asset URL alone is not displayed; StaticMesh / StaticTexture2D / material / MeshRenderer connections are also needed. The bundle's apply describes these connections. Blender's linear socket colors are converted to the sRGB values used by the CLI's colorX tuple, and sRGB images do not get a double gamma conversion.

~~~powershell
resoloop type describe FrooxEngine.StaticMesh --json
resoloop type describe FrooxEngine.StaticTexture2D --json
resoloop type describe FrooxEngine.StaticTexture2D --member PreferredProfile --json
resoloop type describe FrooxEngine.PBS_Metallic --json
resoloop type describe FrooxEngine.MeshRenderer --json
resoloop validate content/prop-v1/model.apply.json --json
resoloop validate content/prop-v1/model.apply.json --strict --json
resoloop diff content/prop-v1/model.apply.json --state .resoloop/state/prop.json --changes-only --json
resoloop apply content/prop-v1/model.apply.json --state .resoloop/state/prop.json --json
resoloop inspect '$slot:root' --state .resoloop/state/prop.json --depth 2 --members --json
~~~

When revising, keep ownership and names, and specify the same state. Only assets changed according to the source hash are imported. Treat returned `local://` / `resdb://` as they are, and distinguish them from completion of persistent storage or distribution. Check appearance with a small capture in Resonite. Use an asymmetric color layout to check UVs, and also check face orientation, shading, and physical size.

When using roughness images or ORM, repack them for base PBS_Metallic as R=metallic, G=occlusion or height, A=1−roughness, and connect them with apply to the provider/member confirmed via Reflection. Distinguish the linear profile for data maps, sRGB for color images, and the handling of OpenGL normals. Other material types may have different channel conventions. See [Resonite channel packing](https://wiki.resonite.com/Channel_Packing) and [PBS_Metallic](https://wiki.resonite.com/PBS_Metallic).

For enums, the `--member PreferredProfile` shown above gets the type including its assembly and the values. When auditing external references, check `externalRoleCandidates`, investigate the reference target, and then explicitly allow a fully qualified `Type:MemberPath` or session-scoped `ComponentID:MemberPath`. `unmatchedExternalRoles` is a hint that the specification is wrong. Do not unconditionally allow all `_shader`.

Check appearance at three levels: the silhouette at long range, structure and material differences at mid range, and wear and wood grain at close range. Use smooth normals on curved surfaces and intentional hard edges appropriately, and check both the triangle count and the vertex count after attribute splits. See also [Pirate ship test improvement plan and verification record](BLENDER-FEEDBACK.md).

The authoring policy is to first meet the required level of shape and material completeness, then tune the load. Do not push a large hero model toward a low budget meant for small props; you can use sufficient geometry for mechanisms, joints, and other details that matter up close. Do not uniformly minimize the number of materials or image dimensions either. Numeric warnings from export are not limits or reduction orders. Remove invisible and duplicate waste, and optimize while preserving appearance in light of distance, number of simultaneous placements, and measured load. [Tank test evaluation and improvement plan](TANK-FEEDBACK.md) summarizes the reasons for the instruction changes and the priorities for CLI improvements.

## Verification

The normal `dotnet test ResoLoop.slnx --no-build` does not launch Blender or Resonite. Real-instance round trips are opt-in as follows. If Blender is not found, the test fails, and it does not install anything on its own.

Real-Blender regression tests without Resonite are run with `resoloop blender run tests/blender/test_export.py --arg=src/RLoop.ResoniteLink/blender_export.py --json`. They check UV coordinates after tangent computation for triangles, quads, and n-gons, render-active order with multiple UVs, corner coordinates on both sides of UV seams, and that the original mesh's UVs are unchanged. They also check vertex colors, mirroring / non-uniform scale, consistency between normals and faces, normal PNGs, and failure on unsupported shaders. For Normal Map, they check export with a single UV name after GLB import, rejection of unsupported inputs when a UV name is specified explicitly, and validation of the UV name on each output mesh that uses a shared material. The process test for Python exceptions and cancellation can be run with `RESOLOOP_RUN_BLENDER_TESTS=1` set, via `dotnet test tests/RLoop.Tests --no-build --filter FullyQualifiedName~BackgroundProcessReportsPythonFailureAndCancels`.

In addition, they check n-gon tangent generation with the original mesh unchanged, retention of the latest pixels for generated / dirty images, reopening of a saved blend, and diagnostics for missing images. Image buffer handling was confirmed against the [Blender Image API](https://docs.blender.org/api/5.2/bpy.types.Image.html) and the RNA of the runtime environment.

~~~powershell
$env:RESOLOOP_RUN_INTEGRATION='1'
$env:RESOLOOP_RUN_BLENDER_TESTS='1'
$env:RESONITE_LINK_URL='ws://localhost:<current-port>'
# Optional: check the actual appearance at 640x480. The photo is also kept in the Pictures folder.
$env:RESOLOOP_BLENDER_CAPTURE_FILE=Join-Path (Get-Location) 'artifacts/blender-check.jpg'
dotnet test tests/RLoop.IntegrationTests --no-build --filter FullyQualifiedName~BlenderIntegrationTests
~~~

It imports only under dedicated `ResoLoop_Test_Blender_*` Slots, and in a finally block re-checks and deletes the same Slot. Session FPS is not used to evaluate a single model, and is not counted among unfinished verification items either, because the effects of user count, other items, and edits or processing running in the world cannot be separated out. Record the resource usage attributable to that model: triangle count, expanded vertices, meshes / materials / draw sections, image dimensions and approximate size, and added lights or driving Components. These are not measured frame times or measured draw-call values. Checks on a real instance of appearance, structure, and required behavior continue to be done.

API sources: [pinned ResoniteLink source](https://github.com/Yellow-Dog-Man/ResoniteLink/tree/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/Models/Assets/Mesh), [Blender command-line arguments](https://docs.blender.org/manual/en/latest/advanced/command_line/arguments.html). Version-dependent Blender APIs are also confirmed with the runtime environment's RNA and `--help`.
