[English](PROTOFLUX-BRIGHTNESS-STUDY.md)｜[日本語](PROTOFLUX-BRIGHTNESS-STUDY.ja.md)

# Brightness Slider Design and Evaluation

An example that derives display output from a shared input. On October 3, 2026, Orange chose the "brightness slider (shared input)" as the first subject. After the initial Flux draft was deployed and its field responses were checked in a single-user environment, we received from Orange the evaluation "Drive is reasonable in this case. However, also consider existing Components that fit the purpose," along with a reference implementation, ComponentSample0. The criteria for choosing between Component and Flux were reflected in the generation skills. This does not mean that all hands-on operation and multi-user verification has been completed.

## Specification and Design Rationale

The `Value` of the native UIX Slider is the stored state. The range is 0 to 1 and the initial value is 0.5. The operating user updates this non-Driven synced field, and ProtoFlux only reads it. The initial value is placed in `initialFields` to avoid resetting the input on re-apply.

The initial draft allows multiple operating users and does not add host-only restrictions, operation locks, or custom priority rules. Conflict handling is left to the native control and sync, so the final value under simultaneous operation and how closely the local view follows are not verified. The expected behavior is that late joiners also see the display reproduced from the current value.

The input is passed through `Clamp01_Float` to derive the light intensity, emissive color, and display string. The three outputs Drive dedicated fields on each user's side. These are not made into independent stored state, and the same fields are not shared with other drivers.

| Input | Light intensity | Emissive color RGB | Display |
| --- | --- | --- | --- |
| 0 | 0 | 0, 0, 0 | 0 % |
| 0.5 | 2 | 0.5, 0.5, 0.5 | 50 % |
| 1 | 4 | 1, 1, 1 | 100 % |

The emissive color is Linear, with Alpha 1. This is a linear first proposal intended to make the relationship between input and output easy to read; it does not guarantee perceptually uniform changes in brightness. Only the integer percentage display is rounded; intensity and color use continuous values.

There are no ProtoFlux event entry points, state writes, or async processing. Because the output Drives act as consumers of the data flow, LocalUpdate is not needed. Because there is no ordering requirement among the three outputs, Sequence is not needed either. Continuous local evaluation does exist, but this is not a graph that writes back to a shared field every frame. [Flux-SDK's explanation of data flow and impulses](https://flux-sdk.samsmucny.com/ProtoGraph/Impulse-Control-Flow.html) was used as the basis for the design.

Re-entering input replaces the current value; invalidating stale delayed processing does not apply. Recovery when a connection target disappears, NaN/Infinity, and save/reload are not verified. On redeploy, re-check the references.

## Files and Placement

- [ProtoGraph source](../examples/flux/BrightnessSlider.pg)
- [World declaration and field response tests](../examples/brightness-slider.json)
- [Input/output bindings](../examples/flux/brightness-slider.flux.json)

The evaluation artifact was placed at `Root/ResoLoop_Example_BrightnessSlider` in `orange World`. The graph is its child `ProtoFlux - BrightnessSlider/BrightnessSlider`. Existing user content was not changed. It is kept for review, and the temporary Slot used for capture was deleted in the capture process's finally block. Session IDs and Component IDs are not reused; targets are resolved from the saved state and re-observation.

## Generated Graph

Checked with Flux-SDK 1.9.0 (e674229f), Resonite 2026.9.18.82, ResoniteLink 0.13.1.0, and repository base b3a84ae.

| Node role | Count |
| --- | --- |
| ValueSource float | 1 |
| Clamp01 Float | 1 |
| float constant | 3 |
| ValueMul float | 2 |
| Pack ColorX | 1 |
| string constant | 1 |
| ToString Float | 1 |
| Output Drive | 3 |
| Total | 13 |

13 nodes were confirmed both in the compile result and in the Component enumeration after placement. The SDK's helper Slots, DynamicVariables, and Drive Proxies are not included in this node count. Re-observation confirmed that the Source's reference target and the targets of the three Drive Proxies match the declared fields. LocalUpdate and Sequence are 0 each. How readable the wiring is when the graph is actually unpacked awaits human evaluation.

The initial Flux draft is the baseline for comparison. A structural comparison with the Component reference implementation below was performed, but because their settings differ, no strict semantic equivalence or performance improvement ratio is claimed. This is not turned into a general rule prohibiting LocalUpdate/Sequence.

## Comparison with ComponentSample0

On October 3, 2026, the user-created `Root/ComponentSample0` was observed read-only down to depth 5. Types and members were also confirmed via live Reflection. Nothing was written to the reference implementation or the shared slider.

The three Components in the `Drivers` Slot all referenced the same slider Value as the Flux example.

| Component | Settings and connections |
| --- | --- |
| LinearMapper1D | SourceMin 0, SourceMax 1, TargetMin 0, TargetMax 4. Target is the reference implementation's Light.Intensity |
| LinearColorMapper | SourceMin 0, SourceMax 1, TargetMin black, TargetMax white. Target is the reference implementation's PBS_Metallic.EmissiveColor |
| ValueTextFormatDriver float | Format is `{0:P0}`. Text is the reference implementation's TextRenderer.Text |

Both Mappers have Clamp and AllowReverseMapping set to true. Reflection also confirmed that the Mappers' Target and the TextFormatDriver's Text are FieldDrives. Therefore, the decision to Drive the outputs and the decision of whether to express the processing as Component or Flux are separate decisions.

| Scope counted | Slots | Components |
| --- | --- | --- |
| Reference implementation's functional part, Drivers | 1 | 3 |
| Initial Flux draft's module body and SDK helper structure | 18 | 37 (13 of which are ProtoFlux nodes) |

Both rows exclude the input UI and the output targets (lamp and display). On the Component side, the in-use GizmoLink was excluded; on the Flux side, the complete observation `graph-01.json`, taken before the nodes' visuals were unpacked, was used. The current graph has additional UI and so on for unpacking, and the depth-limited observation `graph-02.json` was not used for the totals. This comparison is a structural difference, not a measurement of CPU load or network traffic.

The reference implementation as a whole is 5 Slots including the root and 11 Components (10 excluding GizmoLink). Because the input shares an existing external slider, it is not compared with the count for a self-contained UI.

To compare strictly identical output, the color settings and display format would need to be aligned. The reference implementation's color endpoints are sRGB, while the initial Flux draft uses Linear. The reference implementation uses a percentage format and showed `100%` at observation time, while the initial Flux draft explicitly produces `100 %` with a space. Interpolation of intermediate colors, format culture, out-of-range input, and reverse-mapping behavior were not verified in this read. These are not reports of defects in the reference implementation, but differences to check when evaluating equivalence.

## Adopted Decision Criteria

In Orange's evaluation, the choice of Drive this time was reasonable. On the other hand, if a Component fits the purpose, it has the advantage of achieving the goal directly with fewer Slots and Components. Component reference relationships can become hard to read later, and sticking to Components alone and building indirect chains can end up more complex than Flux.

At generation time, organize the required inputs/outputs, state, and events, and confirm existing Components that fit the purpose via Reflection. If it can be achieved directly and readably, prefer Components. Use Flux for processing that only Flux can achieve, or for parts that would be roundabout with Components, and combine them if needed. While keeping the same specification and sync scope, compare the amount of structure and readability, and leave a short note of the reason for the choice.

This policy was reflected in the existing SKILL.md files of `resonite-build`, `resonite-flux`, and `resonite-uix`. Concrete Component candidates and cautions for comparison were added to the existing UIX `interaction-and-migration.md`. The Flux guidance now also states explicitly that output Drives can be chosen as consumers of the data flow, and avoids adding LocalUpdate just to keep nodes in the compile.

## Verification Results

- `flux check`, `flux build`, `flux validate-manifest`, and deploy succeeded.
- 3 cases (0 / 0.5 / 1), with 4 items each (light intensity, emissive color, display, handle AnchorMin), succeeded on the live instance. Each probe restores the original input value.
- After probing, confirmed input 0.5, light intensity 2, Linear emissive color RGB 0.5, and display 50 %.
- Confirmed the front text and slider, and the rear cover, in live images.
- The post-deploy `diff` showed 0 creates, updates, and deletes. Re-apply after changing the preserved input value has not been performed.

Evidence is stored locally in `artifacts/brightness-study/`. `graph-01.json` holds the post-placement structure and references, `test-02.json` holds the results of 12 items including emissive color, and `front.jpg` and `rear.jpg` are the captures. artifacts and state are not tracked by Git.

## Human Evaluation

- [ ] When dragging, do the lamp, display, and handle follow at the endpoints and in between?
- [ ] Is there any unnatural behavior when the input is held, or when it is moved back and forth many times?
- [ ] Is the intent of the branching from the shared input to the three outputs, and of the Drives that each exclusively own a field, readable?
- [ ] Are the intensity upper bound of 4, the linear change, and the integer percentage display appropriate for an example?
- [ ] Operate with two people and check value agreement, conflicts under simultaneous operation, and reproduction for late joiners.
- [ ] Check re-apply after input changes, save/reload, and handling when references disappear.

Human findings on the choice of Drive and implementation approach are recorded above. The results of the checklist items have not yet been explicitly reported. This time the decision guidance was updated; no regression tests were added that pin down equivalence with the reference implementation or the pass/fail of operation and sync.

## Reproduction Steps

Run from the repository root. Check the connection target each time with `resoloop discover --json`, and select the target if there are multiple candidates. Set `$studyUrl` below to the selected URL. If the state of the existing artifact has been lost, do not adopt it automatically; observe the target and then recover.

```powershell
resoloop flux check examples/flux/BrightnessSlider.pg --project examples/flux --json
resoloop flux build examples/flux/BrightnessSlider.pg --project examples/flux --json
resoloop flux validate-manifest examples/flux/brightness-slider.flux.json --json
resoloop diff examples/brightness-slider.json --state .resoloop/state/brightness-slider.json --brief --url $studyUrl --json
# Check the targets of the diff before applying.
resoloop apply examples/brightness-slider.json --state .resoloop/state/brightness-slider.json --brief --url $studyUrl --json
resoloop flux deploy-manifest examples/flux/brightness-slider.flux.json --url $studyUrl --json
# Explicit live verification. Run with no user operating it, and confirm the original value is restored.
resoloop test examples/brightness-slider.json --state .resoloop/state/brightness-slider.json --probe --yes --brief --url $studyUrl --json
```
