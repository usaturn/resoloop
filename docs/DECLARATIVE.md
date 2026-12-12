[English](DECLARATIVE.md)｜[日本語](DECLARATIVE.ja.md)

# resoloop schema v1 authoring

Built-in UIX recipes can be used directly inside `children` as `{"$recipe":"button","$with":{"key":"accept","rect":{}}}`. The argument specification is shared with the existing recipes, and generated keys are prefixed with `uix-<recipe>--<key>`. Missing and extra arguments are rejected together, and no visual settings are added. Child nodes are expanded only once, after the scope of each instance/repeat has been fixed. Existing `$prototype`/include keep their previous keys. Switching to the built-in syntax is a key migration, so do not mechanically rewrite manifests that have already been applied. See the [wiring examples](../skills/codex/resonite-uix/references/recipes.md).

`observe '$member:KEY.FIELD' [...] --state STATE --json` reads 1 to 64 explicit fields read-only. Duplicate selectors are removed, and the same Component is read only once per call. The return value has `count`, `components`, and `values` keyed by selector. Each value keeps the Component ID/type and the existing MemberValue (kind/id/type/value/targetId, etc.). A missing member is a failure, not a partial success. The ambiguity rejection on reconnection through normal stable reference resolution is kept. Reads across Components are not atomic, and the limit of 64 selectors does not limit sizes inside list/nested members.

A new declaration can be generated with `resoloop manifest scaffold --output NEW_FILE.json --key KEY`. `schema list` / `schema describe TOPIC --json` return the partial specification and minimal examples tied to the CLI's type definitions. Source expansion such as prototypes/include is separate from runtime Component Reflection. A camera's position/target are 3 numbers, schemaVersion is the string `"1"`, and cameras is an object keyed by bookmark name. See also [generation, identification diagnostics, and automatic capture](AUTHORING-ASSISTANCE.md).

`resoloop` expands multiple JSON sources and then validates them all at once as schema v1. Expansion runs without a connection, and circular includes, unresolved parameters, stable key collisions, and violations of the default limits of 10,000 JSON nodes / 10 MiB / 64 source files are rejected before mutation. The JSON node count includes fields and values; it is not a Slot count. Included files are added to the same budget. For a large single ownership, you can specify `"limits": { "expandedNodes": 20000 }` at the root (integer 1–250000). The byte and file limits do not change. The compilation result returns the expanded node count, the configured limit, and the byte count. Raising the limit does not guarantee runtime processing time or a comfortable scale.

## Include, parameter, prototype, repeat

UIX structural prototypes can be obtained with `resoloop uix recipe list` / `describe NAME` / `export NAME --output NEW_FILE.json`. They use the same budget, key collision checks, and owned state as ordinary includes, and no new runtime language is added. For the connection points of button, boolean-state, scroll-content, value-state, text-input, toggle, choice, and slider, and for how the caller composes the visuals, see the [recipe reference](../skills/codex/resonite-uix/references/recipes.md). init/skills sync also distribute the JSON assets and protect user edits.

~~~json
{
  "include": ["materials.json"],
  "schemaVersion": "1",
  "ownership": { "key": "my-world" },
  "parameters": { "spacing": 1.5 },
  "variables": { "rootName": "ResoLoop_Test_MyWorld" },
  "prototypes": {
    "box": {
      "slot": { "key": "box-${i}", "name": "Box ${i}", "position": [0, 0, 0] },
      "components": []
    }
  },
  "slot": { "key": "root", "name": "${rootName}", "parent": "Root" },
  "children": [
    {
      "$prototype": "box",
      "$with": {},
      "$repeat": { "count": 4, "as": "i", "offset": ["${spacing}", 0, 0] }
    }
  ]
}
~~~

When `${name}` is the whole value, it is substituted keeping its number, array, or object type; inside a string, it is embedded as a string. `$instance` is an alias of `$prototype`. `$with` holds instance-specific values, repeat's `as` is a 0-based index, and `offset` is a 3-element vector added to each instance's position. Slot/Component keys after expansion must be unique across the whole declaration.

Includes are loaded in the order written; `children`, `components`, and `tests` are concatenated, and objects are merged. The later root document overwrites scalars. Include paths are relative to the declaring JSON file.

## Stable reference

- `$slot:key`: Slot ID
- `$component:key`: Component ID (the old `$ref:key` is also supported for compatibility)
- `$member:key.Member`: Component member ID
- `$slot-member:key.Rotation`: public field ID of a declared Slot (Position / Rotation / Scale / Name / Tag / Parent / IsActive / IsPersistent / OrderOffset)
- `$asset:key`: imported asset URL or declared URI

Forward references can be used. Mutation starts only after all references are confirmed to be declared and, in strict mode, after Components/members are confirmed to exist in runtime Reflection. Closed generic Component types are also passed to Reflection without transforming the string.

Slot fields use `$slot-member` to distinguish them from Component fields. Example: a Spinner confirmed via Reflection with `"_target": "$slot-member:crystal.Rotation"`. The actual field ID is taken from the current Slot, and if the same world session cannot be confirmed, it is re-resolved from the Slot path in state. Unknown Slot keys / public field names are rejected before mutation. Exclude a driven rotation from `managedFields` or split it out into a child of a fixed-placement Slot so that re-apply does not roll back the motion. This is syntax for a reference value and is not used for set-member probes for Components. Flux manifest bindings currently support only the existing Component member syntax.

Structured values such as vector, quaternion, and color/colorX take a JSON array or an `x/y/z/w` / `r/g/b/a` object as canonical input. The older comma string is also accepted as compatible input, and if it is the same value as the runtime object representation, the second apply produces no diff. An invalid element count or number is rejected before mutation with the target type and an accepted example.

A Component's `fields` are converged on every apply. Counters, history, selection state, and other values that the runtime updates can be put in `initialFields`; they are then initialized only at creation and are not overwritten by adopt or re-apply. However, in an apply that recreates a Component because a list member declares fewer elements than the live one (`recreate` in the plan), `initialFields` are set again on the new Component, so the values return to their initial values, and undeclared members also return to the type's defaults. If there are multiple Components of the same type and they need to be identified on reconnection, specify the member names of immutable managed values in `identityFields`. An identity field must also exist in `fields` or `initialFields`. State stores not only the type ordinal but also the index within the Slot, the set of managed members, and the identity values, and stops with `STABLE_COMPONENT_AMBIGUOUS` when multiple candidates remain. After apply deletes or moves a Component, the indexes of the keys remaining in the same Slot are also re-saved to match the live order. A stable selector for an interrupted recreation (state with a leftover `supersededId`) or an unconfirmed index (`componentIndex: -1`) is resolved only when the current saved ID can be confirmed in the same world session. If the session has changed, if the current session is unknown, or if the saved ID is empty or gone, it does not fill in by type or position even when there is only one candidate, and stops with `STABLE_COMPONENT_AMBIGUOUS`. Keep the state, confirm the Component that corresponds to the ownership, and recover.

`initialFields` limits writes to creation time. References declared with a stable selector still become checkpoint matching conditions in that case. If another Component drives a reference at runtime, declare the driver's wiring and remove that reference from the receiver's `fields` and `initialFields`. You can keep using `initialFields` for initial values such as numbers, strings, and selection state.

The CLI's `validate --strict`, `plan`, `apply`, and `test` automatically add `FrooxEngine.AI_GeneratedContent` to the ownership's working root and converge `Source` to the name and version of the running resoloop (e.g. `[resoloop 0.1.0]`). Among child Slots, the same Component is also added to roots with `runtimeRelocatable: true` and to roots that have `Grabbable`, `RawDataTool`, `AvatarRoot`, or `ObjectRoot`. This automatic Component is included in plan and state, and the second apply does not write it. The input JSON itself is not rewritten. The low-level `slot create` likewise tags the Slot created by that command itself as the root of a generated object.

## Transform management and stable key migration

When bringing the placement of an existing Slot into a declaration, you can explicitly narrow the transforms that resoloop manages.

~~~json
{
  "slot": {
    "key": "panel-v2",
    "migrateFrom": "panel",
    "name": "Panel",
    "position": [0, 1, 2],
    "scale": [1, 1, 1],
    "managedFields": ["scale"]
  },
  "components": [{
    "key": "grabbable-v2",
    "migrateFrom": "grabbable",
    "type": "FrooxEngine.Grabbable"
  }]
}
~~~

`managedFields` accepts `position`, `rotation`, and `scale`. When omitted, all declared transforms are managed. Specifying `preserveWorldTransform: true` on an existing Slot leaves these three local values unchanged. If `preserveWorldTransform` and `managedFields` are both specified, preservation takes precedence. The Slot name is managed regardless of either setting. A parent change that keeps the stable key becomes `relocate` in the plan, and the Slot ID is kept through ResoniteLink's Parent update. `relocationTransform` is `local` (default) or `world`. `local` uses the current local values / normal managed fields under the new parent as well. Because Resonite keeps the world transform on a Parent update, `local` writes back position/rotation/scale in the same update as Parent (declared values for managed targets, and pre-move values for the others, including fields being driven). `world` observes the transform chains of the old Slot and the new parent from Root and recalculates local position/rotation/scale that keep the world matrix. An existing transform under `world` is no longer managed from then on, and the second apply does not return it to the declared local values. For a new Slot, either policy applies the declared values as initial values.

For an item root that moves outside its declared parent only at runtime, for example when equipped, you can specify `runtimeRelocatable: true`. Declare at least one managed Component on the same Slot to serve as matching evidence after reconnection. When the world session differs or identity cannot be confirmed, resoloop searches under Root up to depth 64 and re-resolves only when the Slot name and the managed Components' types, member sets, and `identityFields` match uniquely. If multiple candidates have the same evidence, it stops even if a candidate is on the saved path. When adding a Component stopped partway, reservations for additions whose creation has not been confirmed, including checkpoints in the old format, are used neither for Slot matching nor as deletion targets of `--prune` (reservations for recreations that change the type are excluded from this). If the Slot can be uniquely confirmed with existing managed Components, the same apply can be re-run. A Slot that does not yet have a managed Component to serve as matching evidence (one that stopped partway through creation) is matched by its saved path and its creation resumes. If the item's root Slot is not at the saved path and a Slot with the same name exists elsewhere in the world, it may have been moved by equipping or similar, so resoloop stops without creating it. Reservations for additions whose creation has not been confirmed are not resolved from type or position even via a stable selector, and stop with `STABLE_COMPONENT_AMBIGUOUS`. Records of runtimeRelocatable Slots whose IDs could not be confirmed are not deleted by `--prune` even if a Slot exists at the saved path. If the evidence is incomplete, keep the state and check the live Slot and managed Components. While an item is outside its declared parent, `plan`/`apply` stops with `APPLY_RUNTIME_RELOCATABLE_ACTIVE` before mutation, so an equipped item is neither duplicated nor forcibly returned. Drop it back into its declared parent and then apply.

When changing the explicit key of a Slot / Component, you can specify one old key with `migrateFrom` on the new key. Only state is migrated, so the corresponding world object is not deleted and recreated. If both the old and new keys are in state, if the old key is left in the same declaration, or if the migration source is used in multiple places, it is rejected as an ambiguous migration in validation or plan. After the migration has been applied and checkpointed, `migrateFrom` can be removed.

## Asset

~~~json
{
  "assets": {
    "albedo": { "kind": "texture", "source": "assets/albedo.png" },
    "mesh": { "kind": "mesh", "source": "assets/mesh.resonitelink.json" },
    "material": { "kind": "material", "source": "resdb:///..." }
  }
}
~~~

Local `texture`, `audio`, and ResoniteLink `ImportMeshJSON` use the public import API. The source hash and the returned URL are checkpointed to the ownership state, and the asset is re-imported only when the content changes. Absolute URIs such as `resdb:` can be referenced as is. Materials are either declared as in-world Components or use an existing asset URI.

From Blender, `resoloop blender export FILE.blend --output NEW_DIRECTORY --name NAME --parent VERIFIED_PARENT` can generate an apply bundle including mesh, images, and material wiring. Uniform static mesh JSON is converted by the adapter to the official binary API before sending, keeping UV channels. By default, image paths must be readable from the Resonite host. For a different host or a container, pixels can be sent with `--texture-transfer data` ([texture transfer methods](TEXTURE-TRANSFER.md)). See [Blender authoring](BLENDER.md).

## Camera, scene artifact, test

~~~json
{
  "cameras": {
    "main": {
      "position": [0, 3, -8], "target": [0, 1, 0], "fieldOfView": 60,
      "width": 1280, "height": 720, "representative": true
    }
  },
  "tests": [{
    "name": "toggle wiring",
    "assertions": [
      { "target": "$component:toggle.TargetValue", "expected": "$member:renderer.Enabled" },
      { "target": "$component:renderer.Enabled", "expected": false, "phase": "after" }
    ],
    "probe": { "target": "$component:worker", "method": "Run", "arguments": { "count": 1 }, "safe": true },
    "timeoutMs": 2000, "pollMs": 100
  }]
}
~~~

~~~powershell
resoloop scene summary content/main.json --output artifacts/scene.json --json
resoloop capture content/main.json --camera main --output artifacts/main.svg --json
resoloop capture content/main.json --camera main --output artifacts/main.jpg --json
resoloop test content/main.json --json
resoloop test content/main.json --probe --yes --json
~~~

`.jpg` / `.png` output of `capture` creates a dedicated InteractiveCamera from the explicit camera's world coordinates, look-at point, and vertical field of view, and shoots with the public Capture method. It reads the completed new image from the same Pictures/Resonite as Resonite itself (an existing OneDrive redirect target is also detected automatically) and returns `screenshotAvailable: true`. Another save location can be specified with `--screenshots-dir DIR`, and the wait time with `--capture-timeout 60`. The original photo is kept, and the dedicated Slot is deleted in finally. The manifest is not applied automatically. Avoid taking other photos during capture. If the game converts PNG to JPEG, specify `.jpg` or enable Keep Original Screenshot Format. For details, see In-game screenshots in the README.

`.svg` output is the existing deterministic offline projection, with `screenshotAvailable: false`. In CI, SVG and scene JSON can be compared. The scene JSON from `scene summary` and from capture reports declared world bounds, placement, missing materials, and invalid references.

A normal `test` validates only the Field/Reference structure. A probe requires both `safe: true` in the manifest and `--probe --yes` on the CLI. If the method is not in public Reflection, it is not called, and `structuralOnly: true` and the unevaluated after assertions are reported explicitly. If the method is available, it is called through the public SyncMethod API, and after assertions are polled until timeout.

To validate only a field's temporary state without using a public method, you can use a transactional probe.

~~~json
{
  "probe": {
    "kind": "set-member",
    "target": "$component:button.Enabled",
    "value": false,
    "restore": true,
    "safe": true
  }
}
~~~

`set-member` targets fields only; after polling the after assertions during the change, it restores the original value and re-reads it to confirm, whether the result is success, failure, or cancel. `restore: false` is rejected. The existing method probe is the default when `kind` is omitted.

To try multiple conditions together, such as width and long text, use `set-members`.

```json
{
  "probe": {
    "kind": "set-members", "safe": true, "restore": true,
    "values": {
      "$member:canvas.Size": [320, 240],
      "$member:label.Content": "A longer paragraph for the narrow layout."
    }
  },
  "assertions": [{ "target": "$member:canvas.Size", "expected": [320, 240], "phase": "after" }]
}
```

`values` specifies 1 to 32 Component fields, and the existence, type conversion, and duplication of all targets are validated in advance. After the values are saved, they are written in order, and on failure or cancel, the fields whose write was attempted are restored in reverse order and re-read. One restore failure does not abort the rest, and selectors that could not be restored are returned in `targets` of `PROBE_RESTORE_FAILED`. This is not an atomic transaction; do not run it on fields that other users are editing at the same time. The same `test --probe --yes` as usual is required. This is field validation; text wrapping, scroll end, and real clicks are checked separately through capture or real interaction. See the [UIX sample](../examples/uix-responsive.json).

In addition to member values, assertions can handle the existence of `$component:key` and `kind: "child-count"`. child-count can specify `name`, `componentType`, a fixed `count`, or a `delta` from before the probe. Missing `assertions` is `APPLY_TEST_ASSERTIONS_MISSING`. Unknown properties are not silently ignored; for example, `arguments` is suggested for `argumnts`.

## Diff, rename, prune, recovery

~~~powershell
resoloop diff content/main.json --json
resoloop diff content/main.json --changes-only --json
resoloop diff content/main.json --deletes-only --json
resoloop apply content/main.json --prune --yes --json
~~~

`diff` returns create/update/rename/recreate/delete/no-op, the reason, and added/removed list elements, without changing the world. The JSON `changes` always contains everything other than no-op, and `--changes-only` / `--creates-only` / `--deletes-only` / `--summary` only narrow the display of `operations`. SyncObject lists are compared after normalizing child members into structured values. rename tracks the same Slot by stable key and updates its name. Delete candidates are only targets inside the ownership root recorded in state. IDs of stale Slots / Components that apply matched after the world was reloaded are saved to state at that apply's checkpoint (plan and diff do not write state). So they are not dropped from the targets even by `--deletes-only` or `--prune` run next in the same session. A normal apply does not delete. With `--prune --yes`, when there is a stale parent Slot, the Slots / Components under it are not deleted individually; the topmost stale parent Slot is deleted once and the corresponding state is checkpointed together. Only stale Components not contained in a parent are deleted individually.

ResoniteLink operations are not transactions. The context on failure includes `atomic: false` and the checkpoint path. After a partial failure, check the error-specific `recovery` and suggestions. With `APPLY_LIST_SHRINK_NOT_CONVERGED`, re-running without changing the cause may fail again, or, after rolling back the interrupted replacement, re-running with the same declaration may converge.

Checkpoint schema 2 stores exact name segments of Slots. Specifying something like `resoloop slot inspect 'path:["Root","A/B"," Label "]' --json` preserves separator characters and leading/trailing whitespace within names. A normal slash path is interpreted as hierarchy separators. State in schema 1 can be read and is migrated at the next save, but ambiguous name information that was lost is not restored. The declaration's schemaVersion stays `"1"`. Siblings with the same name are rejected in validation even if their keys differ. Before starting a deletion for a Component prune or move, the deletion of the old Component in a recreation, or the deletion for rolling back `APPLY_LIST_SHRINK_NOT_CONVERGED`, the saved indexes in the same Slot are checkpointed as an unconfirmed value (`componentIndex: -1`). Even if re-reading the Slot after the deletion fails, the indexes of Components whose saved IDs remain can be repaired in the same session (if the prune's deletion response was lost, re-run with `--prune --yes`). Keys being moved whose IDs were lost, and similar cases, are not inferred from position; resoloop stops. If the world is reloaded before the repair, it also stops before changes with `STABLE_COMPONENT_AMBIGUOUS`, so check the correspondence between state and the live world.

Checkpoints of generated content contain `worldSessionId` and the diagnostic connection ID `sessionId`. Checkpoints in schema 1 and 2 whose `worldSessionId` is missing or `null` can also be read. When the old and new non-empty `worldSessionId` match, saved IDs are matched against the current Slots and Components. When the IDs differ or identity cannot be confirmed, the saved matching information is used, such as the saved path, type, managed members, identity values, and reference targets. When saving a non-empty `worldSessionId` from a state where the same world could not be confirmed, raw IDs that could not be reconfirmed are emptied and the matching information is kept. If the current world session ID cannot be obtained, `null` is saved. Even when UDP is unavailable, normal operations whose targets can be confirmed with the matching information can continue. See [session discovery](DISCOVERY.md).

Even with the same display name, a new key is created as a new role and gets an ID separate from the prune target of the old role. A live/stale key owning the same Slot stops before changes with `APPLY_SLOT_OWNERSHIP_CONFLICT`. After lifecycle changes to Components/Slots, symbolic references are read back and repaired once, and if they are still not retained, `APPLY_REFERENCE_NOT_RETAINED` is returned. If an old driver occupies the target, check the plan with explicit prune. Prune is never enabled automatically.

When the same manifest has stable selectors for a driver and a receiver that can be confirmed via Reflection, `validate --strict` and the pre-validation of diff/apply stop before writing. The outer error code is `APPLY_VALIDATION_FAILED`, and the detailed code is `APPLY_DRIVEN_REFERENCE_CONFLICT`. The default text output shows, for each conflict, the driver's declaration location and key/member, and the receiver's declaration location and key/member. In JSON, the details can be checked in `code`, `path`, and `message` of `error.context.issues[]`. The target is a confirmed `DriveRef<AssetRef<T>>`. A normal `validate` checks the shape of the declaration and the syntax of references offline.

When looking up a Component again using saved references, members that still have a stable selector in `fields` or `initialFields` of the current expanded declaration are used for matching. When changing the reference target of such a member, the original Component is identified by the reference target in the previous checkpoint before updating it. After removing the condition, if the reference target is unresolved or the candidates cannot be narrowed to one while Components of the same type remain, resoloop does not use position and stops before changes with `STABLE_COMPONENT_AMBIGUOUS`. When pruning a key that has disappeared from the declaration, the reference conditions recorded for that key are used. In re-matching, even if a Component with the saved ID whose type, members, and identity match remains in the same Slot, if matching the saved references leaves zero candidates, it stops with `STABLE_COMPONENT_AMBIGUOUS` (`saved-reference-mismatch`). After removing a driven reference from the receiver's declaration, confirm with diff that the existing Component can be reused, and then apply. `observe` and Flux bindings resolve only from checkpoint information, so use the checkpoint updated by apply.

If, in the same world session, the Component with the saved ID has disappeared and another Component of the same type remains in that Slot, plan/apply stops before changes with `STABLE_COMPONENT_AMBIGUOUS` (`reason: saved-id-not-found`). The same applies when the identity of the world session is unknown and the observed Slot's ID has not changed. Even if type, members, and position match, a different Component is not taken over automatically. Keep the state and check the correspondence. If you can confirm that a managed target was deleted intentionally, back up the state, remove only that deleted Component's key from the state, and re-apply; a new managed Component is then created. If the session changed due to a world reload, the saved matching information is used as before.

ResoniteLink cannot delete list elements (sending a shorter list only replaces the leading elements). An existing Component whose list member declared directly under `fields` has fewer elements than the live one becomes `recreate` in the plan. A Component's type also cannot be changed in place, so a key whose declared `type` differs from the type saved in state also becomes `recreate` and is recreated with the new type. Nested lists, such as those inside a syncObject, are not covered by this recreation, and convergence is not guaranteed even if fewer elements are declared. apply creates a new Component in the same Slot, writes the declared fields, re-reads the lists to confirm them, then repoints the references of managed Components and deletes the old Component. As with moving a Component, this deletion does not need `--prune`. On the new Component, `initialFields` return to the declared initial values, and undeclared members return to the type's defaults. Components with no record in state (those brought in by the first apply of adopt) are not recreated but updated in place. Components that cannot be confirmed by saved ID (those matched by type and position for a key whose creation was interrupted) are also not recreated, and resoloop stops with `STABLE_COMPONENT_AMBIGUOUS`. It stops in the following cases.

- `APPLY_LIST_SHRINK_REFERENCED` (before changes): the old Component or its members are referenced by something for which no managed Component declares a reference at the same position (including undeclared children when only part of a syncObject is declared). Only the hierarchy that apply read (under `slot.parent`, up to the depth that apply reads) is checked; references from outside it are broken by the deletion of the old Component. Either declare the referrer as a managed target with `$component:` or similar, or remove the reference.
- `APPLY_LIST_SHRINK_NOT_CONVERGED` (at verification): the list remained longer than declared even on the new Component. Lists whose writes were deferred due to mutual references and similar are also read back before the old Component is deleted. Only replacements where the old Component remains and which can be deleted without breaking references are rolled back, and the state is restored. Not only replacements created by this apply but also resumed replacements created by a previous apply are covered when they can be rolled back safely. Replacements that are already referenced, or that cannot be reverted because the old Component is gone, are not deleted and are left in the context's `inProgress` and the checkpoint. If the runtime refilled the list, fix the declared element count or the cause of the refill and then re-run. If an interrupted replacement with no references was declared even shorter, after the rollback, re-running with the same declaration can recreate it from the old Component. Follow the error-specific `recovery` and suggestions.
- `APPLY_RECREATE_INTERRUPTED` (before changes): a recreation stopped partway and cannot be resumed automatically. If `reason` is `session-changed`, it cannot be confirmed that this is the same world session, due to a world reload, missing discovery results, or similar. Follow the error's suggestions and `stateFile` (state editing is required). The candidates also include unmanaged Components of the same type, and are not necessarily the pair of the old and new Components. The presence of references, lists, and position are observations, not proof of ownership. Delete with `resoloop component remove ID --yes` only the current IDs of candidates confirmed to be Components of the interrupted recreation; if you cannot confirm them, leave the candidates as they are, keep the state, and do not delete or edit by guesswork. Deleting candidates by hand shifts the subsequent Components in the same Slot forward, so use `position` and `slotKeys` in `candidates` to fix `componentIndex` in the state, and then re-run. If there are other keys of the same type in the same Slot, they cannot be distinguished automatically, so leave the state as it is and check each candidate's reference targets. If it is `key-not-declared`, putting the key back on the original Slot and re-running within the same session completes it. If the key is not needed, then remove the key and delete it with `--prune`. If it is `declaration-shrank`, declare at least as many elements as the new Component has, re-run in the same session, and shorten the declaration after the recreation has finished. If it is `replacement-unverified`, candidates in `candidates` whose lists match the declaration are likely to be the new Component created by the interrupted apply. If the declaration references a Component that the same apply creates later, apply creates it without initial values, so candidates whose lists are all empty may also be it. However, they cannot be distinguished from a user-placed Component with empty lists. Check with `resoloop component inspect ID`, delete with `resoloop component remove ID --yes` only those confirmed to have been created by the interrupted apply, and re-run. If no candidate fits, follow the error's suggestions (state editing is required).

Applies to the same checkpoint are serialized by a writer lock, and a conflict stops before world changes with `APPLY_STATE_BUSY`. Readers read a replaceable complete snapshot. Do not judge that something is running from the mere existence of a lock file, and do not bypass it by deleting a lock in use. This is not a mechanism that guarantees against conflicts where a different state writes to the same world object, or the consistency of the whole world being observed.

## Flux module manifest

See [examples/flux/resoloop.flux.json](../examples/flux/resoloop.flux.json). Declare source, Flux module path, and `dependsOn` for each module. Dependency cycles are rejected in advance, and only successful builds are deployed in topological order.

~~~powershell
resoloop flux validate-manifest examples/flux/resoloop.flux.json --json
resoloop flux deploy-manifest examples/flux/resoloop.flux.json --json
resoloop flux watch examples/flux/resoloop.flux.json --json
~~~

`validate-manifest` validates the manifest JSON, sources, dependencies, module signatures, and binding coverage before a live connection. Using `$slot:key` for parent requires `worldState` or `--state`. An explicit CLI `--state` is relative to the current directory, and `worldState`, `source`, and `deployState` in the manifest are relative to the manifest. In the same world session, saved IDs are verified. If the session differs or identity is unknown, they are re-resolved from the saved path and matching information. parent and bindings share the world session confirmation. Module inputs/outputs can be declared as stable bindings as follows.

~~~json
{
  "name": "controller",
  "source": "Controller.pg",
  "module": "Controller",
  "bindings": {
    "TargetSlot": { "target": "$slot:root", "mode": "source" },
    "Enabled": { "target": "$member:renderer.Enabled", "mode": "drive" }
  }
}
~~~

`source` uses the Flux module's `in` name as the key, and `drive` uses the `out` name. A source target is a slot/component/member, and a drive target is a member only. resoloop re-resolves the current IDs from world state and passes them to Flux-SDK's InputMap/OutputMap. If the binding declarations and the resolution results do not match, it does not deploy. Deploy state stores the hashes of source, bindings, and transitive dependencies, and the module child ID after replacement, and reports no-op/update and non-atomic recovery. In the result, `parentSlotId` is the deploy destination, and each module's `moduleSlotIdBefore` / `moduleSlotIdAfter` are the actual module children re-observed directly under parent. The hash does not include session-scoped target IDs; IDs are stored separately in deploy state.

A module with bindings whose source and dependency hashes match, including when the IDs are the same, is treated as no-op only after reading directly under the module at depth 1 and confirming the connection of **each binding name, direction, and current target**. It matches the input references in the named Slots `Input:` / `Input:[Elem]` / `Input:[Global]` of Flux-SDK 1.9.0 (for normal inputs, also the connection from Source), and the Drive and Node connections of the `Output:` Slot. It is not enough for all target IDs to merely appear somewhere in the module. Duplicate Slots with the same name, broken connections, information that cannot be obtained, and unsupported structures are not treated as no-op and are redeployed. This repairs swapped connection targets and wiring changes with the same IDs, while keeping correctly wired modules from being replaced after save/reload, preserving their `store`/`sync` state. Even when the verification callback is omitted in the programmatic API, modules with bindings are redeployed. watch detects changes and redeploys only successful builds to the verified parent.

Deploy state with bindings from 0.2.0 has different hashes, so redeploy once to update it to the new format. State that includes the added `targets` cannot be read by 0.2.0. Redeploying initializes the runtime state inside the module, so save any values you need before migrating from old state or redeploying a structure that cannot be verified.

manifest deploy matches the `in`/`out` signature of the source header with the bindings one-to-one before proceeding to build/deploy, and checks direction, world target type, and whether drive targets are members. Scalar aliases such as `int`/`int32`/`System.Int32` and `bool`/`System.Boolean` are equivalent. `Packing 0 ProtoFlux nodes` in the build result is `FLUX_EMPTY_MODULE`, and an unwired port is `FLUX_MODULE_PORT_UNBOUND`. In Flux-SDK 1.11, a module child is created directly under parent with the declared name plus `.pg`, and replaces a child with the same name, so modules that would have the same name (such as multiple entries of the same module) are rejected as `FLUX_MODULE_CHILD_COLLISION`. Handle multiple instances together in one module, or split them into manifests with different parents. Interface globals such as `IButton global` in Flux-SDK 1.9.x are rejected before deploy to avoid a known non-atomic failure. Use `asDrivenGlobal` inside the module from a concrete Component's `element` input, or, for events only, choose a Dynamic Impulse bridge.

When using many instances of the same type, such as bullets or targets, do not duplicate a full controller graph in each template; limit template-local Flux to unavoidable processing such as Drivers. Store instance state in namespaced DynamicVariables with unified types, and consolidate bounded pool allocation, updates, collisions, reset, and reuse into a single controller module. Define the behavior when the pool is exhausted, and reset all state before reuse.

## Portable item audit

~~~powershell
resoloop item audit Root/MyItem --strict --json
~~~

For an item used as a RawDataTool, in addition to the portable audit, run the following before equipping.

~~~powershell
resoloop tool audit '$slot:tool-root' --state .resoloop/state/tool.json --depth 16 --json
~~~

`tool audit` checks that RawDataTool.TipReference points inside the item root, that left and right GripPoseReference.HandSide exist, and that the local Z+ of each GripPose faces the tip direction (dot 0.8 or more by default). This is a structural check of geometry, so even on success, the Primary action and the actual feel of equipping remain `structuralOnly: true`.

Before saving a Grabbable, the Slots, Components, and nested members under the root are checked as a reference closure. Normal references and Flux references outside the root are classified as errors that break after saving, references that assume reacquisition such as User as runtime-context warnings, and IDs or stable selectors specified with `--allow-external` as explicit allowances. In strict mode, warnings also fail. Put the Grabbable, Flux modules, and runtime targets in the same save root before auditing.

When intentionally allowing external references whose target IDs change per session, such as engine default shader/font/material, first check the Component type and member path in the normal audit result, and specify the exact role, like `--allow-external-role PBS_Metallic:_shader`, `--allow-external-role TextRenderer:Font`, and `--allow-external-role 'TextRenderer:Materials[0]'`. A role allowance does not automatically infer that the target is an engine default. It is a stable declaration that you have reviewed that member as acceptable to depend on externally. Do not allow by broad type; use only the member paths that appear in the audit result.
