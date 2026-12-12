[English](BLACKSMITH-FEEDBACK.md)｜[日本語](BLACKSMITH-FEEDBACK.ja.md)

# Blacksmith World test12 — Evaluation and Improvements

2026-09-12. We reviewed test12's test-report.md, resource-report.md, the authoring Python, the rebuild comparison records, the concept interior images, and the in-world interior and exterior.

## Results and Causes

The work ran from three concept proposals → five final renders → blockout → interior/exterior, fixtures, props, and environment → in-world fixes. The final result is 105 Slot / 128 Component / 41 asset, and re-apply had 0 creates, updates, and imports. The report says material connections, 16 colliders, 12 local lights, and the time-based change of the crystals were confirmed with actual values. Manual walking and respawn after saving were not confirmed. The sparks are static geometry, and smoke, heat shimmer, and sound are not implemented. FPS was out of scope for verification.

Even with about 968,000 triangles, the tall open ceiling, the wall density, and the distinctive engraving and fine material variation in the concept were not reproduced. In the in-world images the ceiling is low, and repeated stones and smooth weapons and armor stand out. This is an artistic gap separate from whether import succeeded.

Floor 146,640 + roof 164,124 + main stone walls 148,520 = 459,284 triangles (about 47.4% of the total). The shared reg function in the authoring code uniformly added a 3-segment Bevel to many parts. However, this tally counts the whole parts, so we do not conclude that all of it is bevel triangles. Following user feedback, the instruction to spend budget on bevels has already been removed. There is no need to go back to a policy of capping quality with a uniform polygon limit.

## Implementation Plan for This Round

| Priority | Improvement | Completion criteria |
| --- | --- | --- |
| P1 | Artistic review in the skill | Compare the concept's spatial proportions, highlights, and materials in-world at the blockout and main-asset stages, and fix or explicitly note any gaps. Do not treat a polygon total or a list of parts as completion |
| P1 | Declaration references to Slot fields | Add `$slot-member:slotKey.Rotation` and similar. Distinguish it from the Component `$member`, and resolve it to the field ID observed in declaration, diff, apply, and reconnection. Reject unknown keys/fields before writing |
| P1 · added during in-world verification | State path of a parent specified by ID | Fix the bug that embedded the parent ID into the path string. Observe the parent's name and Parent ID up to Root a bounded number of times, save the actual path, and resolve Slot fields on reconnection as well |
| P2 | Amount of initial observation | `hierarchy --summary` shows only Slot ID/name and optional Component ID/type, keeping the reference-only boundary. Narrow the target with `--under`. Keep the default output for compatibility |
| P2 | Blender authoring efficiency and saving | Add to the skill: guidance for avoiding large numbers of sequential operator calls, keeping unused materials, and checking UVs for each added mesh |
| P2 | Isolating regeneration differences | Add a regression that exports the same saved blend from separate processes. Record regeneration differences from Python separately from the no-op of re-applying the same manifest |
| Distribution | Local preview update | After verification, update to preview.9 and reflect the bundled skills in this PC's CLI. Do not publish to NuGet |

The regeneration differences: positions and normals matched, UV max difference about 1.91e-6, tangent max difference about 8.46e-4, 37 more expanded vertices, and 17 meshes became re-import candidates. Differences for inputs whose UVs themselves differ cannot be concluded to be nondeterminism of the exporter alone. This round does not introduce processing that ignores changes by rounding arbitrary UVs/tangents or by approximate hashes. That risks losing UV seams, normals, and fine intentional edits, and a reproducible failure on identical input is needed first.

The finished blacksmith world and the authoring originals are not changed. In-world tests use only an independent temporary Slot, and in finally they re-observe the ID and name and delete the same Slot.

## Verification Results

- 192 regular tests passed. The 9 integration items in the solution do not perform in-world processing in regular runs because of the opt-in guard.
- 15 passed on Blender 5.2.1 LTS. Exporting the same saved fixture from separate Blender processes confirmed matching manifest/mesh bytes and preserved UV seams. This result does not guarantee that regenerating arbitrary authoring Python or modifiers is byte-deterministic.
- 1 in-world test passed on a dedicated temporary Slot on port34409. Confirmed Spinner via public Reflection, and confirmed an explicit connection to the Rotation of a different child Slot, path re-resolution assuming reconnection, 0 updates on re-apply, and internal field ownership checks. The existing Nullable enum/nested regressions also passed at the same time. The temporary Slot was deleted in finally after confirming its name and ID.
- The in-world test that specified the parent by raw ID initially failed at reconnection path resolution. It passed after the fix that observes the parent's actual path. No migration processing was added that unconditionally trusts wrong paths or ambiguous IDs in old state.
- Observed the finished blacksmith read-only with `hierarchy --under Root/ResoLoop_Test_BlacksmithWorld_Test12 --depth 1 --include-components --summary`. It keeps the type/ID and reference-only boundary and does not output Slot/Component field payloads. The evidence is `artifacts/feedback/preview9/hierarchy-summary.json` on the development side.
- The three revised skills, build/blender/inspect, passed quick_validate. The wording that encouraged allocating to bevels has been removed, and FPS remains out of scope.
- Created a local `ResoLoop.0.1.0-preview.9.nupkg` and updated this PC's global tool from preview.8 → preview.9. Confirmed `--version`, help, and that a new init bundles the revised skills. Not published to NuGet. The generated skills in existing authoring projects were not overwritten automatically.

We do not treat this as having completed improvements to the artistic quality of the blacksmith itself, or manual walking and save/respawn, beyond the verified scope of the deliverables. What this round improved is the CLI and the skills that guide future authoring.
