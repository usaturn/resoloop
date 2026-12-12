[English](ORDERED-ATTEMPT-STUDY.md)｜[日本語](ORDERED-ATTEMPT-STUDY.ja.md)

# Attempt counter that needs ordering

October 3, 2026. The last of the five candidates: a contrasting example in which Sequence has a use-driven reason to exist. It is placed at `Root/ResoLoop_Example_OrderedAttempt`, position `[12, 1.5, 2]`, so it can be compared next to the shared inertia marker.

## Specification

Choose a mode and press TRY to attempt a conditional Write. After that synchronous processing returns, the attempt count is incremented by 1 regardless of success or failure, and the result of this attempt is displayed.

| Mode | Write | Attempt count | Result display |
| --- | --- | --- | --- |
| SKIP | Not executed because the condition is false | +1 | SKIPPED |
| SUCCESS | Increments the shared value by 1 with ValueIncrement | +1 | WRITTEN |
| FAIL | Executes a Write with no Variable connected, actually firing OnFail | +1 | WRITE FAILED |

RESET COUNTS sets the shared value and the attempt count back to 0 and the result back to READY. The mode is kept, and the reset operation itself is not counted as an attempt. The initial mode is SUCCESS.

Anyone can operate it, and ButtonEvents run in the context of the user who pressed the button. The mode, value, count, and result are synced fields. Only the intermediate value for this attempt's result is held in a Local<string>. No async processing, Update, or LocalUpdate is used.

The count and value are cumulative totals that are saved and kept, so they are not reset when the world starts. Initial values are placed in initialFields, and re-applying does not erase the running values. The purpose of initialization differs from the delayed door, which depends on a time origin.

This is an example that records once per synchronous execution; it is not a distributed counter that strictly sums simultaneous presses from multiple clients. Competing read-increment-write operations are not arbitrated by the host. Control flow is evaluated with sequential button operations.

## Division of work between Components and Flux

Mode selection uses the existing choice recipe, selection color uses BooleanValueDriver and a single-target ValueCopy, and numeric display uses ValueTextFormatDriver. The related values and display drivers are grouped into 4 Components on the logic Slot. Selection state is placed on the selection field's Slot, which also makes it clear which Component of the same type is which.

Candidates such as ButtonValueSet/Shift/ActionTrigger were investigated, but for the purpose of reading conditional branching, Write success and failure, and the common recording step that does not depend on them, Flux is more direct. It was not replaced with a Component-only chain.

The declaration is 25 Slots and 65 Components. Switching to ValueIncrement reduced Flux from 46 to 42 nodes, and the in-world module including generated helper structures is 47 Slots and 78 Components. The UI's front and back materials, each control, and the display layout each have a meaningful separate Slot. These structure counts are not a performance measurement.

## Why Sequence is kept

```text
_run = impulse {
    _attempt;
    _record;
};
```

Sequence is used only between these two grouped steps. `_attempt` determines the Local result on each of the SKIP, OnWritten, and OnFail paths. Because the processing is synchronous, the result is already settled by the time Sequence's next output is called. `_record` reads that result, so ordering is required.

```text
_record = impulse {
    bind _counted = ValueIncrement<FrooxEngine.ProtoFlux.FrooxEngineContext,int>(Variable=Attempts).OnWritten;
    Summary <- _result;
};
```

Inside the record step, the result is saved only after the ValueIncrement of the count succeeds. Inside the reset step, things are also chained via OnWritten. This does not mean recording is guaranteed even when the count update itself fails; on failure, the subsequent steps stop. Nothing is rolled back.

If `_record` were connected only to the OnWritten of a successful Write, SKIP and FAIL would not be counted, which would be a different specification. Connecting a common recording step to the end of every branch is also possible, but here the two roles of "try" and "always record" are grouped with Sequence. This is not a claim that Sequence is the only solution.

This example is limited to synchronous processing. Do not use Sequence as a substitute for waiting on the completion of async processing. See [Flux-SDK control flow](https://flux-sdk.samsmucny.com/ProtoGraph/Impulse-Control-Flow.html).

## Verification and remaining evaluation

Reflection, check, build, and deploy were performed with Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0 / Flux-SDK 1.9.0.

- The in-world graph has 1 Sequence and 2 Calls. The first is the conditional branch, and the next is the count ValueIncrement. The internals of record and reset are OnWritten connections, with 0 update nodes.
- After switching to ValueIncrement, the same 6 cases still succeed. The two nodes, the float version and the int version, and each one's Variable and OnWritten/OnFail connections were confirmed. The placed panel's settings and cumulative values were preserved, and the position of the module Slot that the user had moved was also restored after redeployment.
- In isolated ResoLoop_Test_OrderedAttempt_* Slots, the 6 cases were verified using the processing body of the production source as-is, with only the button entry point replaced by a host-only OnStart. After success → skip → failure → success → failure, the count was 5 and the value 2. After reset, the count was 0, the value 0, and READY. All cases succeeded.
- Even on failure with an unconnected write target, the value did not change and the OnFail result was recorded. Because this attempt's Local result could not be recorded if the latter half of the Sequence ran first, the result display was also verified.
- If the source hash is the same, deploy-manifest skips redeployment. In the tests, the case-name comment was changed so that OnStart ran on a new instance for each case.
- The front text, selection color, numeric display, and back cover were confirmed by in-world screenshots. Test and screenshot Slots were deleted after checking their names and parents. Declaration diff 0, warnings 0.

On October 3, 2026, the user evaluated this example as "this is fine." As an improvement suggestion, it was pointed out that +1 can use ValueIncrement rather than a Write of the added result. The shared value on the success path and the attempt count on the record path were changed to ValueIncrement. The unconnected Write that causes an intentional failure is kept as a contrasting example. Items whose specific test conditions were not stated, such as simultaneous operation by multiple people or save-and-reload, are not treated as confirmed.

The first version was placed with SUCCESS, READY, count 0, and value 0. On updates, the operation settings and cumulative values are preserved. When evaluating, after RESET COUNTS, you can confirm that SUCCESS→TRY, SKIP→TRY, FAIL→TRY in that order results in count 3, value 1, and WRITE FAILED.

## SDK notes

ValueIncrement also needs its context to match the Variable's. For the mutable inputs here, `ValueIncrement<FrooxEngine.ProtoFlux.FrooxEngineContext,float>` and the same int version are used, and OnWritten/OnFail/Variable were confirmed with in-world Reflection. Distinguish these from the ExecutionContext versions used for ordinary Local/Store.

`ValueWrite<float>(Variable=Target, ...)` compiled, but the mutable input's ValueSource did not fit the requested ExecutionContext IVariable, and the reference connection failed in-world. Writing `switch (Target <- Target + 1.0)` made the SDK select the FrooxEngineContext version of Write, and deployment and behavior checks succeeded. Only the intentionally unconnected Write uses `ValueWrite<float>`. After checking the contents of the failed deployment, the same managed module was redeployed.

## Reproduction and evidence

```powershell
resoloop diff examples/ordered-attempt.json --state .resoloop/state/ordered-attempt.json --brief --url $studyUrl --json
resoloop apply examples/ordered-attempt.json --state .resoloop/state/ordered-attempt.json --brief --url $studyUrl --json
resoloop flux validate-manifest examples/flux/ordered-attempt.flux.json --json
resoloop flux deploy-manifest examples/flux/ordered-attempt.flux.json --url $studyUrl --json
./examples/verify-ordered-attempt.ps1 -Url $studyUrl -Probe -Report artifacts/ordered-attempt-study/new-verification.json
```

Verification uses an isolated copy and does not change the state of the placed panel. Choose a new report name for the output. Evidence outside Git is `artifacts/ordered-attempt-study/verification-03.json`, `structure.json`, `deploy-02.json`, `convergence-02.json`, `front.jpg`, and `rear.jpg`.

Evidence for the ValueIncrement version is `increment-verification.json`, `increment-structure.json`, `increment-deploy.json`, `before-increment-values.json`, and `after-increment-values.json` in the same directory. The original deployed graph was recorded in `before-increment.json`.

Sources are [OrderedAttempt.pg](../examples/flux/OrderedAttempt.pg), [surrounding declaration](../examples/ordered-attempt.json), [Flux manifest](../examples/flux/ordered-attempt.flux.json), and [verification script](../examples/verify-ordered-attempt.ps1).
