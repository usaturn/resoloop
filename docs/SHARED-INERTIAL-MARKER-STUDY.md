[English](SHARED-INERTIAL-MARKER-STUDY.md)｜[日本語](SHARED-INERTIAL-MARKER-STUDY.ja.md)

# Shared Inertial Marker Computed by the Operator

On October 3, 2026, placed at `Root/ResoLoop_Example_SharedInertialMarker`, position `[10, 1.5, 2]`. The existing local version at `[8, 1.5, 2]` was left unchanged. This is a comparison version of the fourth example out of the original 5 candidates.

The user judged that "if it is something that should run locally, the previous implementation is correct," and proposed a version in which the operator computes the motion and syncs the result to everyone. The formula, movement range, and controls are kept the same, and the two versions are compared in terms of who runs the computation and where the state lives.

## Differences by Purpose

| Aspect | Local version | Shared version computed by the operator |
| --- | --- | --- |
| Purpose | Simulation for each user's own display | Everyone observes the result computed by one person |
| Where computation starts | Each user's LocalUpdate | Update with Operator specified, SkipIfNull=true |
| Position / velocity | Per-user Store | The operator Writes to non-Driven synced fields |
| Display | Driven from one's own computed result | Driven by a Component from the received shared values |
| Controls | Anyone can operate the shared settings | Anyone can operate and stop. The computing user is whoever pressed START |
| Late join | Starts one's own motion from the origin with velocity 0 | Designed to receive and display the current shared position and velocity |
| Network | Syncs control settings | Syncs control settings and computation results |

Even in the shared version, the part that displays the received state can use Drive. The difference is whether the integrated result is generated separately for every user, or committed as shared state through Writes by a designated operator.

## Implementation

When START is pressed while unused, the pressing client's LocalUser is saved into ReferenceField<User>.Reference, and Running is set to true after that succeeds. ButtonEvents handles this. No matter who presses STOP / RESET, Running is set to false, position and velocity are set to 0, and the operator reference is cleared. Acceleration is kept. ZERO FORCE sets only the acceleration to 0, for observing coasting and damping.

Following the user's feedback, the rejection by IsLocalUser on the button side and the operator-only Enabled control on the buttons and sliders were removed. Having a single user do the computation and restricting who can operate it are separate requirements. This time it is an item anyone can touch, and anyone can use acceleration changes, ZERO FORCE, and STOP. IsNull<User> is used for null checks.

Update's UpdatingUser is Driven from Operator, and SkipIfNull is fixed to true. This prevents computation from implicitly moving to the host when it is empty. Inside the update, Running and IsLocalUser(Operator) are also checked. This choice is based on [the Update specification](https://wiki.resonite.com/ProtoFlux%3AUpdate), and does not pin the motion computation to the host.

Position is Written to ValueMultiDriver<float3>.Value, and velocity to ValueField<float>.Value. The position MultiDriver Drives marker.Position, and velocity is displayed with ValueTextFormatDriver<float>. The MultiDriver that distributes Running to the label and emission is also kept. The related state and display control is 1 Slot and 8 Components. The surrounding declaration is 26 Slots and 48 Components, excluding what is added automatically at runtime.

The motion uses the same formula as the local version: dt capped at 0.05 seconds, velocity capped at ±1.5, range ±0.7, reflection coefficient 0.65. Intermediate dt, next velocity, and next position are settled in Locals, and written to the shared fields at the end. The main Flux has 83 nodes, and the initialization / leave handling is a separate Flux of 24 nodes. Counting generated helper structures, the in-world counts are 88 Slots and 125 Components, and 29 Slots and 54 Components, respectively.

## Wiring Conditioned on Write Success

Placing standalone Writes in sequence inside an impulse turns them into a Sequence, so dependent subsequent Writes were connected to OnWritten. In Flux-SDK this can be written as follows. The explicit continuation described in [the official bind explanation](https://flux-sdk.samsmucny.com/ProtoGraph/Impulse-Control-Flow.html) is applied to an assignment expression.

```text
impulse {
    bind _claimed = (Operator <- LocalUser).OnWritten;
    Running <- true;
}
```

Dependent Writes for stop, initialization, integration, reflection, and committing the result were connected the same way. In the running world it was confirmed that both modules have 0 Sequences, Writes with a successor are connected via OnWritten, and OnFail is left unconnected. On failure, that successor is not executed. However, this is not a transaction that rolls back Writes that have already succeeded.

This is not a policy of banning Sequence itself. It is useful when the intended behavior is to run the next block of processing regardless of whether the previous processing succeeded. For cases such as incrementing an attempt count after conditional processing, connecting only on success changes the meaning. Do not swap one for the other merely to reduce node count.

## Initialization and Changing Operators

SharedInertialMarkerReset's OnStart (OnlyHost=true) clears the operator, sets Running=false, and resets acceleration, position, and velocity to 0. By design, a guest joining mid-session does not trigger a reset. It also resets when the initialization graph is newly placed or replaced on the host side.

UserLeft is also OnlyHost=true. While Running, if the leaving user matches Operator, or if the operator reference has already resolved to empty, the same initialization runs. The intent is to continue when a spectator leaves, and to stop without handing over when the operator leaves. Actual leave behavior, including the host itself leaving and host transfer, has not been verified.

Changing operators works by stopping and then having the next person press START. Forced takeover and handover that keeps the velocity are not implemented. Simultaneous START relies on conflict resolution of the synced reference, and does not guarantee that temporary multiple writes before convergence are ruled out. If strict exclusive acquisition is the goal, add something such as host arbitration of acquisition requests.

## Scope of Sync

Position and velocity are written on each update by the operator. The actual network send frequency has not been measured, and it is not treated as "always exactly one packet per frame." The two fields are not an atomic snapshot. Interpolation, prediction, and send-rate limiting for spectators are not included, and spectators see network latency. For uses with more users or more objects, design the update frequency and interpolation separately.

## Verification

Reflection, check, build, and deploy were performed with Resonite 2026.9.18.82, ResoniteLink 0.13.1.0, and Flux-SDK 1.9.0.

- All 12 items of the single-operator probe passed. Observed: no computation without an operator, changes in the shared position and velocity after one is set, the operator name, coasting, damping, reversal, and 4 range checks.
- After this fix, all 12 items still pass (`artifacts/shared-inertial-marker-study/review-motion-02.json`). The reversal check uses a weak reverse acceleration, and the subsequent boundary check switches back to a strong acceleration. This avoids the marker reflecting again at the boundary while the CLI waits to observe, which would mix with the reversal check.
- After stopping the computation, position 0.25 and velocity 0.12 were written and held across 2 observations. The marker Slot also became x=0.25, confirming it is not overwritten by a Drive from local integration.
- For verification, the host was set as Operator from a temporary host-only OnStart. This is not an actual START press. The temporary Slot was deleted in finally after rechecking its name and parent, and the shared state was restored.
- Position 0.3, velocity 0.2, and acceleration 1 were set, and redeploying the initialization module was confirmed to reset all of them to 0. This is not a save-and-reload check.
- The UpdatingUser reference path, SkipIfNull=true, and OnlyHost=true on OnStart and UserLeft were observed again.
- A front comparison of both versions and the back of the shared version were captured and checked. The capture Slot was deleted. The declaration diff is 0.

On October 3, 2026, the user reported: "We tried it with multiple people and there were no problems." The user also found the OnWritten wiring style convincing, and it was adopted as the basic policy for dependent processing. Cases without explicit test procedures, such as individual joins and leaves, simultaneous START, and save-and-reload, are not treated as verified. The agent's single-user probe and the human multi-user evaluation are recorded separately.

OnWritten behavior was also verified in an independent temporary graph. A Write with no target fired OnFail, and the successor connected to OnWritten did not run. On the other hand, on the success side that wrote to a valid Local, the successor ran. The verification Slot was deleted in finally after rechecking its name and parent. Evidence is in `artifacts/shared-inertial-marker-study/continuation-probe/result.json`. The in-world structure is saved in `review-structure.json`, and the placement and wiring before the update in `before-review.json`.

## Compatibility with the Current Version

Placing `null<User>` failed because a Reference could not be converted to a Field, leaving 4 Value Null Slots empty. Only for the value of Writes that clear the reference, a Store<User> that is never written and has the default value null is used. Null checks use IsNull instead of comparing against it. This does not move the motion state back into local Stores.

UIX.Button is passed from the element input through ObjectCast<Button,IButton> and asDrivenGlobal to ButtonEvents. The input/output types and in-world references were confirmed. A probe that set a User's raw ID obtained from ResoniteLink directly into a Reference also failed, so for verification LocalUser was written from a restricted temporary Flux. The CLI itself was not changed.

## Reproduction

Select the target with discover and keep the existing state. Run the probe while the item is unused and stopped, and while no other user is operating it. Before redeploying, check the graph that the user has unpacked.

```powershell
resoloop diff examples/shared-inertial-marker.json --state .resoloop/state/shared-inertial-marker.json --brief --url $studyUrl --json
resoloop apply examples/shared-inertial-marker.json --state .resoloop/state/shared-inertial-marker.json --brief --url $studyUrl --json
resoloop flux validate-manifest examples/flux/shared-inertial-marker.flux.json --json
resoloop flux deploy-manifest examples/flux/shared-inertial-marker.flux.json --url $studyUrl --json
./examples/verify-shared-inertial-marker.ps1 -Url $studyUrl -Probe -Report artifacts/shared-inertial-marker-study/new-motion.json
```

Success evidence, outside Git, is in `artifacts/shared-inertial-marker-study/motion-02.json`, `deploy-02.json`, `deploy-03.json`, `startup-reset.json`, `structure-final.json`, `convergence.json`, `comparison.jpg`, and `rear.jpg`. The original example is [Local Inertial Marker](INERTIAL-MARKER-STUDY.md).
