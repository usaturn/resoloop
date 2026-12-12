[English](OBSERVATION-RECIPE-EFFICIENCY.md)｜[日本語](OBSERVATION-RECIPE-EFFICIENCY.ja.md)

# Verifying batched observation and direct recipe declarations

2026-09-25. This round uses the improved state from the [previous measurement](AUTHORING-EFFICIENCY.md) as its baseline and evaluates further improvements. It is not a comparison with the original commit of the previous round.

## Cause and changes in this round

In the previous round, stdout bytes fell by 54.3%, while CLI calls rose from 58 to 85 and total tokens increased by 6.9%. After that improvement there were still 25 individual `component inspect` calls, and 5 key/parameter errors occurred before apply. `schema describe` and the provider scaffold were not used. Small outputs alone had not reduced the number of round trips or the rework in generating declarations. This is a difference in procedure that appeared in the logs, not an estimate that separates the token contribution of each factor.

Implemented in this round:

- `observe '$member:KEY.FIELD' [...] --state STATE`: fetches up to 64 specifiers in one call. The same Component is not fetched twice within a call, and the value, type, member ID, and referenced ID are kept. A missing specifier fails. It reuses the normal stable reference resolution and keeps rejecting ambiguity on reconnect.
- `$recipe` direct declarations: removes the need for export/include and helpers that copy prototypes, and separates the keys of shared state and the control part with `uix-<recipe>--<key>`. All required arguments and unknown arguments are checked together. No shape, color, material, dimensions, or effects are added.
- Expansion of child nodes is consolidated into a single pass after the scope is fixed. Unresolved parameters in nesting or repeat are not expanded early. Existing prototype keys and the include format are preserved.
- The build/uix/inspect skills gained guidance to batch known fields per verification phase, and direct declarations for new authoring.

Keys in existing manifests are not migrated automatically. Because the `$recipe` prefix differs from the previous prototypes, replacing applied declarations requires a planned migration. `observe` does not guarantee that different Components are fetched at the same instant, and the limit of 64 specifiers is not a size limit inside list/nested members.

## Functional verification

- 278 offline tests passed. Additional verification: preserving values and referenced targets, eliminating duplicate reads, 0 writes, rejecting missing members/over-limit/wrong selectors, reconnect, same-named state/control parts, preserving caller visuals, required/unknown arguments, nesting/repeat.
- quick_validate passed for the updated build/uix/inspect skills.
- Live environment: Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0. Under an isolated `ResoLoop_Test_ObserveReplay_*`, ran Reflection → diff → apply → compare → re-apply → ID/name/parent verification → exact root deletion → absence check.
- The live re-apply reported 9 Slots / 9 Components unchanged, with 0 create/update/delete. The test root and state values were isolated from other authoring runs.

## Reproducible comparison of a fixed operation

The same 8 ValueField.Value members were fetched with individual `component inspect` calls in the old CLI and with `observe` in the new CLI. This was done 3 times in the order AB, BA, AB. In every comparison, the 8 values, types, kinds, member IDs, and Component IDs/types matched. Creation, Reflection, and cleanup were excluded from measurement in both conditions.

| Metric (total of 3 runs) | Individual fetch | Batched fetch | Reduction |
| --- | ---: | ---: | ---: |
| CLI calls | 24 | 3 | 87.5% |
| CLI processing time | 30.008 s | 4.872 s | 83.8% |
| stdout | 10,386 bytes | 5,538 bytes | 46.7% |

This is an improvement in the step of fetching known fields only. It is not converted into a reduction rate for total usage including model reasoning, declaration writing, photo capture, and so on. Live-environment timings vary with load and are not a fixed performance guarantee.

## Conditions of the independent authoring comparison

The previous round's improved CLI/skills were fixed as the baseline, and this round's CLI/skills were fixed as optimized. gpt-6-astra / low, 2 runs each, order ABBA. The task was the same as last time: a 560×480 settings panel with a 15-degree roll, with text input, toggle, two-way choice, and slider, a reversible probe, re-apply preserving edited values, 900×700 photos of the normal/modified/back views with visual inspection, and exact cleanup.

Each agent read only its own fixed CLI, skills, and outputs, and all CLI calls were recorded through a common runner. The parent's build, distribution, reproduction tests, and aggregation were excluded from both conditions. Model usage is the final token_count of the session, and non-cached input is input−cached. Tokens or the consumption rate of the account quota are not estimated from bytes.

Evidence is stored in `artifacts/efficiency-round2/`, which is outside git: the task-template, each task/runner, CLI logs, manifests, images, cleanup, DLL hashes, and the numeric metadata extraction script. The reproduction test of the fixed operation is in `replay-99d5459a928547ba99b38a869dc6f1bf/`. Real user interaction, multiple users, and save/reload are outside the scope of this evaluation.

## Results of the independent authoring comparison

All 4 runs met the completion criteria. The parent also visually inspected the final 12 images and checked, from the raw CLI logs, probe success, zero changes on re-apply, cleanup of all capture helpers, matching root ID/name/parent, explicit deletion, and absence. The machine-check results are stored in `verified-evidence.json`.

| run | Non-cached input | Cached input | Output | CLI / failures | Elapsed s |
| --- | ---: | ---: | ---: | ---: | ---: |
| Baseline 1 | 65,587 | 1,666,048 | 9,080 | 76 / 2 | 579.419 |
| New 1 | 74,522 | 1,271,936 | 6,540 | 33 / 2 | 396.595 |
| New 2 | 97,667 | 1,186,560 | 6,492 | 37 / 2 | 396.469 |
| Baseline 2 | 64,294 | 1,467,776 | 6,916 | 66 / 3 | 413.275 |

| Metric (total of 2 runs each) | Baseline | New | Change |
| --- | ---: | ---: | ---: |
| Total tokens (input + output) | 3,279,701 | 2,643,717 | **19.4% decrease** |
| Input | 3,263,705 | 2,630,685 | 19.4% decrease |
| Cached input | 3,133,824 | 2,458,496 | 21.5% decrease |
| Non-cached input | 129,881 | 172,189 | **32.6% increase** |
| Output | 15,996 | 13,032 | 18.5% decrease |
| CLI calls | 142 | 70 | **50.7% decrease** |
| CLI processing time | 237.301 s | 153.838 s | 35.2% decrease |
| Session elapsed time | 992.694 s | 793.064 s | **20.1% decrease** |
| stdout bytes | 262,126 | 195,968 | 25.2% decrease |

CLI failures went from 5 to 4, and stderr bytes from 1,665 to 1,344. Outer tool calls went from 51 to 43. Reasoning output is a breakdown of output and is not double-counted. The baseline DLL's hash matched the previous round's improved DLL. Because these are measurements under new input and cache conditions, they were not combined with past runs, and no inconvenient runs were excluded.

## Interpretation and remaining burden

The baseline made 42 + 27 = 69 individual `component inspect` calls; the new version made 0 in both runs, consolidated into 5 `observe` calls each. Both new-version runs used 10 direct recipes. Beyond merely reading targets in small pieces, the path of batching known checks into the same call was actually chosen. Total tokens fell in both the first and second pairs, but this is a small sample of 2 runs each and does not establish the causal effect of the feature alone or a general reduction rate.

The increase in non-cached input is not hidden to claim that "the usage quota dropped by 19.4%". For example, in the 3rd model call, Baseline 1 had input 35,205 / cache 29,696, while New 1 had input 35,788 / cache 16,128. Even with similar input sizes the cache amounts differed, and the non-cache difference in this call alone was 14,151. New 2 also had calls with 16,148 and 16,361 non-cached input. The numbers are stored in `request-usage.json`. The cause of the cache fluctuation has not been identified, and no correction values or hypothetical reduction rates are produced.

The first model input was about 28,800 tokens, and the history grows after that. Therefore CLI response bytes and total input are not proportional. The reduction in round trips this time is considered to affect total input, but the contribution of each factor has not been separated.

Slot/Component key collisions in hand-written Canvas and similar remained in all conditions, and the burden of safely generating declarations outside recipes has not gone away. New 1 had rework from invalid child elements caused by PowerShell's `R` alias and from Canvas keys, and New 2 from fixing and regenerating Canvas keys. Baseline 1 also failed on aliases/automatic variables and key collisions, and Baseline 2 on a missing URL and Canvas key fixes. The naming separation of recipes does not repair errors in arbitrary hand-written declarations or generation scripts.

Because the measurement runner writes directly to the Console, Baseline 1 and New 2, which tried to receive results through a PowerShell pipeline, had extra rework. New 2 restored text it had changed once in a finally block before retrying. This burden of the measurement environment is not to be confused with the effect of the CLI improvements. In the next experiment it would be desirable to verify the runner's pipeline support in advance, but this time the conditions were not changed after the start, and the full data including failures was kept.

## Checking completion and cleanup

| run | Slots / Components | Re-apply changes | Test root | Absent after deletion |
| --- | --- | ---: | --- | --- |
| Baseline 1 | 26 / 54 | 0 | Reso_BE5E | Confirmed |
| New 1 | 28 / 57 | 0 | Reso_C493 | Confirmed |
| New 2 | 24 / 54 | 0 | Reso_CB22 | Confirmed |
| Baseline 2 | 29 / 59 | 0 | Reso_D143 | Confirmed |

The IDs above are evidence of that session only and cannot be reused. Internal hierarchy and design were left free, so Slot counts do not match. The same functionality and minimum verification scope were required in all conditions. Success with real user interaction, multiple users, or save/reload is not claimed.
