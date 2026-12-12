[English](QUICKSTART.md)｜[日本語](QUICKSTART.ja.md)

# resoloop quickstart

This guide walks you through creating a standalone project, applying your first Slot and Component to Resonite, and deploying ProtoFlux if needed. It assumes PowerShell.

## 1. Install resoloop

You need Windows 10/11, .NET SDK 10, Resonite, and ResoniteLink enabled in the target world. resoloop is installed as a .NET global tool. 0.1.0 is a regular version without the Preview label. To install from a local build, use the [local validation steps](RELEASING.md#local-validation-before-publication).

~~~powershell
dotnet tool install --global ResoLoop --version 0.2.0
resoloop help
~~~

To update, run `dotnet tool update --global ResoLoop --version 0.2.0`.

## 2. Create your own project

~~~powershell
resoloop init MyResoniteProject
Set-Location MyResoniteProject
~~~

The generated layout is as follows.

~~~text
MyResoniteProject/
├─ AGENTS.md              # Basic workflow and safety boundaries for AI agents
├─ .resoloop.json          # Project-level non-secret settings
├─ .resoloop/
│  └─ .gitignore        # Excludes apply checkpoint/state from version control
├─ .agents/
│  └─ skills/           # Project-scoped Codex workflow skills
├─ content/
│  └─ main.json         # Slot and Component declarations
└─ flux/
   ├─ Main.pg           # ProtoGraph source
   ├─ protograph.toml   # Flux-SDK project manifest
   ├─ resoloop.flux.json   # Dependency order and stable parent
   └─ .gitignore        # Excludes Flux build outputs
~~~

`resoloop init` does not overwrite existing files. Files with identical content are skipped; if any file has different content, it stops with `INIT_FILE_EXISTS` before starting to write any other files. The distribution hashes of the bundled skills are also recorded in the lock.

## 3. Connect to ResoniteLink

Enable ResoniteLink in the target world and use the current WebSocket port shown on screen. The port can change between sessions, so do not guess its value or pin it in the repository.

~~~powershell
$env:RESONITE_LINK_URL="ws://localhost:<current-port>"
resoloop doctor
~~~

If `resonite-link-url` and `resonite-connection` are `pass` and the output ends with `ready`, you can start Slot/Component development. Flux SDK, managed data, and log path are optional features, so core development works even when they are not configured. When Flux-SDK is available, `resonite-managed-data` runs a minimal check/build probe and distinguishes between successful resolution of an explicit path, successful auto-discovery when unset, and resolution failure.

Settings take precedence in this order: CLI option, environment variable, `.resoloop.json` found from the current directory upward through its parents, then user settings. For session-dependent values such as the current port, an environment variable or `--url` is recommended.

## 4. Apply your first content

The initial file includes schema v1, ownership, and a stable root key; it creates a `ResoLoop_Test_*` Slot containing the project name directly under `Root` and adds `FrooxEngine.Grabbable` to it. Before making changes, check the targets and reasons with diff. Because diff itself runs offline/runtime validation, you normally do not run validate separately on top of it.

~~~powershell
resoloop diff content/main.json --brief --json
$apply = resoloop apply content/main.json --json | ConvertFrom-Json
$slotId = $apply.data.slotId

resoloop inspect $slotId --members --json
~~~

Edit position, scale, Component fields, and so on in `content/main.json`, check the diff targets and reasons, and then rerun the same apply. State is checkpointed to `.resoloop/state/`, and no world writes are performed for unchanged targets.

On apply, `AI_GeneratedContent` is automatically attached to the working root, and the running resoloop version is recorded in `Source`. `runtimeRelocatable` child roots, and child roots that have `Grabbable`, `RawDataTool`, `AvatarRoot`, or `ObjectRoot`, are also tagged individually.

For a Slot whose existing manual placement should be kept, specify `preserveWorldTransform: true`; to have resoloop converge only part of the transform, specify something like `managedFields: ["scale"]`. To keep the world position when the parent changes, use `relocationTransform: "world"`; to keep the local values, use the default `"local"`. For an item root whose runtime parent changes while equipped, specifying `runtimeRelocatable: true` together with managed Component evidence on the same Slot lets it be uniquely rediscovered after reconnecting, and an apply during a move stops before mutation. When changing a stable key, temporarily adding `migrateFrom: "old-key"` to the new key migrates the state without recreating the world object.

~~~powershell
resoloop validate content/main.json --json
resoloop plan content/main.json --json
resoloop apply content/main.json --profile --json
resoloop diff content/main.json --changes-only --json
resoloop inspect $slotId --members --json
~~~

When bringing an existing root with the same name under management for the first time, resoloop stops with `APPLY_OWNERSHIP_UNVERIFIED`. Inspect the target, and only if you have confirmed it is an exactly matching root, add `--adopt` to the first plan/apply. It is not needed for normal reapplies, because the target is re-resolved from state.

Progress during apply is written to stderr. To process it by machine like the final JSON on stdout, use `--ndjson-progress`; to hide it, use `--quiet`. `--timeout` applies to individual Link requests, and `--command-timeout` applies to the whole command. After an interruption, keep the reported state file and rerun the same apply to reuse the targets that already completed.

Before using a new Component, get its exact type and members from the running Resonite.

~~~powershell
resoloop type search Grabbable --json
resoloop type describe FrooxEngine.Grabbable --json
~~~

Do not guess type names or member names; reflect the results of `type describe` in `content/main.json`.

When a declaration grows large, split it with include, parameter, prototype, and repeat. Use `$slot:key`, `$component:key`, `$member:key.Member`, and `$asset:key` for references. See [DECLARATIVE.md](DECLARATIVE.md) for the full syntax and limits.

If you declare cameras and tests, you can generate artifacts and structural assertions after apply that can be compared in CI.

~~~powershell
resoloop scene summary content/main.json --output artifacts/scene.json --json
resoloop capture content/main.json --camera main --output artifacts/main.svg --json
resoloop capture content/main.json --camera main --output artifacts/main.jpg --json
resoloop test content/main.json --json
~~~

`.jpg` / `.png` are in-game images taken with a dedicated InteractiveCamera. The default read location is Pictures/Resonite, the same as Resonite itself, and an existing export location redirected to OneDrive is also detected automatically. If it differs, specify `--screenshots-dir DIR`. Do not take photos with other cameras while a photo is being exported, and use `.jpg` if the game converts PNG to JPEG. SVG remains an offline spatial projection as before. Interaction probes are invoked only when both `safe: true` in the manifest and `--probe --yes` are present; if unavailable, the result is reported as structural-only.

## 5. Use ProtoFlux (optional)

The resoloop deployer is pinned to Flux-SDK 1.9.0. If `doctor` reports a different version, update it.

~~~powershell
dotnet tool install --global Papaltine.FluxSDK --version 1.9.0
# If already installed:
dotnet tool update --global Papaltine.FluxSDK --version 1.9.0

$env:RESONITE_MANAGED_DATA_PATH="C:\path\to\your\Resonite\managed-data"
resoloop doctor
~~~

Next, check, build, and deploy the generated source.

~~~powershell
resoloop flux check flux/Main.pg --project flux --json
resoloop flux build flux/Main.pg --project flux --json
resoloop flux deploy --project flux --module Main --parent $slotId --json
resoloop flux validate-manifest flux/resoloop.flux.json --json
resoloop flux deploy-manifest flux/resoloop.flux.json --json
resoloop flux watch flux/resoloop.flux.json --json
resoloop inspect $slotId --depth 2 --members --json
~~~

`flux deploy` replaces only the module with the same name under the specified parent. `flux validate-manifest` validates source, dependency, port, and binding without connecting to Resonite. A module manifest can declare multiple modules and their dependency order, and can use a `$slot:key` from the world apply state as the parent. The CLI `--state` is relative to the current directory, while `worldState`, `source`, and `deployState` in the manifest are relative to the manifest. In the manifest result, `parentSlotId` is the deploy target, and `moduleSlotIdBefore` / `moduleSlotIdAfter` are the actual module children observed again. watch redeploys only successful builds.

When using many bullets or targets of the same type, do not duplicate a complete Flux into each instance. Keep only unavoidable Drivers inside the template, put state in namespaced DynamicVariables, and scan, reset, and reuse the entire bounded pool from a single controller module.

When you remove targets from a declaration, first check only the delete candidates within ownership with `resoloop diff content/main.json --deletes-only --json`. A normal apply does not delete. Only after confirming that the candidates are exactly the intended ones, converge with `resoloop apply content/main.json --prune --yes --json`. A stale parent Slot is consolidated into a single Slot deletion that includes the managed targets beneath it. The process is not atomic, so on failure keep the checkpoint path from the result and rerun the same apply.

## 6. Iterate with AI agents

For machine processing, making `--json` the default lets you reliably use `data` on success and `error.code`, `context`, and `suggestions` on failure.

`resoloop init` automatically installs the bundled skills into the Resonite content project's `.agents/skills/`, not into personal skills.

~~~powershell
resoloop init .
resoloop skills sync --check
~~~

Codex loads `.agents/skills/` from the current directory up to the repository root, so these skills are used only within this project. `skills sync --check` checks for differences from the distribution hashes read-only, and `skills sync --update` updates only unedited skills that match the previous hash. User edits are protected as `SKILL_SYNC_CONFLICT`. If you include `.agents/skills/` and the lock in version control, your team can share the same workflow. If Codex does not detect changes, restart it.

Tell the agent the target project directory, what you want to achieve, and the scope it may change. The safe basic loop is as follows.

1. Observe the current state with `doctor` and bounded `hierarchy` / `find`.
2. Check the runtime API with `type search` / `type describe`.
3. Edit the checked-in JSON or `.pg` source.
4. For JSON, use `diff --brief` to validate and check the change targets. Use standalone `validate` for offline work, and `validate --strict` to isolate runtime type problems.
5. Run apply or Flux deploy.
6. Observe the result again with `inspect --members`, and fix any differences.

## 7. Safe cleanup

IDs are valid only within a ResoniteLink session. When the session changes, do not reuse saved IDs; retrieve them again from names and paths.

~~~powershell
$matches = resoloop find --name ResoLoop_Test_MyResoniteProject --exact --json | ConvertFrom-Json
$matches.data
~~~

Delete the ID only if there is exactly one result and you have confirmed that the deletion target is the intended test Slot.

~~~powershell
$exactId = $matches.data[0].id
resoloop inspect $exactId --json
resoloop slot delete $exactId --yes --json
~~~

Do not run deletion against `Root`, unconfirmed IDs, or ambiguous paths. resoloop refuses to delete `Root`, and delete/remove requires an explicit `--yes`.

## Common issues

- `RESONITE_LINK_URL_MISSING`: Set the current port in `RESONITE_LINK_URL` or `--url`.
- `CONNECTION_FAILED`: Check that ResoniteLink is enabled in the target world and that the port on screen matches.
- `COMPONENT_TYPE_NOT_FOUND`: Use the full type name from `type search`.
- `COMPONENT_MEMBER_NOT_FOUND`: Re-fetch the definition, including inherited members, with `type describe`.
- `APPLY_OWNERSHIP_UNVERIFIED`: Inspect the existing root, and use `--adopt` only if you intend to bring it under management.
- `REQUEST_TIMEOUT` / `COMMAND_TIMEOUT`: Check the progress on stderr and the state file, fix Resonite's responsiveness, then rerun the same apply.
- `FLUX_SDK_NOT_FOUND`: Install Flux-SDK 1.9.0 or set `RESOLOOP_FLUX_EXECUTABLE`.
- Flux type resolution errors: Point `RESONITE_MANAGED_DATA_PATH` or `--library-path` at the actual Resonite managed DLL directory.
- Need more detail: Add `--verbose`, and if needed set `RESONITE_LOG_PATH` and use `resoloop logs --tail 200 --json`.
