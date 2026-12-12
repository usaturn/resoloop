[English](DELAYED-DOOR-STUDY.md)｜[日本語](DELAYED-DOOR-STUDY.ja.md)

# Design and Evaluation of a Door That Closes After a Delay

On October 3, 2026, this was placed at `Root/ResoLoop_Example_DelayedDoor` in `orange World` as the third example. The first draft combines Components with a small Flux. Fields, the passage of time, and screenshots have been checked; evaluation of actual presses, walking through, and multiple users is still pending.

## Specification and State

- Pressing the button opens the door to the right, and it closes 3 seconds after the last press. Operating it again while it is open overwrites the closing deadline to 3 seconds after that moment.
- The only shared state is a single closing deadline in `ValueField<double>.Value`. The initial value 0 means closed. It is initialized only on first creation and is not overwritten by a normal re-apply.
- In normal operation, the ButtonValueSet of the user who pressed writes the deadline. At startup, only the host initializes the deadline to 0. Anyone can operate it, and there is no custom ordering guarantee for simultaneous operation by multiple users. The outcome of network conflicts has not been checked.
- Each user derives open/closed from `WorldTimeDouble < CloseAt`. Nothing is written to shared state on closing, and the remaining seconds are not synchronized every frame.
- The position switches instantly between two poses: closed `[0, 1.12, 0]` and open `[1.3, 1.12, 0]`. Smooth animation and entrapment detection are not included in this first draft.
- BoxColliders are placed on the door and frame, with CharacterCollider enabled. That it blocks passage and can be passed through when open will be checked by actually walking.

The deadline belongs to the current world time. In the first draft, the saved deadline remained while only T returned to 0, so there was a defect where the door stayed open for a long time after restarting. Following the user's feedback, a fix was added that resets the deadline to 0 in a host-only OnStart. Guests who join mid-session do not reset the shared deadline and derive the display from the current value. Actual world save/reload and mid-session joining have not been verified.

## Initialization at World Start

The user also appreciated that startup initialization is split into a separate Flux from the normal processing. This structure is kept so that the trigger condition and write target of initialization can be followed independently.

From `OnStart(OnlyHost=true)` in `DelayedDoorReset.pg`, 0 is written to the existing `close-at.Value` through a mutable input. This adds 5 nodes. Together with the 7 nodes of the normal processing that makes 12 nodes, and LocalUpdate, Sequence, and Delay remain at 0. The initialization module was added as a child of the same logic Slot; the existing DelayedDoor module that the user had unpacked and moved was not replaced.

OnStart is not strictly "world start only"; it is the event fired when that node starts on each user's side. OnlyHost=true prevents a reset caused by a guest joining mid-session. The specification also resets when this initialization graph is newly generated or replaced on the host side. Cases where a guest brings it into another world, or where the host changes mid-session, require separate verification.

Among existing Component candidates there is DynamicValueVariableReset, but this time a directly referenced ValueField is used. Rather than adding a DynamicVariableSpace or variable lookup just for initialization, a structure that shows the intent with a small Flux of OnStart and Write was chosen.

In the live world, the saved deadline from before the addition, 6646.254398999951, changed to 0 after the initialization graph was placed, and the door became CLOSED. It was re-observed that OnStart's OnlyHost is true, the Trigger is ValueWrite, the written value is a double 0, and the write target is the existing deadline field. This is a check of initialization at placement time, not evidence that saving, closing, and restarting the whole world was performed.

## Choosing the Implementation

| Role | Implementation | Rationale |
| --- | --- | --- |
| Write the deadline on press | UIX.Button and ButtonValueSet<double> | An existing Component directly expresses writing a value from an event |
| Add 3 seconds to the current time / compare against the deadline | DelayedDoor.pg | Two formulas read concisely. No need to add a Component-only computation chain |
| Store the shared deadline | ValueField<double> | A non-Driven shared field, updated only on press in normal operation |
| Initialize the deadline at startup | OnStart(OnlyHost=true) and Write | Aligns the lifetime of the saved value with world time, and does not reset on a guest joining mid-session |
| Distribute the open/closed bool to two places | ValueMultiDriver<bool> | WriteBack is not needed, so multiple ValueCopy are not used |
| Door position and OPEN/CLOSED text | BooleanValueDriver<float3/string> | Values for the two states can be specified directly with an existing Component |

Native Timer/Delay/Playback Components and Flux delay nodes were also investigated as candidates. Since this specification does not require a side effect after a delay, the approach of keeping the latest deadline and comparing it with the current time was adopted. Because no closing callback is registered, there is no need to cancel stale processing or manage generation numbers. This is an example of "display according to a deadline" and does not generalize as-is to use cases that run a process once after a delay.

`ButtonValueSet.SetValue` is Driven with `WorldTimeDouble + 3.0d`, and that value is copied to the saved deadline on press. Button and ButtonValueSet are on the same Slot, with SendSlotEvents=true. The design does not rewrite the deadline on mere holding or hovering.

The deadline, ValueMultiDriver, position Driver, and text Driver are grouped into one Slot, `Deadline and door drivers`, with 4 Components. The generated Flux is its child `DelayedDoor`. The build result is 7 nodes, with LocalUpdate, Sequence, and Delay at 0. The generated module in the live world has 12 Slots and 27 Components, including the SDK's input, output, and auxiliary structure. Do not equate the node count with the total Component count.

## Verification

Reflection, check, build, and deploy were performed with Resonite 2026.9.18.82, ResoniteLink 0.13.1.0, and Flux-SDK 1.9.0.

- 2 cases / 6 items of the declaration passed. For past/future deadlines, the open/closed bool, text, and the State of the position Driver were checked, and the original deadline was restored.
- 10 time-passage items passed. Checked: writing the 3-seconds-later value passed to the button into the deadline opens and closes the door, overwriting before the old deadline, the open state after the old deadline, the closed state after the new deadline, and the actual Slot position.
- The extension test directly injected a deadline 10 seconds later to give margin for the CLI's connection round trips. The actual 3-second setting was not changed. This is not verification that fired an actual press event.
- The deadline was restored to 0 and CLOSED was confirmed. Declaration diff: create, update, and delete were all 0.
- The closed and open states from the front, and the door and panel cover from the rear, were checked in images. The temporary Slots used for screenshots have been deleted.
- References to the deadline input, ButtonValueSet's TargetValue/SetValue, ValueMultiDriver's distribution targets, and the door's Position were checked in the live world.

In the first declaration test, the CLI's member assertion could not handle Slot members, so the Position item failed. The declaration test verifies the State of the position Driver, and the actual Position was verified separately by Slot inspection within the time-passage script. The CLI itself was not changed.

The first result of the time-passage script alone could not guarantee that the overwrite completed before the old deadline. Therefore an explicit check before the old deadline was added, the margin was widened, and it was rerun. The evidence adopted is `timing-02.json`.

## What to Check in Evaluation

- [ ] Does one press open it, and does it close after about 3 seconds?
- [ ] If you wait about 2 seconds and press again, does it stay open at 3 seconds after the first press and close 3 seconds after the last press?
- [ ] Does it not extend on holding or hovering, and extend only when pressed again?
- [ ] Are passage and collision as expected when opening and closing?
- [ ] How are the deadline and appearance reproduced for other users, mid-session joining, and simultaneous operation?
- [ ] If the world is saved with a non-zero deadline, closed, and opened again, does it become deadline 0 and CLOSED?
- [ ] If a guest joins mid-session while it is open, does the deadline not return to 0?
- [ ] Are the boundary between Component and Flux, the single-deadline state, and the drivers grouped into 1 Slot easy to read?

## Files and Reproduction

- [World declaration](../examples/delayed-door.json)
- [Flux source](../examples/flux/DelayedDoor.pg)
- [Host-only initialization Flux](../examples/flux/DelayedDoorReset.pg)
- [Flux connection declaration](../examples/flux/delayed-door.flux.json)
- [Explicitly run time-passage probe](../examples/verify-delayed-door.ps1)

Run from the repository root. Set the connection target selected with discover in `$studyUrl`, and keep the existing state. Make sure no other user operates this example during the probe.

```powershell
resoloop diff examples/delayed-door.json --state .resoloop/state/delayed-door.json --brief --url $studyUrl --json
resoloop apply examples/delayed-door.json --state .resoloop/state/delayed-door.json --brief --url $studyUrl --json
resoloop flux check examples/flux/DelayedDoor.pg --json
resoloop flux deploy-manifest examples/flux/delayed-door.flux.json --url $studyUrl --json
resoloop test examples/delayed-door.json --state .resoloop/state/delayed-door.json --probe --yes --brief --url $studyUrl --json
./examples/verify-delayed-door.ps1 -Url $studyUrl -Probe -Report artifacts/delayed-door-study/new-timing.json
```

The probe requires `-Probe`, checks the target Root name, and restores the original deadline in finally. It does not overwrite an existing report. Because it restores the deadline itself, the door closes if the original deadline passes during the run.

The evidence is `test-02.json`, `timing-02.json`, `logic-01.json`, `convergence.json`, `front-01.jpg`, `front-open.jpg`, and `rear.jpg` in `artifacts/delayed-door-study/`. The state is `.resoloop/state/delayed-door.json`. These live-world records are not under Git management.

The evidence for the initialization addition is `reset-structure.json`, `test-reset.json`, and `timing-reset.json`. Initialization at placement time and normal opening/closing and deadline extension are recorded separately.

References: [ButtonValueSet](https://wiki.resonite.com/Component%3AButtonValueSet), [WorldTimeDouble](https://wiki.resonite.com/ProtoFlux%3AWorld_Time_Double), [Delay](https://wiki.resonite.com/ProtoFlux%3ADelay), [OnStart](https://wiki.resonite.com/ProtoFlux%3AOnStart). Types, members, and connections prioritized live-world Reflection.
