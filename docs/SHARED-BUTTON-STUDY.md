[English](SHARED-BUTTON-STUDY.md)｜[日本語](SHARED-BUTTON-STUDY.ja.md)

# Design and Evaluation of a Shared Button and Lamp

Created on October 3, 2026 as the second example, following the brightness slider. It separates the shared ON/OFF state, the display derived from it, and a sound played only on press, and is built without ProtoFlux. The user rated the choice of Components as good, and the Slots were consolidated and the setup was switched to a ValueMultiDriver. The field responses after the revision have been verified. Results for actual presses, listening, and multi-user behavior have not yet been explicitly reported.

## Current specification

- The stored state is a single `ValueMultiDriver<bool>.Value`. Its initial value is false, and it is initialized only on first creation. ButtonToggle toggles this Value directly.
- Anyone can press the button. `ButtonToggle` toggles the shared state through the pressing user's interaction. There is no host-only restriction and no custom operation queue. There is no guarantee that all presses during simultaneous operation are reflected in order.
- OFF is light intensity 0, emission color black, label OFF. ON is intensity 4, emission color white, label ON. The display drives dedicated fields.
- The press sound is a short sound of about 80 ms. It is feedback for the press, not a notification that the state change succeeded. No guarantee of processing order between toggling the state and the sound is required.
- Holding, releasing, or merely hovering does not play an additional sound. The design plays a new sound each time the button is pressed again, and overlapping sounds from rapid presses are acceptable.
- The display is reproduced from the shared state. Joining mid-session or re-reading the state is expected not to be treated as a press and not to replay past operation sounds.
- The sound is spatial audio at the operation position, and being audible to nearby participants is the expected behavior. MinDistance 0.5, MaxDistance 4, SpatialBlend 1. The range of users who actually hear it and the behavior on mid-session join are to be verified with two or more people.

Even when the clip is not loaded or the sound cannot be heard, the sound is not a precondition for the state change. Recovery when a target field disappears is unverified. If a strict operation order including sync conflicts, or a sound only after success, becomes necessary, revisit the design including permissions and event handling.

## Choice of implementation

| Role | Component used | Reason |
| --- | --- | --- |
| Input | UIX.Button and ButtonToggle | Directly expresses toggling a shared bool |
| Stored state and value distribution | ValueMultiDriver bool | Value serves as the shared state, and Drives controls the State of the three display drivers |
| Intensity, color, text | Three BooleanValueDrivers | Derive values from the same bool into dedicated fields of different types. ValueCopy is not needed |
| Press sound | ButtonAudioClipPlayer and StaticAudioClip | Set a sound only in PressedClips to avoid playback from state changes |

Components also use FieldDrive. Whether Drive is appropriate and whether to express the processing with Components or Flux were judged separately. This time there was no special branching, delay, or processing order, and existing Components matched the roles, so there was no reason to add Flux, LocalUpdate, or Sequence.

`ButtonToggle` and `ButtonAudioClipPlayer` are placed on the same button Slot, with `SendSlotEvents=true`. Clip lists other than Press are empty. The temporary Slots for sounds are configured to be generated under `Transient press sounds` within the owned root. The lifetime and cleanup of the sounds will also be confirmed with actual presses.

The shared state and the three display drivers have the same purpose and lifetime, so they were combined into one `Shared state and display drivers` Slot. Parts that need a different boundary, such as the UI layout and the temporary generation target for sounds, are kept separate.

## Revision: Slot consolidation and ValueMultiDriver

User's observation: the use of Components is good, but there is no need to split state, light, emission, and label into separate Slots. Rather than driving the same value with multiple ValueCopy instances, combine them with a ValueMultiDriver when two or more targets do not need WriteBack. ValueCopy is suitable when copying to a single target or when WriteBack is needed.

The Value and Drives of `ValueMultiDriver<bool>` were confirmed via Reflection on a live instance. The standalone ValueField and three ValueCopy instances were replaced with one ValueMultiDriver, whose Value doubles as the stored state. Since ValueMultiDriver has no Source input, this time the button was connected directly to Value. In a design that reads an existing external value, keep ownership of that value and pass it to Value once.

| Part | Before revision | After revision |
| --- | --- | --- |
| Slot | 4 | 1 |
| Component | 7 (ValueField 1, ValueCopy 3, display Driver 3) | 4 (ValueMultiDriver 1, display Driver 3) |

The existing state Slot was renamed while keeping its ID, and the three display Components were moved into it. Moving recreates Components, so the references were reconnected. The current value false was re-observed just before, and false was confirmed again after the revision. Only the three old Slots and the old ValueField were removed with an explicit prune after confirming the deletion targets. Stable keys were not changed for the sake of tidying Slot names.

After the revision, all 8 OFF/ON checks still succeeded. The 3 references of ValueMultiDriver.Drives, the output target of each display Driver, and the button's TargetValue were re-observed, with a diff of 0. The implementation and decision criteria were reflected in resonite-build and resonite-uix, and in the existing UIX reference.

## Placement and files

Placed at `Root/ResoLoop_Example_SharedButton` in `orange World`. The earlier slider example and the user's ComponentSample0 were not changed.

- [Declaration and test cases](../examples/shared-button.json)
- [Press sound](../examples/assets/button-click.wav)

The sound is an 880 Hz sine wave generated for this example, 24 kHz, 16 bit, mono, 1920 samples. It is an 80 ms asset with amplitude 0.35 and a sin² window, played at volume 0.2. No external recorded material is used.

The live observation of the first draft was 19 Slots and 35 Components (including engine-generated ones), with 0 ProtoFlux nodes. The first draft had 34 managed Components. This change removes 3 Slots and 3 managed Components, bringing the whole declaration to 16 Slots and 31 managed Components. Gizmos and the like during work come and go, so these are distinguished from the current raw totals.

## What was confirmed

On Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0, types, members, and references were confirmed using Reflection, and diff/apply were run.

- 4 checks in each of the two cases OFF/ON, 8 in total, succeeded. Light intensity, emission color, text label, and a child count of 0 for the sound Slot at the time of observation were confirmed.
- The original shared state was restored after each probe. It is OFF after verification.
- In the first draft, the button's TargetValue, the three ValueCopy instances and Drivers, and the clip reference were re-observed. After the revision, the references of the ValueMultiDriver and the three Drivers were re-confirmed.
- The diff after deployment was 0 for all of create, update, and delete. One sound asset was imported.
- The front OFF display and button, and the rear cover, were confirmed by screenshot. The rear screenshot was partly obscured by an existing inspector in the foreground, so the appearance of that area is unconfirmed. The temporary Slot used for capturing has been deleted.

The field probes do not fire a press event. The child count check of the sound Slot is also a single-point observation and does not prove that no sound ever plays or that the actual press sound was heard. The public Reflection of ResoniteLink did not yield a SyncMethod that can fire this Button's press, so the operation is to be confirmed by a human.

Local evidence is `structure-01.json`, `test-01.json`, `convergence-01.json`, `front.jpg`, and `rear.jpg` in `artifacts/shared-button-study/`. Evidence after consolidation is `consolidated-logic.json`, `test-consolidated.json`, and `consolidated-convergence.json`. The state is `.resoloop/state/shared-button.json`. None of these are tracked by Git.

## Human evaluation

- [ ] Does one press turn it ON and the next press turn it OFF?
- [ ] Does holding the button avoid repeated toggling or sounds? Does releasing or hovering alone avoid playing a sound?
- [ ] Does one press play the sound once, with no unneeded sound Slots left after rapid presses?
- [ ] Can the roles of the stored state, display drivers, and press sound be read later?
- [ ] Do other users see the same state, and is the press sound heard nearby? How should simultaneous operation behavior be evaluated?
- [ ] On mid-session join, is only the display reproduced, without replaying past sounds?
- [ ] Is the state kept across re-application after input changes, and across save and reload?

The observations on Component choice and Slot structure are recorded above. Checks on operation, listening, and sync are not treated as complete based on the evaluation of the structure alone.

## Reproduction steps

Select the connection target with discover and set it in `$studyUrl`. Run from the repository root, and apply after confirming the diff targets. Keep the existing state, and run tests explicitly when no other user is operating.

```powershell
resoloop diff examples/shared-button.json --state .resoloop/state/shared-button.json --brief --url $studyUrl --json
resoloop apply examples/shared-button.json --state .resoloop/state/shared-button.json --brief --url $studyUrl --json
resoloop test examples/shared-button.json --state .resoloop/state/shared-button.json --probe --yes --brief --url $studyUrl --json
```

Public references: [ButtonToggle](https://wiki.resonite.com/Component%3AButtonToggle), [ButtonAudioClipPlayer](https://wiki.resonite.com/Component%3AButtonAudioClipPlayer). The actual types, fields, and list elements to set were taken from live Reflection results in preference to these.
