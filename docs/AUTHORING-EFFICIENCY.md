[English](AUTHORING-EFFICIENCY.md)｜[日本語](AUTHORING-EFFICIENCY.ja.md)

# Agent Efficiency Measurement for Declarations, Material References, and Automatic Capture

Further improvements and re-measurements under different conditions that follow from these results are recorded in [Batched Observation and Direct Recipe Declaration](OBSERVATION-RECIPE-EFFICIENCY.md). The past measurements below are not changed.

2026-09-25. Following the previous [feature verification](AUTHORING-ASSISTANCE.md), this measures declaration assistance, provider generation/identification warnings, and automatic Canvas capture together with the skill guidance that leads to them.

## Conditions

- Before: export/publish from commit `167dc82561954b5fdc466a149dbb4a501576cef5` into a separate directory. It already includes the 8 structural recipes and brief/report.
- After: publish the current working tree and copy the corresponding skills to pin them.
- Model: independent gpt-6-astra / low. 2 runs per condition. Order: before 1 → after 1 → after 2 → before 2.
- Each agent accesses only its own pinned CLI, skills, and artifacts. It is not allowed to read the implementation source, other runs, or past artifacts. Investigating the public DTO metadata of the pinned binary is allowed for both conditions if needed.
- Fixed task: a 560×480 Canvas, world scale .002, position [2,1.5,2], 15-degree roll. Build a text input, a bool toggle, a two-way choice, a float slider, a front background/back cover, and readable labels.
- Verification: reference connections, reversible probes of the 4 values and their downstream state, zero changes on re-apply while keeping the edited values, real 900×700 captures of normal/after-change/back, visual inspection of each image, and cleanup of the exact test root.
- Connection target: a local ResoniteLink that the user permitted. Work within a ResoLoop_Test_* boundary dedicated to each run. Runs were executed one at a time to avoid interference between captures.

The parent's build, distribution, and aggregation work is excluded from both conditions. A common runner records every CLI call. Real operation of user input, multiple users, and save-and-reload checks are not part of the task.

## Measurement Method

Input, cached input, and output are taken from the final token_count of each session. Non-cached input is input − cached input. The reduction rate is `(before total − after total)/before total`. The per-run numbers are also kept, so totals do not hide the variance.

Tokens, CLI call count, CLI processing time, and session elapsed time are separate metrics. Because caching conditions and the weighting of pricing/usage limits differ, these are not converted into reduction rates for account consumption or billing. Even with 2 runs each this is a small sample, and it is not treated as a definitive general reduction rate.

## Evidence

In the git-ignored `artifacts/efficiency-authoring/`, the common task-template.md and each run's task.md/runner/CLI logs/report/manifest/images/cleanup records are stored. The DLLs being compared are identified by binary-hashes.json. collect-metrics.ps1 extracts only session metadata and numbers and saves them to session-metrics.json. Session transcripts are not added to the repository.

## Results

All 4 runs met the completion criteria. The parent also checked the 12 final images and confirmed zero changes on re-apply and the cleanup records. The baseline feature/verification scope is the same, but each agent independently chose its internal hierarchy, design, and observation procedure.

### Per-Run Measurements

| run | Non-cached input | Cached input | Output | CLI calls | CLI failures | Session elapsed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Before 1 | 52,761 | 845,824 | 6,011 | 26 | 0 | 351.082 s |
| After 1 | 53,008 | 1,138,688 | 6,475 | 46 | 2 | 369.512 s |
| After 2 | 54,470 | 1,075,456 | 6,650 | 39 | 3 | 370.822 s |
| Before 2 | 58,195 | 1,213,568 | 7,337 | 32 | 0 | 406.983 s |

### Totals of 2 Runs per Condition

| Metric | Before | After | Change |
| --- | ---: | ---: | ---: |
| Non-cached input tokens | 110,956 | 107,478 | **3.1% decrease** |
| Output tokens | 13,348 | 13,125 | **1.7% decrease** |
| Cached input tokens | 2,059,392 | 2,214,144 | 7.5% increase |
| All input tokens | 2,170,348 | 2,321,622 | 7.0% increase |
| Total tokens (input + output) | 2,183,696 | 2,334,747 | **6.9% increase** |
| CLI calls | 58 | 85 | 46.6% increase |
| Total CLI execution time | 113.036 s | 134.390 s | 18.9% increase |
| Total session elapsed time | 758.065 s | 740.334 s | 2.3% decrease |
| CLI stdout bytes | 818,279 | 373,677 | 54.3% decrease |

Stderr was 0 bytes before and 2,782 bytes after. Returned bytes are not the same as the number of tokens the model actually read; helpers sometimes save/extract output. CLI time does not include model generation, shell editing, or image checks, and differs from session elapsed time. Reasoning output is recorded as a breakdown within output_tokens and is not added separately.

The conclusion is: "there were small decreases in non-cached input, output, and elapsed time, but no large reduction in usage could be confirmed." The cache-inclusive total and the number of calls increased. In the first pair non-cached input rose by about 0.5%, and in the second pair it fell by about 6.4%, so the direction of the results is not consistent either. With 2 runs each, no statistically significant difference or general reduction rate is claimed.

## Observed Factors and Scope

- Both after runs used `manifest scaffold` once and `capture --frame` 3 times. Automatic capture succeeded in all 6 attempts, capturing the specified front/after-change/back without retries.
- `schema describe` and provider scaffold were not used in either after run. There were also 0 identification warnings in the final plans; each agent chose a separately named provider Slot. Therefore, this measurement does not reveal the reduction effect of partial queries or of the warnings alone.
- In the after runs there were collisions with PowerShell helper aliases/automatic variables, unspecified prototype parameters, and stable key collisions among provider/Slot/shared state. All 5 CLI failures occurred in diffs before apply, and they were measured including their fixes. They are distinguished from compatibility failures of the new features.
- Before 1 had no CLI failures and no capture retries. Before 2 shared the background depth material with the front controls, which hid the control surfaces, so it fixed this with a dedicated foreground material and 6 references and captured again. Even though the CLI succeeded, this rework is included in the time/tokens.
- The after runs split observation into finer steps. Against a total of 8 `inspect` calls before, after had 5 `inspect` and 25 `component inspect` calls. Output bytes went down, while calls and conversation round trips went up. This is a difference in observed procedure, not a measurement that isolates what fraction of the token increase or decrease a specific feature caused.

The next candidates are a feature that "reads multiple specified Components/members compactly in one call" and generation assistance that avoids key collisions among state/controls/providers when composing recipes. The measurement targets were not changed midway to fit these results, and no inconvenient runs were excluded. Any such change will be treated as a separate comparison.

## Completion and Cleanup

| run | Final managed Slots / Components | Re-apply changes | Test root | Absence after deletion |
| --- | --- | ---: | --- | --- |
| Before 1 | 23 / 54 | 0 | Reso_A433 | Confirmed |
| After 1 | 24 / 54 | 0 | Reso_AA4A | Confirmed |
| After 2 | 27 / 56 | 0 | Reso_B06B | Confirmed |
| Before 2 | 22 / 57 | 0 | Reso_B6CF | Confirmed |

The IDs are cleanup evidence for that session and must not be reused. The final normal/after-change/back images can be traced from each run's report.md. The incomplete initial image from before 2 was also kept, but normal-front-final.jpg was used for the final check. Real operation/multiple users/save-and-reload remain unverified in all conditions.
