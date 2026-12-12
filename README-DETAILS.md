[English](README-DETAILS.md)｜[日本語](README-DETAILS.ja.md)

# resoloop detailed reference

For the human-oriented overview and installation steps, see the [English README](README.md) / [日本語 README](README_JA.md). This document collects agent-oriented operating procedures, command specifications, declarative apply, import and offline analysis, Flux-SDK, design, and limitations.

resoloop is a non-interactive CLI that lets AI agents such as Codex and Claude Code operate Resonite through the loop of

observe → implement → apply → verify → analyze → fix

It does not simply expose ResoniteLink; it maps it onto stable concepts: Slot, Component, member, and runtime type. v0.1 implements project initialization and diagnostics, connection, Hierarchy/search/inspection, Slot and Component CRUD, Reflection, reusable JSON apply, scene/test artifacts, safe diff convergence, Flux-SDK build/hot deploy, and log tail.

## Agent reading guide

- [Reflection metadata and caching](#reflection-metadata-and-caching)
- [Declarative apply and recovery](#declarative-apply)
- [Existing content import](#existing-content-import)
- [Offline bundle analysis](#offline-bundle-analysis)
- [Declaration scaffolding and Canvas framing](#declaration-scaffolding-and-canvas-framing)
- [UIX authoring](#uix-authoring)
- [Flux-SDK](#flux-sdk)
- [Known limitations](#known-limitations)

## Architecture

~~~text
Agent / Codex Skills
        │
        ▼
   RLoop.Cli ───────► RLoop.Flux ─────► flux-sdk / FluxSDK.Core
        │
        ▼
   RLoop.Core (models, workflows, IResoniteClient)
        │
        ▼
   RLoop.ResoniteLink (0.13.1 adapter)
        │
        ▼
   ResoniteLink WebSocket ─────────────► Resonite
~~~

The ResoniteLink dependency is isolated in the Adapter. Upper layers do not depend on the official library's raw JSON or types. The Flux-SDK compiler is not reimplemented; resoloop uses its CLI and the official programmatic API.

## Requirements

- Windows 10/11
- .NET SDK 10
- ResoniteLink enabled in the target Resonite world
- Flux-SDK 1.9 recommended when using ProtoFlux
- Resonite managed DLL directory for Flux Reflection

Decompiling Resonite itself is not a required dependency for building or running.

## Installation

0.1.0 is a regular version without a Preview label. It can be installed from NuGet. To build from source, use the steps below.

~~~powershell
dotnet tool install --global ResoLoop --version 0.2.0
resoloop --version
~~~

Updating a regular version:

~~~powershell
dotnet tool update --global ResoLoop --version 0.2.0
~~~

For release automation and nuget.org Trusted Publishing setup, see [docs/RELEASING.md](docs/RELEASING.md).

To verify and create a package from source:

~~~powershell
dotnet build ResoLoop.slnx -c Release
dotnet test ResoLoop.slnx -c Release --no-build
dotnet pack src/RLoop.Cli/RLoop.Cli.csproj -c Release --no-build -o artifacts
dotnet tool update --global --source .\artifacts ResoLoop --version 0.2.0
~~~

During development you can also run it as follows.

~~~powershell
dotnet run --project src/RLoop.Cli -- help
~~~

## ResoniteLink configuration

preview.13 includes [ResoniteLink session discovery](docs/DISCOVERY.md). `resoloop discover --json` retrieves candidates, and `resoloop status --url auto --json` connects to a unique candidate. If there are several, select one with `--session 'exact name or ID'`. It listens for UDP announcements for 12 seconds by default and does not scan ports. The normal URL configuration precedence is preserved.

To specify it manually, set the current port shown in Resonite. The port changes on every launch, so it is not hard-coded.

~~~powershell
$env:RESONITE_LINK_URL="ws://localhost:12449"
resoloop status --json
~~~

Configuration precedence:

1. CLI: --url, --timeout, --command-timeout, --library-path, --texture-transfer
2. Environment variables: RESONITE_LINK_URL, RESOLOOP_TIMEOUT_SECONDS, RESOLOOP_COMMAND_TIMEOUT_SECONDS, RESOLOOP_FLUX_EXECUTABLE, RESONITE_MANAGED_DATA_PATH, RESOLOOP_TEXTURE_TRANSFER
3. The first .resoloop.json found walking up from the current directory
4. %USERPROFILE%\.resoloop\config.json

If there is no URL, RESONITE_LINK_URL_MISSING is returned. A configuration example is [examples/resoloop.example.json](examples/resoloop.example.json).

## Quick start

Steps to start your own project from scratch are in [docs/QUICKSTART.md](docs/QUICKSTART.md). For the planned implementation order, see [docs/ROADMAP.md](docs/ROADMAP.md).

~~~powershell
resoloop init MyResoniteProject
Set-Location MyResoniteProject
resoloop skills sync --check
$env:RESONITE_LINK_URL="ws://localhost:<current-port>"
resoloop doctor
resoloop validate content/main.json --json
resoloop plan content/main.json --json
resoloop apply content/main.json --json
~~~

From AI agents, use --json as the standard.

~~~powershell
resoloop status --json
resoloop hierarchy --depth 2 --json
resoloop find --name Cube --json
resoloop inspect Root/MyObject --members --json
resoloop find --name Status --under Root/ResoLoop_Test_Game --direct-children --json
resoloop inspect Root/ResoLoop_Test_Game --component Slider --member SnapPositions --depth 4 --json
resoloop type search Grabbable --json
resoloop type describe FrooxEngine.Grabbable --json
resoloop type describe FrooxEngine.StaticTexture2D --member PreferredProfile --json

$slot = (resoloop slot create --parent Root --name ResoLoop_Test --position 0,1.5,2 --json | ConvertFrom-Json).data.id
$component = (resoloop component add $slot FrooxEngine.Grabbable --set Scalable=true --json | ConvertFrom-Json).data.id
resoloop component set $component Scalable false --json
resoloop inspect $slot --members --json
resoloop slot delete $slot --yes --json
~~~

For small observations without member payloads, you can use `resoloop hierarchy --under Root --depth 1 --include-components --summary --json`. Once you know the subtree you need, narrow `--under` to that Slot. To connect a field of a declared Slot to a native driver, use `$slot-member:crystal.Rotation`; for a Component's field, use `$member:componentKey.MemberName`, and check the driver's type before connecting. See the [declaration format](docs/DECLARATIVE.md) and [improvements from the blacksmith test](docs/BLACKSMITH-FEEDBACK.md).

When Reflection confirms that a member is a list, supported field/reference elements can be set with a JSON array. For example, to assign a material provider to a MeshRenderer:

~~~powershell
resoloop component set $renderer Materials ('["' + $materialProviderId + '"]') --json
~~~

Success output:

~~~json
{"ok":true,"data":{"id":"Reso_...","updated":true}}
~~~

Self-correctable failure output (stderr, non-zero exit code):

~~~json
{"ok":false,"error":{"code":"COMPONENT_TYPE_NOT_FOUND","message":"Component type 'Grabbabl' was not found.","context":{"query":"Grabbabl"},"suggestions":["[FrooxEngine]FrooxEngine.Grabbable"]}}
~~~

Exit codes are 2=arguments, 3=configuration, 4=connection, 5=not found, 6=validation, 7=operation, 8=timeout, 9=external tool failure.

## Command reference

| Area | Commands |
|---|---|
| Project | init, doctor |
| Connection | status, ping |
| Observe | hierarchy, find, inspect, observe |
| Existing content | import, bundle summary/tree/find/inspect/refs/extract/collect-dependencies |
| Slot | slot create, slot set, slot delete --yes |
| Component | component list/inspect/add/set/remove |
| Reflection | type search, type describe, type query, type check |
| Declarative | validate, plan/diff, apply [--prune --yes], scene summary, capture, test |
| Flux | flux status/check/build/watch/deploy/deploy-manifest |
| Diagnostics | doctor, logs |

See `resoloop help` for all options, and `resoloop help apply` / `resoloop help diff` for details relevant to avoiding accidents. The default depth of hierarchy is 2, and of find is 8. In large worlds, prefer `find --under` / `--direct-children` and `inspect --component` / `--member`, and avoid depth -1. Deletion requires --yes, and deleting Root is always refused. `connectionId` in status is diagnostic information per ResoniteLink connection. Checkpoints for generated content verify saved IDs when `worldSessionId` matches; when the world has changed or its identity cannot be confirmed, they re-resolve from the saved path and Component evidence.

## Reflection metadata and caching

With Reflection, `type query --request FILE.json --json` fetches the needed members and enum candidates in one batch. The request format can be checked with `schema describe reflection --json`. Saved type definitions are also used, without expiry, for check, diff, apply and value conversion as long as the Resonite and ResoniteLink versions and the Adapter/Core build match. A port change of a local connection does not invalidate them. `verified: true` also includes results trusted by version match, which can be distinguished by `source: version-cache` and the original observation time. `--refresh` updates from the live instance, `--cache off` queries the live instance without reading or writing the disk, and `--cache-dir DIR` specifies the storage location. Refresh when you change the MOD/DLL configuration. IDs, current values and reference targets are checked against the live environment every time. `type check --manifest FILE.json --brief --json` uses strict validation, but a duplicate check right before diff/apply is unnecessary. See [design and measured results](docs/REFLECTION-EFFICIENCY.md).

## Declarative apply

See [examples/agent-test.json](examples/agent-test.json).

~~~powershell
resoloop diff examples/agent-test.json --brief --report artifacts/plan-01.json --json
resoloop apply examples/agent-test.json --json
~~~

A nested real example including Material, furniture, lighting, ReflectionMaterial and TouchButton is [examples/house-world.json](examples/house-world.json).

~~~powershell
resoloop apply examples/house-world.json --json
~~~

Schema v1 requires `schemaVersion: "1"`, `ownership.key` and a root `slot.key` at the top level. State for each ownership is saved by default to `.resoloop/state/<ownership>.json` in the project, and intermediate progress is also checkpointed. This directory is excluded from version control by the ignore settings that `resoloop init` generates.

`children` declares a Slot hierarchy. Explicit `key`s on Slots and Components are used for re-resolution after renames, parent changes and session changes. A parent change of a stable Slot is planned/applied as an ID-preserving `relocate`, and a parent Slot change of a stable Component as creation, reference re-resolution and deletion of the old Component. Because ResoniteLink cannot delete list elements, an existing Component whose list member declared directly under `fields` has fewer elements than the live instance, and a Component whose key's declared `type` changed, are also handled as creation in the same Slot, reference re-resolution and deletion of the old Component (`recreate` in the plan). Nested lists, such as those inside a syncObject, are out of scope for this recreation, and convergence is not guaranteed even if they are declared shorter. When declaring multiple Components of the same type on the same Slot, each one needs a key. `identityFields` can specify immutable management members, and the managed reference topology is also saved to state, so even after a same-type Component is inserted, re-resolution on reconnect does not connect to the wrong one. `fields` are values converged every time; `initialFields` are values set only when a Component is newly created and do not overwrite runtime data (a re-apply that reduces the element count of a list member or changes `type` recreates the Component, so these return to their initial values). `managedFields` limits which of position/rotation/scale resoloop converges, and `preserveWorldTransform` keeps the current local transform values of an existing Slot. On a parent change, `relocationTransform: "local"` is the default; with `"world"`, a new local transform is computed from the old world transform and kept afterwards. For item roots whose runtime parent changes, such as through equipping, you can declare management Component evidence and `runtimeRelocatable: true`. When the saved path disappears, re-resolution happens only with unique evidence, and plan/apply during movement stops before mutation. The selected policy is also shown in the plan's relocate reason. When a key changes, `migrateFrom` migrates state without recreating the world object. Fields can reference `$slot:key`, `$component:key`, `$member:key.MemberName` and `$asset:key`, and forward references are also available. The old `$ref:key` is also compatible. For vector, quaternion and color, JSON array/object is canonical, and the former comma string is also accepted as compatible input.

Stable selectors can also be used with `inspect`, `slot`, `component` and `item audit`. Example: `resoloop component inspect '$component:controller' --state .resoloop/state/item.json --json`. Raw IDs are per connection; stable selectors are re-resolved to the current ID from the state's path, type, identity and reference topology.

The source after preview.10 saves an array of Slot names in checkpoint schema 2, preserving names that contain `/`, `\` or leading/trailing whitespace. An exact-specification example in PowerShell is `resoloop slot inspect 'path:["Root","A/B"," Label "]' --json`. Same-name siblings are rejected in the initial validation. Old state is migrated on the next save, but older CLI versions cannot read schema 2. The declaration schema remains `"1"`. For investigations of UIX reference switching, checkpoint conflicts and checkerboard patterns in images, see the [test14 improvement record](docs/UIX-TEST14-FEEDBACK.md).

The specifications of include, parameter/variable, prototype/instance, repeat, asset, camera and assertion are in [docs/DECLARATIVE.md](docs/DECLARATIVE.md). The house fixture was split into 3 files, and 22 boxes and 4 table legs were turned into prototypes. While keeping the expanded result of 69 Slots and 148 Components, the declaration size went from 46,178 bytes to 42,430 bytes, an 8.1% reduction.

`validate` checks schema, value shapes, keys and references without a connection; `validate --strict` checks Components/members using the runtime Reflection of the connected instance. `plan` lists create/update/no-op without changing the world. When bringing an existing root under management for the first time, confirm the exact-match target with inspect and plan, then add `--adopt` just once. It is not needed for normal re-applies when state exists.

Stable selectors written in `initialFields` also become Component matching conditions for the checkpoint. If another Component changes the reference target at runtime, declare only the wiring of the driving source. When the confirmed driving source and the receiving reference are in the same declaration, strict validation, diff and apply stop before making changes. When removing reference conditions from an old checkpoint, confirm with diff that the existing Component can be reused before running apply. `observe` and Flux binding use the checkpoint updated by apply.

~~~powershell
resoloop plan content/main.json --json
resoloop diff content/main.json --changes-only --json
resoloop diff content/main.json --deletes-only --json
resoloop apply content/main.json --profile --json
resoloop diff content/main.json --json
resoloop scene summary content/main.json --output artifacts/scene.json --json
resoloop capture content/main.json --camera main --output artifacts/main.svg --json
resoloop capture content/main.json --camera main --output artifacts/main.jpg --json
resoloop test content/main.json --json
~~~

The final JSON of apply goes to stdout and progress to stderr. The plan/diff JSON always separates all changes into the `changes` array, and `--changes-only` / `--creates-only` / `--deletes-only` / `--summary` only narrow the displayed amount of `operations`. `--prune --yes` consolidates the subtree under a stale parent Slot into a single parent deletion. Use `--ndjson-progress` if you need machine-readable progress, and `--quiet` to suppress the display. `--timeout` is the deadline for each ResoniteLink request, and `--command-timeout` the deadline for the whole command. When interrupted by Ctrl+C or a deadline, the state file and number of completed items are reported, and the same apply can resume.

### Generated-content labels

Work roots generated by resoloop automatically get `FrooxEngine.AI_GeneratedContent`, with the running tool name and version recorded in `Source` (example: `[resoloop 0.1.0]`). Portable and equippable roots in the declaration tree get the same tag.

### Saved assets and Component recovery

After a world is saved and reloaded, the `resdb:///` URLs of imported assets are kept when the `$asset:` declarations recorded in the state's `assetFields` match. If an old state without such records cannot confirm the correspondence, apply stops with `APPLY_ASSET_MIGRATION_UNVERIFIED` before making changes. Confirm the actual asset, explicitly set a verified storage URI (example: `"source": "resdb:///…"`) in the manifest's asset source, and then rerun `diff`. Do not guess the correspondence from changed declarations alone, and do not delete state to bypass the check. Evidence of the old asset correspondence is invalidated before writing fields. If a write is interrupted, the checkpoint is kept; rerun with the same manifest.

If the saved Component ID disappears and another same-type Component remains, plan/apply stops with `STABLE_COMPONENT_AMBIGUOUS` before mutation when the world session matches or when the world session is unknown and the observed Slot ID is unchanged. It never adopts that candidate by type or position. Preserve the checkpoint and verify the missing binding; after a deliberate removal, back up state and remove only the confirmed stale Component key so apply can create a new managed Component.

When looking up a Component again from references after a reload, `diff` and `apply` use for matching the members of stable selectors that still remain in the current expanded declaration. Reference targets are matched against the values saved in the previous checkpoint. If, as a result of reducing matching conditions, a remaining same-type Component cannot be uniquely identified, they stop with `STABLE_COMPONENT_AMBIGUOUS` before making changes. After safely applying the updated declaration, resolve the references of `observe` and Flux binding with that checkpoint.

### List shrink and recreation

ResoniteLink cannot delete list elements. If a list member directly under `fields`, such as `MeshRenderer.Materials`, is declared shorter than the live instance, `diff` shows `recreate` and apply recreates the Component in the same Slot. A key whose declared `type` changed is recreated the same way, because a Component's type cannot be changed in place. Nested lists, such as those inside a syncObject, are out of scope for recreation, and convergence is not guaranteed even if they are declared shorter. A new Component is created with the declared fields, the list is verified, the references of managed Components are rewired, and then the old Component is deleted without `--prune`. In the new Component, `initialFields` return to their declared initial values and undeclared members return to the type's default values. Within the range apply has read, if something other than the declared references of managed Components references the old Component, apply stops with `APPLY_LIST_SHRINK_REFERENCED` before making changes; if the runtime leaves the replacement's list longer than declared, apply stops with `APPLY_LIST_SHRINK_NOT_CONVERGED` before deleting the old Component and deletes only replacements that can be safely undone. If the replacement is already referenced or the old Component has disappeared, the replacement and the checkpoint are kept. If an interrupted recreation cannot be resumed in the same session, apply stops with `APPLY_RECREATE_INTERRUPTED` before making changes. Follow the error-specific `recovery` and suggestions, and avoid rerunning without fixing the cause. `resoloop test` before apply inspects the currently existing Component even when `diff` has planned a `recreate`.

## Existing content import

```powershell
resoloop import Root/WorldRoot --output artifacts/worldroot-import --url ws://localhost:PORT --command-timeout 600 --json
resoloop diff artifacts/worldroot-import/manifest.json --summary --profile --report artifacts/import-plan.json --json
# Optional: split a large observation into hashed groups sharing the same keys/state.
resoloop import Root/WorldRoot --output artifacts/worldroot-split --split-slots 256 --url ws://localhost:PORT --command-timeout 600 --json
```

`import` reads the exact subtree, Reflection and captured external dependency IDs. It writes a literal `origin: existing` manifest, an immutable `snapshot.json` containing all observed Slots/Components/members and type capabilities, `state.json` for edit baselines, and `report.json` for limitations. Names (including duplicate siblings), transforms, runtime values, unknown Components, external references and existing tags are preserved. Import never adds `AI_GeneratedContent`. Re-import requires a new directory and never overwrites prior edits or observations. Keep all four files together; this is an observation and management bundle, not a portable world/asset backup.

The initial `existing.changes` is empty: **diff reports zero changes even when runtime-owned values evolve**. To edit, find the exact Component key and baseline in `snapshot.json`, verify its current Reflection, and add only the desired fields to `manifest.json`, for example `"changes": { "c000042": { "Intensity": 2 } }` (replace the example key/member with the verified target). Run `diff` and review the one-field update before `apply`. Successful edits update local baselines; a concurrent world-side edit produces `IMPORT_EDIT_CONFLICT`. Interrupted writes can be retried with the same declaration; apply re-inspects each written value. Checks and writes are not atomic.

P1 also records reference edges and external dependencies in `snapshot.references`. Use `existing.referenceChanges[REFERENCE_KEY]` to select an imported `component`, `slot`, `member`, `slotMember` or `external` target (or `null` to disconnect). For example, `"referenceChanges": { "r000003": { "kind": "member", "key": "c000012", "path": [{"member":"Values"},{"index":1}] } }` selects a nested member; `{"kind":"external","key":"e000002"}` selects a captured dependency without owning or editing it. Replace example keys/paths with verified observations from this bundle. Paths use literal member names, indices or dictionary keys, never dotted-string parsing. New assignments require Reflection-proven type compatibility. Writes support direct references, partial SyncObjects and unchanged-length reference lists; list element IDs/order are verified, and unrelated references are preserved. Conflicts stop before mutation; opaque external targets can be retained but cannot be newly assigned. See [reference management and verification](docs/EXISTING-REFERENCES.md).

Use `existing.slotChanges` for explicit `Position`, `Rotation`, `Scale`, `IsActive`, `IsPersistent`, `Tag` and `OrderOffset` edits, for example `"slotChanges": { "s000042": { "Tag": "${0}:literal", "IsActive": false } }`. Transforms are local; Rotation is a normalized quaternion. Empty Tag text clears it (an unset runtime Tag may be null). Only requested attributes are sent, after baseline/current/desired checks; omitted runtime values are preserved. Name and Parent changes remain unsupported in this import workflow.

`--split-slots 256` writes a schema-3 snapshot index plus hashed files in `snapshot/`. Keys share one namespace across all parts, so forward references resolve without copying IDs. Optional `existing.editFiles` lists relative JSON files containing `schemaVersion: 1`, matching `ownershipKey` and `snapshotSha256`, and any `changes`, `referenceChanges` or `slotChanges`. Duplicate edits fail rather than overriding one another. Parts are literal, are bound to one import and use its single state; they are not independent imports. Keep the entire directory together. See [split bundles and Slot editing](docs/EXISTING-BUNDLES-SLOTS.md) for examples and verification.

Unsupported containers, events and unknown types remain observation-only. Existing imports cannot create, recreate, prune, move or auto-tag content. They require a matching world-session announcement (UDP discovery), fresh instance IDs, parent relationships and types. Changed sessions stop with `IMPORT_SESSION_CHANGED`; missing/ambiguous bindings are reported and edits to affected targets stop. No duplicate-name/ordinal fallback is used. Re-import after a world restart, and review any pending edits before transferring them; keys from different bundles are not interchangeable. P0 and single-file P1 snapshots remain readable. Imported state is dedicated to this workflow and is not a generated-content `--state` file for primitive stable selectors.

See [existing import contract and verification](docs/EXISTING-IMPORT.md) and [ResoniteLink issue drafts](docs/RESONITELINK-IMPORT-ISSUES.md).

## Offline bundle analysis

Imported content can be investigated offline with `resoloop bundle summary|tree|find|inspect|refs`. For example, `resoloop bundle find artifacts/worldroot-split --text EnemySpacing --json` searches saved member names/values, and `resoloop bundle refs artifacts/worldroot-split --key c000123 --direction in --json` traces recorded incoming references (replace the example key). `bundle collect-dependencies` saves bounded external observations without expanding edit ownership; `bundle extract` writes a source-backed analysis excerpt. See [offline analysis and dependency capture](docs/BUNDLE-ANALYSIS.md) for limits, session requirements and examples. These commands are included in version 0.1.0.

## Declaration scaffolding and Canvas framing

New declarations can start from an offline structural scaffold. Inspect only the schema section you need; examples come from the parser DTOs. Provider scaffolds contain no visual settings.

~~~powershell
resoloop manifest scaffold --key panel --output content/panel.json --json
resoloop schema describe camera --json
resoloop manifest scaffold --kind provider --key front-material --type '[FrooxEngine]FrooxEngine.UI_UnlitMaterial' --output content/front.node.json --json
resoloop validate content/panel.json --json
# After appending the provider node, designing and applying the panel:
resoloop capture content/panel.json --frame '$slot:canvas' --view front --output artifacts/front.jpg --json
resoloop capture content/panel.json --frame '$slot:canvas' --view rear --output artifacts/rear.jpg --json
~~~

`--frame` requires the exact Slot containing one live planar Canvas, and uses its collider plus ancestor transforms. It preserves content scale; overflowing children, curved geometry, mirrored scales and occlusion require an explicit camera. `validate`/`diff` return conservative identity warnings for same-type Components sharing a Slot; separate named providers avoid this ambiguity for new content. See [authoring assistance](docs/AUTHORING-ASSISTANCE.md) for contracts and verification.

## Blender modeling

With `resoloop blender find`, `blender run SCRIPT.py` and `blender export FILE.blend`, you can go from modeling with background Python all the way to importing into Resonite. Blender can be detected without being registered on PATH, and it does not need to be running beforehand. The bundled `resonite-blender` skill covers modeling, resource design for VR, and importing UVs, normals, textures and materials of static meshes. If it is not installed, the user's permission is confirmed first; the CLI never installs it on its own.

export generates a reviewable apply bundle into a new output directory. At this point it neither renders nor changes the world.

~~~powershell
resoloop blender find --json
resoloop blender run modeling/model.py --arg=artifacts/prop.blend --json
resoloop blender export artifacts/prop.blend --output content/prop-v1 --name Prop --parent VERIFIED_PARENT --json
# To keep independent parts/pivots and the corresponding directly connected PBR data images
resoloop blender export artifacts/prop.blend --output content/prop-v2 --name Prop --parent VERIFIED_PARENT --preserve-hierarchy --pack-pbr --json
resoloop validate content/prop-v1/model.apply.json --strict --json
resoloop diff content/prop-v1/model.apply.json --state .resoloop/state/prop.json --json
resoloop apply content/prop-v1/model.apply.json --state .resoloop/state/prop.json --json
~~~

Replace `modeling/model.py` with your project's modeling script, and `VERIFIED_PARENT` with a parent Slot confirmed in the current world. `--preserve-hierarchy` keeps the part hierarchy and pivots, and `--pack-pbr` packs the corresponding directly connected PBR data images for Resonite. For overriding the detected path, texture packing, supported shaders, test procedures and constraints, see the [Blender workflow](docs/BLENDER.md).

n-gons with UVs and the current pixels of generated or edited image buffers are supported. Even with Blender 5, the channel order with UV coordinates and render-active first is preserved after tangent computation. Bundles whose UVs were corrupted by an unfixed version are not repaired automatically, so re-export from the original `.blend` into a new output directory. For a texture's color profile, check the runtime environment's enum with `resoloop type describe FrooxEngine.StaticTexture2D --member PreferredProfile --json`. Also check the external reference candidates and unused allow entries returned by item audit. There is a record in [improvements and verification from modeling tests](docs/BLENDER-FEEDBACK.md).

Resonite opens texture and audio files on Resonite's own host (for meshes, the CLI sends the content). When applying to Resonite on Windows from a Dev Container on WSL2 or from another PC, Resonite cannot open the CLI's path, and importing new textures stops with `REQUEST_TIMEOUT` (because Resonite returns a failure after about 50 seconds) or `ASSET_IMPORT_FAILED`. In this setup, use `--texture-transfer data` (environment variable `RESOLOOP_TEXTURE_TRANSFER`, `textureTransfer` in `.resoloop.json`) so that the CLI decodes the image and sends the pixels. The default is `file`. Unreadable formats stop with `ASSET_TEXTURE_UNDECODABLE` before changing the world, and since audio is imported as a file even with `data`, plan/diff warns with `ASSET_AUDIO_FILE_TRANSFER`. Supported formats, errors and live comparisons are in [texture transfer modes](docs/TEXTURE-TRANSFER.md).

New exports split providers into named Slots to prepare for recovery from an interrupted apply. To keep the existing placement of providers directly under the root, you can use `--legacy-root-providers`. Strict validation, nested SyncObject diffs, observation of Slot fields, and distinguishing geometry/partial/pivot bounds follow the observation and verification procedures described later. See also [improvements from the clock tower and tank tests](docs/CLOCKTOWER-FEEDBACK.md).

In modeling, first meet the required appearance, then adjust the resource amount by omitting unnecessary duplication and the like. Do not use the FPS of the whole session to judge a single model; evaluate the geometry, materials, images and so on attributable to the model. Running a final render in Blender is not required for modeling.

## UIX authoring

The bundled `resonite-uix` skill covers shared Assets, Layout metrics, fitting, scrolling, input state and hierarchy migration. An existing UIX Slot is relocated after preparing the Components at the destination, and new Component keys do not reuse IDs scheduled for pruning. For skill reference distribution and protection of user edits, see Codex Skills below.

~~~powershell
resoloop uix audit '$slot:panel' --state .resoloop/state/panel.json --depth 6 --max-slots 128 --json
resoloop validate examples/uix-responsive.json --strict --json
~~~

UIX audit is a read-only partial structural observation. Computed sizes remain unknown, and even if texture/material settings and the Button color driver are confirmed, successful image loading and rendering is not guaranteed. `--strict` treats warnings as failures too. The [responsive example](examples/uix-responsive.json) shows a shared font, equal-width cards, and a probe that temporarily changes multiple fields and restores them. For `set-members` and explicit expansion limits, see the [declaration format](docs/DECLARATIVE.md); for verified behavior and remaining issues, see [UIX feedback](docs/UIX-FEEDBACK.md).

Preservation of exact Slot names in schema 2, up-front validation of same-name siblings and invalid assets, reference re-verification after lifecycle changes, coexistence of a single checkpoint writer with readers, and investigation results that do not attribute checkerboard patterns solely to compression settings are collected in the [test14 improvement record](docs/UIX-TEST14-FEEDBACK.md).

### Structural recipes and summary output

`uix recipe list`, `uix recipe describe NAME` and `uix recipe export NAME --output NEW_FILE.json` require no connection. button, boolean-state, scroll-content, value-state, text-input, toggle, choice and slider are distributed as ordinary prototypes. They do not fix color, shape, text, dimensions or press feedback; through arguments and ports they connect to whatever structure the consumer builds. Tabs can be built from choice's selected output, and open/close panels from a bool state. See [connection examples and constraints](skills/codex/resonite-uix/references/recipes.md) and the [verification template](skills/codex/resonite-uix/references/control-verification.md). Dropdown focus, outside clicks and keyboard operation require additional implementation.

diff/plan with `--brief` outputs the change targets and reasons only once, and `--summary --brief` gives only counts. UIX audit omits the full enumeration of Slot observations while keeping problems, truncation and partial status. test shows failures or structural-check-only cases. apply progress is suppressed, but an explicit `--ndjson-progress` is still honored. Unsupported result types return the usual data.

`--report NEW_FILE.json` saves the success/error JSON before abbreviation. It refuses existing files and secures the output destination before connecting or changing anything. When using brief/report, the output is JSON even without `--json`. The normal JSON format does not change. With the existing `--summary` alone, the changes array remains as before.

diff/plan internally runs both offline and runtime Reflection validation. In the normal change loop, there is no need to run both validate modes beforehand. Standalone validate remains for offline work and diagnosis, and re-validation right before apply also remains. Summary display does not change the validation/observation scope or the `--yes` requirement for deletion.

### Direct recipes and batched observation

~~~powershell
resoloop uix recipe list --json
resoloop uix recipe describe button --json
resoloop uix recipe describe text-input --json
resoloop uix recipe export button --output content/recipes/button.json --json
resoloop diff content/main.json --brief --report artifacts/plan-01.json --json
resoloop apply content/main.json --brief --json
resoloop uix audit '$slot:panel' --state .resoloop/state/panel.json --brief --report artifacts/audit-01.json --json
~~~

For new content, declare `{"$recipe":"button","$with":{"key":"accept","rect":{}}}` directly in `children`; no include/export is needed. Generated keys use `uix-button--accept` as their prefix. Exported prototypes remain supported for pinned editable wiring; their existing keys do not change. See [Structural recipes](skills/codex/resonite-uix/references/recipes.md) for parameters and ports. Recipe export and reports require new filenames. `--brief` reduces displayed evidence, not validation: diff already performs offline and runtime checks, and apply repeats preflight against the current world. Standalone validate remains useful for offline authoring or diagnosis. Full reports preserve the existing JSON format.

Batch known managed fields with `resoloop observe '$member:state.Value' '$member:toggle.TargetValue' --state STATE --json`. This read-only command accepts up to 64 selectors and returns typed values and reference IDs, failing if any selected field is missing. It uses normal stable re-resolution after reconnect. Cross-Component values are sequential observations, not an atomic snapshot.

## Flux-SDK

Before implementing behavior, use Reflection to check for existing Components that fit the purpose. If it can be achieved directly and readably, prefer Components; use Flux for behavior that Components cannot achieve or that would require a roundabout structure. Combining both is also possible. Compare not only Slot and Component counts but also the sync scope, who controls the output, and readability later on. A concrete example is recorded in [comparison and evaluation of a brightness slider](docs/PROTOFLUX-BRIGHTNESS-STUDY.md).

The [delayed-closing door](docs/DELAYED-DOOR-STUDY.md) is a combined example that uses Components for writing the deadline on press and for display, 7 Flux nodes for adding and comparing time, and 5 Flux nodes for host-only initialization at startup. Operating it again overwrites the deadline and leaves no stale closing process behind. To align the lifetimes of the saved deadline and world time, the deadline is reset to 0 at startup. Live time-elapse probes are recorded separately from unverified operation, sync and save/reload.

The [inertial marker](docs/INERTIAL-MARKER-STUDY.md) is a contrasting example of continuous computation in LocalUpdate. It shares the operating settings, integrates velocity and position in each user's Store, and Drives the local display. Operation and display use Components, while motion computation and host-only initialization are separate Flux modules.

In the [shared version computed by the user](docs/SHARED-INERTIAL-MARKER-STUDY.md), the user who pressed START is assigned to Update, and the position and velocity are Written to shared fields. It is a comparison example where the same motion places the executor and the state differently depending on the purpose. Anyone can operate it, and a user evaluated it as having no problems in a multi-user test. The evaluation record distinguishes the extent to which individual conditions, such as joining/leaving and save/reload, were exercised.

The [attempt counter that needs ordering](docs/ORDERED-ATTEMPT-STUDY.md) is a contrasting example that, after trying a conditional Write, records the attempt whether it succeeded, was skipped or failed. It uses only one Sequence to connect the two processes, and Writes that recording and reset depend on are connected with `bind _uniqueName = (Target <- value).OnWritten;`. Live probes of 6 cases and an evaluation with actual button operation are recorded separately.

~~~powershell
dotnet tool install --global Papaltine.FluxSDK --version 1.11.0
$env:RESONITE_MANAGED_DATA_PATH="D:\Users\star_\AppData\Local\RESO Launcher\profiles\profile1\Game"

resoloop flux check examples/flux/ResoLoopHello.pg --project examples/flux --json
resoloop flux node search DynamicImpulse --json
resoloop flux node describe DynamicImpulseTrigger --json
resoloop flux build examples/flux/ResoLoopHello.pg --project examples/flux --json
resoloop flux deploy --project examples/flux --module ResoLoopHello --parent ResoLoop_Test --json
resoloop flux validate-manifest examples/flux/resoloop.flux.json --json
resoloop flux deploy-manifest examples/flux/resoloop.flux.json --json
resoloop flux watch examples/flux/resoloop.flux.json --json
~~~

build/check/watch on `.pg` wrap the existing Flux-SDK CLI. `flux node search/describe` caches Flux-SDK's normal metadata output into a versioned catalog that keeps same-name nodes separate by full identity (1.9.0's `froox-docs --json` fails on same-name keys, so it is not used). `flux validate-manifest` checks, without connecting, the JSON shape, sources, dependencies, and the one-to-one correspondence between module ports and bindings. watch on a JSON module manifest redeploys only successful builds in dependency order. A `$slot:key` parent is verified and re-resolved for the current session from world state. In a module's `bindings`, Flux input names can be connected with `mode: "source"` and output names with `mode: "drive"` to `$slot:key` / `$component:key` / `$member:key.MemberName`. drive accepts only member targets. An explicit CLI `--state` is relative to the current directory, while `worldState`, `source` and `deployState` in the manifest are relative to the manifest. Flux scalar aliases such as `int`/`int32`/`System.Int32` and `bool`/`System.Boolean` are matched as the same type. IDs are re-resolved using world state's component index, managed members and `identityFields`. Unwired ports in the source signature, direction/type mismatches, and Flux-SDK 1.9.x interface global inputs become structured errors before build/deploy, and 0 nodes after a successful build becomes a structured error before deploy. deploy uses Flux-SDK 1.11's Loader.Deploy and returns the deploy destination's `parentSlotId`, the re-observed actual module child's `moduleSlotIdBefore` / `moduleSlotIdAfter`, resolved bindings and checkpoint recovery. `doctor` uses minimal check/build probes to confirm that the explicit managed-data path or auto-discovery actually succeeds.

Flux-SDK 1.11 creates a slot named with `.pg` appended to the declared name (example `ResoLoopHello.pg`). If a 1.9-style `ResoLoopHello` remains under the same parent, deployment stops beforehand to prevent double execution. Check the existing slot and wiring, migrate the old module, and then rerun.

`resoloop doctor --library-path DIR --json` specifies where to search for DLLs. If the `resonite-managed-data` probe fails, check the DLL and search location shown in the message. If you need the SDK's full output, run `resoloop flux check <file.pg> --json` on a small existing `.pg` with the same SDK, environment and effective path, and read `error.context.stdout` and `error.context.stderr` on failure. If you used `doctor --project DIR`, move to DIR or pass the effective `--library-path` as an absolute path.

#### Flux managed data and catalog

For a directory explicitly given with `--library-path DIR` or in the configuration, `flux node search` and `flux node describe` select the cache using the SDK version, the resolved directory, and the name, resolved link target, size and last-modified time (UTC) of each `.dll` directly in it. The case of the extension does not matter. Replacing, adding or deleting files, or changing link targets, in ways that change these values triggers regeneration. Generated results are saved when the DLL state still matches. If `FLUX_NODE_CATALOG_INPUTS_CHANGED` appears, run the same command after the DLL update has finished.

Replacements with the same path, size and recorded time, and DLLs the SDK loads from outside the configured directory, may not be detected by this fingerprint. To regenerate, use `resoloop flux node search QUERY --library-path DIR --refresh`. Because the paths and list of DLLs the SDK auto-discovered cannot be obtained, the catalog is generated every time for auto-discovery and whenever the fingerprint cannot be determined, and no persistent cache path is shown.

`flux-node-comparison` in `doctor` is an optional warning item. The connected Resonite version is shown in `resonite-connection`, and the local item shows the configured DLL path, a readable `Build.version`, and the attributes of a representative DLL. Because DLLs and version files can be copied separately, the displayed values cannot determine whether DLLs are newer or older or whether they are compatible. Since it has not been confirmed that a complete node list of the same scope can be obtained from the connected instance, the comparison result is undetermined with a reason.

For many same-type objects such as bullets, targets and effects, do not duplicate the full Flux graph into each template; keep the template side to the unavoidable Drivers and adapters. Instance state goes in typed, namespaced DynamicVariables such as `Projectile/Active`, and a single controller module scans, allocates, updates, fully resets and reuses a bounded pool. This way, increasing the pool size does not proportionally increase the number of ProtoFlux modules or deploy cost. [PooledProjectiles.pg](examples/flux/PooledProjectiles.pg) and its [manifest](examples/flux/pooled-projectiles.flux.json) are a minimal example.

When `flux deploy-manifest` is rerun, it checks source/dependency hashes and each binding's name, direction and actual connection target, and if they match, keeps the module even after a world reload. Even when the ID is the same, it observes the wiring and does not treat swapped connections or ambiguous structures as no-op. Check the result with `moduleSlotIdBefore` / `moduleSlotIdAfter` and each module's `reason`. State with bindings from 0.2.0 requires one redeploy. Structures that cannot be verified are also redeployed, so if there is runtime state you want to keep, back it up before running. See [details of the decision and compatibility](docs/DECLARATIVE.md).

Grabbables to be saved or distributed can have their reference closure audited before saving.

SyncPlayback members such as `AudioClipPlayer.playback` keep their type information, so they can be connected to `in Rain: SyncPlayback element` with `$member:player.playback`. When a Playback node requires IPlayable, confirm the implementation with Reflection and then use `ObjectCast<SyncPlayback,IPlayable>`.

~~~powershell
resoloop item audit Root/ResoLoop_Test_Teleporter --strict --json
resoloop tool audit '$slot:tool-root' --state .resoloop/state/tool.json --depth 16 --json
~~~

`item audit` collects Slot, Component and member IDs under the root as a closure, and classifies external references into required world element, Flux external, runtime context and explicit allow. References that break after saving are `ITEM_NOT_PORTABLE`, and runtime context is a warning. Allow only intended dependencies with `--allow-external`, and place Flux modules and binding targets inside the Grabbable root as well.

Intentional external dependencies whose session IDs change, such as engine-default shaders/fonts/materials, can be allowed after reviewing the audit result with an exact `Component:MemberPath` such as `--allow-external-role TextRenderer:Font`. This mechanism allows reviewed reference roles stably, rather than guessing engine defaults from the type alone.

A role can be a simple type name, `Namespace.Type`, `[Assembly]Namespace.Type` or an exact Component ID. A type specification targets all matching Components; an ID specification targets only that one in the session. Choose a fully qualified role whose target you have confirmed from `externalRoleCandidates`, and check for invalid specifications with `unmatchedExternalRoles` / `ITEM_ALLOW_ROLE_UNUSED`. Unused specifications become warnings and fail a strict audit. External shaders are never allowed automatically.

Non-Component types such as enums may require the assembly name. `type describe COMPONENT --member FIELD --json` uses Reflection's valueType, unwraps Nullable, and returns the type definition and enum values. An example is `FrooxEngine.StaticTexture2D --member PreferredProfile`. There is no need to guess assemblies or numeric values.

`tool audit` checks RawDataTool.TipReference, the left and right GripPoseReference.HandSide, and the dot product of each pose's local Z+ and the tip direction. Even if the geometry passes, a runtime smoke check of the Primary action is needed separately.

## Codex Skills

skills/codex contains the following workflow Skills.

- resonite-build: integrated loop from observation through editing, Reflection, verification and fixing
- resonite-uix: shared Assets, Layout, input and state retention, UIX hierarchy migration and visual verification
- resonite-debug: read-first diagnostics
- resonite-inspect: observation that does not waste context
- resonite-blender: Blender detection, background Python modeling, VR resource design, and mesh/UV/texture/material import. [Modeling procedure and CLI examples](docs/BLENDER.md)
- resonite-flux: ProtoGraph check/build/deploy

`resoloop init` automatically installs these into the target project's `.agents/skills/` as skills limited to Resonite content projects.

~~~powershell
resoloop init .
resoloop skills sync --check
# After confirming an update is needed and there is no conflict with user edits
resoloop skills sync --update
~~~

`resoloop init` records skill contents and distribution hashes in `.agents/skills/.resoloop-bundled.json`. `skills sync --check` inspects differences read-only, and `--update` updates only unedited skills whose current contents match the previous distribution hash. User edits or unknown contents without a lock stop with `SKILL_SYNC_CONFLICT` before any update. Codex reads `.agents/skills/` from the current directory up to the repository root, so these skills are used only within the target project. CLI commands are primitives; Skills are workflows.

Bundled skills also track references by hash per file. The lock migrates to `files` in lock schema 2, and schema 1's `skills` can still be read. Even when the user has edited a reference, it is protected by a full preflight, and missing files are restored.

## Plugins

A plugin is a package that adds commands, skills, UIX recipes and tools checks to one project. In ResoLoop versions that support plugins, `resoloop help` has a `plugin install` line. If the line is missing, build from source.

| Feature | Command |
|---|---|
| Install, list, remove | `plugin install SOURCE [--ref GIT_REF]`, `plugin list`, `plugin remove NAME --yes` (also deletes `data/`) |
| Plugin commands | `resoloop [--project DIR] COMMAND [ARGUMENTS...]` (arguments after the command name are passed to the plugin as is) |
| Skill distribution | `init` and `skills sync` copy to `.agents/skills/<skill>/` (the result does not appear in text output, so check `plugins` in `--json`) |
| UIX recipes | `uix recipe list/describe/export`; `$recipe` in a declaration accepts `PLUGIN:RECIPE` |
| tools checks | `doctor --project DIR` uses the connection settings of the given directory and reports plugin check results as `plugin:<plugin-name>:<tool-name>` items |

For details, see the [plugin guide](https://github.com/orange3134/resoloop/blob/main/docs/PLUGINS.md) and the [minimal example](https://github.com/orange3134/resoloop/tree/main/examples/plugins/hello).

## Tests

~~~powershell
dotnet test tests/RLoop.Tests/RLoop.Tests.csproj

$env:RESOLOOP_RUN_INTEGRATION="1"
$env:RESONITE_LINK_URL="ws://localhost:12449"
dotnet test tests/RLoop.IntegrationTests/RLoop.IntegrationTests.csproj --filter Category=Integration
~~~

Integration tests create only unique ResoLoop_Test_Integration_* Slots and clean them up in finally. They do not touch existing user content.

## Logs and troubleshooting

resoloop logs does not depend on Resonite's internal private APIs; it tails the latest .log in the configured file or directory.

~~~powershell
$env:RESONITE_LOG_PATH="C:\path\to\Resonite\Logs"
resoloop logs --tail 200 --json
~~~

- CONNECTION_FAILED: check that ResoniteLink is enabled in the world and that the port on screen matches the URL
- COMPONENT_TYPE_NOT_FOUND: use the full result of type search
- open generic: generate a closed generic with `resoloop type specialize '[FrooxEngine]FrooxEngine.DynamicValueVariable<>' string`
- COMPONENT_MEMBER_NOT_FOUND: check the flattened members with type describe
- VALUE_CONVERSION_FAILED: for vector/quaternion/color, prefer JSON array/object, and check the error's target type and accepted examples
- FLUX_SDK_NOT_FOUND: install flux-sdk as a global tool, or set RESOLOOP_FLUX_EXECUTABLE
- Flux type error: check RESONITE_MANAGED_DATA_PATH or --library-path

## In-game screenshots

`capture FILE.json --camera BOOKMARK --output capture.jpg` takes a picture using the bookmark's world coordinates, look-at point, vertical field of view and resolution. It does not apply the manifest automatically, so apply the necessary content first. It confirms `InteractiveCamera.Capture()` with Reflection and creates a camera in a dedicated `ResoLoop_Test_Capture_*` Slot. After capturing, it deletes only that Slot, even on failure. Existing cameras are not changed.

~~~powershell
resoloop capture content/main.json --camera main --output artifacts/main.jpg --url ws://localhost:<current-port> --json
resoloop capture content/main.json --camera main --output artifacts/main.png --screenshots-dir 'C:\Users\YOUR_NAME\Pictures\Resonite' --width 1280 --height 720 --capture-timeout 60 --json
~~~

The default read location is `Resonite` under the same Windows Pictures known folder that Resonite uses. If the OneDrive redirection differs between processes, it also checks localized Pictures candidates directly under OneDrive and automatically selects the `Resonite` folder with the newest existing photos. Only when the save location is on another PC or a shared location, specify that photo folder, readable locally, with `--screenshots-dir`. For a new folder, it waits for Resonite's first write. The original photo is kept, and only the completed image is copied to `--output`. If your settings convert PNG to JPEG, use `.jpg` or enable Resonite's Keep Original Screenshot Format. A mismatch in format or resolution is an error.

In environments where the save location differs, such as with OneDrive, you can set the save location with the environment variable `RESOLOOP_SCREENSHOTS_DIR` or `screenshotsDirectory` in `.resoloop.json` / `%USERPROFILE%\.resoloop\config.json`. The precedence is CLI → environment variable → project settings → user settings. [examples/capture.json](examples/capture.json) is a minimal example that captures the area around the origin.

Simultaneous resoloop captures using the same photo folder are refused. Avoid other cameras and manual photo-taking during capture. The public API has no ID that associates a capture request with the saved file, so detection uses the difference in new files before and after capture, and `CAPTURE_AMBIGUOUS` is returned if there are multiple candidates. If no image arrives, the result is `CAPTURE_EXPORT_TIMEOUT` (exit 8). Check that the target world is displayed, that the renderer is running, and that the save location is correct. `--capture-timeout` is the time to wait for the write, and `--command-timeout` is the overall limit including connection and preparation.

On success, it returns `screenshotAvailable: true` and `format: jpeg` or `png`. The accompanying `.scene.json` is a summary based on the manifest. For offline comparison, the former `--output capture.svg` can be used.

`ownership` returns the temporary camera Slot's `parentId` / `slotId` / `slotName` and `cleanupCompleted`. Currently the camera is created under Root and cleaned up after confirming the exact ID and name. `bounds.kind` in `scene summary` distinguishes the basis as `geometry` / `partial` / `pivots`, and obtains the outline from the vertices of local mesh assets. It is the rest AABB after applying parent transforms, not the swept range during motion or the collision shape.

A Slot's `--position` / `--scale` / `--rotation` accept JSON arrays and objects as well as the former comma format, and require finite values. Example: `resoloop slot update VERIFIED_SLOT --position '[1,2,3]'`. inspect also includes the Slot's own `members` and IDs, and item audit treats Position/Rotation fields and the like within its owning root as internal references.

Strict validation runs the adapter's write conversion and detects invalid values, including Nullable enums, before asset import. Nested SyncObjects are compared recursively only for the specified children; omitted default values are not treated as differences, while drift of declared values is detected. Merely adding the manifest's identityFields to an old checkpoint does not add identification evidence. Confirm the candidates and ownership scope before recovering. New Blender exports split providers into named Slots, and `--legacy-root-providers` can be specified for the old root placement.

Live capture tests are run with both `RESOLOOP_RUN_INTEGRATION=1` and `RESOLOOP_RUN_CAPTURE_INTEGRATION=1` set. Specify `RESONITE_LINK_URL` and, if necessary, `RESOLOOP_SCREENSHOTS_DIR`, and run `dotnet test tests/RLoop.IntegrationTests --filter FullyQualifiedName~CaptureIntegrationTests`. The dedicated Slot is deleted, but photos saved by the game remain in the photo folder.

## Known limitations

- ResoniteLink 0.13.1 itself is in Beta, and breaking changes are possible.
- apply supports only schema v1 JSON. Operations are non-atomic and cannot be rolled back, but per-operation checkpoints and rerun procedures are returned.
- List updates are whole-member replacements in the public API. `diff` shows added/removed elements and then updates them all at once. SyncObject elements are normalized into structured values including child members for comparison.
- `capture --output capture.jpg` / `.png` takes an in-game image with a dedicated InteractiveCamera and reads the local photo export. It requires the Resonite renderer and access to the photo save location. `.svg` remains an offline projection, with `screenshotAvailable: false`.
- logs is not a stream from the Link protocol but a tail of an explicitly specified local log file.
- runtime probes require double permission: `safe: true` and `--probe --yes`. In addition to `method` probes that call SyncMethods exposed in public Reflection, `set-member` probes are available that temporarily change a field, poll the after assertions, and restore the original value in `finally` with a restore check. Interactions that are not exposed are structural-only, and the test result's `verification` becomes `partial`. Do not treat `partial` as confirmation of live interaction.
- ResoniteLink 0.13.1 does not expose UIX `SyncDelegate` members in the Component definition/update model, and does not expose Dynamic Impulse helpers or `CallInput.Trigger` as callable SyncMethods. resoloop does not guess raw messages or member names, and reports these interactions as structural-only.
- Flux-SDK 1.9.x interface-typed global inputs (such as `IButton global`, confirmed on a live instance) are rejected before deploy with `FLUX_INTERFACE_GLOBAL_UNSUPPORTED`. Make it global inside the module from a concrete Component's `element` input, or use a Dynamic Impulse bridge. Wiring of `Slot element` inputs has been confirmed to work correctly.

## Related measurements

- [UIX agent efficiency](docs/AGENT-EFFICIENCY.md) — implementation and measured before/after token usage
- [Control recipe efficiency](docs/CONTROL-RECIPE-EFFICIENCY.md) — expanded controls and a separate before/after benchmark
- [Authoring assistance efficiency](docs/AUTHORING-EFFICIENCY.md) — two runs per version measuring declaration, material-reference and capture assistance
- [Batched observation and direct recipes](docs/OBSERVATION-RECIPE-EFFICIENCY.md) — follow-up implementation, fixed-operation replay and independent authoring comparison

## License and upstream notes

ResoniteLink is MIT, and the Flux-SDK programmatic integration is AGPL-3.0-or-later. Because this setup links to Flux-SDK, resoloop is also distributed under AGPL-3.0-or-later. The implementation centers on public interfaces, and it does not bundle private Resonite source or decompilation results.
