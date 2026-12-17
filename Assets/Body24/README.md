# BODY 24 prototype

Open `Assets/Body24/Scenes/Body24.unity` and press Play. The original `Assets/Scenes/SampleScene.unity` is preserved. BODY24 is the first enabled Android build scene.

## Editor controls

The Editor simulator is enabled on `BODY24 Application > TrackedHands`. It is automatically excluded from device input by `Application.isEditor`.

This is BODY24's custom keyboard/mouse simulator, not a separate PICO headset emulator. Click inside Unity's **Game** window while Play Mode is running so it receives input. **Right-click and drag** to look around, use **WASD** to move horizontally, **R/F** to move up/down, and **H** to reset the camera. **Space** switches standing/plank poses and resets the camera offset. Moving outside the plank presence zone during a session will pause it.

1. Wait for the simulated standing measurement. Hold **O** for 0.5 seconds to confirm clear floor placement.
2. Hold the **left mouse button** over a floor control for 0.5 seconds. Hold **Left Shift** to use the right hand instead. Move onto another control to select it; the previous hand may remain on its button.
3. Choose Tutorial, or Play > Classic. Press **Space** to toggle between standing and the simulated plank. Both hands rest in their lanes; the shared three-second countdown and one-second START follow.
4. Use number → operator → second number. Selecting another number before an operator replaces the first selection. The second card moves into the first card's slot and the combined result stays selected, ready for an operator or a different number. When the final two numbers can make exactly 24, they combine automatically 0.35 seconds after the preceding merge animation finishes. Practice uses the same selection and final-pair rules.
5. During a number/operator hold, press **B** within 0.5 seconds to lift the opposite hand; keep B held until confirmation to earn the optional bonus. The other hand must start supported.
6. Press/release **Q**, **E**, **Q**, **E** to simulate four alternating near-head/shoulder gestures. Either side may start. Reroll is available with four uncombined cards.
7. **Space** stands up and triggers presence-based pause. Return to resume. Hold **O** during pause to finish, or let its countdown expire. **Escape** exits immediately. Hold **T** to simulate loss of headset tracking.

Mouse selection is an Editor-only input simulation. On the headset all controls use tracked-hand contact; gaze, mouse, voice, and controller rays are not gameplay selection inputs.

**Middle mouse** simulates a pinch on either height handle; **Left Shift** chooses the right hand. Keep middle mouse held while dragging vertically, including beyond the dotted line, then release to let go. On a headset, pinch thumb and index together near any part of a handle. A 9 cm vertical pinch movement moves the playzone 3 cm. The 0.12 m handles sit on the two side edges at 75% of the playzone depth; the 0.006 m-radius marker remains on the captured vertical axis. The dotted shader uses world height so dots do not scroll with the moving base. Vertical adjustment is session-local.

All existing button prefabs use the shared **Jelly Button Graphic**. Idle buttons have a faint rim, combined numbers retain a stronger glow, and hold progress builds a travelling edge wave. Confirmation adds a short damped jiggle. The 24-only fingertip mode gives one jiggle per fresh contact, without a hold. Text and colliders remain still.

Classic includes an instant red **SKIP −50** beside Reset. It deals a different solvable set and deducts the full 50 points, including below zero, with a penalty flight. Every 30 seconds of active Classic plank presence adds 30 points across puzzles; pauses, missing head tracking and time outside the presence zone do not advance this clock. The **+30 pts / hold time points** popup holds for 2.5 seconds, then the number flies to the score while the caption fades in place. Concurrent solve, time and skip rewards have independent animations.

The session score label displays only **Score: N**. Each earned lift multiplier briefly pops up above the top edge of the number or operator where it was earned, floats upward and fades over 0.75 seconds. It never flies to the score or adds points itself.

Hand-placement lanes and their particles are shown during the Classic and tutorial start countdowns. Correct placement stops and clears that lane's particles; leaving before the countdown finishes restarts them. Menus, settings, calibration and active gameplay keep the lanes off. There is no Place Your Hands message or hold/lift footer.

## Designing the UI in the Editor

Audio is assigned on **BODY24 Application → Body24 Audio**. Its clip fields and SFX/music volumes are editable in the Inspector. All ten named effects and five music tracks under `Assets/Body24/Audio` are wired. Fill entry and progress sounds restart on contact and stop on cancellation, completion, disabling the button, or changing state. Both adjustment types use the pinch effect and tick every 0.005 m of hand travel along their axis. Menu tracks continue through hand placement and the entire Classic countdown, then crossfade into the Classic playlist over 1.2 seconds. 24-only practice retains menu music. Music tracks stream and crossfade between playlist entries.

The scene is saved with **Session** preview enabled. Under **Floor Frame → Ground Canvas**, edit **Game Session UI** for the HUD and the sibling cards, operator buttons, Reset/Skip, ScorePopup and Hold Time Caption Template for the gameplay controls and reward templates. HUD child positions and font sizes are preserved during Play Mode; the group anchor follows calibration. The reusable button designs remain in the NumberCard, OperatorButton, GroundActionButton and ResetButton prefabs.

Use **BODY 24 → UI → Preview Session / Settings / Menu / Calibration / Paused / Results**, or select the **Body24UILayout** component and press **Show selected preview**. Save the scene after editing. **Expose current session UI for editing** shows the existing layout without reformatting it. Enable **Preview Reward** only when editing the popup templates.

Settings has its own scene-owned **Floor Frame → Ground Canvas → Settings UI** group: page title, section headings, four maximum-number buttons, Recalibrate and Back. These are independent of the shared menu buttons. Runtime binds callbacks and updates selection highlights without setting their RectTransform positions, sizes, fonts or labels. **BODY 24 → UI → Expose settings for editing** selects this group. The existing operator sliders, preview outlines, pinch marker and height handles are also saved in the scene; their Initialize methods cannot generate missing objects in Play Mode. Adjustment positions still respond to calibration, operator reach and dragging.

The main menu is independently authored under **Floor Frame → Ground Canvas → Main Menu UI**. It contains its own title, subtitle/background, and Play, Tutorial and Settings buttons. Runtime only binds their actions and controls group visibility; it does not reposition, resize, relabel or restyle them. Use **BODY 24 → UI → Preview Menu** or **Expose main menu for editing**, edit the scene children, and save the scene. The session title and instructions are separate objects.

The game mode menu is independently authored under **Floor Frame → Ground Canvas → Game Mode UI**, with its own title, subtitle/background, Classic, 24 Practice and instant Back controls. Use **BODY 24 → UI → Preview Game Modes** or **Expose game modes for editing**. Their layout, labels and styling are preserved when screens switch.

The main-menu progress tracker is authored under **Floor Frame → Ground Canvas → Progress Tracker UI**. **Front Stats Pivot** follows the same upper-edge position and slant as Game Session UI. Edit its Body card, stacked Mind cards, graph graphics, texts and Weekly Goal panel directly. **Floor Tabs** has Body/Mind tabs whose top edges start 0.05 m inside the playzone, with Month/Year/All Time controls underneath. Children are never generated or relaid out in play. Use **BODY 24 → UI → Preview Progress Body / Preview Progress Mind** to see sample designs in Edit Mode; **Capture progress design previews** writes PNGs to `Temp/ProgressTrackerPreview` without Play Mode. Turn off **Editor Sample Data** on ProgressTracker to preview actual local data. Samples never enter saved history or runtime.

Body displays cumulative Classic plank minutes. Mind displays cumulative Classic puzzles above per-period average solve seconds; rest days never count as zero-second solves. Month uses calendar days, Year calendar months, and All Time twelve buckets across recorded history. Local history starts with this version and saves during training, state transitions, app suspension and exit. The Weekly Goal panel groups its count, three flat UI circles, labels and 9-unit segmented line under **Training Days**. Reached sections turn mint with persistent animated wavy borders; all sections turn gold at three days. Child positions and weekly summary text formatting remain scene-owned. Use **BODY 24 → UI → Preview Weekly Goal In Progress / Preview Weekly Goal Complete** to inspect the states without Play Mode. The weekly goal counts distinct local calendar days the app reaches the main menu (or records active Classic training), Monday through Sunday; any three days complete the goal. Its plank/puzzle totals reflect the current week, independently of the graph's selected date range.

**Floor Frame → Ground Canvas → Session Results UI** contains the results heading, Menu button and a statistics container. Its **Time**, **Score**, **Puzzles**, and **Average Solve** rows each have separate **Label** and **Value** TMP texts, with `--` as sample values. Values use the branding mint color and a dedicated **Results Value Glow** material in `Assets/Body24/UIEffects`; labels have no added glow. Edit either text independently. Use **BODY 24 → UI → Preview Results** or **Expose session results for editing**. Runtime updates only the value strings; Edit Mode previews preserve your sample text. The group inherits the playzone through its parent without resetting its authored local position, rotation or anchors.

Calibration floats in front of the player at eye height. Classic pause uses **Floor Frame → Classic Pause Zone**, anchored at the captured head-check center at playzone height. **Head Zone Particle Ring** is a standard editable Particle System; its radius follows the circular horizontal head check (0.28 m), with the existing vertical limits and return hysteresis retained. Change its material, emission, size, color and lifetime directly in the scene. **Pause Floor UI** contains the remaining 15-second timeout and independent **OK To End Session** artwork below the ring. **Return Message UI** starts 0.4 m above the zone. Child layouts remain authored; runtime updates only the group pose, radius, countdown and OK fill. Use **BODY 24 → UI → Expose Classic pause for editing** or **Preview Paused**. The old head-following panel is hidden for Classic; tutorial pause retains its existing behavior. The session HUD retains its original −70° local rotation and 0.81144 scale, with its pivot following the upper playzone edge. Other menus are centered around the former hand-placement area. All mobile, PICO and Quest URP assets use render scale **1.3**.

Paused and calibration child RectTransforms, font sizes, margins and styling are scene-authored; runtime only follows the player with their panel roots and updates state text. Calibration status is always one line, **CALIBRATING N%**, including 0% while waiting and 100% after completion. The deprecated shoulder-tap label is kept hidden in every state.

Settings replaces Reach +/− with two static horizontal white dotted pinch sliders. The inner endpoint is 0.08 m plus half the operator width beyond the nearest number-grid edge. The outer endpoint remains 0.10 m plus half the operator width beyond the lane's outer edge. Hand-lane centers default to 0.40 m apart and calibrate within 0.36–0.44 m. The default operator position gives a 0.05 m edge-to-edge gap outside each lane; saved slider adjustments are relative to this default, so calibration cannot leave old absolute positions inside the lanes. Both operator sides move together at one third of the pinch movement and clamp to the endpoint offsets; the playzone and sliders stay fixed. Empty translucent rounded outlines above them preview the operator positions. The white height handles have two-line pinch labels. Middle mouse simulates either type of pinch; Shift chooses the right hand.

The OK prompt stays visible after calibration to confirm placement. During the start countdown, Cancel is a wide, single-line button centered above the hand lanes. Pausing uses the OK gesture to end the session, with a rounded **End session** label below it and no overlapping quit button or countdown display. Game Session UI is activated by the presentation state even if its parent was disabled while designing.

The scene-owned **24 Practice** hierarchy is the authored 24-only layout. Its controls, stats and hint references are assigned on **Practice24Mode**. Runtime binds actions and updates values/highlights without rebuilding the hierarchy or changing child RectTransforms. Only the panel's root follows the player. It starts hidden, appears only in 24-only mode, and remains available for editing; only the fingertip proxies are generated at runtime.

**Ground Canvas → Session Results UI** contains the editable results layout. The group anchors 0.12 m below the playzone top edge; the larger **Menu** button is centered above the heading and stats, with clear vertical gaps. Runtime moves the group pivot without reformatting its children.

Highlighted buttons use the original green combined style as their fill. Unselected combined numbers use a light-purple fill. Only Recalibrate retains a small caption; Settings has separate Maximum Number and Operator Offset Adjustment titles and a red Back button at the upper left.

During the guided tutorial, the next required number or operator gets an additional edge glow without changing its selected state or face color. **Tutorial Button Guidance** uses independent copies of the left/right lane particle systems according to the button's side of the playzone center line. Each hand effect is centered above the button and sized to 82% of its shorter frame dimension; **Frame Coverage** and **Surface Lift** are editable on the component. Cues advance with tutorial steps and clear during merges, on exit or pause, and during the free-solve tutorial. Original lane effects are unchanged.

## What is implemented

- Stable-sample standing height/reach calibration; configurable floor offset, lane width, operator reach and snap-follow instructions.
- Floor frame, playzone outline, support lanes, OK hold, optional first-launch tutorial, menu, Classic mode, maximum-number settings, reach adjustment and recalibration.
- Shared continuous one-second hold with cancellation, exit/re-entry latch, deterministic earlier-hand arbitration and disabled invalid-tracking probes.
- Exact normalized rational arithmetic, ordered operations, recursive solvability search, solver-validated generation for ranges 10/11/12/13, reset, and duplicate-first/highest-value solvable rerolls.
- Guided `(3+5)×(6÷2)` tutorial; unsolvable `3,5,8,10` tutorial with four-tap `10 → 4`, then independent solving.
- Optional lift-after-contact bonus, multiplicative scoring, 15-second active solve speed bonus, second-to-first merges, intermediate styling, gold 24, point flight and score increment.
- Shared plank-start countdown, HMD presence estimation with hysteresis/grace, three-second tutorial exit, fifteen-second Classic pause, intact resume, OK/button/timeout end, results with zero-solve handling.
- Persistent tutorial offer status, maximum initial number and adjustable operator distance.
- Editable common target/progress/prompt/outline/results prefabs, procedural transparent hand and OK art, configuration asset, test runners and Editor simulation.

## Runtime and SDK evidence

Unity 6000.3.14f1; URP 17.3.0; installed PICO XR SDK 6.1.1. The user selected **native PICO XR with passthrough** after inspection found Spatial mode selected while Android already used the PXR loader. The existing Android loader was retained. `isSpatialAdapter` is now false and `ENABLE_PICO_XR_SDK` is enabled; no package manifest edits or package version changes were made.

- `PXR_HandTracking.GetJointLocations(HandType, ref HandJointLocations)` is the verified installed joint API. Both `isActive` and required joints' `PositionTracked` flags gate input. Local SDK poses use its `ToVector3()` / `ToQuat()` helpers and the rig's tracking-space transform.
- The 5 cm palm proxy is the midpoint of **JointMiddleProximal (12)** and **JointRingProximal (17)**, the stable finger-base equivalents. Menus also accept **JointIndexTip (10)** proximity.
- OK is a configurable thumb-tip/index-tip proximity heuristic with extended remaining fingers. Open-palm calibration uses extended fingertips and the palm's orientation. These are provisional pose heuristics requiring device tuning.
- `PXR_Manager.EnableVideoSeeThrough` enables native passthrough. The camera clears to transparent black. The selected SDK project settings enable hand tracking and video see-through.
- XR tracking-origin mode requests **Floor**. This prototype uses the runtime floor plus an Inspector-adjustable `floorHeight`; it does not scan a room mesh, infer an unknown floor, or persist platform spatial anchors. Recalibration is available each run.
- The documented installed **MR Safeguard** option is enabled. The SDK's own tooltip states that it selects MR safety policies instead of VR policies. No guardian-disable or boundary-bypass APIs are used. Runtime policy behavior remains a headset acceptance check.
- A single XR Origin wraps the existing scene camera, with Input System tracked pose and one PXR manager. The source scene had no XR rig to reuse. No locomotion or controller interactor is installed.

## Tuning and boundaries

Edit `Assets/Body24/Body24Config.asset` for hold/bonus timing, floor offset, support/lift hysteresis, shoulder distance/cooldown, calibration bounds, presence limits and presentation. `BODY24 Application` exposes calibrated height, reach and confidence through runtime properties for inspection. Settings adjust lateral operator reach conservatively.

Hand/head tracking approximates support, lifted-hand state and presence. It does not measure actual weight-bearing, shoulder contact, knee position, hip alignment or plank form. High-plank target reach and near-floor tracking have not been validated on physical hardware. The outline art and progress UI are prototype visuals; the contact probes are simple visible spheres rather than full rendered hand skeletons.

The prototype has local calibration, not durable room anchors. Palm-up axis, OK pose, finger confidence thresholds and support height may need tuning for the actual headset/runtime. Reroll is intentionally unavailable once a pair has combined. Reset restores the current puzzle's original four values, including an accepted reroll, without resetting active solve/session time.

## Validation

Use the **BODY 24** menu:

- **2. Validate rules** runs exact-math, generation/reroll, selection, hold, lift, tap and score assertions. It writes `Reports/Rules.txt`.
- Enter Play Mode, then **3. Validate live Play Mode**. It injects abstract tracked poses through the real contact engine, exercises calibration, tutorial and session flows, then writes `Reports/LivePlayMode.txt`. Do not operate the simulator during this automated run. Saved tutorial/max-number preferences are restored afterward.

The reports distinguish Editor simulation from physical-device testing. Screenshots in `Reports/` are taken from the running camera, including a simulated plank sightline. The external AI/model services' license/network messages are unrelated to this app; no generated-asset service is required at runtime.

## Android build and device run

Use **BODY 24 > Build Android APK**. This builds only the BODY24 scene to `Builds/Android/Body24.apk` and writes `Reports/AndroidBuild.txt`. Android is the target; IL2CPP/ARM64 and the existing PXR Android loader are preserved. See the build report for the actual outcome.

The delivered development APK built successfully with zero errors. Existing SDK/project dependencies emitted 17 warnings, recorded in `Reports/AndroidBuild.json`; these include PICO spatial-audio libraries without 16 KB alignment, which Unity warns may affect Android 15+ ARM64 devices. This needs target-device verification. No device was connected during this implementation.

With a developer-enabled PICO headset connected and authorized:

```powershell
adb devices -l
adb install -r 'Builds/Android/Body24.apk'
```

Launch the installed app from the headset library. Complete standing calibration and choose clear floor space before getting into a plank. Exit at any time by moving out of the presence zone, then use the pause end button/OK gesture or wait for timeout. The platform system menu remains available.

## Headset acceptance checklist

1. Confirm passthrough, transparent clear, correct floor height, tracking-origin/recenter behavior and MR safety/obstacle protections.
2. Check palm-up calibration and OK recognition with each hand; verify invalid tracking resets holds and grants no bonuses.
3. Check the 5 cm probes near the floor and target legibility from a comfortable plank. Tune lane/target reach and support/lift thresholds before exercising.
4. Run both tutorials, including four alternating tap proxies and fixed 10 → 4 replacement.
5. Verify early/late opposite-hand lift and early return, with and without tracking occlusion. Normal holds must always work without a bonus.
6. Confirm presence tolerates ordinary shifts, pauses on leaving, resumes intact, and ends via OK/button/timeouts. Recenter or recalibrate if the runtime floor moves.
7. Run several Classic puzzles; check thermal/frame stability, reward animations and results. Editor success alone does not establish device performance or exercise safety.
