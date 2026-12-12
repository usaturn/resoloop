[English](AUTHORING-ASSISTANCE.md)｜[日本語](AUTHORING-ASSISTANCE.ja.md)

# Reducing the investigation burden of declarations, material references, and capture

2026-09-25. Additional improvements targeting the guessing of declaration format, multiple material providers on the same Slot, and position/scale adjustments for capture, as observed in the control recipe comparison.

## Generate a declaration and query only the items you need

```powershell
resoloop manifest scaffold --key panel --output content/panel.json --json
resoloop schema list --json
resoloop schema describe camera --json
resoloop schema describe probe --json
```

scaffold generates ownership, a named root, empty components, and a camera bookmark. It does not specify a Canvas, colors, shapes, or materials. It does not overwrite existing files. If you need to initialize a whole project, use the existing init. The camera example in init is based on the same type.

schema describe generates item names, types, and default values from the constructor of the actual parser DTO, and serializes examples with that DTO. It covers document/node/slot/component/camera/test/assertion/probe. This is the specification of the declaration after expansion, not output in the JSON Schema standard. include/prototypes/parameters and the like are expanded first. The correctness of Component fields and type names is verified with runtime Reflection.

The JSON path of a failed declaration is returned as before. For things such as a numeric schemaVersion, cameras given as an array, camera.rotation/lookAt, and a key directly under children, it returns a valid example for that location and a pointer to a partial query. Unspecified vectors, identical position/target, and non-finite values in a camera are also handled by validation.

## Diagnose material connections before creating them

```powershell
resoloop manifest scaffold --kind provider --key front-material --type '[FrooxEngine]FrooxEngine.UI_UnlitMaterial' --output content/front.node.json --json
```

This outputs a single node fragment to add to children. It prepares only the Slot key/name and the Component key/type, and fields is empty. The user fills in the observed material settings and references it with `$component:front-material`. Do not apply a standalone provider fragment as a document, or include it directly into the root.

Added an `APPLY_COMPONENT_IDENTITY_RISK` warning to validate/diff. For Components of the same type within the same Slot, if the declaration has no evidence of immutable, differing identityFields, it returns the relevant keys (up to the first 8) and how to address it. Plan warnings can be checked in the normal output, brief, summary, and full report. The warning does not prohibit applying; it is a conservative diagnostic that also covers placements that can be distinguished by runtime reference relationships.

New providers are easier to identify when placed on separate named Slots. For an existing ambiguous checkpoint, merely adding identityFields to the manifest does not fill in past identity values. An explicit recovery that checks the actual candidates and ownership is required. Automatic adopt, guessing by ordinal, and moving/deleting existing materials are not performed.

## Measure a flat Canvas and capture it

```powershell
resoloop capture content/panel.json --frame '$slot:canvas' --view front --output artifacts/front.jpg --json
resoloop capture content/panel.json --frame '$slot:canvas' --view rear --output artifacts/rear.jpg --json
```

The target must already be applied, and the selected Slot must have exactly one Canvas. Descendants are not searched automatically. The stable selector uses the manifest's default state; for a different state, specify it with `--state FILE`. `--camera` and `--frame` cannot be specified together. frame requires output, and .svg is not supported.

It checks Canvas.Collider and BoxCollider.Size/Offset with Reflection, and reads the rectangle from the reference target on the same Slot. It reads the parent hierarchy up to a maximum of 64 Slots and computes the four corners in Root coordinates. It computes the distance from the image aspect ratio and vertical field of view, and adds the optional margin `--margin 1.1`. `--fov 60`, `--width`, and `--height` can also be specified. Front is the Canvas's local -Z side, and rear is the opposite side. The camera uses world-up as before, so any tilt of the Canvas itself remains in the image.

The returned framing records the source of the bounds, the local size/center, the four corners in Root coordinates, and the computed camera. It does not change the target's position, rotation, scale, or size. It creates only a temporary Slot for capture and uses the existing finally cleanup.

The scope is the Canvas's flat collider. Child elements that extend beyond it, curved surfaces, mirroring/zero scale, occluders, and targets that move during automatic capture are not guaranteed. For unsupported/unknown bounds, use an explicit camera. Checking actual captures is still required.

## Verification and efficiency

Offline, it checks scaffold expansion/validation, protection of existing files, parsing of schema examples, localized fix suggestions, identity risk and distinct identity, propagation of warnings to strict plan/brief, and that the four corners fit within the field of view, including rotation, non-uniform scale, and offset.

In the opt-in live test, a parent with rotation/non-uniform scale and a 600×400 Canvas were created under a unique ResoLoop_Test_CanvasFrame_*. Actual front and rear captures were taken, and the four corners and the front text/rear cover were visually checked. Preservation of the target pose, zero changes on re-apply, and cleanup of the capture Slot and the test root were confirmed. Evidence is saved in `artifacts/authoring-assistance/live/`, which is excluded from git.

The final build had 0 warnings/errors. 275 offline tests and 17 normal integration harness tests passed (the opt-in tests themselves are not run in a normal run). Separately, 1 live test with CanvasFramingIntegrationTests enabled via an environment variable also passed. It also succeeded via the CLI for scaffold/schema/provider/validate/diff/apply/frame capture/reapply; the re-apply kept 6 Slots and 11 Components with 0 changes, and absence after deleting the verification root was confirmed. quick_validate for both skills and git diff --check also passed.

The same 4 inputs were given to the pinned CLI from the previous comparison and the new CLI, reproducing the offline diagnostics before and after:

| Input | Old version | This version |
| --- | --- | --- |
| Numeric schemaVersion | Conversion error, no fix suggestion | Suggests the string `"1"` and a document query |
| cameras as an array | Conversion error to a dictionary, no fix suggestion | Shows a valid example of the bookmark dictionary |
| camera.lookAt | Suggests the unrelated `count` as a candidate | Shows a valid example using `target` |
| 2 providers of the same type on the same Slot | Validation succeeds with no warning | Still succeeds, and warns of the relevant keys and identity risk |

The reproduction steps and results are saved in `artifacts/authoring-assistance/compare-diagnostics.ps1` and `diagnostic-replay/comparison.json`, and the live CLI steps and results in `cli-smoke.ps1` and `cli-*` in the same directory. The comparison is of the diagnostic content for fixed inputs, not a comparison of autonomous authoring time by an agent.

This is a functional verification against the causes of the previous failures. It does not measure the reduction rate of agent input/output tokens or account usage. The previous [Astra comparison](CONTROL-RECIPE-EFFICIENCY.md) is unchanged, and no usage reduction rate is estimated from this automation alone.

Two measurements each by subsequent independent agents are recorded separately in [Efficiency comparison of declarations, material references, and automatic capture](AUTHORING-EFFICIENCY.md).
