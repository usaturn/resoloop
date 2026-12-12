[English](INERTIAL-MARKER-STUDY.md)｜[日本語](INERTIAL-MARKER-STUDY.ja.md)

# Design and evaluation of a continuously updated inertial marker

On October 3, 2026, the first draft of the fourth of five candidates was placed at `Root/ResoLoop_Example_InertialMarker` in `orange World`, at position `[8, 1.5, 2]`. So that the need for continuous updates can be read on its own, spawning and destroying were removed from the original PooledProjectiles candidate, narrowing it to a single marker with acceleration, damping, and reflection at the edges. Human evaluation of the graph and of how it feels to operate is still to come.

## Controls and state

The user judged this implementation correct for the purpose of running locally. To show how the purpose changes things, a [shared version](SHARED-INERTIAL-MARKER-STUDY.md), in which the operating user computes the same motion and syncs it to everyone, was added next to it.

START begins the motion, and the slider changes the left/right acceleration. ZERO FORCE sets only the acceleration to 0, so the marker keeps moving by inertia afterward and slows down. STOP / RESET returns position and velocity to 0. The slider value is kept even when stopped.

There are two pieces of shared state: Running and Acceleration. Position, velocity, and the previous Running are kept in per-user Stores. Because the output is displayed by Driving, no shared field is written every frame. Late joiners apply the current control settings starting from the origin with velocity 0. It is not for physics simulations where everyone's trajectory must match, nor for decisions in shared games.

[LocalUpdate](https://wiki.resonite.com/ProtoFlux%3ALocalUpdate) fires on each user's update. Since this example is designed so that each user updates their own display state, it is not restricted to the host. A ContinuouslyChangingValueRelay is inserted so that updates to the [Store](https://wiki.resonite.com/ProtoFlux%3AStore) are re-evaluated on the output side.

## Choice of Components and Flux

The controls are ButtonToggle, ButtonValueSet<float>, and Slider; the numeric display is ValueTextFormatDriver<float>. A ValueMultiDriver<bool> that distributes Running to the label and emissive color, and two BooleanValueDrivers, are placed on the same logic Slot. The related control and display Components are gathered into 1 Slot with 7 Components.

For constant speed or back-and-forth motion, Panner1D could be a candidate; for interpolation toward a target value, SmoothValue. This time, because the example handles acceleration that changes midway, velocity carried over from before that, damping, and boundary reflection, the computation and branching are gathered in Flux. This does not mean "anything that moves must use LocalUpdate."

The Position output Drives marker.Position via the Value of a ValueMultiDriver<float3>. This is the only place where it has a single target. Because the current Flux manifest binding validation does not accept direct output to Slot members, an adapter is used in which a single Component holds both the output receiver and the target reference. The CLI itself was not changed.

## Updates and initialization

InertialMarker has 67 nodes. There is one LocalUpdate, and the motion is computed only while Running. On the transition to stopped, the Stores are cleared, and after that only the condition check runs. There are 5 Sequences representing the local update order, which run the velocity calculation, the position calculation, reflection, and state finalization in order.

- dt is limited to 0–0.05 seconds. Long pauses are dropped rather than caught up.
- `v = clamp((v + a * dt) * (1 - 0.6 * dt), -1.5, 1.5)`, `x = x + v * dt`.
- When x goes beyond ±0.7, it is returned to the edge, and the velocity is reversed and multiplied by 0.65.
- A simplified model in which continuing to accelerate into a boundary repeats small reflections. It has no static friction or contact solving and is not a rigorous physics simulation.
- Only one fixed marker; no Slots are spawned or destroyed during updates. Disabling the module stops it, and re-enabling is designed to continue from the same local state. The stop button is an explicit reset.

The separate InertialMarkerReset has 9 nodes. OnStart(OnlyHost=true) initializes the shared Running=false and Acceleration=0. The initial placement and replacement of this host-side initialization graph also act as reset boundaries. By design, a guest joining midway does not reset the shared controls. The user appreciated the previous example's structure of splitting initialization into a separate Flux, so it is kept separate from the normal processing this time as well.

The generated normal module is 72 Slots and 91 Components; the initialization is 14 Slots and 26 Components. The surrounding UI, shape, and native-control declarations are 26 Slots and 48 Components. The generated module counts include auxiliary structure and are distinct from node counts. The surrounding declaration counts do not include Components automatically added at runtime.

## Verification and limitations

Reflection, check, build, and deploy were performed with Resonite 2026.9.18.82, ResoniteLink 0.13.1.0, and Flux-SDK 1.9.0.

- All 16 items of the time-based probe passed. Confirmed: acceleration in the positive direction, inertia with acceleration 0, decreasing velocity, switching to the negative direction, 10 checks of range and velocity limits, position, velocity, and display when stopped, and the actual marker Slot returning to the origin.
- The first inertia probe reflected at the edge before observation and did not meet the condition of positive velocity. Re-verification with the acceleration weakened to 0.04 and the boundary separated from damping succeeded. The implementation was not changed.
- After reaching the left edge with negative acceleration, x=-0.7 and a positive velocity of about 0.019 were observed, confirming velocity reversal at the boundary. This is not a measurement that guarantees the numerical precision of the reflection coefficient or the range for every frame.
- The 2 stop-case items in the manifest passed. The diff against the declaration was 0 for create, update, and delete alike.
- The front and back were captured to check readability and the back cover. The temporary Slots used for capturing have been deleted.
- At the end, Running=false, Acceleration=0, and position and velocity 0 were restored.

Inputs were written from the CLI to the existing control fields. Actual clicking and dragging, operation by multiple people and late joining, saving and reloading the world, and disabling and re-enabling are unverified. Observations by a single user are not taken as proof of synchronized behavior.

## Reproduction

Choose the target with discover, and keep the existing state. During probing, nobody else must operate this example. Before redeploying, check the existing graph that has been expanded and placed.

```powershell
resoloop diff examples/inertial-marker.json --state .resoloop/state/inertial-marker.json --brief --url $studyUrl --json
resoloop apply examples/inertial-marker.json --state .resoloop/state/inertial-marker.json --brief --url $studyUrl --json
resoloop flux validate-manifest examples/flux/inertial-marker.flux.json --json
resoloop flux deploy-manifest examples/flux/inertial-marker.flux.json --url $studyUrl --json
resoloop test examples/inertial-marker.json --state .resoloop/state/inertial-marker.json --probe --yes --brief --url $studyUrl --json
./examples/verify-inertial-marker.ps1 -Url $studyUrl -Probe -Report artifacts/inertial-marker-study/new-motion.json
```

Evidence is in `artifacts/inertial-marker-study/`, which is outside Git, and the successful time-based probe is `motion-02.json`. The next candidate is a "control example that requires ordering," which increases the attempt count regardless of whether a conditional write succeeds.
