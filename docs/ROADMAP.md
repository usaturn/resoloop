[English](ROADMAP.md)｜[日本語](ROADMAP.ja.md)

# resoloop development roadmap

This roadmap is based on the results of actually building a small house world and a breakout game with `resoloop apply` / Flux deploy. Priorities, in order: convergence of diffs, safe re-execution, automatic verification of results, the amount of observation needed per iteration, and expressiveness.

## 2026-09-14 UIX test 13 improvement plan

See [UIX-FEEDBACK.md](UIX-FEEDBACK.md) for details and evidence. Skill distribution, the P0 fixes, and the P1 foundations below have been implemented in the source tree. The package has not been published yet.

- [x] Add to the UIX-specific skill: shared Assets per save unit, LayoutElement / UseZeroMetrics, ContentSizeFitter, IgnoreLayout, separating press handling from Layout, input and state retention, and scroll-edge verification. The references are also distributed and hash-synced.
- [x] Reproduce the conflict between reusing old/new Component keys and prune with a minimal fixture, and prevent double ID assignment and deletion of in-use IDs before mutation.
- [x] Reproduce the loss of Image rendering after a parent change with a dedicated live fixture, and fix the apply order so the move happens after the parent RectTransform/Layout is ready. Confirm ID retention, a re-apply with 0 changes, and resume after interruption.
- [x] Add an explicit upper-limit setting for the expanded JSON node count, boundary checks, and time/allocation measurement so that include can be used within a single ownership.
- [x] Add a bounded `uix audit`, a `set-members` probe that saves and restores multiple fields, and live samples for shared Assets, width, long text, and scroll end.
- [ ] Expand verification of hierarchy migrations involving Text/Mask, retention of input and selection state, and representative controls including real clicks and keyboard input.
- [ ] Add shared provider references via dependency state across multiple apply manifests plus exported stable keys.
- [ ] Improve dependency extraction for parts, Slot names containing delimiter characters, and font import, then move on to standalone saving and multi-user verification.

## 2026-09-06 Shooting range production feedback

- [x] Treat scalar aliases such as `int` / `int32` / `System.Int32` and `bool` / `System.Boolean` as equivalent in Flux bindings.
- [x] Resolve a `--state` given explicitly on the CLI relative to the current directory, and `worldState` inside a manifest relative to the manifest.
- [x] Add `flux validate-manifest`, which checks the manifest JSON, sources, dependencies, ports, and binding coverage before a live connection.
- [x] Return context-specific suggestions for wrong JSON shapes in apply's children Slot wrapper and Component reference fields.
- [x] Add `verified` / `partial` / `failed` to test results, and mark structural-only explicitly as `partial`.
- [x] Update the skill so that, for equipable Primary-action tools, RawDataTool, TipReference, left/right GripPose, and on-device smoke checks take priority.
- [x] Add a skill and example that, for many same-type bullets, targets, and effects, minimize template-local Flux and control the whole bounded pool with namespaced DynamicVariables and a single controller module.
- [x] Add a `runtimeRelocatable` policy that lets managed Slots be uniquely re-resolved on reconnect even after a runtime parent move caused by equipping. A world-wide fallback is used only when the name matches and the managed Component evidence is unique, and plan/apply during a move stop before mutation.
- [x] In `tool audit`, compare RawDataTool.TipReference, left/right HandSide, and the dot product of GripPose local Z+ and the muzzle direction.
- [x] Add a portable item audit that lets intended external dependencies, such as engine-standard shaders/fonts/materials, be explicitly allowed by stable `Component:MemberPath` roles from the audit result rather than by raw session IDs.
- [x] Pin with a minimal fixture the measured pair in which `RangeLoopInt` failed at runtime load after a successful build (Resonite 2026.9.2.1275 / Flux-SDK 1.9.0+e674...), and reflect it in a versioned preflight before manifest deploy. Do not extend it to other versions by guesswork.

## 2026-08-31 Improvement plan from real item development feedback

Reflects the results of actually building and fixing an instant camera, a teleporter gun, and a team-assignment UIX panel using only the installed resoloop skills. The three cases took about 194 minutes in total, with 993 commands and 136 failures. The main areas explored were Component/Member/SyncMethod, Flux nodes, interface-typed global bindings, the representation of declared values, stable Components after reconnect, and UIX-specific rendering constraints.

### P0: Reliable convergence of declared values and interactions

- [x] Normalize vector, quaternion, color/colorX, nullable, and nested values into typed canonical JSON, and use the same comparison rules in strict validation, write, diff, and test. Accept arrays, objects, and the legacy comma string as compatible input, and make the second apply converge to 0 mutations and 0 update candidates.
- [x] Detect malformed or unsupported values before mutation, and include the target type and accepted examples in `VALUE_CONVERSION_FAILED`.
- [x] Report a missing `tests[].assertions` as `APPLY_TEST_ASSERTIONS_MISSING` instead of a NullReferenceException.
- [x] Add an existence assertion for `$component:key` itself, and assertions with child Slot count, the before/after increment, and a Component type filter.
- [x] Document the method probe's `arguments` in the schema, examples, and help, and suggest the closest official name for unknown properties.
- [ ] **Waiting on upstream API:** Make WorldDelegate bindings targeting public SyncMethods declarable, diffable, appliable, and re-readable.
- [ ] **Waiting on upstream API:** Add a `dynamic-impulse` probe that fires once, with `safe: true`, `--probe --yes`, and an optional value/reference payload.

ResoniteLink 0.13.1's `ComponentDefinition` / update model does not expose `SyncDelegate` members such as UIX Button's `Pressed`, so a WorldDelegate's target method cannot be read or written as a verified member. In addition, `DynamicImpulseHelper.TriggerDynamicImpulse` and `CallInput.Trigger` are public in the CLR but are not exposed as `SyncMethodDefinition`s callable from ResoniteLink, and there is no general-purpose event-sending API. Therefore, safe declaration, diff, re-read, and one-shot firing cannot be built with the current public API alone. We will not bring raw messages, non-public member names, or decompile-derived calls into the implementation, and will resume when ResoniteLink exposes SyncDelegate updates, general-purpose events, or a callable SyncMethod for the relevant trigger.

### P0: stable identity, relocation, runtime state

- [x] Show a parent change of a stable Slot in the plan as `relocate`. Verify Parent updates against the pinned upstream, and keep the ID if a direct reparent is possible. If not, perform create, managed reference/Flux rewiring, and deletion of the old target with checkpoints.
- [x] Treat moving a stable Component to another Slot as `recreate-and-rebind`, and finish reference updates and deletion before the old Component is lost from state.
- [x] Declare with `relocationTransform` whether to preserve the local transform or the world transform on relocation, and show it in the plan. `world` recomputes the local transform using the old Slot / new parent matrices from Root, and preserves it on the second apply as well.
- [x] Add `initialFields` to Components to set initial values only on new creation. They are not re-applied on adopt, re-apply, or to existing runtime data.
- [x] Add managed reference topology to Component re-resolution after a session change. Combine it with the component index, managed members, and optional `identityFields`, and when multiple candidates remain, return `STABLE_COMPONENT_AMBIGUOUS` instead of connecting to the wrong one.
- [x] Have apply/test/inspect/component primitives use a common stable selector syntax, and have CLI primitives re-resolve `$slot:key` and `$component:key` to current IDs from `--state`.

### P0: portable item closure

- [x] Add `item audit`, which checks the reference closure of Components, Flux modules, Flux bindings, and runtime targets within the subtree for a saved root with Grabbable.
- [x] Classify external references into required world elements, addressable assets, runtime context, and explicit allowances, and make only references that break after saving into actionable errors.
- [x] When a Flux module itself or a binding target is outside the portable root, return a warning or strict error before deploy/verify.
- [x] In the teleporter gun fixture, fail the state with Main/Runtime outside, and pass the state where they are moved under Grabbable.

### P0: Flux discovery and deploy preflight

- [x] Add `flux node search/describe`, which indexes node names, categories, generics, inputs, and outputs from the pinned Flux-SDK's public metadata. The compiler is not reimplemented.
- [x] Cache the node catalog per Flux-SDK/library identity, and keep same-named nodes by full runtime identity to avoid duplicate keys.
- [x] When a non-empty source is optimized to 0 nodes, return `FLUX_EMPTY_MODULE` with a suggestion to keep an entrypoint.
- [x] Check module input/output types declared in the source header against resolved world target types before deploy. Make unconnected ports, type mismatches, and non-writable drives into structured errors.
- [x] Detect the known Flux-SDK 1.9.0 issue with interface-typed global inputs before deploy, and suggest an element input plus globalizing within the module, or a Dynamic Impulse bridge, to avoid failures that leave a partial state.

### P1: scene/UIX/item lint and verification coverage

- [x] Detect active Image/Text placed on the same Slot as `UIX_GRAPHIC_CONFLICT` in `uix audit`.
- [ ] For the rearmost Image in world-space UIX, check UI Unlit's `ZWrite=On`, `OffsetFactor=1`, and `OffsetUnits=100`.
- [ ] Warn when a field updated by a runtime driver, DynamicVariable, or Flux output is also managed in the normal `fields`.
- [ ] Lint redundant double-sided, coplanar renderers, interaction collider occlusion, zero-size/unreferenced colliders, and InteractiveCamera local Z+ occlusion.
- [ ] Add `rotationEuler` as an alternative input to Quaternion, and add a workflow to the skill for checking the left and right GripPose individually.
- [ ] Return schema, convergence, reference wiring, runtime interaction, visual, portability, and runtime state preservation as separate coverage, and express the overall status as `verified` / `partial` / `failed`.
- [ ] Detect and explain that changes to runtime clones/templates do not automatically propagate to existing instances, and design data-preserving migration as a future dedicated workflow.

### Skills, fixtures, completion criteria

- [x] Add camera Z+, single/double sided, UIX Graphic separation, world-space background material, the Grabbable save boundary, GripPose, `initialFields`, and runtime clone migration to `resonite-build`.
- [x] Add 0-node, interface global, element input plus globalizing within the module, Dynamic Impulse bridge, and module placement inside the portable root to `resonite-flux`.
- [x] Lock the distribution hash of bundled skills, and add `skills sync --check/--update`, which safely updates only unedited old skills. User-edited content or unknown content without a lock is protected as `SKILL_SYNC_CONFLICT` before any update.
- [x] Build minimal offline fixtures of the broken and fixed versions from the three cases. Machine-check the camera quaternion, teleporter closure, and UIX interface global/element binding.
- [x] Live tests create only unique `ResoLoop_Test_*` and clean up the exact IDs in finally. They do not change Root or existing content.
- [x] **P0 completion criteria with the current API:** Confirm teleporter item closure, stable resolution after reconnect, runtime data retention, offline fixtures for the three cases, and 0 mutations on the second run of the apply/deploy fixtures.
- [ ] **Additional completion criteria after the upstream API is unblocked:** Confirm camera capture via the real button and UIX Dynamic Impulse as runtime interactions. Until then, distinguish them from the overall result as structural-only coverage.

2026-08-31 implementation results: 87 offline unit tests and 5 integration harness tests passed, and 5 live integration tests also passed on `localhost:22599`. On a unique test root, we confirmed ID retention on Slot Parent updates, relocation of an owned root and pruning of old children, 0 mutations on the second apply, and strict item audit. We also reproduced Flux-SDK 1.9.0's `froox-docs --json` throwing an exception on the same-named `ToLower`, and worked around it with the normal metadata parser. The two incomplete interaction items remain because ResoniteLink 0.13.1 does not expose UIX `SyncDelegate` in definition/update, and does not expose the Dynamic Impulse helper or `CallInput.Trigger` as callable SyncMethods. Without guessing at the raw protocol, we documented the current state as structural-only in the skills and Known limitations.

2026-09-02 implementation results: Completed the P0 items that can proceed with the current public API. 105 offline unit tests and 5 integration harness tests passed, and 5 live integration tests also passed on Resonite 2026.9.1.1216 / ResoniteLink 0.13.1.0 at `localhost:21876`. On a real instance, we confirmed ownership root relocation preserving the world transform, pruning of old children, stable Slot/Component selectors, and 0 mutations on the second apply. The only remaining incomplete checks are those waiting on upstream APIs: WorldDelegate, Dynamic Impulse, `CallInput.Trigger`, Flux-SDK's `IButton global`, camera capture via the real button, and UIX runtime impulse.

## 2026-08-28 Improvement plan from breakout feedback

### Implemented this time

- [x] Normalize Lists whose elements are SyncObjects into structured values including child members, so diffs converge when they match the declared values. Confirmed that the false diff disappears for `Slider.SnapPositions` in a real world.
- [x] Always include `changes` in plan/diff JSON, and add `--changes-only`, `--creates-only`, `--deletes-only`, and `--summary`.
- [x] Add `find --under` / `--direct-children` / `--exclude-reference-only` and `inspect --component` / `--member` / `--components-only`.
- [x] Turn Flux-SDK's positioned diagnostics into an array, and return the stdout/stderr channel, parse/type/cascade classification, and `primaryDiagnostics`.
- [x] Return the ID from status as `connectionId`, and make explicit that it is not a stable world identity.
- [x] Add `type specialize`, which builds a closed generic name from an assembly-qualified open generic, and help for the subcommands involved in the incidents.

### Progress on the next P0

Flux manifest binding:

- [x] Confirm the public `DeployTarget.InputMap` / `OutputMap` of pinned Flux-SDK 1.9.0 and the structure of the generated Slots and Components.
- [x] Add a manifest schema that declares a module's `in` / `out` names as `source` / `drive` and connects them to `$slot:key`, `$component:key`, and `$member:key.MemberName`. The global/element generation method follows the ProtoGraph declaration.
- [x] Re-resolve connection target IDs from the world state's key, path, and type ordinal, and pass them to Flux-SDK's InputMap/OutputMap. When a resolved ID changes, update the hash and redeploy.
- [x] Reject unresolved bindings, mismatches between the manifest and the resolution result, and drives targeting something other than a member as structured errors before deploy.
- [x] In addition to offline contract tests, confirm a successful deploy of `Slot element` and the target wiring of a global reference with a dedicated `ResoLoop_Test*` live fixture.
- [ ] **Waiting on upstream API:** Resolve the `Invalid component type` that Flux-SDK 1.9.0 returns after wiring an `IButton global` reference, so that a global binding to PhysicalButton completes as a success of the whole module. Currently, the global reference Component generated inside the public SDK fails Resonite's type validation, and there is no public extension point for resoloop to replace the generated type. Keep the preflighted workaround of receiving it as `PhysicalButton element` and globalizing it within the module.
- [x] Validate type compatibility between declared Flux input/output types and world targets, and unconnected states, before deploy, and make them structured errors. After deploy, re-observe the module and binding targets to verify.

Safe interaction probe:

- [x] Require `safe: true` and the CLI's `--probe --yes`, and reject unauthorized probes.
- [x] Add a `set-member` transactional probe that temporarily changes a field, polls the after assertion, then restores the original value on success, failure, or cancel and confirms it by re-reading.
- [x] Verify restoration on success and on assertion failure offline, and also confirm the temporary change and restoration with a dedicated live fixture.
- [ ] **Waiting on upstream API:** Add a probe that sends a Dynamic Impulse, and a Dynamic Impulse with value/reference, once and with explicit permission. ResoniteLink 0.13.1 exposes no message/event API for sending Dynamic Impulses, and the operation is not exposed through general-purpose SyncMethod invocation either.
- [ ] **Waiting on upstream API:** Add a probe that safely triggers a ProtoFlux CallInput exactly once after checking its capabilities via Reflection. In ResoniteLink 0.13.1's Reflection, `CallInput.Trigger` is not listed as a callable SyncMethod, so it cannot be triggered with the public API alone.

### Next implementation candidates

- [x] Separate Flux deploy's return value from the actual module child, and return `parentSlotId`, `moduleSlotIdBefore`, and `moduleSlotIdAfter` from re-observed results.
- [x] Make it possible to declare the scope of transform management for existing Slots with `managedFields` and `preserveWorldTransform`.
- [x] Migrate Slot / Component stable keys with `migrateFrom`, updating state without recreating world objects.
- [x] Consolidate prunes under a stale parent Slot into a single deletion of the parent Slot, and checkpoint the state beneath it together.
- [x] In doctor, distinguish "managed-data not configured" from "Flux-SDK auto-discovery succeeded/unresolvable" via a build probe.

Flux binding and interaction probes are areas where guessing type names, member names, or messages can break the world, so we proceed in this order: pinned upstream verification, offline contract tests, then a dedicated `ResoLoop_Test*` live fixture.

## What we confirmed in practice

- From a declaration including nested Slots, Components, Lists, `colorX`, and Component/Member references, we were able to build a world of 69 Slots and 148 Components.
- Basic convergence behavior usable for re-applying the same declaration, and the safeguard that rejects ambiguous same-named Slots, worked.
- For the mirror's ButtonToggle, we confirmed structurally that the target Component and Member references were connected correctly.
- The first apply with the old implementation took more than ten minutes. After the P0 implementation, the same fixture took 9.45 seconds, and a re-apply with no changes took 1.83 seconds, 10 Link requests, and 0 world mutations (2026-08-26, same local environment).
- apply has progress, an upfront plan, request/command timeouts, and checkpoint resume, and can report the current position of long operations and the state after stopping.
- Stable keys and the state file made it possible to handle multiple same-type Components, rename Slots with explicit keys, and re-resolve from a different connection session.
- After the P1 implementation, the house fixture was split into 3 files with include, and 22 boxes and 4 table legs were turned into prototypes. It kept 69 Slots and 148 Components, and the declaration size decreased by 8.1%, from 46,178 bytes to 42,430 bytes.
- Since ResoniteLink 0.13.1 has no screenshot/event stream API, we adopted the policy of using deterministic camera-space SVG for visuals, probing interactions only when a public SyncMethod exists, and machine-classifying everything else as structural-only.

## P0: A practical iteration loop

### 1. Speeding up and measuring apply

- [x] Add `--profile`, which measures the number of Link requests, processing time, and cache hits.
- [x] Cache Component definitions, Slot snapshots, and reference resolution results per apply.
- [x] Batch Field updates and read-backs as far as the public API allows, and remove unnecessary re-fetches.
- [x] Make the house-world fixture a performance regression test, and make the first apply at least 5x faster than the current state in the same environment.
- [x] On a second apply with no changes, perform no writes, and record the request count and elapsed time.

Completion criteria: We can explain in JSON where time was spent, and house-world iterations have a practical wait time rather than taking minutes.

### 2. Timeout, cancel, progress display

- [x] Apply timeouts not only at connection time but also to each Link request and to the whole command.
- [x] Propagate Ctrl+C safely, and report completed and unprocessed targets.
- [x] Show `apply` validation, creation, update, and reference resolution progressively on stderr, with counts and target paths.
- [x] When `--json` is used, do not break the final result on stdout, and allow NDJSON progress to be selected when needed.

Completion criteria: Hangs do not continue indefinitely, and the user can judge the current position, the remaining amount, and the state after stopping.

### 3. validate and plan before mutation

- [x] Detect schema, value shapes, duplicate keys, and unresolved references without a connection using `resoloop validate <file>`.
- [x] Add a strict validation mode that also uses the connected instance's Reflection results.
- [x] List create/update/no-op/error before mutation with `resoloop plan <file>`.
- [x] Allow forward references, and start mutation only after all references can be resolved.
- [x] Make schema version mandatory, and explicitly reject incompatible input.

Completion criteria: Failures caused by wrong types, reference mistakes, or ambiguous targets are, as a rule, found before the world is changed.

### 4. Persistent identity, resume, ownership boundaries

- [x] Keep Slot/Component stable keys across sessions in a state file.
- [x] Allow multiple same-type Components to be updated uniquely by key and type ordinal.
- [x] Detect session changes, reject old IDs, and re-resolve from key/path/type ordinal.
- [x] Add checkpoints that allow resuming after an interruption by reusing completed operations.
- [x] Declare the root boundaries owned by resoloop, and do not update unverified existing roots without an explicit `--adopt`.

Completion criteria: The same declaration can be safely re-applied from a different session, and after a mid-run failure it can resume without creating duplicates.

## P1: Verifiable content development

### 5. Visual and spatial verification

- [x] Implement `resoloop capture` with the public API, specifying an explicit camera, resolution, and output location. Supports JPEG/PNG capture via InteractiveCamera.Capture and local photo export. Deterministic SVG projection is also kept for offline use.
- [x] Add a scene summary that checks world bounds, placement, missing materials, and invalid references for groups of Slots.
- [x] Allow camera bookmarks and representative views to be declared in the manifest.
- [x] Put capture SVG and scene summary JSON in a format that can be compared from CI as artifacts.

### 6. Gimmick behavior verification

- [x] Create a specification for `resoloop test`, with assertions that read Field/Reference and monitoring of before/after changes.
- [x] Add interaction probes such as Button press only when safely possible with the public API.
- [x] Turn the mirror example into a fixture, and verify ButtonToggle's target/member wiring and the on/off result when using a probe.
- [x] In environments where runtime events cannot be invoked, clearly report that verification is structural only.

### 7. Safe diff convergence

- [x] Output create/update/rename/delete candidates and their reasons as JSON with `resoloop diff`.
- [x] Implement rename by stable key, avoiding delete-and-recreate behavior.
- [x] Limit deletion to within the ownership boundary, and require a preview and an explicit `--prune --yes`.
- [x] Show per operation whether rollback is possible on failure, and output recovery steps when it is not atomic.

## P1: Expressiveness of the declaration format

### 8. Reuse and file splitting

- [x] Add include, parameter, and variable to centralize common materials and dimensions.
- [x] Add prefab/prototype and instance, and repeat for arrays and grids.
- [x] Design a reference syntax that handles `$slot:key`, Components, Members, and assets uniformly.
- [x] Put limits on circular includes, key collisions, and expanded size.
- [x] Rewrite house-world.json with multiple files and reusable parts, reducing the declaration size by 8.1%.

### 9. Supported types and assets

- [x] Bulk writes of Lists with supported scalar/reference elements
- [x] JSON handling of `colorX` and named floating-point values
- [x] Element-level diff preview plus bulk update for Lists, and reading/writing Dictionary and SyncObject
- [x] Type specification for generic Components and validation via Reflection
- [x] Boundary tests for asset URIs, enum flags, nullable, and nested values
- [x] Import/reference lifecycle for assets such as material URIs, textures, audio, and meshes

## P1: Iterative ProtoFlux development

- [x] Safely redeploy only successful `flux watch` builds to a verified parent.
- [x] Handle module manifests, multiple modules, and dependency order.
- [x] Show structural diffs before and after deploy, and the recovery policy on failure.
- [x] Add Flux-SDK version compatibility tests and representative graph fixtures.
- [x] Integrate world declaration stable keys with ProtoFlux references.

## P2: Adoption, distribution, operations

### 10. versioned release

- [x] Publish an immutable, versioned dotnet tool package. As the first preview, `ResoLoop 0.1.0-preview.1` was published to nuget.org.
- [x] Run build, offline tests, and a package install smoke test on Windows CI.
- [ ] Prepare an opt-in live test job that always operates only under a dedicated `ResoLoop_Test*`.
- [ ] Diagnose version compatibility between the `resoloop init` template and the CLI/schema.
- [ ] Prepare a changelog, an upgrade guide, and a signing policy. Automation for NuGet Trusted Publishing via GitHub OIDC and GitHub prerelease creation is already implemented.

2026-09-02 implementation results: Published to nuget.org a framework-dependent .NET 10 tool distributed via `dotnet tool install --global ResoLoop --version 0.1.0-preview.1`. Windows CI runs build, 106 offline unit tests, 5 integration harness tests, pack, install to an isolated tool path, `init`, the bundled skill check, and generated manifest validation. Releases use a short-lived NuGet API key via GitHub OIDC and store no long-lived secrets. While keeping the repository private, the corresponding AGPL source is bundled in `source/` of each nupkg, and the workflow checks for the required source/build files. The Trusted Publisher is pinned to the permanent GitHub repository ID and allows only the exact package ID `ResoLoop`.

### 11. Diagnostics and observability

- [ ] Add strict exit codes for automation to `doctor --json`.
- [ ] Safely detect the Resonite log path, and gather settings, versions, and recent errors into a diagnostic bundle.
- [ ] Evaluate Link event/log streaming using only available public APIs.
- [ ] Add structured logs that can correlate request ID, target key/path, and elapsed time.
- [ ] Add adapter contract tests for ResoniteLink Beta / Flux-SDK updates.

## Implementation order

1. Add measurement first, then shorten apply time with request caching and fewer unnecessary read-backs.
2. Add timeout, cancel, and progress to make long operations controllable.
3. Implement validate/plan to settle the whole input before mutation.
4. Introduce stable identity, checkpoints, and ownership boundaries to complete safe re-application.
5. Close the result verification loop with screenshot/scene assertion/interaction probes.
6. Expand reuse syntax, types and assets, ProtoFlux, and the distribution foundation in sequence.

The P0/P1 items from the old house-world are complete. For the next P0 from breakout, the stable Flux binding foundation, binding type compatibility and unconnected-port preflight, upfront rejection of interface globals, the transactional `set-member` probe, re-observation of actual module child IDs, the transform management policy, stable key migration, consolidated parent Slot prune, and the managed-data build probe are complete. Actually firing Dynamic Impulses and CallInput is waiting on upstream APIs, because ResoniteLink 0.13.1 does not expose callable SyncMethods or a general-purpose event API. The constraint that ResoniteLink has no transaction, framebuffer, or general-purpose event API is made explicit as non-atomic checkpoint recovery, deterministic SVG, and a structural-only capability. We continue to recommend introducing resoloop from a dedicated `ResoLoop_Test*` Slot that it manages, and running `validate --strict` and `diff --changes-only` first.
