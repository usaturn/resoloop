[English](UIX-FEEDBACK.md)｜[日本語](UIX-FEEDBACK.ja.md)

# UIX Test 13 Evaluation and resoloop Improvement Plan

2026-09-14. The subject is all 3 turns of the Codex task "Create Resonite UIX template" (`01a09ed6-05ff-7440-8435-f393732e69b2`), plus the authoring sources, Reflection, verification JSON, and real screenshots left in `../rloop-test13/`. We traced the initial build, the fixes to interaction and shared assets, and the responsive conversion and user feedback. Below we record the original improvement plan, and the scope later implemented in the source tree along with its verification results. The package has not been published.

## Implemented scope

- Added `resonite-uix` and 3 references for Assets/Layout/interaction. The 6 skills plus references are distributed by init/sync, and lock schema 2 tracks hashes per file. Loading schema 1, updating unedited files, full-preflight protection of user edits, and recovery of missing files are covered by regression tests.
- Reproduced with a minimal test, and fixed, a bug where a new Component key on a managed Slot reused an existing Component by ordinal. ID overlaps among active keys, migration sources, and prune are rejected before writing as `APPLY_COMPONENT_OWNERSHIP_CONFLICT`. Use migrateFrom for renames.
- Moving to a new parent is now done after Component creation and field/reference setup are finished. We reproduced the Image rendering loss live, and with a move into a prepared parent and a corrective apply confirmed the display, preservation of Slot IDs, and a re-apply of 0. Resuming from an interrupted checkpoint is also covered by an offline test.
- Added `uix audit`. Within a depth/Slot budget it summarizes public fields of Layout, Fitter, Mask, ScrollRect, drivers, and so on, and reports Graphic conflicts, missing Rects, Fitters lacking a size source, and observation truncation. It does not summarize body Content. computed size is unknown and verification is partial. The budget limits detailed reads and output; it does not limit the traffic for listing each Slot's direct children.
- Added `limits.expandedNodes` (default 10000, maximum 250000) and a display of the expansion result's limit. includes also share a single ownership/state and budget, and the 10 MiB / 64 source file limits are kept. Boundaries, invalid values, and large loads are tested. In a standalone local measurement, loading 40,000 Slots, 160,005 JSON nodes, and 3,897,870 bytes took 689 ms with about 256 MB of cumulative managed allocation. This is not a guarantee of peak resident memory or runtime apply performance.
- Added the `set-members` probe. It implements preflight of all targets, saving, sequential writes, and on success/failure/cancel restoration in reverse order followed by re-reading. Even if a restoration fails it continues restoring the other targets and returns the failed selectors. This is distinct from atomic processing or real-input verification.
- Added `examples/uix-responsive.json`. It shows a shared font, equal-width cards, IgnoreLayout, variable content height, Mask/ScrollRect, and width plus long-text probes. With a live fixture we captured normal/narrow/long-text/end/wide cases and confirmed restoration of original values, font sharing, and a re-apply of 0. Rows were set to Top alignment so that long and short cards would not be hidden by center alignment.

The real environment was the user-specified `ws://localhost:3207`, Resonite 2026.9.9.1136 / ResoniteLink 0.13.1.0. Experiments ran inside a unique `ResoLoop_Test*`, and in finally the root's ID, name, and parent were re-observed before deletion. Final images, observations, and deletion records were saved locally in `artifacts/uix-final/` (not tracked by git). The original Test 13 and the user's creations were not modified.

Future scope: exported stable references across multiple manifests, extraction of a part's dependency closure, Slot paths containing the separator character, local font import, additional fixtures for Text/Mask migration and input state, and save/re-retrieve and multi-user verification. The public API cannot provide the computed Rect, and we do not substitute declared sizes for it. The sample font uses an external URL; we do not bundle the font binary or guarantee portability.

Final verification: `dotnet build ResoLoop.slnx --no-restore` had 0 warnings and 0 errors. `dotnet test ResoLoop.slnx --no-build` passed 220 offline tests and 11 non-connected integration harness tests. Separately, 2 UIX fixtures plus 6 existing end-to-end tests, 8 in total, passed live on 3207. Skill format validation and the diff whitespace check also passed. The capture fixtures use the same screenshot directory, so they were run serially, and the images were inspected visually.

## Evaluation

The final result is 5 boards and 41 standalone parts. At the final audit there were 1,095 Slots and 3,035 Components, 35 shared providers in the top-level Assets, and 1 explicitly allowed external shader reference. Re-applying the 5 manifests produced 0 creates, updates, and deletes, and 23 items such as inputs and selection values before and after migration also matched. The effect of asset sharing can be confirmed from the provider structure, but reductions in GPU memory, FPS, or transfer volume were not measured.

The user confirmed input, and interaction and scrolling after the responsive conversion. There are verification records for Core at widths 480 / 1120, scrolling to the end, long-text cards, and the states of press, Switch, Tabs, and Pagination, and this time we also checked real screenshots of narrow, wide, long-text, and Switch off. The long-text card keeps its width, wraps its body text, and grows in height without overlapping the button below.

On the other hand, the first result was centered on fixed coordinates, and the TextField focus setup and asset sharing were only fixed after additional instructions. The responsive turn took about 89 minutes, and beyond layout adjustment, the major burden was old Component identification and recovering from rendering loss. We prioritize a skill that decides reuse boundaries, Layout, and state owners from the start of new authoring, and core fixes that make migrating existing content safer.

The verification scope has limits. Verification of the 41 parts was offline validate for all plus strict for 5 representative kinds; it does not prove independent generation, interaction, or save/re-retrieve for every part. The existence assertions of `resoloop test` remain `structuralOnly / partial`. Driver checks by switching values directly, real input, real screenshots, re-apply, and save portability are treated separately. Multi-user interaction and re-retrieval after saving to the inventory are unconfirmed.

## 1. Knowledge to capture in skills first

Add a standalone `skills/codex/resonite-uix/SKILL.md` and apply it to new UIX authoring, fixes, and responsive conversion. Point to it from the existing `resonite-build`, and do not duplicate the shared Reflection, ownership boundary, and apply procedures. Keep the essentials needed for decisions in the body, and split details into `references/assets.md`, `references/layout.md`, and `references/interaction-and-migration.md`.

The following is the design of what to include. Rather than fixing values or structures for all UIs, it explains which symptoms and requirements lead to which choice. The measured environment this time was Resonite `2026.9.9.1136` / ResoniteLink `0.13.1.0`. In future builds too, check types, members, and enums with the target environment's Reflection.

### Organizing assets and reuse boundaries

- **The unit of sharing is the item that is saved and distributed.** Consolidate fonts, FontChains, textures, SpriteProviders, and materials into the item's top-level Assets and share them across parts. Do not move them to the world Root and out of what is saved.
- **Separate Assets from normal UI placement.** This time's `Fonts / Rounded sprites / Icons / Materials` is a clear example of categorization. Place providers in Slots with role names, and do not mix them into children that are Layout targets.
- **Do not decide shareability from an identical URL alone.** Even the same image is a different configuration if the import profile, Sprite slice/dimensions, material render settings, or FontChain order differ. As a rule, keep variable colors and states on the part side, and be aware of whether the design makes every part change when a shared material changes.
- **Distinguish being able to grab the board from being able to save a part standalone.** This time's board Grabbable is for adjusting placement and depends on the overall Assets. For standalone distribution, include only the necessary dependencies in that standalone root, re-point the references, and audit that root.
- **Migration order for consolidation.** Create the new shared provider → reconnect all consumers → inspect references → delete only the old provider. Do not delete while existing consumers still reference the old ID.
- **Separate font loading from portability.** This time the local file URI failed to render and was recovered with a public URL for the same typeface. Do not generalize that all local fonts are unsupported; check URL reachability, actual glyphs, Japanese fallback, weight, and save/reload. Sharing does not mean the original font binary is imported.
- **Limit allowance of external references to observed results.** This time's example was allowed after checking the StaticShader of `UI_TextUnlitMaterial:_shader`. Do not unconditionally treat providers of the same type as engine-standard.

Example of the intended hierarchy:

```text
ItemRoot（保存・配布するルート）
├─ Assets
│  ├─ Fonts（名前付きの Font・FontChain）
│  ├─ Rounded sprites（Texture・SpriteProvider）
│  ├─ Icons（Texture・SpriteProvider）
│  └─ Materials（共有マテリアル設定）
└─ UI
   └─ Canvas
      ├─ Header
      ├─ Viewport（Image・Mask）
      │  └─ Content（VerticalLayout・ContentSizeFitter・ScrollRect）
      │     └─ UI 部品群
      └─ Footer
```

This is an example of a structure that succeeded this time; it does not require scrolling or an independent Canvas for every UI. Separate parts that are embedded in an existing Canvas from Canvas-bearing wrappers for standalone display.

### Layout roles and pitfalls

| Item | Decision / behavior to keep in the skill | Evidence and verification method this time |
| --- | --- | --- |
| `Canvas.Size` and Slot.Scale | Separate the usable dimensions inside the Canvas from the display scale in the world. Check relayout with Canvas.Size | Core verification at widths 480 / 1120. Do not treat simple overall scaling as responsiveness |
| `LayoutElement` | Min is the minimum size, Preferred is the desired size, Flexible is the distribution of surplus space. Aligning only Flexible does not guarantee equal widths if the desired widths differ | In long-text cards one side took too much width. The fix aligned width distribution with the cards' `PreferredWidth=0, UseZeroMetrics=true` and the same FlexibleWidth |
| `UseZeroMetrics` | Check it when using 0 as an explicit metric. Distinguish it from -1, which means unspecified, and also check the needed Min/Preferred etc. | Setting 0 alone did not produce the intended card width; fixed by enabling UseZeroMetrics. Do not set it uniformly on every element |
| `ContentSizeFitter` | Determines its own RectTransform from the layout metrics of the same Slot. To aggregate children, a Layout is needed on the same Slot. Match MinSize / PreferredSize to the children's size declarations | The reference UI used MinSize and the finished gallery used PreferredSize. Neither is always correct |
| Parent Layout and size owner | Decide control per axis, e.g. width from the parent and height from the content. Look for conflicts among Layout, Fitter, drivers, and fixed Rect values | The finished Content has horizontal Fit Disabled and vertical PreferredSize. Check actual size and real screenshots, not only declared values |
| `HorizontalLayout` / `VerticalLayout` | Design ordering, Padding, Spacing, and ForceExpand on the parent, and minimum size and surplus distribution on the children. Do not enable ForceExpand uniformly on both axes | This time the vertical body used ForceExpandWidth=true, Height=false. Horizontal rows used different settings |
| `GridLayout` | Wraps homogeneous sets such as buttons and Badges into cells. Choose CellSize, Spacing, ExpandWidthToFit, and PreserveAspectOnExpand by use | The column count changes with width. Icons and effects used settings that avoid horizontal stretching. Do not equate it with arbitrary CSS wrap |
| Text dimensions | Keep the font size and combine width constraints, wrapping, and minimum height. Do not rely on automatic text shrinking to squeeze in long text | Disabled Text AutoSize and set a minimum line height. Checked long-text cards for overlap between body and button |
| `IgnoreLayout` | Exclude backgrounds, frames, shadows, etc. from layout calculation and separate them from real content. Conflicting Graphics such as Image and Text go on separate Slots | Decorations follow the parent; the body participates in Layout. IgnoreLayout is not a setting that solves every draw-order or depth problem |
| Press feedback | Do not move the Layout-managed outer frame or hit area; move the inner surface Offset and text Padding. Keep the shadow fixed | This time 2px toward the bottom right. Changed from the old structure where pressing fought over the same RectTransform as Layout |
| Small moving parts | Switch knobs, check marks, and Slider movable areas have their own dimensions and drivers. Do not apply general panel stretch to them wholesale | Stretching reached the knob frame and the black frame stretched. This time reverted to 20×20 and checked in both states |
| Scrolling and decoration overflow | Check the Viewport Mask, Content dimensions, and ScrollRect references/position together. Reserve end Padding that includes shadows and press offsets | The Pagination shadow was clipped at the bottom edge. This time's 8px is a design-specific value. Capture the top edge, bottom edge, and pressed state |
| Minimum width of fixed columns | Tabs / Pagination / Table do not necessarily wrap automatically at narrow widths. Decide on a supported minimum width, column changes, or an alternative layout | Extremely narrow widths are still not guaranteed this time. Do not generalize the successful Core range to all parts |

We checked LayoutElement metrics and the handling of 0 against [Resonite Wiki: LayoutElement](https://wiki.resonite.com/Component:LayoutElement), the relationship between the Fitter's same Slot and child aggregation against [ContentSizeFitter](https://wiki.resonite.com/Component:ContentSizeFitter), and excluding decorations against [IgnoreLayout](https://wiki.resonite.com/Component:IgnoreLayout). Runtime Reflection proves that a member exists, but whether the layout succeeds is also verified with actual sizes and images.

### Input, state, and migration

- This time's input field worked with Button + TextField on the same Slot, connected to the child Text and TextEditor. Do not treat input as complete just because a TextField was added. Check click, focus, real character input, and Disabled.
- For the pressed state, `Button.IsPressed` → `ValueCopy<bool>` → `BooleanValueDriver<T>`; the Switch background and knob, and the selection display of Tabs/Pagination, were linked to native state and references. Check the concrete connections with Reflection and the existing structure. Do not require Flux at a stage where there is no complex behavior.
- Settings go in `fields`; initial values of user-edited inputs, selections, and progress go in `initialFields`. Also decide the owner of Rect values updated by Layout/drivers. Do not move all settings into initialFields to hide false diffs.
- Recreating a Component re-applies initialFields. Preserving values on a normal re-apply and preserving them during a destructive migration are separate problems. In a migration, save the target values and references, then restore and verify them after regeneration.
- Adding many drivers of the same type to the same Slot makes them hard to identify. Use named Logic Slots per role, stable keys, and verifiable identity. The CRC-derived `UpdateOrder` used as a workaround this time also changes execution order, so it is not recommended as a general identification technique.
- After moving existing UI to a new parent, there was a case where rendering disappeared even though the settings were correct. Toggling active/Enabled or reparenting did not recover it; regenerating the UIX-related Components did. We do not claim an engine-internal "re-registration" as the confirmed cause, and record it as an unresolved issue in the migration procedure. Automatic full regeneration is not made a standard procedure.
- Recovery by hand-editing IDs or identity in saved state is not part of the normal workflow. Merely adding identityFields to existing state afterward does not supply the past identification basis.

## 2. Core improvement backlog

The following are the original design candidates and completion criteria. For implemented commands and scope, see the beginning of this document and the README, and do not present unimplemented items as current features.

| Priority | Item | Implementation approach and completion criteria |
| --- | --- | --- |
| P0 | **Prevent conflicts between Component reuse and prune** | Make a minimal fixture for the path where a new key implicitly reuses a Component owned by an old key, and deleting that old key removes a live Component. Reserve owned IDs across the whole plan, and before mutation reject double assignment to different active keys and overlap between active IDs and the deletion set. Steer intended renames to migrateFrom. Check offline: mixed old and new keys, same-type insertion and reordering, reconnection, with and without prune, and interrupted resume |
| P0 | **Isolate rendering loss in UIX hierarchy migration** | Compare moving existing children to "a parent that only has a new Slot" versus "a parent with RectTransform / Layout already configured". Narrow down by Graphic, Text, Layout, and Mask. Record API write order, actual sizes, references, and images, and if needed implement an order that moves children after preparing the parent UIX, keeping the boundary between the adapter and Core. Do not add a regeneration command first while the cause is unconfirmed |
| P1 | **UIX observation and lint** | With bounded UIX observation, gather Canvas/Rect relationships, Layout settings, size metrics, Fitter axes, decoration exclusion, driver inputs/outputs, and Mask/Viewport. Connect to the existing Graphic conflict and runtime field conflict proposals. Return evidence for zero sizes and unconnected references. Do not make equal-width or padding preferences a uniform error. If the public API cannot obtain actual sizes, report unknown and do not substitute declared values |
| P1 | **Shared references across multiple manifests** | Design a proposal to replace this time's `bind_shared_assets.py` and raw-ID re-injection with explicit dependency state + exported stable keys. Preflight dependency order, re-resolution in the current world, cycles, duplicate ownership, missing items, ambiguity, and different worlds. Do not auto-adopt. After reconnection, the 5-way split sharing must be reproducible without raw-ID editing and resumable after a mid-way failure |
| P1 | **Explaining and controlling the expansion limit** | The compiler's 10,000 is not a Slot count but the number of expanded JSON nodes. Splitting with include still counts toward the same limit. State Slot/Component counts, JSON node counts, and byte counts explicitly, and consider a managed limit setting or staged processing under one ownership. Do not force splits that break shared references. Decide on raising the limit after memory/time measurements and boundary tests |
| P1 | **Reusing UIX verification cases** | Using the existing set-member probe / capture / test, make normal, narrow, wide, long-text, end, pressed, and selected cases declarable. Design saving of multiple fields with restoration in finally, explicit reporting of restoration failures, and capture after rendering has stabilized. Establish it with representative fixtures rather than all 41 parts from the start |
| P1 | **Preserving migration state** | Only when regeneration is needed, design an explicit migration plan that captures and restores typed inputs, selection values, and external consumers. Do not dump everything into initialFields. Confirm reference reconnection, value matching, re-apply 0, and checkpoint recovery |
| P2 | **Extracting and auditing part dependencies** | Compute the closure of shared providers a part root needs, and bundle each identical configuration only once. Explain differing audit results between saving the whole and saving a part. Do not pull in unrelated Assets, other parts, or world references, and verify re-resolution at the extraction target and save/re-retrieve |
| P2 | **Separator characters in Slot names** | Design a path representation that distinguishes Slots with `/` in their names from hierarchy separators. Separate display paths from machine segments, and test state compatibility, same-named siblings, rename, and reconnection. Do not resolve it by rewriting arbitrary user names |
| P2 | **Clarifying font import** | Minimize the file URI failure and investigate the scope of asset import supported by the pinned public API. Only if supported, provide local font → portable URL → StaticFont. If unsupported, give the reason and a verified alternative, and do not describe a URL for the same typeface as the same binary |

### Core investigation evidence and fix boundaries

At investigation time, `BuildComponentPlans` / `MatchComponent` in `src/RLoop.Core/WorldService.cs` proceeded to select an existing Component by type and ordinal even for a new key without state. `BuildDeletionPlans` and apply's prune handled deletion of the old state, and also deleted IDs that had been reused for the new key. This time we reproduced this path with a minimal regression test and fixed it. It is a bug independent of the UIX-specific rendering loss.

`src/RLoop.Core/ApplyDocumentCompiler.cs` limits the number of JSON nodes after expansion, 10 MiB, and the number of include files. The goal is not to remove the limits; we improve this as a real example where splitting made shared references hard to handle.

Core holds the general plan, identity, dependency reference, and diagnostic models. ResoniteLink's types, members, and lifecycle differences are isolated in `RLoop.ResoniteLink`. Cases that need Flux also use the existing SDK. We do not copy private implementations, guess the raw protocol, or connect through private WorldDelegate paths.

## 3. Skill distribution and order of work

1. **Distribute the knowledge and the new authoring workflow first.** Create `resonite-uix` and the references above, and reorganize the UIX portion of `resonite-build` into an entry point. Reduce the representative input field, equal-width long-text cards, shared Assets, scroll end, and pressed button into small fixtures. Do not unconditionally bundle the original design's fonts and graphics; use neutral verification materials.
2. **Complete the distribution path at the same time.** At investigation time, `BundledSkillManager.Names` and `RLoop.Core.csproj` listed only the SKILL.md of 5 skills. Add registration of the new skill and embedding, installation, and hash tracking of references. Verify existing lock migration, updating unedited files, stopping on conflict when the user has edited references, recovery of missing files, and full preflight in `ProjectInitializerTests` and the like. Do not add only links to references that do not exist at the distribution destination.
3. **P0 Component ownership and prune fix.** Add a failing minimal fixture to `ApplyWorkflowTests` before fixing. Confirm that the target sets of plan and apply match, and that ambiguous states result in 0 writes.
4. **Live minimal reproduction of UIX migration.** Inside a dedicated opt-in `ResoLoop_Test*`, compare new generation, parent change, and regeneration. Do not reuse the original Test 13 or reference items. If no fix on the real environment is needed, leave the constraints and a safe migration example.
5. **Improve shared references, observation, and verification.** Design the limit measures together with cross-manifest references, and replace the hand-made Python ID re-injection and value verification step by step. Update the existing declaration schema, help, README, and related skills to match the implementation.
6. **Extraction, save, and multi-user verification.** Embed a standalone part into another Canvas, and confirm save/re-retrieve and sharing of input and selection between 2 users, to widen the guaranteed scope of portability and state synchronization.

For CLI fixes, run `dotnet build ResoLoop.slnx` and `dotnet test ResoLoop.slnx --no-build`. Live tests are opted into explicitly with environment variables, the target is checked in the current session, and only the exact ID of the experiment root is cleaned up in finally. Keep `--yes` for delete/prune.

### Skill completion criteria

- The new skill is chosen for UIX authoring requests and handles save boundaries, shared Assets, per-axis Layout policy, and real-input checks from the first draft.
- Applying the knowledge prevents, in representative fixtures, long text monopolizing width, the stretched Switch frame, conflicts between press and Layout, and the clipped shadow at the end.
- Reflection of settings, structural checks, value tracking, real interaction, real screenshots, and save/re-retrieve are not confused.
- Initial-state settings are distinguished from preserving in-use state, and references and input values are verified after migration.
- Reference documents exist after init / skills sync as well, and user edits are not overwritten.

## 4. Do not turn past workarounds into general rules

- Do not adopt procedures that delete and regenerate all UIX every time, edit state directly, or put random-like values into UpdateOrder for identification.
- The 20×20 knob, 12px Navigation margin, 8px end margin, and widths 480 / 1120 are this test's values, not standards common to all UIs.
- Do not automatically allow arbitrary world-standard providers. Also do not treat turning things into shared Assets alone as completing the guarantee of saving and redistribution.
- Distinguish the constraint that SyncDelegate cannot be updated through the public API from the fact that native interaction with Button/TextField etc. is possible. Do not declare all UI interaction impossible because of API constraints.
- When reading references, narrow the scope and output. Do not replicate the large `--members` dumps in the authoring history as a standard procedure in the skill.

## Entry points to the evidence

The following is evidence in the adjacent test project as of the review. These are not paths the distributed skills should depend on.

| Evidence | Location (relative to `../rloop-test13/`) |
| --- | --- |
| Finished state, items not yet connected on the usage side, save boundary | `content/README-pipipi.md` |
| Layout, UseZeroMetrics, IgnoreLayout, press separation, knob exception, scrolling | `content/responsive_uix.py` |
| Native state connections and provider consolidation | `content/uix_behaviors.py` |
| The current burden of re-resolving raw IDs across manifests | `content/bind_shared_assets.py`, `.resoloop/shared-assets-bindings.json` |
| Reading of the reference UI and type information | `.resoloop/responsive-ref-template.json`, `responsive-ref-hanafuda.json`, `responsive-layout-types.json`, `metadata/` |
| Recovery of old identification and missing bindings | `.resoloop/r3-pre-identity.state.json`, `r3-identity-recovery.json`, `r3-missing-bindings.json` |
| Images comparing rendering loss and recovery | `.resoloop/r3-core.jpg`, `r3-core-rebound.jpg`, `r3-core-rebuilt.jpg`, `r3-button-smoke.jpg` |
| Final re-apply | `.resoloop/r3-final-converge-*.json` |
| Before/after migration check of 23 items | `.resoloop/r3-preserved-value-checks.json` |
| Value tracking and restoration | `.resoloop/r3-state-checks.json` |
| Size, long text, scrolling, and restoration | `.resoloop/r3-responsive-checks.json`, the corresponding `r3-responsive-*.jpg` |
| Fixed Switch, Navigation, Pagination | `.resoloop/r3-switch-off-final.jpg`, `r3-switch-on-final.jpg`, `r3-navigation-top-final.jpg`, `r3-pagination-selection-final.jpg` |
| Standalone part verification and whole-item reference audit | `.resoloop/r3-parts-validation.json`, `r3-item-audit.json` |

In preparing this plan, we read the authoring logs and local artifacts and checked them against the Wiki and the current development code. We did not connect to or modify the real environment, nor edit the original test artifacts.
