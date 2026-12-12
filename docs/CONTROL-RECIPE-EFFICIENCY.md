[English](CONTROL-RECIPE-EFFICIENCY.md)｜[日本語](CONTROL-RECIPE-EFFICIENCY.ja.md)

# Extending UIX Control Recipes and Comparing Efficiency

2026-09-24 to 25. Added value-state, text-input, toggle, choice, and slider to the existing button, boolean-state, and scroll-content. Shape, color, text, material, fixed dimensions, and feedback presentation are specified by the caller.

## Features and Boundaries

| Recipe | Functional structure | What the caller provides |
| --- | --- | --- |
| value-state | A typed ValueField and its initial value. Keeps the current value on re-apply | Type, initial value, purpose |
| text-input | A Button for focus, a TextField, and reference wiring for the TextEditor | Graphic for input, a Text on a separate Slot, wording, font, layout |
| toggle | A Button slot event and ButtonToggle, plus a reference to a shared bool | Where the state is stored, hit area, optional feedback |
| choice | ValueRadio, shared state, and a derived selected output for each item | Selection values, number of items, layout and appearance |
| slider | float range, initial value, and direction, plus a reference to the handle | Track, knob, reference position anchorOffset, dimensions and presentation |

Connecting choice's selected bool to each page's IsActive gives you tabs, and connecting a bool state and toggle to a panel's IsActive gives you an open/close panel. These do not need dedicated recipes with built-in appearance. Dropdown focus, outside-click, and keyboard handling are not considered implemented by these parts alone.

Strings in use go into the caller Text's initialFields.Content, and initial values for shared state and slider values go into the recipe's initialFields. Do not overwrite the derived selected or the driven anchor with another writer or fields. The [wiring guide](../skills/codex/resonite-uix/references/recipes.md) and the [verification template](../skills/codex/resonite-uix/references/control-verification.md) are also distributed via init/skills sync.

## Fixes from Live Testing

ResoniteLink 0.13.1's TypeReference returns the open generic and its arguments separately. The previous adapter appended the arguments at the end, producing `Slider<>+Direction<float>` as the type for Slider's direction. After checking the description of the public upstream model, we fixed the adapter so that it places the arguments into the placeholders. Runtime Reflection confirmed `Slider<float>+Direction` and the enum values Horizontal/Vertical, and strict declaration validation and value conversion passed on a live instance. No ResoniteLink model was added to Core.

We also measured that changing only the direction leaves AnchorOffset at its horizontal value. In the final recipe, anchorOffset is also a required caller argument. For a horizontal slider through the center you can specify [0,0.5], for a vertical one [0.5,0], and other reference positions are supported too. This is not a fixed design of the recipe.

## Comparison Method

Both sides were independent subagents running Astra light (gpt-6-astra / low). The CLI and skills were pinned to separate directories, and publish was done by the parent and excluded from both agents' measurements. Both sides were given the same settings-panel task, and neither was allowed to read the other's output or the current product source.

The task was to build text input, a bool toggle, a two-option single choice, and a float slider in one world-space panel. It required reference wiring, reversible probes, re-apply that preserves edited values, live captures of the normal/changed/back views, and a finally cleanup of the exact test root. The live instance was user-specified port 55855, Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0.

The baseline was the version before this extension, that is, the version with the 3 recipes added last time and brief/report available. The improved side used the 8 recipes and the generic type fix. This is therefore a separate experiment from the previous button-only comparison.

After the comparison CLI was pinned, the final source extended slider so that anchorOffset is a required argument. The comparison task was horizontal and worked with the pinned version's default offset. The following are measurements of the pinned version and do not include any efficiency effect from the final version's vertical support. Horizontal/vertical directions in the final version were confirmed in a separate live regression.

## Measured Results

Results from one run per condition. This recipe extension alone did not show a reduction in agent usage.

| Metric | Before extension | After extension | Change |
| --- | ---: | ---: | ---: |
| Total input tokens | 1,946,731 | 1,947,509 | +0.04% |
| Of which cached input | 1,890,816 | 1,882,880 | −0.42% |
| Input excluding cache | 55,915 | 64,629 | +15.6% |
| Output tokens | 8,317 | 8,420 | +1.2% |
| CLI invocations | 58 | 62 | +6.9% |
| Total run time of logged CLI calls | 105.380 s | 86.153 s | −18.2% |
| Agent session elapsed time | 8 min 51.7 s | 9 min 20.0 s | +5.3% |
| Source manifest file size | 28,805 bytes | 24,021 bytes | −16.6% |

Tokens are the measured final token_count of each session. Input excluding cache was computed as input_tokens − cached_input_tokens. CLI counts include each arm's run.jsonl plus one help call each made before the logger was introduced. The time and output bytes of those help calls were not estimated. CLI run time does not include model generation, file editing, image checking, and so on, so it differs from time to completion. Session time is the difference between the first and last records and does not include the parent's implementation, publish, regression verification, or aggregation work. Reduction rates for account usage quota or cost cannot be derived from these.

Both sides captured live normal/changed/back views and completed 9 reversible probes, preservation of 4 edited states, zero changes on re-apply, and exact deletion of the owned root with an absence check. The extended side also left 24 explicit checks of references, state, and materials. The final panel was 26 Slots / 67 Components before the extension and 26 Slots / 60 Components after. Because the design and the author's choices differ, the differences in component count and manifest size are not attributed to the recipes alone.

Both sides had to investigate and fix things such as schemaVersion and the camera declaration format. On the extended side, to fix ambiguous reconnection caused by multiple material providers on the same Slot, the agent verified the owned root and rebuilt it once. It also fixed the world scale during capture. No recipe compatibility or internal wiring failures were reported, but trial and error over the declaration schema, material identification, and capture was not eliminated by the recipes. The improved side also printed a large amount of public DTO metadata at one point. These are observed factors; we did not separately measure the token increase attributable to each factor.

Next candidates for improvement are a valid manifest/camera declaration template that contains no appearance, limited schema queries from the CLI, and a mechanism that checks for stable identification of material providers before creation. We do not conclude that adding more parts alone lowers usage. Since this single-run-per-condition comparison also includes generation variance and independent design decisions, claiming a reduction rate requires multiple comparisons with the same structure and verification scope.

## Evidence

In the local `artifacts/efficiency-controls/` (not tracked by git), each of baseline/optimized has a report.md as its entry point, and manifests, helpers, CLI logs, probes, captures, and state-preservation/cleanup records are saved there. session-metrics.json is extracted from the last token_count in each session JSONL. collect-metrics.ps1 and binary-hashes.json record the aggregation procedure and the identity of the DLLs used for comparison. Full personal session logs and assets are not added to source control.

Regression for the final source checks recipe expansion, unspecified arguments/invalid references, state ownership, skill distribution protection, and generic type mapping offline. The opt-in live regression confirms the editor reference, the toggle reference, both selection states/no selection, slider endpoints/midpoint/vertical direction, value restoration, preservation of edited values, tab display, and no changes on re-apply. Physical clicks, keyboard input, drag, multiple users, and save/reload are treated as separate items not yet performed.

Final verification: `dotnet build ResoLoop.slnx --no-restore` had 0 warnings/errors, and `dotnet test ResoLoop.slnx --no-build` passed 264 offline tests and 16 normal integration harness tests. The opt-in body of the latter does not run without environment variables. Separately, UixRecipeIntegrationTests with `RESOLOOP_RUN_INTEGRATION=1` and a connection URL passed 2 live tests. The skill's quick_validate and git diff --check also succeeded.
