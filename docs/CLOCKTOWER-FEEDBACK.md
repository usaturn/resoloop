[English](CLOCKTOWER-FEEDBACK.md)｜[日本語](CLOCKTOWER-FEEDBACK.ja.md)

# Clock Tower Test 11 Evaluation and Integrated Improvement Plan

2026-09-11. We checked the test11 report, the adopted concept, the final wide and close-up shots, and the records of behavior and workarounds against the tank plan.

The final clock tower has 126,522 triangles, 123,196 expanded vertices, 5 materials, and 10 draw sections. Rotation of 4 parts, the piston's reciprocating motion, and the local-light pulse were confirmed with actual values, and re-apply gave 56 noOps / 0 changes / 0 imports. Not targeting the first draft's low triangle count but adding modeling detail, and reducing vertices while preserving the shape through smooth normal adjustment, fit the new policy. On the other hand, the concept's carvings, dense machinery, and distinctive wear were not sufficiently reproduced, and the number 126k alone is not used to judge that the art quality was achieved. FPS is out of scope for evaluation.

## Changes from the Tank Plan

| Priority | Item | Approach and verification |
| --- | --- | --- |
| P1 · continued | Nullable enum / write preflight | Align the conversion of strict and the actual write, and detect failures before asset import. Confirm Linear/null/readback |
| P1 · added | False diffs in nested SyncObject | Recursively compare only the specified child members, and normalize references and values. Ignore omitted defaults, detect drift in specified values. Remove the need to fall back to initialFields |
| P1 · added | Ownership determination for Slot fields | Keep Slot member IDs from the public API, show them in inspect, and include them in the audit's owned set. Classify internal rotation / position FieldDrives as internal references, and keep genuine external references |
| P1 · continued | Recovery from interrupted checkpoints | Provider placement identifiable from the moment of creation, and regressions for mid-way failure / reconnection. Do not adopt old state without grounds |
| P2 · common to both tests | Hierarchy / pivot preservation | Compatibility-preserving opt-in export. Preserve parent-child transforms and the centers of moving parts, removing the need for custom vertex rebasing |
| P2 · continued | PBR packing | Pack directly connected metallic / roughness images with an explicit option and connect them to a linear profile. Do not extend to support arbitrary node graphs |
| P2 · common to both tests | bounds | Compute the outline by referencing the local mesh. When unknown, state explicitly that it is pivot-derived / partial |
| P2 · added | Slot vector input | Unify JSON array / object with the conventional comma format, and check for finite values and element count |
| P2 · added | capture ownership boundary | Include the actual temporary Slot parent, its ID, and the cleanup result in the result. If parent specification is added, design the coordinate transformation separately; first make the current exact cleanup under Root visible |
| P3 · docs | Behavior examples / image retention | Add to the skills a procedure for confirming Panner3D's target and RelativePositioner's reference space via Reflection, and the retention of unused packed images |

The implementation order puts correctness of writes, re-apply, and audit first, followed by export improvements and bounds, then docs and distribution. The tank plan's idea of making numeric warnings configurable remains a future candidate; this time we keep the quality-first skill instructions. We do not modify the finished ship, tank, or clock tower, nor measure FPS. Mutations on the real instance are performed in a dedicated temporary Slot, and only that same Slot is cleaned up after re-observation. No NuGet publishing is done.

## Implementation Results — 0.1.0-preview.8

The items in the table above were implemented. Nullable enum uses the public `Field_Nullable_Enum`, and strict's pre-conversion is shared with the actual write inside the adapter. The public field IDs of Slot are kept in Core's generic member information and included in the audit's internal owned set. nested SyncObject recursively compares only the specified children, and nested entries inside lists are matched by the same rule. Differences in numeric type representation are normalized, and for dictionaries, extra elements are also treated as differences.

Provider re-identification defaults to a separate named Slot, and the old output is kept with `--legacy-root-providers`. Ambiguity in old checkpoints is not resolved arbitrarily; instead, a diagnostic reports candidate confirmation and that the identification grounds for the old state are insufficient. `--preserve-hierarchy` and `--pack-pbr` were added, and no implicit conversion of arbitrary shader graphs / animation / shear is performed. bounds are computed from the current local mesh file, and precision is stated explicitly when they cannot be obtained. capture did not add parent specification, and makes the current temporary Slot and cleanup result visible.

### Verification

- Build warnings 0 / errors 0, 185 regular unit tests passed. The solution's 9 integration items do not perform real-instance operations in regular runs due to the opt-in guard.
- 14 passed on Blender 5.2.1 LTS. In addition to n-gon / image regressions, confirmed hierarchy pivot, normals / front and back faces under non-uniform scale and mirroring, provider placement and legacy placement, PBR intermediate value 0.25 and smoothness 0.3, and explicit failure on image dimension mismatch.
- 2 real-instance tests passed in a dedicated temporary Slot on port34409. Confirmed write readback of Nullable enum Linear / null / numeric 0, pre-mutation failure for an invalid enum, 0 updates on nested re-apply, and the internal FieldDrive audit. Also verified import of a minimal Blender prop with re-apply giving 0 changes and 0 re-imports, plus a 640×480 capture and its cleanup result, and visually inspected the image. The temporary Slot was re-observed by ID and name in finally and then deleted.
- Audited the finished clock tower without modifying it. 5 internal FieldDrives that were previously external moved to internal, giving internal31 / external5. The remaining 5 are shared shaders and are not automatically allowed. The no-Grabbable warning and the unverified save-and-respawn remain.
- Recomputed bounds from the finished clock tower's declaration plus local mesh: min[30.40,0,39.92] / max[40.24,16.18,49.05], kind=geometry. Matches the rest outline that test11 derived from the mesh.
- Directly exported the tank's editing `artifacts/tank.blend` with `--preserve-hierarchy --pack-pbr` successfully. Kept 26,032 triangles, 48,093 vertices, 6 meshes, 1 material, and 3 images, and generated a Linear packed provider and parent-child / pivot. Saved the output, which does not use the old adapt_bundle.py, to the development side's `artifacts/feedback/tank-native`.
- Also directly exported the clock tower's editing blend with `--preserve-hierarchy`, keeping 126,522 triangles, 123,196 vertices, 5 materials, and 10 sections. Saved to the development side's `artifacts/feedback/clocktower-native`. Neither original nor the finished world content was modified. This does not mean that existing native behavior additions were also converted automatically.
- Simulated interruption and reconnection at 3 points during named provider creation, converging with the same state without duplicates. Regression-tested equal-value no-op and real drift detection for nested references, rejection of genuine external Slot fields, the case where bounds cannot be obtained, and JSON / comma vectors.
- quick_validate passed for the 4 revised skills. The quality-first, FPS-out-of-scope policy is kept.

Public API grounds: [pinned enum wrappers](https://github.com/Yellow-Dog-Man/ResoniteLink/blob/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/Models/DataModel/Fields/Field_Enum.cs), [pinned Slot model](https://github.com/Yellow-Dog-Man/ResoniteLink/blob/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/Models/DataModel/Slot.cs). Link-specific models are kept inside the adapter.
