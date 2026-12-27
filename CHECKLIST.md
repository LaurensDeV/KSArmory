# Test checklist

## Status: the system works end to end in game

Confirmed against KSA `2026.8.5.5168`: the part loads and renders, the craft launches standalone,
the radar searches and classifies threats, the launcher slews and fires salvos, proportional
navigation intercepts, the proximity fuse detonates, the blast destroys the target, and the
overlay draws correctly on the craft.

Two engagements, a crossing target and a head-on one, both from 9 km, gave four detonations at
**15, 17, 18 and 20 m** and two kills, with no warning or error in the log. All 30 launcher
subparts resolved and `drive=True part=True` held throughout, so the engine accepts the per-frame
subpart transform writes.

Two things those runs do not exercise, so they stay unproven on this build: everything ran at
`sim 1.00x` with every step classified `running`, leaving the timewarp and step-overrun path
untested; and the cannon never left `want=False`, because both engagements sat well outside its
200–4000 m envelope.

**Re-flown after the retarget to KSA `2026.8.19.5261`.** That build renamed `SimTime` to
`UniverseTime`, moved the vehicle solver behind a worker pool, and replaced the physics update task
with `PhysicsBubble` — so the drone spawn path, the solver barrier and the whole simulated clock
were rewritten and needed proving rather than assuming. `scenario.sh head-on` and `overhead` both
pass unattended, and a Pantsir engagement destroyed three drones on the head-on, passing and
overhead geometries, firing both missiles and cannon, with `bubble yes` on every spawned drone —
which is the `AddToBubble` rewrite confirmed rather than inferred. The only log warnings are the two
that describe a launcher honestly: no turret on the rail, no round bodies on the gun-only CIWS.

What that run does **not** cover, so it stays unproven on this build: the optical head's sight at
magnification, the chase camera, the bomb rack, and the editor's **Weapons** category — none of
which a headless scenario reaches. `validate-parts.py` passes against the install, so the tags are
declared; that they still group the parts is unwatched.

**Re-flown after the retarget to KSA `2026.8.22.5348`.** That build removed `Vehicle.PhysicsBubble`
outright: a vehicle in no bubble is now collected by `Universe.PrepareVehicleWorkers` and given one
by `VehicleUpdateTask.IntakeOrphans` before the step it was found on, so the manual `AddToBubble`
the drone spawner did is gone rather than rewritten. The evidence inverts accordingly — a spawned
drone reads **`bubble none`** in the world dump and flies anyway, where the previous build's proof
was `bubble yes`. `scenario.sh head-on` passes unattended, the drone crossing 9 km and being
destroyed by the round; the captured frame shows the plume smoke drawing, which is the reflected
`Program._volumetricTrailRenderer` still binding, and the overlay on the craft rather than beside
it.

Two engine changes in that build survive into flight and were **not** flown, so they are the ones to
watch. Staging became stage-accurate: `SequenceList.ActivateNextSequence` now calls
`Part.ActivateSubtreeInStage(vehicle, sequenceNumber)`, which walks the part's whole subtree and
fires only modules whose own stage matches, where it used to fire every `IActivate` on the listed
part and nothing below it. The mod stages through KSA's own entry point so it inherits this, but a
multi-stage ballistic shot has not been flown against it. And the terrain height field's **seam**
sampling changed — a bicubic tap landing off its cube face is now unfolded and point-fetched
instead of bilinear-blended at a half-texel offset — so a height within two texels of a cube edge is
not the number it was, which reaches the bomb's ground test and the ballistic impact predictor.
`docs/KSA-TERRAIN.md` has the detail.

Unchanged from the note above: the sight at magnification, the chase camera, the bomb rack and the
**Weapons** category stay unwatched, and this retarget flew the rail rather than the Pantsir, so the
turret traverse and pod elevation are unwatched on this build too.

**Retargeted to KSA `2026.9.4.5400`, and flown.** Everything below this paragraph predates it. That build rewrote the viewport subsystem — `Viewport` became `IViewport` / `ViewportBase` /
`GameViewport`, the list became `ViewportRegistry`, and `Viewport.Index` and `IsOffscreen` went — so
every camera path in the mod was retargeted onto it. The suite passes and the mod builds, which
proves neither: the tests link no KSA assembly.

**What was flown on 2026.9.4.5400**, all unattended:

| Scenario | Result |
| --- | --- |
| `head-on` | **PASS** — detonation at 15 m, drone destroyed |
| `overhead` | **PASS** — detonation at 17 m, drone destroyed |
| `mirv` (save `ICBM E2E`, 12,902 km downrange) | **PASS** — 6 of 6 arrived, worst 0.624 km, mean 0.622 km, spread 0.004 km against a 5.0 km bar |
| `passing` | **TIMEOUT, and correctly so** — see below |

The ballistic shot exercised the whole chain and every stage behaved: cutoff at **0 m/s to gain**
with a 0.21 m/s residual, `WarpPolicy` clamping a requested 100x to 10.5x and then 6.3x off the
step it was handed, separation, and `BusTrim` converging once per warhead (0.030, 0.023,
0.017 m/s). The attitude hook held throughout — `before Auto/Custom -> after Auto/Custom`, never
the `Manual/None` that means the write was overwritten — and the pointing deadband sat at
**0.20 deg**, not the 11.40 deg mass-properties pathology. The mod cost **0.62 ms of frame mean**,
3.26 ms worst. **No warning or error in the log for the whole session.**

`passing` times out because the LAU-7 is a **fixed** rail and the profile puts the drone 50 deg off
the tube, past the seeker's 40 deg — `WeaponSystem` refuses and says so. That geometry needs a
launcher that trains. It is the scenario pairing that is wrong, not the mod.

Three things the scenarios could **not** reach, so they stay unverified:

- **The reflected `FixedController` install.** No scenario takes a chase camera — `mirv` parks the
  view on Earth — so `LevelTheHorizon` was never called and neither its success line nor its
  warning appears. This is the one path the retarget changed by reflection. Trigger a chase and
  look for `camera: levelling the horizon on the main view` in the log.
- **The sight at magnification, the turret traverse and pod elevation.** These runs flew the rail
  and the ballistic stack; nothing drove the Pantsir.
- **Debris after a kill.** `DestroyVehicleFromEvent` now sheds debris, and nothing checked what the
  radar then holds.
- **Part damage.** Added after those runs and flown by nothing. See 4.4a — it is the largest
  unverified thing in the mod.

A screenshot wart, not a mod fault: `--shots` reported writing captures that never appeared.
`tools/screenshot.sh` refuses when the game is not the foreground window, which it is not when a
scenario runs unattended.

Four things changed shape and need watching, worst first:

1. **The camera and the sight.** `MainViewportIndex`, `CollectUsableViewports`,
   `TryProjectIntoViewport`, `ViewportFovRad`, `TryLookFromViewport` and both cursor-ray paths now
   index `ViewportRegistry.GameViews` instead of `Program.Viewports`. Viewport *numbers* therefore
   mean a position in a different list. `OpticConfig` is not saved at all (flown 2026-10-21), so no
   stored viewport number can select a different window than it did. Watch: the sight centres its target at 16x, the chase camera, and
   the secondary-viewport picker naming the windows that actually exist.
2. **The levelled horizon is installed by reflection now.** `IGameViewport.FixedController` is
   get-only, so `KsaWorld.LevelTheHorizon` writes `GameViewport`'s backing field. It verifies the
   write took and warns if it did not. Watch for `camera: levelling the horizon on the main view`
   in the log on the first chase, and for either warning beside it. If it failed, the chase
   horizon comes in rolled *and* the sight's aim lags a frame under warp.
3. **A kill now leaves debris.** `Universe.DestroyVehicleFromEvent` calls
   `PartFailure.ShedDebris(vehicle, 12)` before destroying. Debris are craft, so they enter
   `ContactCandidates` and can be detected, tracked and shot at. Nothing in the mod knows about
   them. Watch what the radar holds after a kill, and whether a salvo re-engages wreckage.
4. **Plume colour is per-emitter.** `SubmitEmitter` gained `color`, `densityMultiplier` and
   `lifetimeSeconds`, and the global `DebugTrailColor` is gone. The mod passes Core's
   `DefaultPlumeTrail` values (white, 1, 1200 s), so smoke should look as it did — and a nuclear
   cloud's tint should no longer discolour a booster burning at the same time, which it used to.

Also unflown on this build: everything the previous retarget listed as unwatched, and the turret.

**Retargeted to KSA `2026.12.16.6121` — a craft has to stand 5° above a station's horizon to have a signal.**
No member the mod binds to moved. Control without a signal is now `NoSignal`, and KSA drops the craft's held jets and
throttle keys every frame as well as shutting its engine down and resetting its attitude hold.

- [x] **`head-on`** on 6121, 2026-12-24: PASS, `built for KSA 2026.12.16.6121, running 2026.12.16.6121 - reporting on`,
      round 1 burst **29 m** from the drone (34 parts dented, none broken), as on 6067; nothing in KSA's log, air
      mirrored to a worst density error of 0.
- [x] **The ballistic computer loses the bus on 6121 as retargeted.** `mirv:24S,62W` on `SOLVER SCALE 1`, 2026-12-24:
      FAIL, `somebody else took the attitude (Auto/None)` at 766 km with 306 s to fall and all 7 warheads aboard. The
      one station still in sight, Kourou, stood about 5.5° over the horizon by a spherical estimate, and sinking.
- [x] **And at the split, once it flew on without a signal.** The same shot with the stations cut off below 45°,
      2026-12-24: the climb, cutoff and coast flown with no signal from 32 km up, then FAIL at the separation. The stack
      left behind has no control part, so KSA called it `None` rather than `NoSignal`, and the hold KSA had just dropped
      was read as somebody else's.
- [x] **Both shots with the computer flying on without a signal**, 2026-12-24. The one with the stations cut off below
      45°: no signal from 32 km up, through staging, cutoff, coast, separation, trim and release; PASS, 7 of 7 within
      **0.01 m** of the aim as the traces print it, worst walk from the release probe 7.3 mm. The one that failed on
      `SOLVER SCALE 1`: the signal went at 766 km, 26 s before the release; PASS, 7 of 7 within 0.01 m, worst walk 4.7
      mm. Nothing in KSA's log on either.
- [x] **Seen through the bridge on 6121**, 2026-12-24, on `TARGET PRACTICE`: the Pantsir's turret traversed and its pods
      went from low to high; a 57E6 left its own tube with the flame at its nozzle, and its body was whole in flight;
      the LITENING in the main view at 3x and 16x and in a camera window, on its designated craft to under 0.0001°; a
      1 kt burst's cloud 12 s old. The only warnings were a disabled pack's, two refused bridge commands and the roll
      probe as the view was handed over.
- [ ] **The world overlay sits on its craft, the sight's reticle paints, and the parts are under Weapons** in the
      editor. The bridge's captures leave KSA's interface out, so none of the three has been looked at on 6121.
- [ ] **`signal back` is not logged at the split.** The stack left behind used to say it; corrected after the flights.

**Retargeted to KSA `2026.12.7.6067` — a G-buffer, terrain on its own object, and probes that need a signal.**
The opaque pre-pass is now a G-buffer drawn into the scene's own depth, and the depth validator is gone, so
`CloudPass` reads the normal and the PBR target through `PrePassData`'s accessors (roughness is still red, and
terrain and clutter still write one). `Celestial`'s terrain moved to `Celestial.Terrain`, whose
`MaxTerrainHeightApprox` now includes the modifiers. `WingLoadsHook` answers false for a collider it keeps out,
because KSA's new aero voxel gather reads the newest shape on true. The fire light reads the G-buffer's albedo
rather than recovering it from the pixel. An atlas not marked `HostOnly` now skips every `_Col` mesh, which hid the
F-16 (its hulls' meshes come out of its own `.glb`), so a second `HostOnly` entry on that file lists them, and
`validate-parts.py` checks every `_Col` reference against what the atlases register. The bridge's shader reload
names `FileReference.DoLoad()`'s empty parameter list, since 6067 added an overload.

- [x] **`head-on`** on 6067, 2026-12-12, three times: PASS, `built for KSA 2026.12.7.6067, running
      2026.12.7.6067 - reporting on`, round 1 burst **28 m and 29 m** from the drone, no exception in KSA's
      log once the F-16 loaded.
- [x] **The ballistic computer under the comms rules fails, as read.** `mirv:24S,62W` on `SOLVER SCALE 1`,
      2026-12-12: the first frame on the pad logs `not controllable (Controllable, AttitudeOnly, signal
      NoAntenna)` and the computer gives the craft up 40 ms later (`somebody else took the attitude
      (Auto/None)`), then idles.
- [x] **With an antenna on the bus it flies.** The same shot, 2026-12-12, the bus carrying Core's medium probe
      core's `<Antenna>`: `controllable` from the pad, PASS, 7 of 7 down within **8.1 mm** of the aim after
      287 s, nothing in KSA's log. Signal is read at each status line, not every frame, so a drop that recovered
      between two would not show.
- [ ] **Drones and bridge craft out of a ground station's sight** lose full control the same way and have their
      engines shut down. A Core probe core carries an antenna; the six stations are at the launch sites.
- [x] **The F-16 loads**, 2026-12-12: on the first launch KSA logged sixteen `unresolved ref: no MeshReference
      named "_ColMesh_F16..."` and `Part 'KSArmory_Prefab_F16' failed to load`; with the `HostOnly` collision
      atlas, nothing.
- [x] **The F-16 brakes on B**, 2026-12-22: 25 m/s to a stand in 7 s in a straight line, held there, with the rocking
      on its wheels under 1°/s where it was 9°/s.
- [x] **The F-16 turns on its wheels at speed without going over**, 2026-12-22: full pedal one way and then the other,
      four seconds each, on the Uyuni flats at -20.69, -67.9135: most bank 4.5° at 36 m/s and 6.5° at 60. With the stick
      held forward at 60 and then B, 4.3°, and a full-throttle roll with it held forward runs straight past 88 m/s,
      where it went over at 77. It takes off as before.
- [ ] **The F-16 stays up on full pedal at 85 m/s over dunes**: right then left held at 4.5°; left then right broke it
      up landing from a hop.
- [ ] **The F-16 flies** with KSA's aero voxel gather running every frame (`TryAdd` answering false).
- [ ] **A director's camera window centres its bracket and pipper.** A secondary viewport's `Camera.ScreenSize`
      is now its `DisplaySize`, latched from KSA's own window before the mod hides it, so a window resized to
      the mod's picture may project its sight scaled off target. Log `ScreenSize` against the viewport's size.
- [x] **A fireball lights a craft beyond 3 km from the G-buffer's albedo**, 2026-12-12: 50 Mt 100 km east of a
      rocket at night, paused at 5.7 s and photographed with the fill and again with the shader returning at
      once: 2,050 pixels changed, all on the rocket's faces towards the burst, up to (37, 31, 21) warm; 5
      elsewhere by at most 2; none on the grass, so the ground is still not lit twice.
- [ ] **The splats paint the ground and a shell hole paints a hull** on the G-buffer layout.
- [ ] **Vessel cubemap reflections on** (off by default): the mod's draw hooks run for up to six probe faces too.

**Retargeted to KSA `2026.11.25.5949` — a rocket of several cores, a pre-pass in two targets, and a save that
swaps the solar system.** `Rocket.ComputeCoreConditions` now fills every core's conditions at once, so a damaged
core's flow is refreshed from its own slot. The light pre-pass keeps a packed normal and a separate roughness
target, so the fire light, the splats and the holes read the ground off roughness = 1 and unpack the normal --
left alone, `w == 1` read a channel KSA no longer writes and no pixel was ground. Loading a save of another
installed system rebuilds the renderers (`Program.SwapSystem`), so the weather and trail renderers are read
every call rather than held. Every other contract in the upgrade skill reads the same.

- [x] **`head-on`** on 5949, 2026-11-24, twice: PASS, `built for KSA 2026.11.25.5949, running 2026.11.25.5949 -
      reporting on`, no exception in KSA's log, air mirrored to a worst density error of 0. Round 1 burst **26 m
      and 28 m** from the drone (41 and 48 parts dented, none broken), against 17 m on 5901 with the drone on
      the same 75 deg dive; the fuze fires on the fragment band, not its 12 m radius, so this is the closing
      geometry moving. Not chased: 5949 also stops moving the bubble origin between RK stages, which changes how
      the drone flies.
- [x] **Engine damage through the per-core conditions**, 2026-11-24: `KSARMORY_SCENARIO_CLOUDS=1
      KSARMORY_SCENARIO_SAVE="CIWS" gunnery:2,head-on,20,300,1` PASS, 71 bursts at 0.0 m, 2 of 2 drones; engines
      capped to 93%, 70% and 66% and shut down at 9% and 6%, no `could not be written`, nothing in KSA's log.
- [x] **A paint splat is painted on the ground in the main view** (the roughness path), 2026-11-24, from the
      `5inch_gun` mount with Paintball on: a 5"/54 shell's splat on open ground 380 m out, seen from 700 m up.
- [ ] **A shell hole is painted on a hull** (`KSArmoryHole.comp` on the roughness target): the CIWS run held up
      to nine holes and painted none, the drones being out of view.
- [ ] **A fireball lights a craft beyond 3 km** (`KSArmoryFireLight.comp` on the new layout).
- [ ] **A save of another solar system** reloads the weather clouds and smoke onto the new renderers. Two known
      gaps there: `SaveHook` names a save KSA refused for an uninstalled system as open, and the planet map's
      exporter is held across the swap. Only reachable with a second system installed.

**Retargeted to KSA `2026.11.16.5901` — rockets reworked, two silent breaks, and aerodynamics that fly.**
Engines and thrusters hold `Rocket`s rather than cores. `MinimumThrottle` and `MinimumPulseTime` moved onto
`<Rocket>`, where an unset floor is 1.0, and the weather-shadow struct traded `middleRadius` for `topRadius`;
left alone, those two would have silently made the bus's engine full-or-nothing and lit every burst as if
under a clear sky. `GetCloudShadowsRenderer` is gone, and reflection replaces it. A craft in air is now flown
on its aerodynamic mesh, so `Sim/DragShape.cs` copies a fallback (`docs/BLOCKED-ON-KSA.md`). Every other
contract in the upgrade skill reads the same.

- [x] **`head-on`** on 5901, 2026-11-17: PASS, `built for KSA 2026.11.16.5901, running 2026.11.16.5901 -
      reporting on`, round 1 burst 17 m from the drone and 16 parts dented through the engine, no exception in
      KSA's log, and the air mirrored to a worst density error of 0.
- [ ] **The bus's post-boost engine throttles below full** (`mirv`, or a hop with `HopsBurnTheEngine` on).
- [ ] **Weather clouds shade a burst and stand in front of and behind it** as on 5801
      (`KSARMORY_SCENARIO_CLOUDS=1`), with no `cloud shadows renderer did not resolve` warning.
- [ ] **A damaged engine burns less propellant**, now that its cached flow is refreshed.
- [x] **The gun's lead against KSA's new aerodynamics**, 2026-11-17. On the old drag box the 5"/54 missed the
      overhead drone by a median 216 m; sampling the engine's loads (`Ksa/AeroTables.cs`) took it to 44 m, and
      flying the drone's tumble under their moment (`Sim/AttitudeTrack.cs`) to a PASS:
      `gunnery:3,overhead,30,300,1500` 3 of 3 drones, 7 of 7 bursts inside the lethal radius, median 5.7 m;
      `KSARMORY_SCENARIO_SAVE="CIWS" gunnery:3,passing,15,200,500` 3 of 3 at 0.0 m.
- [x] **The ballistic computer through the new air**, 2026-11-17: `KSARMORY_SCENARIO_SAVE="SOLVER SCALE 8"
      mirv:24S,62W` 8 of 8 rockets, 56 of 56 warheads within 10.3 mm (median 2.5 mm), as on 5801; and the
      200 km short shot that steers at any angle of attack, `mirv:26.8106N,80.604W,5` on `SOLVER SCALE 1`, 7 of 7
      within 2.3 mm. No exception in KSA's log on either.
- [ ] **A dry core dropped in thick air** (`StagesIntoTheAirflow`, tuned on the old box's side force): the
      RealLiquid2 1,000 km cell, whose `TEST RealLiquid2` save no longer exists; rebuild it with
      `tools/make-rocket.py` to fly it.
- [x] **Saves made on 5801 have landed craft under the ground** -- 5901's terrain stands about 50 m higher, 75 m
      at LC-39A. The bridge's `reseat` set them down; 30 of 36 saves had craft 42-58 m down.
- [x] **Fin authority, airframe lag and turn drag on the 57E6** (`LateralGPerKpa`, `AirframeLagSeconds`,
      `MaxAngleOfAttackDeg`), 2026-11-23, A/B on one build against the three zeroed in the deployed
      `Pantsir.xml`, `GUIDED MISSILE TEST`, two reps a cell: `overhead:7500,40,500` and `overhead:16000,60,500`
      (`ThreatRadius` raised to 20 km for the second, first pair away at a 20 km slant). 96 of 96 rounds burst,
      12-21 m from the drone in both arms -- **no difference**. Again with the drone tumbling at 20 deg/s and
      its engine lit (`overhead:7500,40,500,20,burn`, and the 16 km pass the same way): 96 of 96, 12-21 m, no
      difference. Nothing a Gemini does asks the dart for its limit; the model decides only against a target
      that breaks hard, which no KSA craft can fly (`AirframeTests` has the headless break). `head-on:1,90,400`, `drop` and
      `drop:6000,30,guided,,,20@800` PASS on it too.
- [x] **Controllability changes nothing the mod commands** (read from the source): only the player's keys and
      gauges ask it, and `AttitudeHook` writes the attitude again the frame KSA releases it. The flights above
      ran through it.

**Retargeted to KSA `2026.10.25.5707` — one member gone, two silent breaks, and crew radiation.**
`PlanetRenderer.GetRenderBillboardMatrix` is gone; it returned the identity, which the planet map now passes
itself. `Radiation.ComputeDoseRate` now returns `SievertsPerSecond` and **nothing calls it**: the gauge and
the new crew dose read `ComputeDoseRates`, so the hook moved there and a burst now doses kittens (sickness
at 1 Sv, death at 4). The cloud renderer's settled history went per viewport and its private fields with
it; public getters replace the reflection. The mod's belts are now all electrons and every orbit-average
cache is cleared on a re-write. Every other contract in the upgrade skill reads the same, and no XML
element or attribute the mod writes moved. Findings left open:

- [ ] **`head-on`** on 5707, with the log's `built for KSA 2026.10.25.5707, running 2026.10.25.5707 - reporting on`.
- [ ] **The planet map renders**, and the weather clouds sit in front of and behind a burst as before
      (the accumulated pair, not the crawling one — no `accumulated images did not resolve` warning).
- [ ] **A burst moves the Radiation gauge**, and a crewed craft in fallout accumulates dose.
- [ ] **Sickness during a salvo keeps the rounds.** KSA sets 1x itself when a kitten crosses 1 Sv; landing
      while `WarpPolicy` awaited its own write, that read as a refused write and abandoned every round.
      A speed below the request now counts as landed (`WarpPolicyTests`); unflown.
- [ ] **A fireball's light does not double-light the ground beyond ~3 km.** Terrain and clutter now go into
      KSA's light pre-pass and still light themselves forward; `KSArmoryFireLight.comp` now skips a pixel
      whose pre-pass normal has w exactly 1, which only they write. Unflown: a burst at night beside the
      pad, the pad lit, the ground round it no brighter than with the pass off.
- [ ] **A burst's aurora takes its body's own colours.** KSA's default green changed and three bodies now
      declare their own; the pass reads `GetAurora()` per body and packs both colours into the push
      constant. Unflown: Earth's aurora a deeper green than before.
- [ ] **A storm scales Earth's outer belt, not a burst's above it.** A patch on
      `ComputeBeltDoseRate` gives the engine the natural belts alone and adds the burst's at a scale of one.
      The map overlay still scales the burst's, during a storm only. Unflown.
- [ ] **A holed gas tank vents.** 5707 stores gas at a pressure; a holed tank holding one vents at choked
      flow and logs `gas tank ... venting`. Unflown, and no stock craft carries a gas tank: fill one in the editor.

**Retargeted to KSA `2026.10.19.5638` — eight assemblies renamed, no member moved, and not yet
flown.** `Brutal.Core.Numerics`, `Common`, `Strings` and five siblings lost their `Core.` (`Common`
became `Brutal.Core`); the types and namespaces are identical, so only the references moved, and a mod
built against the old names cannot load. That includes **StarMap 0.4.7 itself**, which throws
`Could not load file or assembly 'Brutal.Core.Numerics'` before starting the game
(StarMapLoader/StarMap#91, open). Flown instead on 0.4.7 rebuilt against 5638, with a type-load
failure in one mod skipping that mod rather than ending the process, and ModMenu 0.2.2 rebuilt the same
way; the originals are in `StarMap-0.4.7-original/` and `mods-backup/`. ModMenu and KSACars reference the
old names too. Every contract in the upgrade skill reads the same; no XML element or attribute the mod
writes moved. Once a StarMap that loads 5638 is installed:

- [x] **`head-on`** **PASS**, flown 2026-10-20 on a locally rebuilt StarMap 0.4.7 and ModMenu 0.2.2
      (see above): the AIM-9J burst 15 m from the drone and broke 7 parts off it, the far-launcher draw
      hook fired, and the stamp read `built for KSA 2026.10.19.5638, running 2026.10.19.5638 - reporting on`.
- [x] **Also flown 2026-10-20 on 5638:** `gunnery` (Mk 42) PASS, 4 of 4 drones, every burst inside the
      lethal radius; the Phalanx PASS on `gunnery:4,overhead,5,250,500,0,burn`, 4 of 4, 12 bursts inside
      2.7 m; the M197 on the same geometry hit all four, then lost its gun to the last drone's wreckage
      falling on the mount and timed out waiting; `drop` PASS 0 m from the ring, the chase taken and handed
      back; a photographed 0.3 kt burst with fireball, front, column, rings, skirt and scorch drawn; flares
      and chaff thrown and drawn; the LITENING pod in a camera window and the main view, centred on its
      target. **The default `gunnery` geometry cannot test the short guns** — drones pass 3 km off against
      a 1,486 m envelope, and an unpowered drone sent closer is dragged to half speed and falls short.
- [ ] **The HARM homes on a radar.** Two fired from the vertical rocket on `GUIDED MISSILE TEST - CHAFF`
      landed 2.07 and 2.60 km off; the bridge's `fire` ignores `at_craft` on a launcher that does not
      train, and a vertical launch at a radar 1.8 km away is no test. Fly it off something flying level.
- [ ] **The sight's reticle and bracket paint** over the pod's picture — the bridge's captures leave out
      the UI layer they are drawn on.
- [ ] **A split leaves the staging list where it was.** `SequenceList.Add` no longer advances
      `ActiveSequence` when a rebuild finds a new low-numbered sequence; it marks it `Activated`
      instead. `LauncherSeparation` skips activated sequences — fly a MIRV shot and a rail drop and
      read the stage counts.
- [ ] **KSA's own aurora** now draws from a declared field (`docs/BLOCKED-ON-KSA.md`). Look at a
      high burst's aurora beside it.
- [ ] **A burst reads on KSA's Radiation gauge** (`docs/NUCLEAR-RADIATION.md`). Hold a craft about 2 km
      from a 20 kt surface burst: the gauge pegs for a few seconds, drops, then reads fallout once it
      arrives, more downwind than up. A burst at 400 km should log a belt filled at L ~1.1 and show in
      the map's Magnetospheres overlay, and the orbit-average digits should move. Reload: the belt goes.
- [ ] **A landed craft's acceleration** no longer jumps when the physics bubble snaps its origin
      (`PhysicsBubble._snappedVelocityDeltaPhys`); `AccelerationEstimate` reads it. Gunnery against a
      grounded target should be no worse.

**Retargeted to KSA `2026.10.13.5602` — two renames, one data drift, and two flight-model changes
that compile clean.** `Vehicle.Ctrl2Body` is `Helm2Body` (same expression), and the static
`ExplosionVolumeSystem` became `Program.Instance.ExplosionVolumes`. Core's conflagration fireball
went from 56 m to 30 m at intensity 1, so `WarheadExplosion` moved with it and the 57E6 now goes off
as `Explosion_Conflagration`. No XML element or attribute the mod writes moved, and the frame order,
the `PrepareWorker` window, the render cull, `SunbloomRenderer.Render`, every reflected member and
the drag model read the same.

**Flown on 2026.10.13.5602:** `head-on` **PASS**, the AIM-9J bursting 14 m from the drone and
destroying it. All seven patches installed, every warhead preset resolved, the trail renderer
bound, and the stamp read `built for KSA 2026.10.13.5602, running 2026.10.13.5602 - reporting on`.
Also flown: `gunnery` PASS, each of four drones killed by its first Mk 42 shell striking it; `drop`
PASS 0 m from the ring. Not flown or looked at:

- [x] **A gimbaled burn steers on its thrust line.** KSA's control frame is now `Tnm` (the helm
      turned onto the trimmed net thrust) whenever a gimbaled engine makes thrust, and RCS is mapped
      against it; `KsaWorld.TryControlFrameCci` still reads the helm. Coast and the bus's trim are
      unaffected (no gimbals); `docs/KSA-MODDING-NOTES.md` has the engine code. **Flown on
      2026.10.13.5602**, four shots of 2026-10-13's night re-flown on rockets with gimbaled EngineA2/A3
      or SRB-E, worst warhead and cutoff residual against that night's: GeoSat FAT 200 km 5.1 mm /
      0.94 m/s (11.1 / 0.93), RealLiquid2 200 km 2.8 mm / 0.25 (2.1 / 0.17), Any LowTWR 200 km
      12.6 mm / 0.79 (247 m / 2.81), ORBIT 300 to 40N 10E 1.0 mm / 0.01 (1.8 / 0.01). Six of six
      arrived every time, no engine exception.
- [x] **A warp raise or unpause now ramps.** The sim step grows at most 2x per frame, so
      `WarpPolicy` calibrates on a step still climbing. **Flown on 2026.10.13.5602**: a 57E6 at a
      point with 50x asked mid-flight stepped 50 -> 17.7 -> 4.3 -> 2.4 -> 1.4x in 0.5 s and burst
      12 m from its aim, and `drop:6000,30,guided,,800` stepped 800 -> 270 -> 11.4 -> 3.9 -> 2.3 ->
      1.2x and landed 0 m from the ring. The same cascade is in the 2026-10-10 logs, before this
      build: it is the in-air step, not the ramp. Nothing abandoned.
- [ ] **The 57E6's burst is a conflagration** — 30 m fireball at KSA's floor. Flown, not watched:
      `KABOOM` `passing` set off `Explosion_Conflagration` for 20 kg at 52 kPa, 19 m from the drone,
      9 parts broken off. Look at one.
- [ ] **A camera window's terrain should be unshadowed and still** while the main camera turns —
      `docs/BLOCKED-ON-KSA.md`.
- [ ] **Motor and flare smoke cast shadows** through KSA's new trail shadow cascades (the
      `PlumeTrailShadows` setting), and a trail laid at rest now creeps to its expanded radius over
      120 s. Look at a flare salvo and a motor trail, and read the cost off `FrameBudget`.

**Retargeted to KSA `2026.9.22.5482` — nothing the mod binds to moved, and five things compile
clean and still have to be watched.** No member of the surface is missing, no XML element or
attribute the mod writes was renamed, and every contract in the `upgrade-ksa` table reads the same:
the frame order, the `PrepareWorker` window, the render cull (now `Vehicle.IsLargeEnoughToRender`,
same formula), `ReportContact`, `ComputeDrag`, the explosion sizing, `SunbloomRenderer.Render`'s
barriers and the reflected trail renderer. One code change: `LauncherSeparation` now asks for the
sequence list with `EnsureDerived`, because derived part data is rebuilt once a frame before the
solvers and a tree split after that holds the old list until the next frame.

- [ ] **Smoke and explosion volumes now draw over an airless body.** The trail volume is raymarched
      for the camera's nearby body with or without air, and KSA's explosion volumes are gated on a
      new `Graphics.Explosions` setting instead of on clouds. `MotorSmoke` has no air gate of its
      own, so a motor burning above the atmosphere or over the Moon now lays a visible trail, and a
      `Detonation` preset on the Moon now draws its volumes beside `BurstEjecta`. Fly a missile out
      of the air and a burst on Luna, and decide whether either wants a gate.
- [ ] **A chased round's body may shiver on a long shot.** Part matrices are now packed to `float`
      per term — part to vehicle, then vehicle to Ego — and multiplied there, so a round 80 km from
      its launcher is placed by two 80 km translations cancelling in float, however close the camera
      is. Expect about a centimetre; chase a long 5"/54 shot and look.
- [ ] **Frame pacing may have moved.** A new `FrameQueueLimit`, default one frame, makes the frame
      wait on the previous present. `SmoothedStep` exists for the 8.33/25 ms beat measured on a
      120 Hz screen; read the step off a chase transition's probe before assuming it is the same.
- [ ] **A bound mouse button is taken before the camera sees it.** Any button but the left can now
      be bound to an input action, and `Program.OnMouseButton` dispatches that before the
      controller — so a player who binds the right button loses the chase's orbit drag.
- [ ] **Bubbles leave and go on rails differently.** A vehicle leaves a bubble only on a parent
      change, a lone craft is no longer forced off rails for analytic precision, and
      `TryToPutOnRails` works from any bubble frame — which closes the rails half of the rotating-
      frame entry in `docs/BLOCKED-ON-KSA.md`. No shot compares across this build either.

**Flown on 2026.9.22.5482:** `head-on` **PASS**, the AIM-9J bursting 15 m from the drone and breaking
5 parts off it, and the shove read back 8.7° from straight away from the burst. All five patches
installed (`PrepareWorker`, `OnFrameCelestials`, `OnGameLoaded`, `UpdateRenderData`,
`SunbloomRenderer.Render`), the trail renderer bound, the stamp read `built for KSA 2026.9.22.5482,
running 2026.9.22.5482 - reporting on`, and KSA's own log has no error. Only the rail flew; nothing
above was looked at, and neither was any of this:

- [x] **The turret traverses and the pods elevate.** Part matrices are now cached per tree and
      rewritten only when `ResetCachedPosMatrixValues` marks them dirty, so a subpart write is either
      drawn or never drawn. Fly a Pantsir engagement and watch the turret, the pods and the round
      bodies leave the tubes. **Seen in game on 2026.9.22.5482**: laid through the bridge's cannon trigger, the turret swung from west-low to north-high with the pods near level for the first and raised for the second, and a 57E6 body came out of a pod tube along its line.
- [ ] **The optical head centres its target at 16x.** The frame order held on reading; look through
      the sight at a crosser to confirm it.
- [ ] **The parts still appear under Weapons in the editor.**

**Retargeted to KSA `2026.9.10.5438` — the managed surface moved, and most of what matters does not
show in a build.** Three things were compile errors: `GameSettings.Graphics.ScreenSpaceParticles`
is gone, `KeyHash` now lives in `Planet.Render.Core.dll` under the same namespace, and the ImGui
bindings grew function-pointer overloads that made a `null` text-input callback ambiguous. The
Numerics rewrite (2026.6 to 2026.9) was read member by member and changes no meaning. What compiles
clean and still has to be flown or looked at:

- [ ] **Burst smoke rises.** `GravityStrength` is gone from the particle schema
      and the XML deserialiser drops it without a word, so every stage fell at full gravity until
      each was given a `Density`. The values reproduce the old behaviour in sea-level air only:
      higher up the smoke rises less, and below 100 Pa everything falls. Watch a burst at a low
      site and one at altitude.
- [ ] **A warhead goes off as KSA's own explosion**, flash and sound included: `PopSmallExplosion`
      for a cannon shell, `SmallFire` for a missile or the 5"/54, `Explosion_Conflagration` from
      15 kg up (the 57E6 included, since 2026.10.13.5602 cut Core's conflagration fireball from 56 m
      to 30 m) and for a nuclear yield. Look at one of each, and grep the newest
      `KittenSpaceAgency.*.log` for `ExplosionSystem:`, which is where a dropped one says so.
      Flown, not watched: `head-on` set off `SmallFire` for the AIM-9J at 43 kPa and
      `gunnery:1,overhead,30,300,1500` for all seven 5"/54 shells at 47 kPa, with every preset
      resolving at load and no `no explosion` in the mod's log. KSA's own log cannot say: under a
      scenario it ends before the first burst.
- [x] **KSA draws its own explosion on every kill and every broken part**, from
      `DestroyVehicleFromEvent` and `PartFailureEvent.Apply`, on top of the warhead's. Kept on
      purpose.
- [x] **Parts break at different ranges.** `CrashTolerancePascals` now comes from collider volume
      against a 9 MPa base at 330 kg/m³, clamped to 0.1–100 MPa, and `BlastDamage.ReferencePascals`
      moved with it to 9 MPa — flown below.
- [ ] **The stack's delta-v may read lower mid-flight.** `SequencePerformanceList.TotalDeltaV` skips
      sequences already passed in flight mode, and `IcbmProgram` judges reach on it.
- [ ] **The rotating-frame fix is in** — `docs/BLOCKED-ON-KSA.md` — so the frame gate that re-flies
      a shot with a rotating-frame probe is now dropping sound shots. Not retired.
- [ ] **Cost, and comparability.** Bubbles now step to mid-step merge horizons, `FxDeformation` runs
      every step for every vehicle, `ExplosionSystem.Update` runs every frame, and KSA's explosion
      volumes share the trail renderer's globals that `PlumeSmoke.Tune` writes. No `SolverLoad` or
      `FrameBudget` number from an earlier build compares, and no shot does either: the new
      Numerics may fuse multiply-adds, so arms flown on 5402 and 5438 differ by more than the arm.

| Scenario | Result |
| --- | --- |
| `head-on`, reference 3 MPa | **PASS** — burst at 17 m, **2 of the drone's parts broken, and no kill** |
| `head-on`, reference 9 MPa | **PASS** — burst at 17 m, 2 broken |
| `head-on`, reference 9 MPa, verbose | **PASS** — burst at 15 m, **6 broken** |

A pass is the harness's — engagement over, no rounds left — and not a kill: 5402 burst at 16 m and
broke 7, fragmenting the drone into 11 vehicles, and none of these reached the fragment guard's 11.

**`ReferencePascals` moved to 9 MPa, and the verbose flight is what settled it.** KSA did not rescale
strength uniformly. Against the tolerances its 5402 log printed, the drone's 20 damageable parts rose
2.09x on the geometric mean — the service module 8.5x (1.5 to 12.7 MPa) and the RCS blocks 3.8-5.4x,
while two tanks weakened to 0.46-0.60x and the engine's authored 3 MPa did not move — so no anchor
reproduces 5402, and 6.3 MPa would match the mean exactly. At 9 MPa a typical part's reach is 1.13x
5402's and the seven parts 5402 broke average 1.04x; at 3 MPa those are 0.78x and 0.72x. 9 MPa is the
nearer, and it is KSA's own constant, which the next update can follow. The burst distance moves the
count more than the anchor does: the weak parts sit 14-16 m from a burst at 15-17 m, right at their
reach. `KSARMORY_SCENARIO_VERBOSE=1` puts every part's gap, reach and tolerance in the mod's log.

Everything else in all three was clean: the three patches installed (`Vehicle.PrepareWorker`,
`Program.OnFrameCelestials`, `Program.OnGameLoaded`), the trail renderer bound, the rail's body and
tube resolved, all four fireball stages registered, and the stamp read `built for KSA
2026.9.10.5438, running 2026.9.10.5438 - reporting on`. KSA's own log has no warning or error, and
ModMenu injected its menu entry. **KSA's log is now per session**,
`Logs/KittenSpaceAgency.<yymmdd-hhmmss>.<pid>.log`, and it records nothing about the part failures.
Its last line comes before the burst, so either this build logs no crash tolerances or the harness's
`taskkill` lost the buffer — the `.abnormal-exit.log` beside it is that kill. Only the rail flew.

**Retargeted to KSA `2026.9.7.5402`, and flown — nothing in the *managed* surface moved.**
RocketWerkz's note for 5402 is one line: *fixed crash for incorrect data stride for thumbnail
rendering*. That fix is in code this corpus cannot see, and the distinction is worth keeping.
Every first-party managed assembly was rebuilt, but the decompiled output is byte-identical to
5400 but for three `AssemblyInfo.cs` version stamps — `KSA.Rendering.Thumbnails` included, which
is where the thumbnail renderer actually lives — and `tools/ksa-api-diff.sh` reports no missing
members and no file defining a type this mod uses touched. The hashes moved because a rebuild
restamps version and MVID, not because the code differs.

The one **native** library rebuilt alongside them is `VulkanEx.dll`, which `Brutal.Vulkan` loads
through `NativeLibrary.Load` and which nothing decompiles; every other native lib in the install
kept its old date. A Vulkan buffer stride is exactly what lives there. So a clean corpus is
*consistent* with the changelog rather than in tension with it: it says the fix landed somewhere
this mod cannot bind to. **The corpus proves the managed API did not move and says nothing about
native code** — worth remembering the next time a changelog and a clean diff disagree.

Nothing in the mod was retargeted, because there was nothing to retarget — the diff is the lock,
the five prose build lines and this paragraph. Core's
XML is unchanged where the mod binds to it: all 416 asset references resolve against the install,
`Radial` still carries `FaceSnapTargetBlacklist` and `NoFaceSnapping` still carries
`FaceSnapBlacklist`, and every Core character Id the mod names still resolves to the element type
it expects.

| Scenario | Result |
| --- | --- |
| `head-on` | **PASS** — detonation at 18 m, drone destroyed |
| `overhead` | **PASS** — detonation at 16 m, drone destroyed |

**No warning or error in either session.** Both runs confirm the bindings that a rebuild could
still have broken even with identical sources, because they rest on layout rather than on
signatures: the Harmony prefix installed (`attitude control hooked into Vehicle.PrepareWorker`),
the reflected trail renderer bound (`volumetric smoke: the trail renderer is reachable`), the
per-frame subpart transform writes accepted (`1 bodies, 1 tubes, tubesResolved=True`), both weapon
packs registered, and both warhead effects placed. The build stamp also reads
`built for KSA 2026.9.7.5402, running 2026.9.7.5402 - reporting on`, so in-game reporting is live
rather than silently off.

Both runs flew the **rail**, so everything the 5400 retarget left unwatched is still unwatched:
the turret traverse and pod elevation, the sight at magnification, the chase camera and its
reflected `FixedController` install, the editor's **Weapons** category, and what the radar holds
after a kill. The four items above are 5400's and are unaffected — 5402 touched none of the code
they describe — so they carry over verbatim rather than being re-opened.

The failure modes worth recognising before starting, and how to tell them apart, are in
`docs/KSA-MODDING-NOTES.md` and `docs/FRAMES-AND-EPOCHS.md`.

Known wart: the **miss distance slider on test targets is nominal, not achieved**. The ballistic
solve is a vacuum solution and KSA models atmosphere, so drones undershoot: a requested 1500 m
pass arrives at roughly 4000 m.

Remaining untested: sections 5 (safety) and 6 (robustness) below.

## 0. The panel, after it was rebuilt around components

Nothing here has been flown. The whole window moved in one evening and every item is a claim
made from reading.

- [ ] **Components** is the first tab and the only one a craft always has. Rows are sectioned by
      kind of part, each one folds open, and the position line is still there.
- [ ] A **Camera** row holds everything the Director tab used to. Two directors on one craft are
      two rows that aim independently, and taking the main view on one drops it from the other.
- [ ] A **Launcher** row holds the tally, the reload bar, the mount readout, `live`, Reload,
      Safe all, chase and the bomb sight. A **Gun** row holds its belt and its own `live`.
- [ ] A **Sensor** row holds the lock and the contact. The director's own sensor row says it is
      not the one fire control reads.
- [ ] A **Fire control** row holds rounds per target, *Never target the vehicle I'm flying*, the
      mouse controls and Reset settings. Auto-engage and FIRE are on the header strip.
- [ ] A second launcher of the same kind is a second station under one heading (`<kind>  x2`),
      not a row of blanks.
- [ ] The strip above the tabs shows *Ready* / *Holding: …* from **every** tab, plus
      rounds in flight and a word about the clock only when it is the problem.
- [ ] A craft carrying **only a director** opens the window, lists its Camera and Sensor rows,
      and says *no weapons system on this craft* on the rest — **without faulting**. This is the
      case that crashed twice tonight; both were null `_battery` reads on an uncrewed path.
- [ ] *KSArmory settings* holds Display, Sound and the warp hold; *Debug tools* is a window of
      its own beside it. The main panel is the craft list and nothing else.
- [ ] **Tuning** says at the top that it edits every system running that loadout.


## Status: the Pantsir model renders in game

The launcher is a full Pantsir-S1: an 8×8 vehicle carrying twelve rounds and shipping **its own mesh
atlas and textures**. The ticks below were flown on the generated model; the authored one that replaced it
has its own list in 0.1.

The vehicle renders correctly and is recognisable, which settles the biggest open question in this
file: **a user mod can ship its own `<MeshAtlas>` and `<PbrMaterial>`, with PNG textures, resolved
relative to the mod root.** The tube markers land on the container mouths, so the generated launch
geometry agrees with the mesh in game and not just in `validate-parts.py`.

Coplanar faces where two boxes abut on a shared plane z-fight, and the whole vehicle then flickers
with white speckle. **Blender's preview render does not reproduce the defect**; `checkmesh.py` finds it.

Still untested:

- **Mass and size** — 30 t and 8 m. Colliders, attachment, pad physics.
- **Round count** — `12/12` in the panel, twelve markers, a full twelve-round salvo.

Guidance, radar, fuse and the draw anchor are unaffected by the model and stay ticked.

### 0.1 The authored Pantsir

The same part Id with new art: an authored mesh on its own 4096 sheet, new pivots, tubes, muzzles and
colliders, and a tracking radar that is a subpart of its own.

- [x] A save holding a Pantsir from before loads, and every body is in its place, the roof director
      included.
- [x] It draws with its paint, and raised detail is lit as raised rather than sunken.
- [x] The turret traverses, and the racks, the cannon and the tracking drum elevate without parting from
      it or passing through it.
- [x] Twelve rounds leave the tube mouths, and the shells leave the barrels.
- [x] The search radar turns and the roof director looks where it is pointed.
- [x] It stands on its wheels on the ground, neither sunk nor floating.

Flown on 2026.12.7.6067 off a save made with the old art: six bearings and elevations, all twelve tubes,
60 shells by hand, then auto-engage on a crossing drone, which broke up. No shimmer on the bodies at 0.02x.

### 0.2 The Pantsir drives

- [x] On its legs W does nothing and an alert says to press G. G raises them, W and S drive, A and D steer,
      B brakes, and G lowers them again.
- [x] On its wheels the turret sits forward with the tubes level and the search array is still; a missile and
      a cannon burst are both refused with `on its wheels, lower the legs to fire`.
- [x] Back on its legs the turret rises and both fire: a missile burst 12 m from its aim point, 30 shells away
      1.9 s after the order.
- [x] Legs lowered at 8 m/s with full throttle held: it stops first, then stands on them.
- [x] It climbs and stops on a 20° slope, parks itself there with no creep, and backs down.
- [x] Set down on hillsides up to 13°, and jumped at 15 m/s down a 20° one, it is still one craft.
- [x] A tree at 5 m/s falls and does it no harm.
- [x] At 2x and 4x it drives as at 1x. From 10x KSA holds it still, and it sets off again from a standstill.
- [ ] The **Raise legs** / **Lower legs** button on the launcher's panel row does what G does.
- [x] A save made with the legs up loads with the truck standing on its legs where it was.

Flown on 2026.12.7.6067.

### 0.3 The F-35B

`docs/F35B-MODEL.md` says how each is meant to work. The ticked ones were flown on 2026-12-26 and 27 from the bridge. The
editor ones were driven through the editor's own code, without a mouse and without seeing its screen.

- [x] It loads: no `unresolved ref` and no `failed to load` in KSA's log.
- [x] It starts a craft in the editor, and that craft launches.
- [x] It draws right: skin and glass, with no shimmer at 0.02x from three sides, and the kitten sits clear of the canopy.
- [x] The cockpit displays, seen from the seat, by day and at night.
- [x] It stands on its gear on open ground, and does not creep or sink.
- [x] ...and on a pad, with every station loaded.
- [x] In the editor each of the eleven stations takes a store, held as it is picked up, and hangs it nose forward.
- [x] In the editor both bays stand open, 95° and 80°, and each of the four pylons and two tip rails is drawn only with a
      store on it: read from the editor's own parts, since KSA takes no screenshot there.
- [ ] ...and a player has seen it on the screen.
- [x] **V** on the ground, then throttle up: the doors open, the nozzle goes down, and it lifts off within 8° of level.
- [x] It hovers full and down to 35 kg of fuel within 0.1° of level, without stores.
- [x] ...and with all eleven stations loaded.
- [x] Hover to forward flight and back, without a pitch over 16° or a tumble: about 32 s out, and 75 s back to a stop from 130 m/s.
- [x] In forward flight, hands off, it keeps its height within 1.5 m/s, and a climb or a dive it was put in, without stores.
- [x] Banked and let go it turns level: 57° within 2 m/s, and rolled past what it can hold it opens out instead of falling.
- [x] A yaw key held turns it level and lets go of the turn with the key, with **T** on or off.
- [x] That turn keeps its speed at 15,000 ft and Mach 0.8: 4.5 g clean on half its fuel, 4.1 g on full tanks, 1.9 g with eleven stores.
- [x] A pull held for eight seconds eases from 7 g to about 3; with Shift it does not.
- [x] With **T** off, every stick key and Shift held for nine seconds does not take it past 50° of incidence or spin it, clean or loaded.
- [x] With **T** off, banked and let go, it drops away gently instead of falling.
- [x] What it says when it is first flown names the keys as the keyboard prints them: Q, D, A, E and S on a Belgian one. Read off the log.
- [x] **T** in the hover lets it drift, and starts it braking again. One of KSA's own holds replaces the jet's, until **T**.
- [x] It glides with its engine off, turns level doing so, and relights.
- [x] ...and with all eleven stations loaded, except **T** in the hover, the glide and KSA's own holds.
- [x] Flown by hand on the keys, by a player, on 2026-12-27 without stores: it flies well.
- [x] With all eleven stations loaded it converts over a 3,700 m plain in about 55 s, sinking at 2.9 m/s at worst, and near the sea in 54 s without sinking.
- [x] A pull reaches its limit in under a second.
- [x] Its engine cut in the hover, with a stick key held or not, it stays upright, and it stops falling once relit.
- [x] Its tanks down to the last 60 kg, the engine stops and it still answers the stick.
- [x] At full throttle on half its fuel it gains speed at 15.2 km and loses it at 16, and zoomed to 14.7 km it comes back down under control.
- [x] Mach 0.8 to 1.2 at 30,000 ft takes 51 s, and without its afterburner it settles at Mach 1.13.
- [x] In the hover, pulling climbs and pushing sinks, the throttle keys lean it forward and back, and let go it keeps its height and its place.
- [x] ...and with **T** off the throttle is the player's again, and it leans and drifts.
- [x] It lands in the hover on the push alone, at 1.5 m/s, sits with its engine at idle and deaf to every key but a pull, and lifts off on one.
- [x] **V** begun at 200 m/s, 250 m up: it slows itself within 1.8 m/s of level, then converts, and ends standing still.
- [x] A pitch key held as **V** finishes does nothing until it is let go.
- [x] A pull out of a 45° dive keeps more than 6 g for as long as it is held.
- [x] With **Shift** a pull at 140 m/s passes 40° of incidence, and it recovers when let go.
- [x] It rolls at about 120° a second at 1 g and slowly, 10 to 25, above 6.
- [x] Ten stores dropped give their drag back: 5.0 m² to 3.95, gliding at 220 m/s.
- [x] What it warns of is seen on the screen: fuel low and out, thin air, too heavy to hover, too long in afterburner.
- [x] Level at full throttle it stops at 630 knots or Mach 1.6: 330 m/s near the sea, 380 at 4 km, 477 at 11.5 km.
- [x] ...and the message saying its engine eases off is seen on the screen.
- [x] It burns about 10 kg/s in reheat and 3.2 kg/s hovering, of 5,942 kg.
- [x] The hover's exhaust is a faint grey haze over pale ground and over forest, with no red by day or in the dark.
- [x] While **V** switches it, the readout is seen on the screen, under KSA's own messages.
- [x] The gear doors are fully open before a leg moves, and no leg passes through one.
- [x] **G** moves the gear, and is refused on the ground.
- [x] It lands after a gear-up flight, with **G** put down again in the hover.
- [x] A store released from a bay clears the doors, and they shut again.
- [x] One press of the trigger at a shut bay opens it and releases by itself, 1.2 s later.
- [x] A bomb and a missile from each kind of station clear the airframe, and the gun pod's shells leave its muzzle.
- [x] The radar's row lists contacts, **Radar silent** empties it, and an AGM-88 homes on it only when it transmits.
- [x] The EOTS follows the radar's best contact under **Track**, level with the horizon, and its picture shows no skin.
- [x] Saved hovering with the gear up, it loads hovering, level and at the same height, with the gear down.
- [x] Saved with a bay open, it loads shut.
- [x] Hit in the hover until its engine is dead, it stays within 2° of level while the engine weakens (61% health is 68%
      of its thrust), sinks, says why on screen, and once dead the engine stays out. The jet is one part, so no engine
      is lost alone.

---

The order below is deliberate: **riskiest unknowns first**. If something fails, the *If it
fails* line says what it means and where to look.

---

## Where trouble is expected

Ranked by how likely a failure is. Worth reading before you start.

| Risk | What might break | Covered by |
| --- | --- | --- |
| ~~High~~ | ~~The mod's own `<MeshAtlas>` / `<PbrMaterial>` paths don't resolve~~ — **settled, it renders.** | [2.2](#22-the-part-renders) |
| **Medium** | 30 t and 8 m of part on a stack: colliders, editor attachment, pad physics. | [2.3](#23-the-part-attaches), [2.4](#24-the-part-behaves-physically) |
| **Medium** | `mod.toml` serving as both content manifest and StarMap manifest. Plausible, untested. | [1.1](#11-the-mod-loads) |
| **Medium** | The census (`KsaWorld.CollectVehicles`, off `Universe.CurrentSystem.All`) may not contain the loaded vehicles, so radar sees nothing. | [3.3](#33-radar-sees-a-target) |
| **Medium** | Boresight is local "up" derived from the parent body; if `Vehicle.Parent` misbehaves the cone points somewhere daft. | [3.2](#32-the-search-cone-is-drawn) |
| **Medium** | Shooting down a round. Three seams changed at once and none of them is reachable from the test project. | [7.1g](#71g-shooting-down-a-round---never-once-worked-so-nothing-here-has-ever-been-seen) |
| **High** | The viewport rework on `2026.9.4.5400`. Every camera path was retargeted; the LITENING in a camera window and the main view, and the drop's chase, have flown since (5638 note above), and the sight at 16× and the secondary-viewport picker have not. | [3.1b](#31b-the-turret-slews), status note above |
| **Medium** | The levelled horizon is now installed by writing a private backing field. It says in the log whether it took. | status note above |
| **Medium** | A kill sheds debris, which are craft the radar can see and shoot at. | [4.4](#44-the-warhead-kills) |
| **Medium** | Individual parts break instead of whole craft. Flown once against a drone; the ordering fault it exposed is fixed, and a long craft losing one end is still unwatched. | [4.4a](#44a-individual-parts-break--flown-once-against-a-drone-most-of-it-still-unverified) |
| **Medium** | A fragmenting craft costs frame time nobody has measured: one craft becomes several, each simulated. | [4.4a](#44a-individual-parts-break--flown-once-against-a-drone-most-of-it-still-unverified) |
| **Medium** | A launcher or director part destroyed outright now retires its roster entry after 120 fruitless searches. The bound has never been reached in flight. | [4.4a](#44a-individual-parts-break--flown-once-against-a-drone-most-of-it-still-unverified) |
| **Medium** | The ballistic computer writes attitude, throttle and staging on a vehicle nobody designed for it. Flown and arriving; what is unwatched is each change since. | [12](#12-the-ballistic-computer--flown-and-landing-inside-a-hundred-metres) |
| **Low** | Guidance and fuse maths — covered by the headless suite, but never against real KSA motion. | [4.3](#43-a-crossing-target-is-intercepted) |
| **Low** | `DestroyVehicleFromEvent` may behave oddly with `Cause = Collision`. | [4.4](#44-the-warhead-kills) |

---

## 0. Before the game

Use the wrapper scripts, not bare `dotnet`. The mod targets **net10.0** and a distro `dotnet` 8
cannot build it — the scripts put the right SDK on PATH for you.

- [x] **0.1** `./tools/sync-import.sh` — Import/ populated, no errors.
- [x] **0.2** `./tools/build.sh` — succeeds.
- [x] **0.3** `./tools/test.sh` — the suite passes.
- [x] **0.4** `./tools/validate-parts.py` — ends "OK: N asset reference(s) resolve" with no
      errors above it.
- [ ] **0.5** `./tools/deploy.sh` — prints an install path containing `KSArmory.dll`,
      `mod.toml`, **the `KSArmory*.xml` files at the root**, the `KSArmory/*.xml` files, and the
      `Meshes/`, `Textures/` and `Sounds/` folders. An `Assets/` folder left by a previous layout
      must have been deleted by the script — two copies of the part would fight over one Id.
- [ ] **0.6** Re-run `./tools/deploy.sh` — it must say it **registered the mod in
      manifest.toml**.
- [ ] **0.7** `./tools/setup-starmap.sh` — installs StarMap and writes `StarMapConfig.json`.
      One-off; skip if already done.

> Dropping the folder into `mods/` is **not** enough. KSA discovers mods through
> `Documents/My Games/Kitten Space Agency/manifest.toml`, and StarMap walks the same list —
> without an `[[mods]] id = "KSArmory"` entry, nothing loads.

> Running `dotnet` directly gives `error NETSDK1045: The current .NET SDK does not support
> targeting .NET 10.0`. Either use the scripts, or `source tools/env.sh` once per shell.

### Launching and reading output

Launch from the terminal — build, deploy and start in one go:

```bash
./tools/run.sh              # build, deploy, launch, show the mod's output
./tools/run.sh --verbose    # ...and KSA's own log spam as well
./tools/run.sh --no-build   # launch what is already deployed
./tools/run.sh --attach     # don't launch; follow a game that's already running
```

The default filters out KSA's several hundred startup DEBUG lines and shows only the mod's
output, StarMap's load messages, and anything that looks like a failure.

**You do not need the in-game console.** The mod writes its own log next to KSA's:

```bash
./tools/run.sh --attach                  # finds the log and follows it
tail -F "$(./tools/ksa-user-dir.sh)/Logs/KSArmory.log"
```

It is truncated at each launch, so it always shows the current session; the session before is kept
as `KSArmory.prev.log` beside it. KSA's own log
(the newest `KittenSpaceAgency.*.log`, same folder) covers mod discovery and asset loading — that is where
part XML errors would appear.

The in-game console is a nice-to-have: toggle with **`\`** (backslash), `help` lists commands,
`simspeed 1` forces real time. On an AZERTY keyboard the toggle is bound by *physical key
position*, not the printed label, so `\` is likely the key next to left-Shift or beside Enter.
If you cannot find it, ignore it — the log files cover everything on this checklist.

---

## 1. The mod loads

### 1.1 The mod loads

- [x] Launch via **`StarMap.exe`**, not `KSA.exe`.
- [x] `KittenSpaceAgency.*.log` contains `INFO found mod 'KSArmory'`.
- [x] StarMap prints `Loaded mod: KSArmory from manifest`.
- [x] `Logs/KSArmory.log` contains `loading (mod id: KSArmory)`.
- [x] Then `ready - <every registered launcher>, safe.`

Both StarMap hooks fire. `[StarMapAllModsLoaded]` lands about **21 s** after
`[StarMapImmediateLoad]` — it waits for the game to finish loading, so the `ready` line appearing
late is normal, not a hang.

**If it fails:** no `KSArmory.log` at all means StarMap never ran the mod's entry class. Check
`mod.toml`'s `EntryAssembly = "KSArmory"` matches the DLL name, and that StarMapConfig.json
points at the right KSA folder. An exception mentioning TOML means the `assets` array in
`mod.toml` isn't tolerated there; move the part XML into a second mod folder and keep
`mod.toml` StarMap-only.

### 1.2 No XML parse errors

- [x] Nothing in `KittenSpaceAgency.*.log` about failing to load `KSArmoryAssets.xml` or
      `KSArmoryGameData.xml`.

Re-check after any XML edit.

**If it fails:** the schema differs from Core's. Compare against
`Content/Core/CoreStructuralAAssets.xml`, which the mod's XML is modelled on.

### 1.3 A weapon pack registers its own weapons

**Confirmed against KSA `2026.8.19.5261`**, with `KSArmory-example-mod` installed beside the mod.

- [x] StarMap prints `Loaded mod: ExampleMod from manifest`, and KSA `found mod 'ExampleMod'`.
- [x] `KSArmory.log` reads `pack 'ExampleMod': 3 registered`, with no fault lines.
- [x] The pack's launcher appears in the `ready -` roster beside the compiled-in ones.
- [x] The audit is silent — the pack's part Id resolves and both its markers match one subpart.
- [x] Its part renders correctly in the editor, right way up.
- [ ] Release a bomb from it, and check the sight ring against where it lands.
- [ ] The panel drives it exactly as it drives a compiled-in launcher.

**Two bugs only the flight could find**, both invisible to the suite and to every offline gate:

- `ModLibrary.Has<T>` and `TryGet<T>` dispatch through a branch chain with no `PartTemplate` case
  and fall through to `false`, so the audit called **every** part in the game undeclared. Only
  `Get<T>` reaches `AllParts`, and it reports a miss by throwing.
- The pack's mesh was exported a quarter turn out, so its bomb hung across the hull instead of
  along it. Blender's glTF importer always converts Y-up to Z-up, so a script that *round-trips* an
  atlas needs `+Y Up` **on** — the opposite of the generator, which builds in Blender coordinates
  and writes them raw. `checkmesh.py` passes a rotated body, because UV area and coplanarity are
  both fine; comparing bounding boxes against the source is what catches it.

---

### 1.4 What a pack or a code mod can now do that only a built-in could

Built 2026-12-24 and tested headlessly; none of it has been flown. A pack re-declaring built-in parts with
`Base` flies it on an existing save, with those families switched off under *KSArmory > Built-in weapons*.

- [ ] A definition started with `Base` flies as its base does, with what it says changed.
- [ ] A gun with `GunDispersionDeg` spreads: its hit rate falls, and its tracers fan.
- [ ] `GunSpinUpSeconds` holds the first round while the barrels come up.
- [ ] A gun past `GunMaxHeat` stops, says "overheated", and fires again once cooled.
- [ ] Switching a `<Belt>` on the gun's row changes the rounds and their count, and a save keeps the choice.
- [ ] `MotorSmokeWidth="0"` leaves no trail, a decoy's `SmokeWidth` thins its own, and a `MotorSoundId` is heard.
- [ ] A `<Beam Colour>` is that colour in the beam, its glow and the cloud it meets; one without is the green it was.
- [ ] The flare looks as it did: its declared size moved to 0.48 with the drawn size meant to stay.
- [ ] The empty Weapon Mount hides its rack while a store hangs there, now that `Carriages.xml` says so.
- [ ] A code mod hears `Fired`, `Hit` and `Over` for a burst and a kill, and `Aim` then `Fire` shoots.
- [ ] A `SemiActive` round steers while the set lights the target and coasts the moment it stops:
      *Radar silent* on, the launcher turned away, or the launcher destroyed. The fire ladder reads
      `not illuminating <name>` with the set silent, and chaff in the target's cell still takes it.
      `ksa_system seeker=semi-active` flies the Pantsir's rounds that way without a pack.
- [ ] A `<Terminal>` round changes mode where it says: the verbose round line reads `on CommandLink`
      past the handover range and `on Seeker` inside it, and the Tuning tab's guidance node says
      what it flies on and what it hands over to.
- [ ] A `LaserHoming` round flies at a mark rather than at a track: with nobody lasing on the
      weapon's code the ladder reads `no laser spot on code <n>` and the trigger refuses, and with a
      director holding one — another craft's will do — it is released at the spot with no lock, and
      follows the mark as the director walks it. Stop lasing and it coasts; start again and it
      arrives. Auto-engage never fires one. `ksa_system seeker=laser code=<n>` flies the Pantsir's
      rounds that way without a pack.

## 2. The part

### 2.1 The part appears in the editor

- [x] Open the vehicle editor.
- [x] Under **Weapons**, find **Pantsir-S1 Point Defence System**.

**If it fails:** the `PartGameData` didn't register. Check the `EditorTag Value="Weapons"` — and
that the `<EditorTagDef>` declaring it is still there, since a tag nothing defines groups nothing —
and that `mod.toml`'s `assets` paths match where deploy.sh put the files. They are at the mod root,
**not** under `Assets/`.

### 2.2 The part renders

**The highest-risk item in the whole list.** The mod carries its own mesh atlas and textures, so
this is the only thing that exercises the loader path resolving them relative to the mod root.

- [x] The part is a **green 8×8 military truck**: four axles, a cab at the front, and a turret
      at the back carrying two pods of six missile tubes elevated to about 55°.
- [x] Two thin gun barrels point forward from the turret, above the cab roof line.
- [x] A large pale grey panel (the search radar) stands at the very back, leaning aft.
- [x] A pale grey array faces forward at the front of the turret, with a small dome beside it.
- [x] Colours are right: olive green body, near-black tyres, grey radar faces, dark glazing.
- [ ] **No flickering speckle** on flat surfaces — cab roof, hood, deck, turret sides. Coplanar
      faces z-fight; `box()` inflates every primitive by 8 mm to prevent it, and Blender's
      preview render does not reproduce the defect, so the game is the only place to check.
- [ ] Rough size: **8 m long, 3 m wide, 5.6 m to the tube mouths.**

**If it fails, the symptom tells you which half broke:**

| What you see | What it means |
| --- | --- |
| Nothing at all, part missing | `<MeshAtlas Path>` did not resolve. Try `Assets/Meshes/…` — the path may be relative to the mod root rather than to the XML. |
| Correct shape, **magenta** patches | UVs landed on an unpainted palette cell. Rerun `tools/model/build.sh`. |
| Correct shape, flat white / black / untextured | `<PbrMaterial>` paths did not resolve, or `.png` is not accepted for these slots after all. Fall back to `.ktx2` (needs `toktx`, not installed). |
| Correct shape, wrong proportions — short and wide | The glTF Y-up conversion got applied somewhere. *+Y Up* has to be off in the export. |
| Shape right, lying on its side or buried | The part origin or the connector transform is wrong, not the mesh. |

Take a screenshot (`./tools/screenshot.sh`) either way — the preview renders in
`/mnt/c/Windows/Temp/airdefence-model` show exactly what it is supposed to look like, so the
two can be compared directly.

### 2.3 The part attaches

It stacks rather than surface-attaching. `_adConnectorAft` is a node connector with no
`<Flags>`, because `IsAllowedAsRootPart` rejects a part any of whose connectors is `ToSurface`
— so a vehicle roots and a store rides, and this is a truck.

- [ ] Attaches to the top of a 3 m stack via its node.
- [ ] Symmetry placement works (2×, 4×).
- [ ] **Stands alone** — a craft consisting of only the launcher builds and launches, with no
      command pod. This is the quickest way to test everything else.
- [ ] A director or another store can be mounted **on** it. It carries `NoFaceSnapping` and
      deliberately not Core's `Radial`, which is a face-snap target blacklist that beats the
      `Weapons` whitelist.

**If it fails:** the connector Ids must match exactly between GameData and Assets, and the
Assets one needs a `<Transform>`.

### 2.4 The part behaves physically

- [ ] Craft mass increases by **~30 t** per launcher (it is a whole vehicle, not a pod).
- [ ] It doesn't clip weirdly or fall through the launchpad. The hull collider starts at the
      ground plane, so it should rest on its wheels rather than sink to the axles.
- [ ] Craft launches without the part exploding or detaching.
- [ ] Thirty tonnes on a small stack does not fold the craft in half on the pad.

---

## 3. Panel and detection

### 3.1 The panel appears

- [x] In flight, a **KSArmory** window is visible.
- [x] Closing it leaves a small **KSArmory** button that reopens it.
- [ ] The **Components** tab lists the Pantsir's launcher, gun, sensor and fire-control rows.
- [ ] The strip above the tabs shows auto-engage off and a full twelve-round tally.

**If it fails:** `no weapons system on this craft` while the part *is* on it means
`LauncherPart.Find` isn't matching — `Part.Id` may not equal the `PartGameData` Id, or the part
is registered as a launcher and missing from `Catalogue.Components`, which is silent everywhere
else.

### 3.1b The turret slews

**The open question is whether KSA honours a runtime transform write at all.** Everything else
here is instrumented so the answer is readable either way.

- [x] `KSArmory.log` has a `launcher subparts: ...` line naming both subparts. If the turret
      one is missing or oddly named, `Part.ResolveRuntimeId` rewrote it and the profile's
      `TurretMarker` needs to match whatever is actually there. **Flown on 2026.9.22.5482**: `launcher subparts: KSArmory_Launcher_Chassis, ..._Turret, ..._Pods, ...`.
- [ ] The panel shows `Turret: N deg` and not `subpart not found` or `engine refused`.
- [ ] A **cyan line** points out from above the vehicle. That is where the drive *thinks* it is
      aimed — it comes from the mod's own maths, not from the engine.
- [ ] Spawn a test target. The cyan line sweeps round to follow it, taking about a second.
- [ ] **The turret mesh follows the cyan line.** This is the actual test.
- [ ] The twelve tube markers stay on the container mouths as it turns.
- [ ] Turning **Track with turret** off on the launcher's *Components* row returns it to facing
      forward.

**If the line moves but the mesh does not:** the slew maths is right and the engine is ignoring
`Asmb2ParentAsmb`. Next thing to try is splitting the turret into its own `<Part>` joined by a
node, rather than a subpart.

**If the turret swings round the chassis instead of spinning in place:** the mesh recentring and
the XML `<Position>` disagree, or KSA composes child transforms rotate-then-translate rather
than translate-then-rotate. Compare `TurretPivot` in `Pantsir.xml` against the `<Position>` on
`KSArmory_Launcher_Turret`.

### 3.2 The search cone is drawn

- [x] A blue wireframe cone extends from the launcher.
- [x] It points **away from the planet** (straight up when you're on the pad).
- [ ] **Twelve** dots at the tube mouths: **green** = loaded. They must sit *on* the container
      mouths, not in a ring floating beside them — that is what `validate-parts.py`'s launch
      geometry check is guarding, but only the game proves it.
- [ ] Adjusting *Tuning → Radar*'s **Range** and **Cone half-angle** resizes it live.

**If it fails:** cone pointing sideways or through the ground means `KsaWorld.LocalUp` is
picking a bad parent body. Cone missing entirely means gizmo rendering isn't reaching the
screen — check `Program.GizmosRenderer` is non-null at that point.

### 3.3 Radar sees a target

**Skip the editor.** `./tools/install-testcraft.sh` writes a ready-to-fly craft ("AA Defence
Site") into your vehicle saves — a single Pantsir-S1, which is its own command source.

To fly it: **File → Launch Existing Vehicle**, pick **AA Defence Site** from the *Vehicle Save*
dropdown, then **Launch Vehicle**. Saves are only re-scanned at startup, so relaunch the game
after installing the craft.

> If **Launch Existing Vehicle** is **greyed out**, KSA found no user vehicle saves at all —
> the craft file did not load. If the menu item is live but the craft is missing from the
> dropdown, the folder was read but that save was rejected.

**Use the built-in spawner.** *Debug tools → Test targets*: set time-to-pass, speed and miss
distance, then press **Overhead**, **Head-on** or **Passing by**. A drone appears that far out on
exactly that course, so a 60 s / 400 m/s overhead pass spawns 24 km away and arrives in a minute.
Drones are clones of your own craft, so no second craft needed.

Tick **Auto engage** *before* the drone arrives and it will handle the rest.

- [ ] Spawn a drone while the world is running, several times in a row. The spawner now waits for the
      vehicle worker to release the shapes registry before building the drone. Racing it built half a
      vehicle, logged `test target spawn failed: … shapes registry cannot be mutated while the vehicle
      update is stepping`, and the game died on a `NullReferenceException` a fifth of a second later.
      Expect at most a one-frame stall on the button press, and never that line.

Doing it by hand instead: launch a craft, leave it flying, launch a second with the launcher
and switch control. Two craft parked on the pad won't work — nothing is moving, and the radar
filters out anything below *Min target speed* (default 15 m/s).

- [ ] With another vessel within range and moving, it appears under **Tracks**.
- [ ] Its range, CPA and time-to-CPA update sensibly.
- [ ] Orange marker sphere drawn at its position.
- [ ] Moving out of the cone or beyond range drops it from the list.

**If it fails:** empty track list with a vessel clearly nearby means `KsaWorld.CollectVehicles`
isn't returning loaded vehicles (the verbose world dump's `vehicles:` line counts them). Try widening *Cone half-angle* to 180 and *Range* to max
first — that rules out geometry before blaming the API.

### 3.4 Threat classification

The distinction that matters: **passing by** should engage, not just **incoming**.

- [ ] A vessel heading roughly at you: marked as a threat (red), `CPA` small.
- [x] A vessel crossing nearby but not aimed at you: **also** marked a threat, if its CPA is
      under *Threat radius*. **Flown on 2026.9.22.5482**: `KSARMORY_SCENARIO_SAVE=KABOOM scenario.sh passing` engaged and killed a drone flying past, 17 m.
- [ ] A vessel heading away: shown as a track but **not** a threat.
- [ ] Lock indicator goes `acquiring...` → `LOCKED` after *Lock time* (1.5 s).

---

## 4. Engagement

Do all of this at `simspeed 1`.

### 4.1 Manual fire

- [ ] With a lock and nothing else touched, press **FIRE**. There is no arming step.
- [ ] `Rounds` drops to 11/12; one muzzle dot turns grey.
- [ ] A tracer leaves that tube with a trail behind it.
- [x] Console logs `[KSArmory] round N away at <target> (X.X km)`.

**If it fails:** "refused: …" in the log tells you which gate stopped it — no launcher,
empty, or target gone.

- [ ] On a Pantsir, the **Weapons** button is on the header strip, and the window lists
      `Pantsir-S1: Missiles` and `Pantsir-S1: Cannon` as two rows. Select the cannon: the header reads
      `showing Pantsir-S1 (1): Cannon`, and FIRE with nothing detected fires a burst. The line beside
      it reads `Ready`, with `auto: nothing detected` after it in grey while auto-engage is on, not
      `Holding: …`.
- [ ] Back on the missiles, with no threat locked, shift-click a craft the radar can see and press
      FIRE: a round leaves for *that* craft. The line beside the trigger does not say `Holding: …`
      about it, even if it is not closing.
- [ ] Shift-click a craft beyond the radar's reach: the line reads `Holding: <name> is not on
      the radar`, and FIRE refuses with the same words.
- [ ] With auto-engage on, shift-click a craft that is not a threat and inside the guns' reach: the
      guns do **not** open fire on it by themselves.

### 4.1a A low shot from a site near sea level, at 1x

- [ ] From a Pantsir parked near the coast, fire at a target on the ground or skimming it, at 1x.
      The rounds keep flying after the motor burns out and reach the target. The fault this checks
      reads in the log as `expired after 30.0s - ... flew 0.8 km, final speed 19 m/s`: a round
      flown through water because its altitude was read a frame of the planet's travel low.

### 4.2 The round guides

- [ ] The tracer visibly **turns** toward the target rather than flying straight.
- [ ] A red line connects round to target (the seeker line).
- [ ] It accelerates for the first ~2 s (boost), then coasts.

### 4.3 A crossing target is intercepted

This is the headline behaviour and the thing the headless tests prove in isolation.

- [ ] Against a target crossing your position, the round **leads** it — aims at where the
      target is going, not where it is.
- [x] It detonates near the target.
- [x] Console logs `round N detonated with the target at X m` with X under ~25 m. **Flown on 2026.9.22.5482**: 17 m head-on and passing, 20 and 18 m overhead.
      **Flown on 2026.12.16.6121**, once the fuse waited for the nearest point: 0.0–0.2 m on all 11
      bursts, AIM-9J, AIM-120C and 57E6 against F-16s and Gemini7s (`docs/DAMAGE-PLAN.md`).

      That number is the range to the target's middle at the nearest point of the pass, where a missile's
      fuse fires, so a good shot reads a few metres at most and never more than the round's fuse radius plus the
      target's `MeanRadius`. A burst at exactly that sum is a fuse going off at the edge of its reach.
      What a bad shot looks like is `expired`, with the closest approach on the same line.
- [x] A round that reaches the skin reads `detonated on contact` instead, and breaks the parts
      nearest where it struck rather than the ones in the middle of the craft. **Flown on
      2026.12.16.6121**: all 11 bursts on contact, 4.3-7.1 m from the craft's middle. Against the
      Gemini7 the nearest-point burst broke 63 of its 89 parts and left 26 standing within 14.5 m;
      the contact burst broke 47 and left 42 standing out to 19.6 m. Against the F-16 both take its
      airframe and leave the two stores as craft of their own, and only the contact burst leaves
      those stores at 68% and 81% rather than breaking the AIM-9J (`docs/DAMAGE-PLAN.md`).

**If it fails:** consistently missing behind means the lead isn't working; raise *Nav constant*
and *Max lateral g* and see if it improves. Report the trigger ranges — the headless tests pass,
so a real-world failure points at frame timing or the target-state sampling, not the maths.

### 4.4 The warhead kills

- [x] Target vessel is destroyed on a close detonation.
- [x] Console logs `destroyed <name>`.
- [x] A detonation between *Lethal radius* and *Blast radius* leaves the target flying, and either
      logs `near miss on <name>` or `N part(s) broken off <name>`. **Flown on 2026.9.22.5482**: overhead, round 1 at 20 m broke 4 parts off and left the drone flying; round 2 at 18 m killed it.

#### 4.4a Individual parts break — **flown once against a drone; most of it still unverified**

Flown on `2026.9.7.5402` with `scenario.sh head-on`: a Sidewinder burst 16 m from a 21-part drone
broke **7 parts**, KSA logged each one against its own crash tolerance, and the craft fragmented
into 11 vehicles. Zero exceptions and zero engine errors.

That run is also where the ordering fault was found and fixed: applying `PartFailureEvent` from a
mod hook threw `ArgumentOutOfRangeException` out of `FlightComputer.UpdateTvcParams` every frame
afterwards, for every fragment. The event is queued for the engine now — `docs/KSA-FRAME-ORDER.md`.
**Watch for that exception returning**; it is the failure shape this whole design avoids.

What that run did *not* touch is everything below.

`Settings -> Break individual parts, not whole craft`, on by default. Every part is judged on its
own distance and the strength KSA derives for it, and losing half a craft's parts at once still
destroys it. Untick it to get the old binary kill back and compare.

- [x] Parts break rather than the craft dying, and KSA logs each against its crash tolerance.
- [ ] A burst against one end of a **long multi-part craft** breaks parts near the burst and leaves
      the far end flying. The drone was small enough that the burst reached most of it.
- [ ] The remainder is a real craft: it still has a name, still appears in the panel's craft list,
      and the radar still holds it.
- [ ] A burst that engulfs a **small** craft destroys it outright rather than shedding fragments —
      that is `TrippedTheFragmentGuard`, and it is what keeps a drone kill a kill.
- [ ] KSA logs `Part '<id>' destroyed - exceeded its crash tolerance of ...` per part. If the mod
      says parts broke and KSA says nothing, `PartFailureEvent.Apply` refused them.
- [x] No engine exception on the frames after a craft fragments. This is the one that failed first.
- [ ] Frame time after a craft fragments. One craft becomes several and every fragment is
      simulated — about 2 ms each, `docs/METRE-LEVEL.md` §5b. This is what the toggle is for.
- [ ] Shoot the **launcher part** off a live craft. The system should go loose, fly its rounds and
      retire — log `lost its launcher part and nothing else carries one`. It must not sit there
      searching, and the panel must not keep offering a system that cannot fire.
- [ ] Same for a **director**: log `has been destroyed and nothing else carries one`.
- [ ] With the setting **off**, a lethal burst destroys the whole craft exactly as it used to.

### 4.5 Salvo and auto-engage

- [x] Tick **Auto engage**, present a threat, and let it work unattended.
- [x] It fires *Rounds per target* rounds (default 2), spaced by *Salvo spacing* (0.45 s). **Flown on 2026.9.22.5482**: two rounds 0.47 s apart, every engagement.
- [x] It does **not** dump all twelve at one target.
- [ ] After twelve rounds, `Rounds: 0/12` and a reload progress bar appears. **Seen in game on 2026.9.22.5482**, the log only: `out of rounds` then `reloading (12 s)` counting down. The panel was not looked at.
- [x] After *Reload time* (12 s), back to 12/12 and `launcher reloaded`. **Seen in game on 2026.9.22.5482**: `launcher reloaded` 12.0 s after round 12, and firing resumed.

### 4.6 Manual designation

- [ ] With several tracks, press **designate** on a non-priority one.
- [ ] Lock switches to it and stays there.
- [ ] **Clear designation** returns to automatic priority.

### 4.7 Countermeasures

- [ ] Both ALE-47 parts appear in the editor, surface-attach, and throw out of their face.
- [x] Under **Countermeasures** the flare part reads 15/15 and the chaff part 30/30; **Flares** throws two, a quarter-second apart, and only from a flare part. **Seen in game on 2026.9.22.5482** on `GUIDED MISSILE TEST - CHAFF`, two of each part: 30/30 and 60/60; one press threw four flares, the second pair 0.22-0.25 s after the first, and no chaff.
- [x] With a symmetric pair of flare parts, each press throws from both sides at once, and each part runs down by its own salvo. **Seen in game on 2026.9.22.5482** on `GUIDED MISSILE TEST - CHAFF`: four flares a press, two either side of the craft.
- [x] A flare is a white-hot point with a white smoke trail, and burns out in about four and a half seconds. The point and the trail **seen on 2026.9.22.5482**; the burn time not measured. **Seen in game on 2026.9.22.5482**: the burn time too -- stepped in exact simulated seconds, a pair up at 4.35 s and gone by 4.6.
- [ ] Chaff is a faint grey puff that stops where it was thrown. **Seen in game on 2026.9.22.5482**: a puff either side of the craft that blooms in place and is gone in about five seconds -- but white-grey rather than faint. Whether that reads right is a look, not a measurement.
- [x] An AIM-9J at a craft dropping flares is usually taken: the log reads `was taken by MJU-7 flare`, and it bursts away from the craft. **Seen in game on 2026.9.22.5482**, with the Pantsir's missiles flown on an infrared seeker (`ksa_system seeker=infrared`) rather than the rail: four of six taken, `was taken by MJU-7 flare` at 20:1, bursting 54–189 m out; one lost its flare as it burnt out and came back to hit.
- [x] The same AIM-9J at a craft dropping chaff is not. **Seen in game on 2026.9.22.5482**, the same infrared missiles: flew through the chaff and hit at 18 m.
- [x] An AIM-120C ignores chaff from a craft flying away from it, and is sometimes taken when the craft beams. **Seen in game on 2026.9.22.5482**, `seeker=radar-gated`: flying directly away, four chaff salvos ignored and hits at 22 and 17 m; climbing square to the line of sight, both taken at 120–134 m. An ungated radar seeker was taken every time.
- [x] A seduced missile's burst does not register as a hit on the craft unless it was close enough to be. **Seen in game on 2026.9.22.5482**: a flare-seduced burst 52 m away logged `near miss`, not damage.
- [ ] Beaming the Pantsir and dropping chaff logs `lost <craft> to chaff in the notch`; a 57E6 in flight then logs `lost its uplink` and misses.
- [ ] Three seconds later the Pantsir has you again, and more chaff while still beaming does not break it a second time.
- [ ] The same chaff while flying straight at or away from the Pantsir breaks nothing.
- [x] **Auto-dispense** answers an AIM-9J with flares and an AIM-120C with chaff, at most once a second. **Seen in game on 2026.9.22.5482**: flares for the infrared seeker and chaff for both radar ones, salvos 1.0 s apart.
- [x] Thirty decoys in the air cost under a millisecond: `decoys` and `decoy fx` in the frame budget. **Seen in game on 2026.9.22.5482**: 32 in the air, `decoys` 0.10 ms mean and 0.31 worst, `decoy fx` 0.01 and 0.45.

---

## 5. Safety

Do these deliberately — a failure here is the kind that ruins a save.

- [x] **5.1** With **Never target the vehicle I'm flying** ticked, it never locks or fires on
      your own craft.
- [x] **5.2** A round fired at a close target does not destroy your own launcher platform
      (the launcher is in neither its own contact nor its own blast sweep, and the proximity fuse
      arms late on top of that).
- [ ] **5.3** **Safe all** removes rounds in flight with no detonation, **and turns auto-engage
      off**. Without that, a guarding system holding a lock fires again immediately and the
      button appears to do nothing.
- [ ] **5.4** With auto-engage off nothing launches on its own, however good the lock, and
      **FIRE** still does.

---

## 6. Robustness

Where latent bugs are most likely.

- [x] **6.1** **Timewarp** — raise sim speed with rounds in flight. Nothing should NaN, crash,
      or spam the log. Rounds behaving oddly under warp is acceptable; a crash isn't. **Seen in game on 2026.9.22.5482**: 1000x asked with a 57E6 in the air; held at 1.5x, `timewarp restored to 1000x - nothing in the air` when it expired, nothing thrown.
- [ ] **6.2** **Scene change** — go flight → editor → flight. Panel recovers, no exceptions.

      **Reported broken**: with the optical head driving the main view, switching to the vehicle
      editor leaves the view in a bad state. The log settled it — the restore did *not* fail, it
      succeeded: `sight: released the main view` with no warning. So the mod was writing a camera
      mode and a followed craft belonging to the flight scene onto the editor, which had already
      loaded. It now **forgets** rather than restores when it is no longer in flight, on the
      grounds that the new scene brings its own camera and a dead scene's is not worth handing
      back. Restoring is still what happens when the optic is switched off *in* flight, which is
      the case the recording is actually for.
- [ ] **6.2b** **Camera switching mid-engagement** — fire a salvo, then switch the camera to the
      drone and back. The cone, track markers and tracers must stay locked to the craft and to
      each other. *(`GetPositionEgo` takes a different branch depending on what the camera
      follows, so a mismatch there shifts the whole overlay and makes hits look like misses. The
      log is the arbiter — the fuse trigger ranges stay ~22 m either way.)*
- [x] **6.3** **Target dies mid-flight** — destroy the target another way while rounds chase it.
      They should lose lock and expire, not throw. **Flown on 2026.9.22.5482**: overhead, round 3 went at a drone round 2 then killed; it lost lock and expired after 30 s, nothing thrown.
- [ ] **6.3b** **Rocket smoke trail** — fire a Sidewinder or a HARM and watch the trail behind it
  while the motor burns, then that it stops laying at burnout and the trail stays put and drifts.
  Nothing on an airless world or above the atmosphere, which is the renderer's own limit. Check a
  CIWS burst does **not** lay one (`TotalBoostSeconds` is zero). The mushroom cloud no longer
  competes for the same budget — it left the trail renderer for its own raymarch — so a salvo
  beside a standing cloud can only evict other motor trails.
- [ ] **6.4** **Platform destroyed** with rounds in flight — the rounds **carry on** rather than
  vanishing, and still detonate and kill. No exception spam. Check the log says
  `<craft> destroyed - N round(s) still in the air`, then `last round down, system forgotten`.
  A command-link round (the Pantsir's 57E6) should coast and expire; a Sidewinder or HARM should
  still hit. **Watch a CIWS burst for this one** — a shell keeps its tracer the whole way, so the
  stream should carry on across the frame its gun is destroyed rather than stopping dead. A missile
  keeps its body once loose, drawn from the engine's own part model, so it stays visible past
  burnout. Seen through the bridge's `watch` on a 57E6, a B61 with its tail blades and an AIM-9J
  still guiding after burnout: the same pose either side of the launcher dying, no jump, and one
  body rather than a second left on the launcher's debris. See `Ksa/LooseBodyDrawHook.cs`. **Flown on 2026.9.22.5482** for a store only: `drop:1500,30,guided,8` logged `NewRocket_1 destroyed - 1 round(s) still in the air`, landed 0 m from the ring, then `last round down, system forgotten`, no errors. The 57E6, a Sidewinder and a CIWS stream were not flown.
- [ ] **6.5** **Switching control away** — a system is pinned to the craft carrying its launcher
      when it is crewed and nothing moves it after, so taking control of something else leaves it
      defending itself. There is no button: pinning is not the operator's.
- [ ] **6.6** **Staging away the launcher** — the craft reports no weapons system, firing refuses.
- [ ] **6.7** **Two launchers** on one craft — **two** weapons, each with its own magazine and
      rounds in the air. The header's selector chooses which one the panel and the
      trigger are pointed at.
- [ ] **6.8** **Long session** — leave auto-engage on for a while. No unbounded log growth, no
      frame-rate decay.
- [ ] **6.9** **Fault handling** — if anything throws, the console shows
      `[KSArmory] ERROR … (n/10)`. After 10 it disables itself rather than spamming. If you
      see this, **copy those lines** — they are the most useful thing to report.

---

## 7. Gaps — never exercised at all

Paths that have never once run. These are not "probably fine".

### 7.1 Save / load with the part fitted  ← highest risk

- [x] Build a craft with the Pantsir, save the game, quit to menu, reload. Craft intact, part present.
- [ ] Save *while rounds are in flight*, reload. No exception; rounds simply gone is fine.
- [x] A save made with the mod active still loads with the mod **removed** — **it does not, and
      it does not fail cleanly.** `PartInstance.GetTemplate` calls `ModLibrary.Get<PartTemplate>`,
      which throws `NullReferenceException` for an Id nothing declares. Same family as removing a
      subpart. Proved by removing the Mk 82 rack: the three instances across two saves had to be
      lifted out of `universe.xml` by hand first.

**Why it matters:** the part goes into the save's part tree. If KSA cannot resolve
`KSArmory_Prefab_Launcher6` on load, the craft — or the whole save — may fail.

Saving with rounds in flight, and loading with the mod removed, are the two still untried.

### 7.1b Timed airburst (flak)

Untested in game. `MunitionProfile.TimedFuse` makes the cannon fuse each shell for the
flight time of the lead solution it was aimed with; the proximity fuse still fires first if
something arrives early.

**The 5"/54 is the first weapon to ship with it on** (7.1d3), so this path now runs whether or not
anybody sets out to test it — where before it was a field nothing enabled. Everything below is
therefore about the Mk 42 unless the box says otherwise, and the last box has become the
regression test rather than a curiosity.

- [x] Fire the Mk 42 at a crossing drone. Shells burst **at** the target's predicted position
      rather than flying past it. **Flown on 2026.9.22.5482**: `gunnery`, the first shell at each of four drones struck it on contact 6.1-6.2 km out.
- [ ] The burst is visible. The Mk 42's 3.3 kg charge is twenty times the 20 mm's, so this is the
      one case where the drawn effect should read on its own without the floor — if it does not,
      the floor is hiding something rather than helping.
- [x] A burst with the target already dead does not count as a hit. `MissDistance` is infinity when
      nothing is being tracked, and the kill path must not treat that as zero. **Flown on 2026.9.22.5482**: the six shells after each kill burst on their timers `with nothing in range` and none counted.
- [ ] The CIWS is unchanged. Its 20 mm leaves `TimedFuse` off, so the whole flak path must still be
      inert for it: same burst behaviour, same kills, nothing bursting early in the air. **Seen in game on 2026.9.22.5482** on MASSACRE: the Phalanx's shells detonated on contact or expired at 2.5 s, none timed. Not compared against an earlier build.

### 7.1c Horizon masking

The controls for this were unreachable until now — `HorizonMasking` and the limb margin had no
panel control and no profile set them — so every box below has been untestable rather than
untested. They are under a system's *Tuning → Radar*.

- [ ] Put a drone on the far side of the planet. It does **not** appear on the scope, and the
      panel says `N behind the horizon` rather than showing an empty list with no explanation.
- [ ] A drone overhead and a neighbour on the same pad are both still seen. If short-range
      contacts vanish, the mount is being treated as sitting at mean radius.
- [ ] Raise **Limb margin** and watch low contacts drop out at shorter range.
- [ ] With **Horizon masking** off, everything is visible again exactly as before.

### 7.1c2 Terrain masking, and what it costs

Ships at zero samples, which is the mean sphere alone. **The point of flying this is the frame
time**, not the behaviour: the behaviour is covered by `TerrainMaskTests` against a synthetic
ridge, and the cost is the thing no test can answer.

- [ ] Note the frame time with **Terrain samples** at 0. Raise it to 16, then 64, with a dozen
      contacts up. Write down all three. That measurement is the whole reason this is a number
      and not a switch, and `SensorProfile.TerrainSamples`' default should be set from it.
- [ ] A drone low behind a ridge disappears from the scope; the same drone climbing reappears.
      If it never disappears, the samples are not reaching the ridge — try more of them, since
      they are spread over the whole band that passes under the body's highest terrain.
- [ ] A launcher on a slope still sees along its own ground. If it goes blind at close range,
      **Terrain clearance** is too low and the height map is finding the hill the site stands on.
- [ ] Contacts high above the ground cost nothing: raising the sample count with everything at
      altitude does not move the frame time. That is `TryBandBelow` doing its job, and if the cost
      *does* move, it is not.
- [ ] Nothing throws over a body with no height map, and over a moon.

### 7.1g Shooting down a round  ← never once worked, so nothing here has ever been seen

Rounds have been visible to radar and engageable by fire control from the start, and could not be
hit by anything: a round is not a `Vehicle`, so the shell's contact list never held one, the
missile's target sample refused one, and the kill path had no way to reach one. What changed is
`IProjectile.ShootDown` and the three seams that now find their way to it. **All of it is
unverified in flight** — `RoundInterceptTests` covers the state machine and the shell geometry,
and nothing under `Sim/` can reach the wiring.

- [x] Two sites, opposite teams, one firing at the other. The defender's **cannon** shells reach
      the incoming round and the log says `intercepted <name> at <n> m`. Before this, the same
      engagement fired the whole belt and the missile arrived regardless. **Seen in game on 2026.9.22.5482**, with no teams declared: on MASSACRE with the Phalanx set 3 km from the Pantsir, the Pantsir's laying burst was engaged and five 30 mm shells intercepted at 1-3 m, each logged `intercepted AA Defence Site shell from barrel N` and `... was shot down after 3.4 s`.
- [ ] The intercepted round disappears — from the scope, from the world, and its body with it. Its
      own launcher says `round N was shot down after <t>s`. **Seen in game on 2026.9.22.5482**, the log half: each shooter said `shell from barrel N was shot down`. The scope and the body were not looked at.
- [x] It does **not** explode where it was intercepted. `ShotDown` is not `Detonated`, and an
      explosion there means something is reading the two as one. **Seen in game on 2026.9.22.5482**: one explosion line for the first contact, the Phalanx's own shell's, and none for the shells it killed.
- [ ] The defender's **missiles** can do it too, by proximity rather than contact. Needs a target
      further out than the 1.2 km minimum range — inside that the cannon is the only answer, which
      is what `auto-engage held: target out of reach` says when it happens.
- [ ] Nothing shoots down its own salvo. Every launcher filters its own rounds out before the radar
      sees them, but a *second* launcher on the same craft is a separate system with its own list. **Seen in game on 2026.9.22.5482** for one case: the Pantsir engaged nothing of its own. A second launcher on the same craft was not flown. A missile on a flat path is shot down too, now the VPS-2 searches down to the mount's own -25 deg: detected at 2.6 km, engaged from 1.5, intercepted at 2.9 m about 0.7 km out. At 85 deg it was first seen 0.2 s before it burst beside the mount.
- [ ] Frame time with a full CIWS burst up against a salvo of incoming rounds. The designated-target
      path is one extra sweep per shell, which should be nothing — but that is a prediction.
- [ ] Two defenders engaging one missile, at different simulation speeds and under warp. Both
      should agree on whether it died; if they disagree, the airborne sample is not being read at
      one instant and `docs/FRAMES-AND-EPOCHS.md` says why that matters.

### 7.1c3 Telling targets apart — size, Doppler and clutter

All three ship at zero, which is the behaviour every earlier section was flown against. The
arithmetic is in `RadarSignatureTests`; what a flight adds is whether the numbers land anywhere
useful against real craft, whose `MeanRadius` is a bounding half-diagonal rather than a skin.

- [ ] Read the **Reference RCS** line with it at zero: the set reaches the same distance whatever
      it looks at, and the track list matches what earlier sections recorded.
- [ ] Set it to roughly a drone's own cross-section and confirm a drone is still detected at about
      the profile range. Wildly short means `MeanRadius` is much larger than assumed and the
      reference needs to be too.
- [ ] With it set, fire a round and watch a *second* system see it. A round should appear at a
      fraction of the range a craft does, not at the same range and not never.
- [ ] **Doppler notch** to 40 m/s, then fly a drone across the site rather than at it. It drops off
      the scope near the beam and comes back either side. That loss is the feature.
- [ ] Confirm the same drone flown straight at the site is unaffected.
- [ ] **Clutter floor** to a few hundred metres: low contacts vanish, high ones do not. Then put it
      back to zero, because the Pantsir exists to kill things down there.
- [ ] All three back at zero: the track list is exactly what section 3.3 recorded.

### 7.1d The Sidewinder rail

**`./tools/scenario.sh head-on` flies this unattended and kills the target.** The log shows the
LAU-7 rail crewed, armed with 1 round, target away, round away, and KSA reporting
`Vehicle 'AD Test Drone 1' destroyed by Collision (50.0 g)`. So the fixed-launcher path crews,
arms, fires and kills.

What a log cannot answer is appearance: the screenshot lands after the kill, so it never shows the
round leaving the rail. The unticked boxes below are those.

The LAU-7 part (`KSArmory_Prefab_SidewinderRail`) is hidden in the editor now and kept for saves;
the store a player fits is the AIM-9J (`KSArmory_Prefab_Aim9J`), which brings its own rail and is
the same fixed launcher.

A *fixed* launcher — no turret, no pods, one round, no reload — takes paths the Pantsir never
does, so a green suite says little about it.

- [ ] The rail appears in the editor under **Weapons**, and **surface-attaches** to the side of a
      stack. It is not a command source, so a craft made only of a rail will not fly — expected.
- [x] The AIM-9J is **visible on the rail** before firing. A tube launcher hides its rounds inside
      the containers; a rail cannot, so `TubeVisual.Loaded` is exercised here and nowhere else. **Seen in game on 2026.9.22.5482**: on `rocket missile`, a bridge capture before firing.
- [x] The round sits along the rail, fins in an X straddling it. A roll that puts one fin through
      the rail means the seating rotation is not the shortest one `RotationFromTo` promises.
- [x] It fires. `Trains` is false, so `IsLaid` is true from the start and nothing waits for drives
      that do not exist — the failure to look for is fire control deadlocking rather than missing. **Flown on 2026.9.22.5482**: `head-on` and a bridge `fire` both launch at once.
- [x] The round leaves **along the rail** and is clear of the craft before it turns.
      `LaunchAlongTube` is true and the round coasts for `MunitionProfile.SeparationSeconds`
      before steering, so the arc it then flies is bounded by its own lateral g. Watch for a
      round departing *through* the craft carrying it. **Seen in game on 2026.9.22.5482**: paused 0.05 s after a bridge shot at 0.05x it was sliding up the rail, motor lit; 0.6 s later a straight trail from the rail and nothing through the craft.
- [ ] The search volume follows the craft's attitude, not local up. `BoresightSource` is
      `PartForward` — pitch the craft over and the cone must go with it.
- [x] After the one round is gone the launcher stays empty. `ReloadSeconds` is zero. **Seen in game on 2026.9.22.5482**: `refused: out of rounds` over a minute after its shot.

- [ ] **A Pantsir and a rail in the same world at once.** Each keeps its own search cone, round and
      envelope in the panel and in the overlay. Profiles belong to the system for exactly this
      case: a session-scoped profile shows up here as one site drawing the other's numbers, and
      nowhere else.

- [ ] Two rails on one craft: **two** weapons. The roster keys on the craft and the launcher's
      ordinal, so each has its own magazine, and the header's selector chooses which
      one the trigger is pointed at. Dropping one must not refill the other.

### 7.1d2 The AMRAAM rail — it loads and lays, and nothing past that is confirmed

The LAU-128 part (`KSArmory_Prefab_AmraamRail`) is hidden in the editor now and kept for saves; the
store a player fits is the AIM-120C (`KSArmory_Prefab_Aim120C`), which brings its own rail.

**It reached the world.** From `KSArmory.log`, first session after it shipped:

```
ready - Pantsir-S1, LAU-7 Sidewinder rail, LAU-128 AMRAAM rail, Mk 15 Phalanx, ...
LAU-128 AMRAAM rail tracking AA Defence Site
LAU-128 AMRAAM rail: turret on AA Defence Site -- driving at 1.8 km
holding fire: auto-engage is off
```

So the part loads, is recognised by the survey, gets crewed, acquires a target and lays on it, and
fire control gates it for the right reason. That covers registration and the whole acquisition
path — which is most of what a *new profile* can get wrong, and none of what new *art* can.

**Everything below is still unverified**, because a log says nothing about appearance and this is
the first part in the mod whose art was authored in Blender rather than generated — so the export
contract is being trusted rather than demonstrated. Nothing has been seen to fire, either.

It is mechanically the LAU-7 (7.1d), so that section's list applies whole and is not repeated. What
is genuinely new:

- [ ] The part appears in the editor under **Weapons** and surface-attaches. Its collider is
      hand-declared from the mesh bounds rather than read off a `_ColPrim_` node, so a part that
      cannot be placed or that snaps oddly points here first.
- [ ] The round and the rail **render textured**. They share one material across two subparts,
      which nothing else in the mod does — an untextured or black body means the atlas, the
      material Id or a texture path, and `validate-parts.py` cannot see a path that resolves to
      the wrong image.
- [ ] No **speckle or sparkle** anywhere on either body, at any range, and specifically where the
      hanger lugs sit between the shoe cheeks. The cross-body pass now honours `<Rotation>` and
      reports this part clean, which it could not have done before — the round is seated with a
      quarter turn, and until that landed the pass was comparing a body lying across the launcher
      rather than along it. So this is checked rather than assumed; what a checker cannot see is
      whether KSA's renderer agrees.
- [ ] The round sits **nose-forward on the rail**, its tip level with the rail's forward fairing
      and its tail fins just aft of the beam. The mesh is centred on its own origin and the seat
      offset assumes it: a round half a body length out of place means that assumption broke.
- [ ] The seated round does not **jump** when the mod takes over on the first frame. The XML seat
      and what `TrySeatMissile` computes are the same numbers by construction, and
      `validate-parts.py` now checks that, but only against the committed files.
- [ ] It reaches. The envelope is 105 km on paper and the round is boost-only, so a long shot
      should arrive slow and turn badly — the failure to look for is a round that holds speed
      like a sustainer, which would mean `DragK` is wrong rather than the guidance.
- [ ] **A LAU-7 and a LAU-128 on separate craft in one world.** Two fixed launchers with different
      rounds and different seekers is the case the per-system profiles exist for, and it has never
      been run.

### 7.1d3 The 5"/54 Mk 42 mount — it shoots, recoils and hits; the ground lay by hand and some looks are left

**Confirmed from the log**, first version: it registers (`ready - ... 5"/54 Mk 42`), is crewed, and
resolves its turret and cannon by name, with no asset or XML error in KSA's own log. One shell was
fired and fell through the planet, reaching 725 km/s — which is what `HitsTerrain` on its profile now
stops, and that is unflown too.

Everything below is Mallikas's second version — a barrel that recoils, a shell body and a painted texture set. Most of it was flown on 2026.9.22.5482; what is still open is unticked. The headless gates are green:
`checkmesh.py` clean, `validate-parts.py` holding the trunnion, the barrel, the muzzle and the shell to
the mesh and the XML, and the suite.

**The model**

- [x] It renders painted rather than white or magenta, and the shell body carries its olive and yellow. **Seen in game on 2026.9.22.5482**: the mount in haze grey with its dark trunnion band, the shell olive with its yellow band and painted nose.
- [x] It sits upright on a 3 m node with the barrel forward. The model was rotated into part space by
      a map baked into the vertices, and a frame error there is the mount on its side, not something subtle. **Seen in game on 2026.9.22.5482**, on the `5inch_gun` save.
- [x] On a 2 m or a 3 m tank its base sits on the tank's end, not inside it. **Seen in game**; the
      CIWS, fixed the same way, not looked at. Both
      nodes were unsized, so KSA mated them on the tank's nested `Internal` node: saved at 1.92 m on a
      4 m tank rather than 2.00. Only a mount attached afresh moves; a saved one keeps its position.
- [ ] Moving a Mk 42 on its tank with the craft mover leaves the tank whole. Reported breaking it, and
      probably not the overlap: parts of one craft never collide. KSA breaks a part whose contact
      pressure beats its crash tolerance, and a near-empty tank's is the 0.9 MPa floor, which 61.4 t
      settling at half a metre a second on 3.1 m² already reaches. If it still breaks, `crash
      tolerance` in KSA's own log says which part and whether this is it.
- [ ] The barrel stays in the cannon through a full traverse and from -15 to +85. It rides the
      cannon's trunnion, so it should never part from the breech; if it does, the barrel's `<Position>`
      and the trunnion disagree. Seen seated at about +82° and traversed due south on 2026.9.22.5482; depression not flown.
- [ ] Nothing checks the barrel against the gun house roof at high elevation: its travel has not been
      swept.

**Recoil**

- [x] Each shot runs the barrel back and eases it home in about two thirds of a second. The numbers
      are set by eye; if it reads as a twitch or a slide, `GunRecoilMetres`, `GunRecoilSeconds` and
      `GunReturnSeconds` are the three to move. **Seen in game on 2026.9.22.5482**: at 0.1x the barrel is back in the gun house on the first frame and out again by about half a second of sim time.
- [x] Pausing freezes a barrel mid-recoil rather than finishing it: recoil runs on simulated time. **Seen in game on 2026.9.22.5482**: two paused captures 4 s apart show it retracted to the same place.

**Shell bodies**

- [x] A shell in flight is drawn as the shell. **Seen in game.**
- [x] It flies nose first and carries its olive and yellow; easiest from the chase camera, since at
      807.7 m/s it covers thirteen metres a frame. **Seen in game on 2026.9.22.5482**, ridden with the bridge's `watch`.
- [x] A shell drawn as a body has no streak line and no glowing tracer on it. Those are for a shell
      with nothing else on screen, and were drawn on top of the body when it was first seen. **Seen in game on 2026.9.22.5482**, with the shader pass on.
- [ ] A shell that bursts or lands takes its body with it; nothing is left hanging in the air.
- [x] Every shell in the air has a body however many there are: shells are instances of one model
      now, not subparts lent from a pool of twenty.
- [ ] The shell is 78 mm across where a real five-inch shell is 127 mm. Worth a look against the bore
      before asking Mallikas whether that was meant.
- [x] The Pantsir's missiles and the CIWS's tracers still draw as before. Tube
      bodies are now searched only on a launcher with tubes, so a CIWS session should also stop
      opening with `no round bodies`.

**Accuracy against a target that is not flying straight**

- [x] Long shots hit a test drone. Flown before this, the miss matched half a gravity drop times the
      flight time squared at every range — 38 m at 2.8 s, 255 m at 7.3 s, 470 m at 8.7 s — because
      the lead predicted the drone along its velocity and an unpowered drone slows and falls. The
      lead now adds the target's own acceleration, read off the engine with gravity put back. **Flown on 2026.9.22.5482**: `gunnery`, contact hits after 10 s of flight on all four drones.
- [ ] After each timed burst, `lead check` splits the burst's offset along the drone's track, up and
      right, beside what a lead assuming it held its velocity would have missed by. With the fix
      working the first is small while the second is large. If the two still agree, the acceleration
      never reached the lead.
- [ ] A craft in steady level flight is led as it was: it is held up, so its acceleration reads near
      zero. If shots against one start missing, the engine's `AccelerationBody` does not mean what
      `KsaWorld.AccelerationEcl` assumes.
- [ ] A distant craft on rails may carry a stale measured acceleration. Worth one engagement.
- [ ] Timed bursts land on the drone at range, not short of it. The lead timed the fuse as distance
      over muzzle speed, and the air slows the shell: flown, the misses grew with flight time, 16 m at
      2.9 s to 201 m at 6.5 s, and headlessly the same lead bursts 1.6 km short at 15.7 km. The lead now
      flies the shell through `Medium.Drag` and the body's own pull, and headlessly bursts within a
      metre on Earth, the Moon, Mars and a 250 km asteroid (`FlownLeadTests`). `lead check` along the
      track should now be metres, not hundreds.
      **Flown 2026-09-14** with `scenario.sh gunnery` (4 drones passing 3 km off at 250 m/s): inside
      ~4 km, 5–11 m; further out the burst lands *behind* the drone, 152 m at 8.4 s, 77 m at 8.0 s,
      26 m at 7.3 s. That is the target's prediction, not the shell's: a velocity-only lead would have
      been 294 m ahead, so holding the drone's current deceleration for the whole flight overshoots a
      drag that eases as it slows. A persistent −5 m along track and +3 m right remain at short range.
      **Flown again** with the target's drag flown as drag (`BallisticLead.Flight`), same scenario:
      median 11.4 m against 17.4, every drone with a burst inside the lethal radius against one, and
      the first shell at 6.3 km and 8.3 s a contact hit where it had been 152 m behind. Along track
      the bursts are now 2–9 m.
- [ ] A burst that breaks parts off a target no longer throws the next leads high. It did: the
      engine's `AccelerationBody` is an accelerometer — the step's change of velocity less gravity,
      over the step, impulses included — so it spikes on a blast, and the lead flew the spike, 36–40 m
      high on the next shells and 154–232 m on a fragment tumbling away. Reading the median change of
      velocity over half a second *instead* **lost, flown**: median 16.0 m against 11.4, because it
      lags — every first shell 16 m behind its drone at 8.3 s — and the ±25 m vertical misses after a
      hit stayed, so those were never accelerometer spikes. The radar now keeps the accelerometer and
      overrules it with the history only when they disagree by more than 3 m/s²
      (`AccelerationEstimate.Believe`). **Flown once**, same scenario: PASS, every drone killed by
      its first shell on contact at 6.3 km and 8.3 s. The first shell killing means no shot was
      fired after a hit, so the case the check exists for was not exercised.
- [ ] Most shells go at something already dead, **by choice**. 47 of 66 in one run: about four of
      every five fired at a target are still in the air when the first kills it, and the gun then
      engages the pieces the kill split it into. Those come from `PartFailure.IsolateAndDestroy`,
      which splits at joints and marks nothing, so only the small pieces `ShedDebris` makes carry
      `IsDebris` — and those are no longer threats. Kept as a barrage, as the real mount fires, with
      599 rounds to spend; a shoot-look-shoot cap and not engaging uncontrollable pieces were both
      considered and declined.
- [x] A burst is drawn where the shell was when it went off, not beside it. **Seen in game.** Reported from play as
      airbursts jumping to one side of the target: a round's offset on the frame it bursts pairs its
      mid-frame position with the frame-end platform, so the burst carried the platform's ecliptic
      motion over the rest of that frame — 377 m at 60 fps, always the same way
      (`BurstOffsetTests`, `DrawAnchor.OffsetAtBurst`). Missile bursts go through the same call and
      should have stopped jumping too; not yet looked at.
- [ ] Long shots are biased high and behind. `scenario.sh gunnery:3,passing,55,300,4000`: from 13.2 km
      (18 s) the bursts run −12 m along the drone's track and +15 m up, peaking at −41 m and +62 m
      around 12 km and closing to −6/+16 m by 8 km; median 43 m. A velocity-only lead would have been
      700 m and 1.2 km out. The lead is predicting about half a metre a second squared more fall and
      slowing than the drone has.
      **Measured since** (`gunnery:2,overhead,30,300,1500`, the drone's own motion logged twice a
      second): no lift and no push, and a drag coefficient that drifts — 1.09e-3 to 0.82e-3 over the
      pass — with the accelerometer and the velocity agreeing within 3%. The barrel is within 0.06 mrad
      of the lead at every shot, so it is not the gun still laying. The engine's drag has no Mach or
      speed term: it is a drag box fixed to the body (`BoundingBoxCdA`) plus a skin term, and the
      drone holds its attitude while its path bends, so the air meets a different area — 65.8 m²
      falling to 52.9 while slowing over that area held at 0.6125 to four places. The lead now flies
      the target's drag box against its turning airflow (`Sim/DragShape.cs`). A fit of the coefficient
      against airspeed was flown first and fixed the 9 km pass but not the 12.6 km one, because it was
      the wrong law. Flown overhead at 300 m/s, three drones each: at 9 km the first shell burst on
      every drone at 7 km; at 12.6 km, where the first five had burst 35–49 m off, the first shell
      burst on every drone at 10 km. Then three drones each, first shell on every one: passing
      (250 m/s, 3 km off, 6.3 km), head-on (6 km), overhead from 15 km (12.4 km), overhead at 150 m/s
      (9.3 km), and tumbling at 20°/s (7 km), where the area predicted half a second ahead matched
      the engine's within 0.1 m². With the engine lit the lead first held the thrust, and every burst
      went 19.5 m and further under the drone as it burned mass away; carrying the mass flow off the
      engines' exhaust velocity put the first shell on every drone at 8.1 km. Incoming rounds now
      report their pull and drag, unflown against a gun. The whole model is a copy of today's
      engine drag, which RocketWerkz are reworking — `docs/BLOCKED-ON-KSA.md`.
- [ ] A drone tumbling **and** burning is not hit. Flown 2026-11-22 on KSA 2026.11.16.5901, `gunnery:3,overhead,30,300,1500,20,burn`, twice: 0 of 3 drones, 69 bursts at a 205-207 m median, 87 shells. The miss turns from burst to burst (-259 m up and -109 right, then -82 up and -185 right, then +99 up and -40 right on one drone), as an acceleration whose direction is predicted wrong would. The lead already turns the thrust with the body (`DragShape`), so what is left is the rotation `AttitudeTrack` predicts for a body tumbling under thrust; not yet read. Tumbling alone and burning alone were each hit on 2026.9 builds (above). The engine's damping of the aero moment, built on `agent/aero-limiter` and flown on the same case, read 215-216 m: not the answer. `~/shots/2026-11-21-fc/gunnery`.
- [x] The Phalanx and the Pantsir's cannon go through the same flown lead. Their shells are short-lived,
      so the change is small, but it is unflown: a CIWS against a crossing drone should hit as before. **Seen in game on 2026.9.22.5482**: `KSARMORY_SCENARIO_SAVE="CIWS" gunnery:3,passing,15,200,500` 3 of 3 drones, 11 bursts at 0.0 m from 344 shells; `KSARMORY_SCENARIO_SAVE="KABOOM" gunnery:2,passing,12,200,1500` 2 of 2, 6 bursts at 0.0 m, no missile fired.
- [ ] Frame time with a Mk 42 tracking is not visibly worse. A solve flies the shell a few hundred steps
      per pass and starts from the last frame's answer; it has not been measured in a frame. **Measured on 2026.9.22.5482** with a verbose `gunnery:2`: fire control 0.13–0.38 ms a frame while engaging and the whole mod 0.3–0.7 ms, against 0.15 idle -- but one frame of 44 ms as it took a drone, which is a hitch anyone would see. **Taken apart on 2026-09-30**: the frame is the first kill of the session, not the lead -- the mod's detonation cold at 12.8 ms and KSA's destroy at 28, which sheds up to twelve debris pieces as vehicles. `Ksa/JitWarmup.cs` compiles the path at load and brings that frame to 33-34 ms over two flights; the rest is the engine building its first debris vehicles, 22 ms even with all of KSA.dll compiled. Every later kill costs 8-14 ms, nearly all of it that debris. The one lever left is fewer pieces than the engine's twelve.

**Aiming at the ground**

- [ ] Mouse-aim the Mk 42 at flat ground 2, 8 and 15 km out and fire. The shells come down under the
      cursor, not short of it, and the barrel visibly elevates further as the cursor moves out. Laid
      along the line of sight it had fired level and landed within a kilometre or two whatever the
      range. Headless, the flown lay lands within 8 m out to 15 km on a round Earth
      (`GroundLayTests`). **Flown on 2026.9.22.5482** as a designation, not the mouse -- `gunnery:3,ground,,,R`: worst 3.2 m at 2 km, 0.4 at 8 and 0.2 at 15. The barrel was not watched.
- [ ] Over sky, or over a craft, mouse aim still lays along the line of sight: nothing about the air
      fight changed.
- [x] Designate ground well past the Mk 42's reach, past 23.7 km, and fire. The shell lands as far out
      along that line as it can get rather than a kilometre or two away. Before, on 2026.9.10.5438: 23.3 km
      was laid to land, and 24.2 km fell back to `driving at 24.2 km`, the line of sight, and came down
      short. Headless, a place 35.5 km out is thrown 23.67 km, where the best elevation reaches 23.68 km
      (`GroundLayTests`). **Confirmed on 2026.9.10.5438** with `gunnery:1,ground,,,35000`: `driving a gun
      laid to its longest reach, 23.7 km, 11.3 km short of it at 35.0 km`, and the shell came down 82.2 s
      later 11,289 m short of the place, at 23.7 km, with no exception in KSA's log.
- [ ] The same by hand, with the mouse as well as a designation. The header strip says `Aim point beyond
      reach` and `the gun reaches` names the number, and the designation mark says it under the range.
- [x] Designate ground just inside the longest reach, 22 km out, and fire. The log says `a gun laid to
      land`, not `beyond reach`, and the shell comes down on the place. **Confirmed on 2026.9.10.5438**
      with `gunnery:1,ground,,,22000` on the range-table drag, second-order shells and the centre carried:
      `driving a gun laid to land 22.0 km out`, 64.9 s in the air, down 8.1 m from the place and 7.6 m
      short, where holding the centre still costs about 29 m at that flight time. The log's `burst moved
      119.7 m to where the round is drawn` was the burst carried to the end of its step with the planet's
      29.8 km/s, which is correct: over nine logged bursts that line is 29.8 km/s times how far into the
      step each one struck, and it now reports only what is left after that carry. The lay used to turn the barrel
      along its miss, which near the longest reach moves a lobbed shell's path mostly along itself: on a
      shell with almost no drag nothing past 55 km of a 64.8 km reach could be laid. Headless now, 97% of
      the longest reach lands inside the lethal radius on the range table's drag (22.97 km, 6.9 m) and on
      almost none (`GroundLayTests`). **Flown twice on 2026.9.10.5438 on the almost-airless drag** with
      `gunnery:1,ground,,,60000`: laid to land, 92.4 s in the air, and down 79.8 m from the place, 19.9 m
      long, both times. The lay held the planet's centre still against the gun while the ground carried
      the gun round it, which headlessly on a world spinning like Earth is g·V·t³/6R: 1 m at 15 km, 7 m at
      30, 25 m at 45 and 79–83 m at 60. With the centre carried, the same 60 km shot lands 3.3 and 5.5 m
      off headlessly (`GroundLayTests`).
- [x] **On Mars, where the air is 0.0135 of the reference.** The gun's longest reach there is
      **174.1 km**, and `gunnery:1,ground,,,200000` — the Mars example in `tools/scenario.sh`'s own
      usage block — asks for a shot past it: the lay says `driving a gun laid to its longest reach`
      and throws the shell as far as it goes, landing 25.5 km short of a point it never claimed
      to cover. That example cannot pass by construction, which is worth knowing before reading
      its FAIL as a regression.
- [ ] **Inside that reach the residual grows with flight time, and at 150 km it is outside the
      bar.** `gunnery:1,ground,,,150000` lands **25.3 m** from the place, 25.0 m long, after
      **221.3 s** — against an 11 m lethal radius, so it scores FAIL. The longest Earth shot ever
      flown here is 92 s, and `g·V·t³/6R` on Mars at that flight time is about 459 m, so 25 m is
      roughly 5% of the term the carried centre removes. Not diagnosed further; what it is not is
      new — flown paired with the two fixes below reverted, the same shot lands **25.1 m** (24.9 m
      long, same 221.3 s), so the airless-air and ground-test fixes are no-ops on Mars exactly as
      their code paths predict: Mars has an atmosphere and no ocean, and a shell is always well
      inside a mean radius of the surface.

- [ ] Fire the Mk 42 at 47° with nothing to aim at. The shell comes down about 23.7 km out, as the real
      gun's range table has it, rather than 65 km. `DragCoefficient` is fitted to that: headlessly 23.69 km at
      47.25° in 83.6 s, and 16.1 km straight up against the real 14.8, which one constant cannot match.
- [x] Re-fly the passing drones on the range-table drag. Every first-shell number in 7.1d3 was flown on
      the almost-airless drag, and a lead now has longer to be wrong in. **Confirmed on 2026.9.10.5438**
      with `gunnery`: 4 of 4 drones had a burst inside the 11 m lethal radius, the first on each 6.0–6.2 km
      out after about 10 s of flight and all 5 at 0.0 m, from 28 shells, with no exception in KSA's log.
- [x] The same overhead and far out (`gunnery:3,overhead,...`). A shell to 15.7 km now takes 36–43 s
      rather than 20–23, and the envelope's far edge straight up is near the shell's ceiling. **Seen in game on 2026.9.22.5482** with `gunnery:3,overhead,50,300,1500`: 3 of 3 drones, every burst 0.0 m at 11.2–11.4 km after about 22.7 s.
- [x] Gun shells step second order (`Slug.SecondOrder`). Headlessly at 60 fps a shell 15.7 km out bursts
      1.3 m from its target against 3.8 m first order (`FlownLeadTests`); a CIWS and a Pantsir burst
      should look and score as before. **Seen in game on 2026.9.22.5482**: the CIWS and Pantsir runs above score 0.0 m on every burst.
- [x] The Phalanx still reaches 1486 m and a burst still kills a crossing drone. Its 20 mm round's drag is
      now its mass, calibre and coefficient, 44 times the constant it had: headlessly it takes 2.1 s to
      get there and arrives at under half its muzzle speed, and it lives 2.5 s rather than 2. **Confirmed
      on 2026.9.10.5438** with `KSARMORY_SCENARIO_SAVE="CIWS" gunnery:3,passing,15,200,500`: 3 of 3
      crossing drones had a burst inside the 2.7 m lethal radius, 7 bursts at 0.0 m from 1,550 shells, and
      no exception in KSA's log.
- [x] The Phalanx settles on a head-on drone and fires. It did not: its 20 mm lead stalled 0.1 to 0.15 m
      short of the solver's tolerance on most close geometries, and seeded from last frame's answer failed
      on the frame after every one it solved, so the gun swung 7 degrees between the lead and the target
      and never settled -- 4 shells and no hit against two drones. **Confirmed 2026-09-19** with
      `KSARMORY_SCENARIO_SAVE="CIWS" gunnery:2,head-on,20,300,1`: 9 bursts at 0.0 m, both drones destroyed,
      and one lay jump per drone, onto the lead as it came into reach. No exception in KSA's log. The
      5"/54 on the same solver, `scenario.sh gunnery`: 4 of 4 drones, 5 bursts at 0.0 m beyond 6 km.
- [x] A burst stops when there is nothing left to put it on -- the target gone, or the gun swung off the
      lay. **Confirmed** in the same run: no round left the gun after either kill, where a burst used to
      run on while the mount turned back to rest.
- [x] The pieces a burst breaks off are not engaged. They were: the CIWS chased the pieces of one drone
      for 9 s and about 480 shells. **Confirmed** in the same run: `nothing detected` the moment each drone
      was destroyed, with 7 and 5 pieces still flying.
- [x] The Pantsir's 30 mm reaches 4 km and still hits: 30 times its old drag, about 8.4 s to get there
      at under 300 m/s, and it lives 9 s rather than 6. **Confirmed on 2026.9.10.5438** with
      `KSARMORY_SCENARIO_SAVE="KABOOM" gunnery:2,passing,12,200,1500`: 2 of 2 crossing drones had a burst
      inside the 4 m lethal radius, 4 bursts at 0.0 m about 2 km out from 96 shells, no missile fired, and
      unspent shells expired at 9.0 s after 4.2 km at 261 m/s. No exception in KSA's log.
- [x] A shell over a body with thin air flies further than over Earth. Drag is measured against Earth's
      sea-level air over every body, where it was each body's own sea level. **Confirmed on
      2026.9.10.5438** from Mars, with `KSARMORY_SCENARIO_SYSTEM=Sol KSARMORY_SCENARIO_SITE=Mars,15,-160
      gunnery:1,ground,,,200000`: 2,097 m up the mount read the air as 0.0135 of the reference, which is
      Mars's 0.02 kg/m³ over 1.225 at that height, where each body's own sea level would have read 0.83.
      The lay reached 90.3 km and the shell came down about 86.4 km out after 114.5 s, where Earth's
      reach is 23.7 km and the old reading predicts 31 km. No exception in KSA's log.
- [ ] Fire a shell high with nothing to aim at, on Earth and from Mars. It flies until it lands and never
      vanishes in mid-air: a path that can only end on the ground runs no clock. With a 30 s life, on
      2026.9.10.5438, shells were removed 23.3 km out while still doing 766 m/s; with a two-minute one the
      clock was the gun's reach from Mars, where the shell above landed at 114.5 s of 120, and a 45° shell
      would have been ended about 40 km up. The 312 km shot below flew 307.7 s and came down on the ground;
      a steep one has not been flown.
- [x] From Mars the gun reaches past its two-minute clock. Headlessly on a Mars-sized world the longest reach
      is 173.3 km in 310 s, and a place at 156 km is laid to land 0.2 m from it (`ReachAlongTheGroundTests`);
      following each shell for its 120 s life, the lay stopped at 90.3 km. **Confirmed on 2026.9.10.5438**
      with the shot below: laid to its longest reach, 174.1 km, down after 307.7 s, no exception in KSA's log.
- [x] Beyond reach on a small body the shell lands on the reach it names. From Mars, laid to 90.3 km of a
      place 199.7 km out along the straight line, it came down 3.9 km short of that: the point was 1,457 m
      under the ground, and a shell laid through it meets the ground first. The reach is searched over the
      ground now. Headlessly a place 312 km out is thrown 173.4 km and lands 0.1 m from the place named,
      where along the straight line the point was 3,525 m under and the shell landed 5,063 m from it
      (`ReachAlongTheGroundTests`). **Confirmed on 2026.9.10.5438** with `KSARMORY_SCENARIO_SYSTEM=Sol
      KSARMORY_SCENARIO_SITE=Mars,15,-160 gunnery:1,ground,,,312000`: `driving a gun laid to its longest
      reach, 174.1 km`, and the shell came down 136,997.5 m from the place, which on a sphere of the mount's
      radius is 174.08 km from the mount. On Earth `gunnery:1,ground,,,35000` still lays to 23.7 km and lands
      11,291.7 m short, against 11,289.0 before, and `scenario.sh drop` still lands 0 m from the ring. The
      first search took 215 ms of one frame from Mars, against 69 ms along the straight line with a
      two-minute horizon, and 76 ms on Earth; what it costs the frames after has not been measured.
- [x] Shift-click a craft parked about 10 km out and fire. The log says `driving a gun laid on it 9.7 km
      out` rather than `driving at 9.7 km`, and the shell arrives at the craft. **Confirmed by hand on
      2026.9.10.5438**: laid on it 9.7 km out from a mountainside, struck on contact 11.8 s after it
      left, one part broken off each of twelve pieces. Before the change the same shot drew
      `driving at 9.7 km` and came down on the ground about 8.8 s out, roughly halfway.
      `gunnery:1,craft,,,10000` on BIG BOOM flies it unattended.
- [ ] The burst line of a shell fired at a designated craft says how far from the aim point it went
      off. It did not on the shot above, and why is not known: the shell is handed the craft as its
      target and its aim point, which is what that line reads. **Still true on 2026.9.22.5482**: `gunnery:1,craft` on BIG BOOM logs `detonated on contact` with no distance.
- [ ] Chase a shell onto a hillside. It stops short well before it lands. On a 9.9 km ground shot
      from the mountainside it stopped 29 ms before and held on the burst from 4 m: the countdown
      is the fall to the ground straight below, and the slope ahead is met first.
- [x] `scenario.sh gunnery:3,ground,,,8000` designates the ground 8 km out and passes with the median
      landing inside the 11 m lethal radius. Flown: 4.0–4.8 m short at 8 km and 3.4 m short at 15 km.
      Laid from the mount rather than the muzzle the 8 km shells landed 25 m long, and before the lay
      allowed for the ground turning they were 15 m long at 8 km and 33 m at 15 km.
      `gunnery:1,overhead,30,300,1500` still bursts 0.0 m from the drone.

**Striking what is close**

- [x] A shell strikes a craft nearer than its fuze's 363 m arming distance rather than flying through
      it. Flown on the "BIG BOOM" save with `gunnery:3,craft`: the tank stack 180 m out was struck by
      the first shell at 182 m after 0.22 s, detonated on contact, and destroyed. Before the fix every
      shell in that save passed through and came down on the ground behind.
- [ ] Shoot at a craft beside the mount by hand. It is struck; the mount itself never is.

**Firing and sound**

- [ ] One press is one shell, with one flash and one gunshot, and auto-engage fires at
      40 rpm. The first flight of this version fired a 20-round burst from one press — a minute of
      firing, with the flash and a machine-gun loop held open the whole time. **Seen in game on 2026.9.22.5482**: four bridge presses 4 s apart, four shells; one flash each; auto-engage 1.45–1.57 s apart over 28 shots. The gunshot has not been listened to.
- [x] The flash shows at all. A one-round burst closes inside the step it opens, so the flash is held
      for 0.12 s after each shot rather than for as long as a burst is open. If nothing appears, that
      hold is too short for the emitter to spawn anything. **Seen in game on 2026.9.22.5482**: caught at 0.05x, a flash at the muzzle, and again after twenty-odd separate shots.
- [ ] No machine-gun rattle. A gun with a gunshot and no loop of its own gets no loop, rather than the
      Phalanx's.
- [ ] A shell's burst is KSA's `SmallFire`, and sounds like it. The shell carries no burst sound of its
      own any more.
- [ ] If a sound is silent, grep `KSArmory.log` for `does not resolve`.
- [x] **A spent launcher's lock cue stands down while its rounds fly.** Chasing a MIRV's warheads after
      the salvo used to bracket the target in red with `out of rounds` under it. **Seen in game on
      2026.10.13.5602**, a LowTWR shot with the view held behind a falling warhead and the target in
      frame: the target's own mark and `impact T+2:29`, and no bracket. It comes back once nothing
      is in the air, and is untouched for a gun, whose magazine is always empty.
- [x] **Stacked targeting rings do not compound into a glow** (`076a9ef7`). **Seen in game on
      2026.10.13.5602**: three targets 4 km apart, their rings and divert outlines crossing, from high
      above and down to impact -- thin lines throughout, nothing blooming where they overlap. Three
      targets rather than the six seen from orbit when it was reported.
- [ ] With shells committed and the chase camera riding one, the lock cue's `salvo committed` sits
      under its bracket and the chase's range beside the target, not on top of each other. Both
      were written to the right of the target at one height.
- [ ] The CIWS and the Pantsir sound and flash as they did. Neither names a sound, so both still get
      the shared recording retuned to their rate, and their bursts hold the flash open as before.

**Still true from the first version**

- [ ] The colliders are declared at the modelled pose, so a raised barrel collides where it is not.
- [ ] The mass is the real mount's, **61.4 tonnes**, three times the first version's guess. A 3 m
      stack under it may now sag or break where it held before.
- [ ] It engages at range: `MaxRange` 15.7 km against the CIWS's 1.5, shells 36–43 seconds out at
      the far end, so the track has to survive far longer than any gun here has needed.
- [x] The mount declares four subparts now, not twenty-four: the shell subparts are gone and a shell
      is an instance of its `BodyModel`. A save written before loads only after
      `./tools/repair-saves.py --fix`; without it the game closes on load.
- [x] A shell in the air when its mount is destroyed keeps its body and flies on.

### 7.1d4 The M197 chin turret — it lays all round and hits a drone; the moving parts not looked at

Mallikas's model, split into a fixed ring, a traversing yoke, the gun, the actuators' cylinders and
rods, the belt and the barrels. Headless gates green: `checkmesh.py --near-max 0` clean (after dropping the belt's
buried end cap and one interior face in the yoke), `validate-parts.py` holding every pivot and the
three muzzles, `ActuatorLinkageTests` and the traverse-limit tests.

- [ ] It renders painted, hanging under the host with the barrels forward. Seen on 2026.9.22.5482 on the `M197 TEST` save, which carries it on the side of a rocket: painted gunmetal, barrels along the host. Not yet seen under a nose.
- [ ] It surface-attaches under a nose and is greyed out on an empty editor, as a store is.
- [x] The yoke traverses and stops at ±110° until its travel map is swept, then at whatever its craft allows — all the way round on the side of a rocket. The log's `travel map:` line says which, and what the sweep cost. **Seen in game on 2026.9.22.5482**: `travel map: M197 chin turret on NewRocket_1 traverses all the way round`, and it laid on points north, south, east and west in about a second each.
- [x] A gun whose line of fire meets its own craft does not fire through it; the Mk 42 on a deck and the CIWS on a stack get the same map. **Seen in game on 2026.9.22.5482**, once the line of fire ran the craft's whole length rather than 30 m past the muzzle: on a 134 m test hull the fantail Phalanx's `travel map:` line reads `line of fire tested 138 m past the muzzle, floor raised most to 25 deg at bearing 175` and the forward Mk 42's `35 deg at bearing 175`, and the Phalanx was watched refusing to fire through the superstructure. At 30 m neither saw the hangar 36 m away or the mack at 60.
- [ ] A craft breaking up is swept once it settles, with no hitch in the frame budget's `travel` entry.
- [ ] Each cylinder turns on its top pin and its rod slides out as the gun depresses, staying on the
      gun's pin from -10 to +50.
- [ ] The belt turns 10° at 50° of depression.
- [ ] The barrels spin up as it fires, run down over about a second after, and stay in the gun.
- [ ] At 50° of depression the back of the gun rises about 5 cm into the ring; decide whether that shows.
- [ ] The loop plays while firing with no click at its seam, and the tail plays when it stops.
- [x] The sight sees targets under and ahead of the host, and the gun hits a drone. **Seen in game on 2026.9.22.5482**: `gunnery:2,passing,15,150,300` on `M197 TEST`, 2 of 2 drones and 5 bursts at 0.0 m, once the scenario brought them in where the sight looks -- on the fixed bearing it saw nothing. Targets under the host not tried.

### 7.1d5 The Zuni pods

Unguided rockets: a `Slug` with a motor, released like a bomb. The flight is tested headlessly
(`UnguidedRocketTests`: 716 m/s at burnout through sea-level air, pushed along its tube off a craft
sliding sideways). Flown 2026-10-22 in the `ZUNI TEST` save: both pods under a weapons pylon on a
rocket standing on the pad, firing level; the owner confirmed what is ticked below.

- [x] Both pods appear under Weapons, click into the weapons pylon, and render painted with the rockets
  seated.
- [x] The fins ride folded and swing out on their hinges as the tube lets go of them, never resized and never
  appearing. **Seen in game on 2026-12-26** at 0.005x: a LAU-10's rocket, folded behind the nozzle, half open, open;
  the six-round pod the same, and its rocket went on opening after its launcher was removed mid-swing. The Pantsir's
  missile: the sustainer's four panels lay folded as they cleared the canister and opened first, then the booster's
  creased tail plates; both whole 15 s into a 16.6 km shot.
- [x] Each 57E6 canister's cover is blown off whole as its missile leaves, tumbles clear, lands and stays, and
  a reload shuts the canister again. **Seen in game on 2026-12-26** at 0.005x and 0.03x: the cover left whole ahead
  of the missile, drifted aside turning over, the missile passed it, and its canister was left open and dark; all
  twelve open when empty, all twelve shut after the reload. Six fired and the truck then removed: all six came to
  rest, 5.9-6.2 s after launch. Loading a save took away the ones lying about and those in the air. One lay flush on
  the concrete; one on gravel stood a little off the drawn ground, and three on grass were not to be seen, because
  KSA draws those surfaces up to 12.5 cm off the ground it collides with (`docs/KSA-TERRAIN.md`).
- [x] FIRE releases one rocket a press with nothing locked, from each tube in turn, and the plume, smoke
  and motor sound run for the burn.
- [ ] The sight draws its ring where a rocket fired now lands, and a rocket lands in it — level (owner:
  yes), in a dive, and off a craft moving across the pod's axis (not flown).
- [ ] A rocket bursts on the ground (yes: all ten, about 300 m out a second after release, on the
  ground round the pad) and on a craft it strikes (not flown).
- [x] The pod gets lighter by 48.5 kg per rocket fired.

### 7.1f Releasing a bomb

**Reported not working in flight**, with no detail yet, so nothing here is a diagnosis.

The Mk 82 rack this was first reported against now ships in `KSArmory-example-mod` rather than
here, which changes nothing about the fault: every piece of the release path — `Slug`,
`Ksa/GroundTest.cs`, `Ksa/BombSightOverlay.cs` — is still this mod's, and the **B61** exercises
all of it (now on its own ejector, `KSArmory_Prefab_B61`; the B61 rack is hidden and kept for saves). Run it against that. Doing it against the example pack as well answers a second question
for free, which is whether a registered weapon behaves like a compiled-in one.

Two things shipped together and either could be it: `feat(rounds): drop a bomb` and
`feat(rounds): show where a bomb would land`. They fail in different places — one is a round that
never leaves or never arrives, the other is a ring in the wrong place over a round that is fine.

What to record next time, in this order, because each answers a different half:

- [x] Does the rack **release** at all? The trigger fires without a lock and auto-engage refuses
      it outright and says why, so the panel's *Holding fire* line is the first thing to read. **Seen in game on 2026.9.22.5482**: `scenario.sh drop` releases at 1001 m.
- [ ] Does the bomb **fall away from the aircraft**, nose-down, rather than sideways or through it?
- [x] Does it **burst on the ground** rather than passing through? `HitsTerrain` is set for this
      round and the Mk 21 reentry vehicle, so it is nearly the only thing exercising
      `Ksa/GroundTest.cs`. **Seen in game on 2026.9.22.5482**: the same drop comes down 36.3 s after release and bursts.
- [x] Does the **ring** sit where it lands? A ring in the wrong place with a bomb that arrives
      correctly is the sight; a bomb that goes nowhere near the ring is the round. **Seen in game on 2026.9.22.5482**: 0 m from the ring and 0 m from a flight off the release state.
- [x] The ring allows for the planet's turn. `BombSight` flies the fall against where the ground has
      carried the release round the centre, reads the terrain where the round is in that turning frame,
      and puts the ring on the ground that will be under the landing: headlessly a 5 km drop at 250 m/s
      over the equator and 150 m ridges lands 0.6–0.7 m from the ring, where holding the planet still put
      it 36.5 m off heading east and 16.4 m heading north, and reading the terrain at the carried point
      26.7 and 190.6 m (`BombSightSpinTests`). **Confirmed on 2026.9.10.5438** with
      `./tools/scenario.sh drop`: released at 1001 m, down 36.3 s later 0 m from the ring (E 0, N 0) and
      0 m from a flight off the release state, with no exception in KSA's log. Reading the terrain at the
      carried point, the same scenario had landed 16 m off, almost all of it height. That release is
      near vertical over KSC and a kilometre up, so the turn it exercises is small: a long level drop at
      the equator has not been flown.
- [ ] Designate a point, fly level, and release with the ring on it. The bomb lands within tens of
      metres of it, with the `detonated on the ground, N m from the aim point` line to say how far.
      Hundreds of metres off is the tail kit; `./tools/scenario.sh drop` flies the same release
      unattended and says which of the sight, the release and the fall the miss belongs to. **Flown on 2026.9.22.5482** climbing rather than level: `drop:3000,70,guided`, 20 deg above the horizon, landed 0.0 m from the aim point.
- [ ] The log line for the release, and the whole `KSArmory.log`.
- [x] The **pipper goes out when the store is released** — the arc from the craft and the ring
      under it, both. It answers "where would one released now land", and once the rack is empty
      there is none: `TryNextReleaseEcl` refused to fall back to tube 0, which had left the sight
      drawn for the rest of the flight. **Confirmed in game on 2026.9.10.5438.**

### 7.1f2 Designating after the store has gone

**The main path is confirmed in game on 2026.9.10.5438** — a store retargeted mid-fall changes
course and arrives, and both rings and the line under the trigger read correctly. What is still
unflown is everything below the first four boxes: the refusals, the horizon and what it costs.

- [x] With a store falling, shift-click the ground. `KSArmory.log` reads
      `round 1 now steering at <place> - inside the kit's reach (... m to walk, ... m of authority
      over ... s of fall)`, and the store visibly changes course.
- [x] It arrives at the new place rather than the old one, with the
      `detonated on the ground, N m from the aim point` line to say how far.
- [ ] Shift-click **again**, somewhere else, while it is still falling. It goes to the second place:
      nothing latches the first.
- [x] The two rings are drawn on the ground — the landing, and the blue-white circle around it that
      is how far it can still be walked. The circle **shrinks** as it falls, fast.
- [x] Click well outside the circle: `./tools/scenario.sh drop:6000,30,guided,,,20@9000`. **Flown
      on 2026.9.10.5438** — warned before anything happened (`7.00 km beyond the kit's reach - it
      will steer at it and fall short`), steered anyway, and landed short rather than ignoring the
      click.

      Scored on whether the ring told the truth rather than on arriving, because a target the kit
      cannot reach can never pass a 30 m bar and a run that can only fail teaches everyone to skip
      this file. `PASS the reach held as a floor: walked 2684 m of the 1985 m the ring claimed
      (1.35x)`. **That is the only in-game evidence for `TailKitReach.SettlingMargin`**, which is
      otherwise measured against a smooth sphere with no terrain — and it is the direction that
      matters: a ring promising a walk the kit cannot fly is the one way the instrument is worse
      than none. Reproduces at 2,705 m on earlier code, so the margin is not noise.
- [x] The line under the trigger reads `Store in the air: N s to go, can still be walked ...`, and
      agrees with the ring. The two are one answer, so a disagreement is a bug rather than a rounding.
- [x] Clearing the designation does **not** turn the falling store back into an unguided one. **Flown on 2026.9.22.5482**: `drop:6000,30,guided,,,20@clear`, landed 0.1 m from the aim it already had.
- [ ] A release above about 15 km draws no circle at all and says nothing false — the probes are
      bounded by the pipper's own `BombSight.MaxSteps` horizon. **Not reachable by the scenario**: `drop:16000,30,guided` climbs past 15.6 km and fails with `the sight had no solution to designate`, so nothing is released.
- [x] **Warp, flown across the range on 2026.9.10.5438.** Identical releases every time — 6,001 m,
      275 m/s, 48 deg above the horizon, ejected 4.0 m/s at 50 deg to the rack — so what differs is
      the warp and nothing else.

      | run | before the fixes | after |
      | --- | --- | --- |
      | `,,auto` | taken out of the world 1.9 s after release, at 8x | **0 m from the ring** |
      | `,,100` | — | **0 m** |
      | `,,400` | 2,776 m off (8 s allowance) | **0 m** (30 s) |
      | `,,800` | still falling at the 180 s budget | **0 m** |

      Three separate faults, and the range is what separated them: KSA refusing a speed change
      during its own warp-to-a-time (deletion), the policy calibrating a frame *rate* off the 3.2 s
      hitch a speed change costs (world stuck at 1x), and the integration clamp discarding whatever
      part of a frame the store could not take (the misses). Only the first was the reported bug.

- [x] **What it costs a frame**, read off `FrameBudget` under `KSARMORY_SCENARIO_VERBOSE=1` while a
      store fell. The rings were **1.96 ms mean** of a 16.7 ms budget — and the flights were not the
      problem: `store reach` (the draw) was 1.52 of it, re-draping 96 terrain lookups every frame
      for a ring that does not move, against `reach solve` at 0.28. Draping once per solve and
      spreading the three flights over three ticks: **0.33 ms mean, worst lump 7.7 → 2-4.5 ms.**
      About 2% of a frame.

- [ ] **By hand, raising warp through KSA's own control** rather than by a scripted jump. The
      scenario sets a speed in one call, which is a harsher input than stepping through warp levels,
      and the hitch it produces is what `MaxPlausibleFrameSeconds` exists for. Stepping up may never
      produce one — untested either way.
- [ ] And a store's **body** is still drawn if `AbandonFlight` ever does fire, not just its tracer.
      That call hides every body on the launcher when nothing survives, which over a survivor would
      hide the survivor. Unreachable from the scenarios now that nothing abandons.
- [x] The burst effects sit where the store landed: **1.5 m at 400x, 31.6 m at 800x**, scaling with
      how far into the frame the burst falls and bounded by the in-air clamp — so tens of metres,
      inside a 490 m lethal radius. Measured by the `burst drawn ... from the ground it reached`
      line, added because a cloud kilometres from the mark looked like an effects fault and was the
      landing being wrong.

### 7.1f3 How long a nuclear burst is watched

**Flown on 2026.9.10.5438.** The chase held a flat 3 s on every burst, which over a cloud that
rises for 38 s and stands for 40 showed about a twenty-fifth of it and took the camera away
mid-event. It is now sized by the charge, the same way `ChaseView.StopShortMetres` already sizes
the stand-off.

- [x] `./tools/scenario.sh drop:6000,30,guided` logs `holding on the burst for 38 s` and then
      `released the main view`. The hand-back had never appeared in a run before: the harness waited
      6 s after the burst and closed the game a sixth of the way into the hold, so the part most
      worth checking never happened. That wait is sized off the hold now.
- [x] `./tools/scenario.sh drop:6000,30,guided,20` — the launching craft destroyed 20 s into the
      fall. The store still landed **0 m from the ring**, the hold ran its full 38 s with no craft in
      existence, and the view came back. The burst is anchored to the ground rather than to the
      launcher (`RoundFollowable.HoldAgainst`), which is what makes that work.
- [ ] **Right-drag and the wheel during the hold.** Wired and unexercised: an unattended run has no
      mouse, so only a person can say whether looking around a mushroom cloud feels right. Without
      it a 38 s hold is a frozen stare, which is why the two changes ship together.
- [ ] A conventional burst still holds 3 s — a cannon putting one round into a drone must not take
      the view away for the next one.

### 7.1f3a The cloud played back from a simulation

`docs/BURST-FILMS.md`. Looked at on 2026.12.16.6121 through the bridge's bursts, at 1280 × 720 on an RTX 3060.

- [x] It draws at 0.3 kt, 20 kt and 5 Mt, on the ground and 600 m up, over desert, a coast and the sea, by day
      with the sun at 14° and at night, and two bursts stand in one picture.
- [x] It costs less than the shader's own cloud from the same view: **1.7 ms against 3.8**, and 3.6 against 4.0
      filling the screen.
- [x] It flickers less at 0.02x: 0.17 levels a frame on bright pixels against 0.50.
- [x] A B61 dropped from 3 km (`drop:3000,30` with the clouds and the chase on): the chase cut to its observer 3.7 km
      out and held fireball, cap and stem in frame for the 57 s it watches.
- [x] The films are on the card while the save loads, 21 ms, and not on the frame of the flash.
- [ ] The Mk 21s and a pack's nuclear weapon, fired rather than set off by the bridge.
- [x] A save with no nuclear weapon in it (`5inch_gun`) loads none of the films.
- [ ] An 8 GB card, and Linux.
- [x] **Clouds from a simulation** off gives the older cloud, and back on the new one, with a burst standing. Set
      through the bridge; the tick box itself has not been clicked.

### 7.1f3b A nuclear burst under water

`docs/BURST-FILMS.md`, *Under water*. Looked at on 2026.12.16.6121 at 1280 × 720 on an RTX 3060, off 28.4 N, 80 W and in
the open Atlantic and Indian oceans.

- [x] 23 kt 27 m down: the white disc, the dome of mist, a hollow column, its crown, and the surge it falls into, with
      the swell running out ahead. 0.3 kt 10 m down is the same shape, smaller and quicker.
- [x] 9 kt 150 m down: a dome with no column, plumes through it from about 7 s, and a low surge.
- [x] At night the flash lights the water and the foot of the column. With the sun at 15° under an overcast it is lit
      from behind.
- [x] **2.8 ms** a frame for the whole pass, 0.22 of it the sea. A burst on land is as it was.
- [x] A B61 with **Burst depth** at 27 m and 23 kt, dropped from an F-16 at 1.5 km: it sank and went off 27 m down in
      48 m of water, about 4 s after going in, and the front dented and shoved the jet as it passed.
- [x] The chase's observer holds on the water while the bomb sinks, then on the burst for 57 s.
- [x] A rocket on the seabed 2.5 km from 23 kt lost a part to the shock through the water, 1.7 s after the burst.
- [ ] **Burst depth (m)** on the Tuning tab, moved by hand. Every drop here set it through the bridge.
- [ ] A bomb steered onto a place in the sea, and one that reaches the seabed before its depth.
- [ ] A floating ship, which takes the worse of the shock through the water and the blast over it.
- [ ] A deep burst dropped rather than set off by the bridge, and a burst off any other body's sea.
- [ ] How it sounds. The test game is muted.

### 7.1f4 The cloud drawn by this mod's own shader, and the burst where there is no air

**Flown on 2026.9.10.5438.** The column is no longer walked with smoke pens: `Ksa/CloudPass.cs`
dispatches a compute shader inside KSA's own frame, prefixed onto `SunbloomRenderer.Render`. That
is the fifth place this mod patches the game and the first in the renderer. On a body with no air
there is no column at all, and `Ksa/BurstEjecta.cs` throws ground instead.

- [x] A B61 burst on Earth grows a raymarched column, lit by KSA's own atmosphere — no uniform
      buffer and no vendored shader code, because the global descriptor set already carried the
      LUTs and `global.lighting`.
- [x] It costs less than the pens it replaced: about **3 ms** against 6–8, read off KSA's own GPU
      profiler through `Ksa/CloudPassCost.cs`, from the pinned pose `Ksa/CloudWatch.cs` sets.
      A `noshader` control run is what says the number is the pass and not the scene.
- [x] **Luna.** `KSARMORY_SCENARIO_SITE=Luna,0,0 KSARMORY_SCENARIO_SYSTEM=Sol` with
      `KSARMORY_SCENARIO_CLOUDS=1`: the store lands in 5.2 s, the dust dome draws, and four
      captures land at 0.10/0.30/0.60/0.95 of a **16.4 s** watch that no longer drifts.
- [x] **And at a yield that is not the B61's.** `KSARMORY_SCENARIO_TWOCLOUDS=100` sets the second
      burst off at a hundred times the store's charge, so one run carries both. Flown on Luna: a
      0.3 kt dome 218 m across beside a 30 kt one at 1378 m, which is the 6.3x that `W^0.4` asks
      for over a hundredfold yield. The drawing had only ever been looked at at 0.3 kt; the
      arithmetic was already tested from 0.3 to 1000.
- [x] Three bugs that only an airless body could show, each flown before and after — a body with no
      atmosphere reading as Earth sea-level air, rounds on the Moon ground-tested against Earth,
      and the two halves of one burst disagreeing about whether it threw anything. The Earth drop
      still lands 0 m from the ring, which is what says none of it reached the scored path.

Not exercised, and the first two are the ones to believe least:

- [x] **The base surge and the fade, which were modelled and undrawn.** `MushroomCloud` computes
      `SurgeRadius`, `SurgeHeight` and `Fade` every frame, and the fade folds into the strength
      float already being sent: at 72 s the sky shows through a dissolving cap rather than a solid
      silhouette. **The surge is drawn by the raymarch now**, as the stem's foot flaring to three
      and a half times its width at the ground. It was a particle collar for a while and that was
      taken out: KSA draws particles after its weather clouds and never tests them against them,
      so the collar sat on top of a cloud deck the column had correctly gone behind — and at
      300 kt its kilometre-wide volumes came out black. `SurgeRadius` and `SurgeHeight` are still
      computed and tested, and drive nothing drawn; they are the obvious thing to drive the foot
      with, since the push constant already carries the age and the cap radius they are fractions
      of.

- [x] **`StemTop` — looked at and deliberately not done.** The shader stops the stem at the cap's
      CENTRE rather than at `StemTop`, which is `min(climb, StemCeiling(capCentre, capRadius))`.
      Both terms it needs are in the push constant, so it is derivable without the uniform buffer
      that was supposed to gate it — but `StemCeiling` is `capCentre - capRadius * Oblate * 0.7`
      with `Oblate` private, so drawing it means copying two geometry constants into GLSL. That is
      the duplication CLAUDE.md warns drifts, and what it buys is the stem ending at the cap's
      underside instead of its centre: both inside the cap, and the taper already widens into the
      underside there. Not worth a constant in two places.

- [x] **More than one cloud, and coincident bursts that are one.** The pass draws every standing
      cloud, one dispatch each, far to near so the nearest composites last, with a compute-write to
      compute-read barrier between them — `KSA.Rendering.BarrierBatch`, which is public, so this
      needs no uniform buffer and no reflection. An earlier reading that no barrier existed came
      from grepping `CommandBuffer` for one; it lives on its own type.

      And a burst landing inside a standing cloud's own fireball is **added to that cloud** rather
      than starting another. A bus's six warheads land about 9 mm apart: six dispatches would march
      the same pixels six times for six coincident clouds at six times the density, where six 20 kt
      bursts at one point is one 120 kt burst.

      Flown on 2026.9.10.5438 with `KSARMORY_SCENARIO_TWOCLOUDS=1`: two bursts 1 km apart both draw
      and composite, 5.3 ms for one against 8.6 for two; at 34.4 m the second merges — `inside its
      72 m fireball, so it is that one -- now 0.60 kt`.

- [x] **An atmosphere that is not Earth's.** Flown on Mars, where the air is 0.011–0.0135 of the
      reference: the column draws with the right shape, and the sky, horizon and terrain around it
      are lit by Mars's own LUTs rather than by Earth's. The thin atmosphere is no longer the
      untried case.
- [x] **The night side is dark, and the sun's elevation is logged beside every capture.** The sun
      term is the cloud's own optical depth toward the sun, which is self-shadowing: nothing asked
      whether the planet was in the way, so a column over pitch-black Martian ground stood there
      brightly and directionally lit. Flown at both ends on 2026.9.10.5438 — sun 27.4 deg up, the
      daylight cloud unchanged; sun 48.3 deg below, dark.

      **Done geometrically rather than through the transmittance LUT, and that is the finding.**
      `GetAerialPerspectiveForObjectInAtmosphere` hands back a `sunToObjectTransmittance` that is
      this and a sunset reddening too, and Core's own `Clouds/RaymarchCloud.comp` lights its clouds
      with exactly it. Fed the radii reachable from the global lighting block it comes back near
      zero **in broad daylight with the sun measured at 27 degrees up**, which took the cloud to a
      black silhouette at every gain tried. Core passes `topRadius`, `bottomRadius` and
      `planetRadius` out of its atmosphere UBO, which this shader does not bind; something in that
      parameterisation disagrees and was not worth being wrong about. The geometric gate needs no
      radii, no UBO and no LUT, and is identically 1 wherever the sun is up, so it cannot cost the
      daylight case anything.

- [x] **The sun's own colour and whether it has set, from the engine.** `global.lighting` carries
      an `occlusionColor`, documented in Core's `Global.glsl` as "the transmittance of the sun color
      through the atmosphere", and every one of Core's mesh shaders multiplies its sun by exactly
      it. So the terminator and the sunset reddening are one term and need no radii, no atmosphere
      UBO and no LUT call — which is what two earlier attempts went looking for.
      `GetAerialPerspectiveForObjectInAtmosphere`'s `sunToObjectTransmittance` is the same quantity
      per-object and better still, and remains unusable here: fed the radii reachable from the
      global block it returns near zero in broad daylight with the sun 27 degrees up. Flown at both
      ends on 2026.9.10.5438 — daylight unchanged, Mars at 48 deg below the horizon dark.

- [x] **What a burst does besides standing there: the flash, the wave, the bang.** All flown on
      2026.9.10.5438 through `KSARMORY_SCENARIO_CLOUDS=1`.

      The **whiteout** is written by the compute shader, not by an ImGui overlay, and that is the
      finding rather than a preference: KSA wraps its entire UI pass in `if (DrawUI)`, and both F2
      and `ScreenshotCapture` clear it — so painted there it vanished from every screenshot the
      harness took, and would have vanished for any player with the HUD hidden. It is driven by the
      fireball's **rise** rather than its brightness, with recovery always running: taken off the
      brightness it held for the ball's whole 1.9 s burn, which is a stuck screen rather than an
      eye adjusting. `Ksa/BurstFlash.cs` is the model; nothing in it draws.

      **It is white only where it clips.** A veil of one colour is what every pixel overexposed
      looks like; a real glare is dimmer off the source, stops clipping there, and shows the light
      itself — a fireball of a few thousand kelvin yellowed by kilometres of air. So the shader
      falls it off with the angle from the burst and warms it both there and as the flash dies. The
      levels are measured rather than assumed: bands written through KSA's whole post chain came out
      0.25 → 130, 1.0 → 240 and everything from 1.25 → 255, where the shader had claimed one was a
      mid grey. At that claim's level of 9 the glare was seven times the clip and every corner read
      255; flown at the measured one, 255 over the burst and (232, 212, 176) in the corners. **That
      read as a weak flash**, reported from play: a see-through gold at the peak rather than a view
      burned out. So the peak is driven past the clip again, 2.6 at the edge and 97% opaque, and
      only the recovery drops under it — which is where the colour now shows. Flown through the bridge
      from a paused burst: burned out white at the instant, a gold veil round a white core at 0.34 s,
      then the orange ball and its halo.

      **And a halo round the ball that lasts as long as it burns.** The whiteout is an eye
      overwhelmed, so it follows the rise and recovers in about a second — while the ball is still
      orange in frame. Light scattering round a bright source lasts exactly as long as the source is
      bright, so `BurstFlash.Glare` is its apparent brightness held at level, in its own colour, and
      the shader lays it on the core only. Flown at 0.3 kt: a warm glow round the cap at 3.8 s,
      glow 32, and none at 11.4 s, when the ball has gone out.

      **There is no blast wave, and the burst carries no `<ExplosionVolume>` at all.** KSA's trail
      renderer, which draws explosion volumes, raymarches into the same low-resolution images the
      weather clouds do, and those are what this pass reads as weather — so the burst's own fireball
      and shock volumes occluded the cloud they sat in, in low-resolution blocks at the fireball's
      edge. The shell's patchy tail was also the white streaks across the sky at 3.8 s. Flown with
      both taken out: the blocks and the streaks gone, at 1.3 s and 3.8 s.

      **A save load clears them.** The clouds, the burned ground, the flash and a bang still on its
      way belonged to the world replaced, and stood in the new one. Checked through the bridge: one
      cloud standing, the save loaded, none.

      The **bang arrives late**, at 343 m/s from the burst, anchored to the ground it happened over
      rather than to the launching craft or to a bare ecliptic point. Silent where there is no air,
      which is the one case a sound of this kind must get right.

- [x] **Three things that separate a drawn cloud from a photographed one**, flown the same day.

      **Shear.** The wind above the cloud used to be one vector, so the column leaned in a single
      flat plane the whole way up. Real wind veers as well as strengthens — the Ekman spiral near
      the ground, the thermal wind above it, twenty to sixty degrees over a column this tall — so
      the lean turns with height and the cloud corkscrews. Free: the axis is the local vertical and
      the downwind is already perpendicular to it.

      **Fallout streamers**, hung off the cap's own field rather than off a plane under it. Hung
      off a plane they *detach*: erosion cuts the cap's real underside well inside the torus's
      analytic one, so the strands begin in clear air with a visible gap over them, and the parts
      of the rim the noise has eaten go on shedding from nothing. Reported from looking at it, and
      fixed by measuring the drop from the cap's own middle so the two overlap. 1.49 to 2.06 ms.

      **The ground burns**, out to `Warhead.LethalRadius` — the radius the panel, the overlay and
      the blast sweep already describe the weapon by, so the stain is not a fourth number. Screen
      space off the depth the march already clips against, so it follows the terrain with nothing
      placed in the world; desaturated before it is darkened, because a multiply leaves grass green
      and merely dimmer, which reads as shadow. 2.06 to 2.08 ms: almost every pixel leaves on one
      comparison.

      **It lasts exactly as long as the pass is dispatched, which is as long as the cloud stands —
      about 78 s.** A mark that outlives the cloud is a decal on the hillside, which is
      `docs/DAMAGE-DECALS.md` and is not built.

      **Both closed the same day, and without a decal.** A mark is no longer the cloud's business:
      `NuclearClouds` keeps a third body-fixed list that outlives both the column and the fireball,
      and `CloudPass` sends it ahead of the clouds so a column composites over ground already
      burned. The shader takes either half alone, so an airless burst — which grows no column at
      all — burns ground for the first time.

      It costs a full-screen dispatch per mark for the rest of the session, which is why the list
      is bounded at **four** where the clouds are at eight: a cloud expires and that list drains
      itself, and this one never does. The oldest is dropped. Marks merge on the rule the clouds
      merge on, so a bus's six warheads make one stain rather than six mixes of the same ash onto
      the same pixels.

      Flown three ways. On Earth the cloud count goes 1 to 0 at 78 s with the mark still at 1, and
      the capture past the column's whole life shows burned ground under an empty sky. With
      `TWOCLOUDS=1` two marks stand a kilometre apart, each with its own edge and neither
      compounding into the other — `TWOCLOUDS=100` does **not** test that, because a 30 kt burst's
      lethal radius is 2.3 km and swallows the 0.3 kt one 1 km away, which is the merge working.
      On **Luna** the pass goes from 0.04 to 0.13 ms and a mark stands on ground no column ever
      covered.

      **In vacuum the mark is how far the radiation reaches, not a blast law.**
      `Warhead.LethalRadius` is overpressure from a shock a vacuum does not carry, and borrowed there
      it drew a 220 m burst under a 493 m mark with `CloudWatch` standing inside it.
      `AirlessBurst.ScorchRadius` is the inverse square of an unabsorbed pulse instead — the square
      root of the yield rather than the cube root — at a fluence that is chosen, not measured,
      because nobody has burned regolith this way. And no plume: nothing lifted anything and no wind
      would carry it. Flown on Luna: 264 m, a round patch just past the 218 m of thrown ground.

      **The bound has been reached.** `MaxScorches` is twelve and the oldest is dropped; sixteen
      0.3 kt bursts through the bridge on 2026-09-23 held the count at twelve with the first row of
      marks gone. `docs/NUCLEAR-NEXT.md` has the flight.

- [x] **All three re-flown at a yield and on a body neither was written against**, same day.

      `KSARMORY_SCENARIO_TWOCLOUDS=100` puts a 0.3 kt burst beside a 30 kt one in one frame, which
      is the check the shear and the streamers most needed: `VeerRadians` is a fixed angle and
      `FalloutReach` a fraction of the radius, so neither had been seen at a cloud of another size.
      Both read correctly at both. Two clouds cost **2.50 ms** against 2.08 for one, so the barrier
      path is sub-linear — and the two scorch marks **merge into one patch of ash rather than
      compounding toward black**, which the desaturate-then-darken form was reasoned to do and had
      never been looked at.

      On Luna the pass falls to **0.04 ms** over 296 frames: the flash-only dispatch returns at the
      cloud guard before reaching the scorch block, the ejecta still arc and land, and nothing the
      airless path does was disturbed by a block added ahead of it in `main()`.

- [x] **Warp and pause.** Flown on 2026.9.10.5438, and what took so long was two instruments
      rather than any doubt about the behaviour.

      The capture ages were **wall clock** and the burst is on simulated time, so a warped run
      photographed a different cloud from the one it was being compared with; they are the burst's
      own age now, which is the same number at 1x and the right one everywhere else. And the linger
      ended on wall clock, so a warped run sat out eighty seconds after photographing everything.
      `KSARMORY_SCENARIO_CLOUDWARP=<n>` then holds a speed through the linger, which the drop's own
      warp argument cannot: that one is handed back the instant the store lands, deliberately,
      because the hand-back should not be watched at speed.

      **Zero needed a call of its own.** `KsaWorld.SetSimulationSpeed` refuses anything at or below
      zero and clamps to `SlowestSimSpeed`, so asking for a pause as a speed left the world at 1x
      while the run reported it had asked for one — flown, and it is why `SetPaused` exists. A
      caller wanting a slow world and one wanting a stopped world want different things.

      At **20x** the captures land at the same seven cloud ages as the 1x run, sun elevations
      agreeing to a tenth of a degree, in 4.2 s of wall clock against 84. **Paused**, the burst
      holds at 0.0 s across 86 s of wall clock with the cloud and the mark both still standing and
      the pass still drawing.

- [x] **KSA's weather clouds hide the burst behind them.** They write no depth — they are
      raymarched into images of their own and composited into the scene colour — so the depth under
      a cloud says "ground", and everything this pass drew off it was drawn in front of every cloud:
      the column over a deck it was behind, and at 300 kt the ground mark as a flat grey disc across
      the tops of the clouds. `CloudPass` now binds the cloud renderer's own low-resolution colour
      and distance, reached through one verified reflected field, and treats each pixel's cloud as a
      thin sheet: what lies behind it is seen through its transmittance, and a mark is dimmed by it.
      With clouds switched off there is no renderer, stand-ins are bound, and a flag says so.

      **Faded in behind the weather's distance, not cut at it.** The renderer gives one averaged
      distance a pixel and it moves a little every frame, so a hard cut flipped a burst inside a
      deck's depth between in front and behind — reported from play as weather flickering through
      the cloud. A band centred on the distance was worse: it counted the back of a burst standing
      before a deck as behind it, and the burst went see-through. Three versions captured on one
      frozen instant through the bridge showed the centred band washing out the cap and the band
      starting at the distance not. **The flicker itself was never reproduced**: paused, all three
      are equally steady, and with the world running and the camera held, eight consecutive frames
      of the hard cut against the fade came out at 15,582 pixels over 4 of noise against 4,743 in
      one round and 5,190 against 5,435 in the next -- the scene's own motion is as large as any
      difference. A capture from play, with the Capture for Claude button, is what would settle it.

      **The images are not only weather.** Explosion volumes and exhaust trails are raymarched into
      them too, which is right for a trail in front of the cloud and wrong for anything the burst
      itself adds — see the blast-wave note above.

      Flown at 300 kt from above a deck: the grey disc gone from the cloud tops, and the stem running
      down behind the deck while the cap stands above it. **And from under one**, at
      `KSARMORY_SCENARIO_WATCHELEV=2`: the cap shows only through the deck's holes, and the stem
      stands below its base.

      **Read off the renderer's accumulated result, not its low-resolution pass.** The low-resolution
      images are sampled at a different sub-pixel every frame, so an edge cut from them crawls with
      the world paused: three stills at `KSARMORY_SCENARIO_STILLAT=25` differed along the whole
      outline of a hole the cap showed through, by up to 122 of 255. The accumulated full-resolution
      pair — four private fields and a flag, since it ping-pongs — has the same layout and the same
      distance encoding, and the outline is gone: what differs between stills is scattered specks at
      the level of KSA's own clouds elsewhere in the sky. One pipeline per image of the pair, so the
      swap is not a rebuild a frame.

- [ ] **The old note, kept because it is what the shipped scenarios still cannot do.** Reasoned, not flown. `NuclearClouds.Update` is driven from `StepOnce` on
      the simulated step, so a pause hands it nothing and warp hands it a large one — and the shape
      and the flash are both pure functions of age, so a cloud that skips its life in one step just
      expires. Nothing in the pass reads a clock at all.

      **The shipped scenarios cannot exercise it**, which is why it stays open: `speeds=` only runs
      in the engagement phase, and the drop's own warp argument is given back by `WarpPolicy` when
      the store lands, before the linger starts — flown at `drop:10,0,dumb,,50` and the captures
      came back at 1x ages. Driving a speed through the linger would contradict a decision already
      in `CaptureBurst`: the capture ages are wall clock, so a run warping through them photographs
      the wrong ones.
- [x] **An instrument that cried wolf on every control run.** `CloudPassCost` printed
      `pass FAILED TO BUILD` whenever there was no pipeline — and a pass switched off by `noshader`
      is never *asked* to build, so the deliberate control reported a shader that would not
      compile. That is the confusion the line was added to remove, back again with the sign
      flipped, and worse: a control is the run that is supposed to report nothing. `BuildFailed` is
      now set only by a build that ran and failed. Flown: the control reads `pass off`.

- [x] **A burst blinds the radar behind it.** A fireball ionises the air round it, and a
      transmitting set loses whatever its beam crosses that region to reach, or everything if it
      stands inside it: `Sim/FireballBlackout.cs`, a sphere of 1.5 peak fireball radii riding up
      with the ball, lasting a minute for a megatonne by the cube root — an order of magnitude from
      the literature, chosen rather than measured. Passive seekers are untouched. Counted like
      terrain masking, on the scope and in the world dump; a session switch turns it off.
      Flown with `KSARMORY_SCENARIO_BLACKOUT=20` on the `CIWS` save, a 20 kt burst halfway to a
      drone the Phalanx already holds: it loses the drone 3.6 s later as the drone's line crosses
      the fireball, holds nothing to +15.2 s, and reacquires and locks as the air clears. The
      control, `NOBLACKOUT=1`, locks at +4.0 s and holds. The LAU-7's passive seeker kept its track
      through the same burst.

- [x] **The grain is resolved over frames.** The march is 48 steps on a dither, and a dither
      fixed per pixel is a screen door the cloud moves behind. The clouds now go into a layer with
      a dither moved by the golden ratio each frame, and `KSArmoryCloudResolve.comp` blends it with
      last frame's result reprojected at the cloud's own depth against the burst — which rides the
      planet — clamped to the current neighbourhood so a cloud that moves on leaves no ghost. Held
      per viewport, which also stopped a camera window of the main view's size drawing into the
      main view's image. Flown: grain inside the cap 0.648 → 0.231 by a high-pass measure, the pass
      unchanged at about 2.2 ms, two clouds under a deck as before. **Not judged with the camera
      moving fast**: the chase ends inside a 0.3 kt column, so its frames are fog.

- [x] **The anvil.** Past the drawn tropopause — the standard 11 km at `DrawnScale`, reached at
      ~49 kt — the cap is braked to `MushroomCloud.StratospherePenetration` of the rise the law asks
      for, fitted to Castle Bravo, and the height it does not make goes into width at constant
      volume. Flown at 300 kt: 16.3 km across under a 10.2 km top, where the law drew a column. The
      fallout curtain is measured in the cap's own thickness, so the anvil sheds a fringe rather
      than the wall a curtain sized off the whole cloud hung from its rim.

- [ ] **Another GPU.** One machine, one vendor. A compute dispatch into someone else's frame is
      exactly the kind of thing that is driver-specific, and a failed patch or a shader that will
      not compile draws no cloud rather than crashing — which is the intended degradation and has
      never been provoked.
- [x] **How strong the aerial perspective should be — and it is not a judgement after all.**
      Flown as an A/B at the pinned pose, same age, haze on against haze off: with it on the cloud
      is cooler and lower in contrast and the stem's foot is visibly bluer than the dirt it is made
      of. That reads as over-applied, and it is not.

      Settled by reading the engine's own volumetric consumer rather than by eye.
      `Clouds/RaymarchCloud.comp:525` is
      `cloudColor.rgb * eyeToCloudTransmittance + inscatter * atmosphereInscatterWeight`, which is
      this pass's expression term for term — and its weight, `1.0 - cloudColor.a`, is the same
      quantity as ours despite reading like the opposite. **Core's `a` is transmittance, not
      opacity**: `:561` composites two layers by *multiplying* alphas and `:438` raymarches only
      while `a < 1.0`. So `1 - a` is coverage, which is what we weight by.

      The amount is therefore the engine's own answer applied the way the engine applies it, and a
      scale factor here would be a fudge fitted at the one distance anybody has looked from. What
      the A/B actually shows is what 2.4 km of the densest air there is does to a near-white
      object, which is more than it does to the dark terrain beside it.
- [ ] **A craft set down on Luna sinks and its tip explodes**, seen in play. `TryPlaceOnSurface` is a
      thin wrapper over KSA's own `Vehicle.TeleportToLocation` and the craft reads 7 m **above** the
      ground when placed, so this is the engine's vehicle-vs-terrain handling or the blast taking a
      rocket standing 7 m from a nuclear detonation. Not diagnosed; the drop passes either way.

### 7.1e Drag, and what a round does once it leaves the air

Never deliberately tested. A flight log reads:

```
round 2 expired after 30.0s - closest 617 m, flew 33.0 km, final speed 1010 m/s, lock=False
```

A 57E6 peaks near 1290 m/s, so that round shed under 300 m/s in thirty seconds and travelled 65 %
past the system's 20 km engagement envelope. Both look wrong and neither is:
`KsaWorld.MediumDensityRatioAt` returns **zero above `air.Height`**, which is correct because there
is no atmosphere to resist anything, and the envelope decides when the system *commits* rather
than how far a round may fly. `MaxFlightSeconds` is what ends it.

So this is here to be confirmed, not to be fixed:

- [ ] A low, flat shot inside the atmosphere **does** bleed speed. If a sea-level round also
      arrives at 1010 m/s, the density lookup is not finding the body and every round is coasting.
- [ ] A steep or high shot coasts, and the flight log's final speed is close to its peak.
- [ ] Somewhere in between, the final speed lands in between. Two points cannot distinguish
      "drag works" from "drag is all-or-nothing".
- [ ] `lock=False` on a long shot is the command uplink breaking when the target leaves the
      sensor volume, which is the documented behaviour — not the round losing its own seeker.
      Check the panel says the launcher lost the track at about the same moment.

**Why it matters:** a round that quietly loses all its drag flies several times too far and still
looks plausible in the log. `MediumDensityRatioAt` falls back to **1.0** rather than 0.0 when the
atmosphere cannot be read, precisely so that failure is a round that stops short rather than one
that sails on — but nothing has ever exercised the branch.

### 7.2 More than one target at a time

- [ ] Spawn three drones close together. Radar lists all three, ranked by time-to-CPA.
- [ ] It commits `RoundsPerTarget` to the top threat, then moves to the next — not all twelve at one.
- [ ] Killing the lock target promotes the next one without a stall.

**Why:** every engagement so far has been one drone. Track prioritisation, round attribution and
salvo allocation have literally never run against a contested list.

**The arithmetic is covered.** `ThreatModelTests` ranks contested lists, checks non-threats
never outrank threats, and walks twelve tubes across three targets to prove the first does not
take the whole magazine. It is headless because the logic lives in `Sim/ThreatModel.cs` rather
than in `Ksa/Radar.cs` and `Ksa/WeaponSystem.cs`.

It does **not** retire these boxes. The tests prove the maths; they say nothing about KSA
handing over the vehicles expected, tracks surviving a rebuild, or the lock promoting cleanly
when a target dies mid-engagement. Run them still — expect fewer surprises.

### 7.3 Blast catching a third party

- [ ] Put two drones close together, kill one, confirm the other reports `near miss` or dies too.

**Why:** the splash path (as opposed to the intended-target path) has never destroyed anything.

### 7.4 Unproven

Closed: the pod frame rings and spine, the search array's turntable, the gun sponsons tied back to
their cheeks, the tube covers and the raised optical head all render correctly on the generated model.

Still open below.

- [ ] **Pods clear the bodywork off the bow** - traverse into the forward sector at low elevation
      and confirm the tubes lift over the cab.
- [ ] **A refused drive holds fire** - cannot be forced on demand, since it needs KSA to reject a
      transform write. If it ever happens the panel says which assembly froze and whether the
      launcher is holding fire; report the line rather than trying to reproduce it.
- [ ] **Teams and IFF** - declare two teams in the **Teams** window, put the launcher on
      one with its flag, and confirm the track list marks F / N / H / ? correctly and that a
      friendly is not engaged. The flag is the only thing that places a craft: one with nothing of
      this mod's fitted is on no team, whatever it is called.
- [ ] **Two mounts on one team do not shoot each other's rounds.** A Phalanx and a Pantsir, both
      flags on the same team, both auto-engaging, one firing. Neither may engage the other's shells,
      and neither track list may show them as `?`. **This is the case that only the rounds reach**:
      two craft standing on the same ground are under `MinTargetSpeed` and never enter each other's
      track lists at all, so nothing before the first shot exercises the classification. Check the
      Radar tab draws them **X** rather than a triangle.
- [ ] **Removing a team** in the **Teams** window moves every craft on it to **No team**
      in the switcher and in that window. Declaring the team again does not bring back the allied or
      neutral ticks it had.
- [x] **Warp overrun** - warp hard enough to exceed 0.32 s of simulated time per frame and confirm
      the log warns how much time was discarded. That warning is a diagnostic, not a fix. **Seen in game on 2026.9.22.5482**: `step 19583 ms exceeds the 320 ms ...; 19.26 s of simulated time discarded`.
- [ ] **Stock drones** — Gemini7 / Hunter / Banjo / Polaris / Rocket each spawn and fly.
- [ ] **The system stays put** — fly a second craft; the system remains on the launcher and the
      panel says so.
- [ ] **Two launchers on one craft** — two weapons, each with its own magazine, and the selector
      switching between them without either refilling.
- [x] **Reload cycle** — let it run dry and auto-reload rather than reloading by hand. **Seen in game on 2026.9.22.5482**: 23 rounds through the bridge across a 12.0 s reload.
- [ ] **Manual designation** — designate a non-priority track and confirm it is engaged.

### 7.5 Known-missing behaviour, worth confirming is *survivable*

- [ ] A round fired at a low target passes through terrain rather than hitting it. Expected —
      rounds only test against their target — but confirm it does not throw.
- [x] **Timewarp during flight.** Fire control steps on `KsaWorld.ConsumeSimStep()`
      (`Universe.GetLastSimStep()`, classified by `Sim/SimClock.cs`), never on StarMap's
      *player-time* delta: player time is wall-clock, so it
      runs through a pause and stays at 1× under warp, which breaks tracking and lets a paused
      system fire.

### 7.5b Timewarp and pause, on simulated time

- [x] Pause mid-engagement: rounds hold position, no launches, no dwell accrued. Resume and the
      engagement continues rather than jumping.
- [x] 2×–10× warp with rounds in flight: they still guide and still intercept.
- [x] Above ~20× (0.32 s of sim time in one frame): the panel says *rounds stand down*, the
      rounds vanish, and nothing throws. Dropping them is intended, not a failure.
      *Superseded: `Sim/WarpPolicy.cs` now holds the world below that step while anything flies
      (6.1, 7.1f2), and abandons a salvo only when KSA refuses the slowdown.*
- [x] Warp up and back down repeatedly: the system recovers each time and re-acquires.
- [x] Load a save while rounds are in flight: they are abandoned, not flown into the new world.

### 7.6b The EO director — the sight as a part of its own

The head is no longer launcher gear: it is a part anything can carry, it finds its own targets
through its own sensor, and it drives the view with no weapon involved. A Pantsir that has not been
given one has no sight at all, which is the intended state and not a fault.

Everything in 7.6 below was flown against a head bolted to the Pantsir's turret. That head is
still there — `PantsirDirector` is a second `OpticProfile` on the launcher's own part Id, riding
the traverse — but what carries it is now a mount frame read off the engine rather than the
launcher's angle, so the items are worth re-running rather than trusted.

**Flown and working.** The faults found along the way, all fixed and confirmed: the panel not
listing a camera-only craft and dropping the selection when it was managed; the horizon drawn
against the mount normal rather than local vertical; the head sweeping through its own mast
between two legal bearings; and the picture flipping, which took three attempts because the first
two moved a threshold rather than removing it — the roll is now corrected towards vertical at a
limited rate instead of being chosen, and cannot move more than a few degrees in a frame.

Levelling is off by default: the roll is rigid with the head, so the picture rolls with the craft
and looking sideways stays sideways. **Level the horizon** is the opt-in.

- [ ] `EO Director` appears under **Sensors** in the editor and surface-attaches.
- [ ] A craft carrying **only** a director and a command source tracks a target and shows the
      bracket. That is the whole point of the split and nothing before could do it.
- [ ] Its row under *Components* has **Camera** (its own window) and **Main view**, and either
      drives the picture.
- [ ] **Track** off parks the head; **Hand** drives it from the sliders.
- [ ] The elevation slider stops at **−20°**. Below that the window would pass through its own
      mast, which is a fact about the model rather than a preference.
- [ ] On an unarmed craft: bracket, horizontal reference, edge cue and zoom, and **no** arm state,
      ammo or gun pipper. On a craft with a Pantsir *and* a director, all of it.
- [ ] A launcher carrying **no director** — a rail, or the CIWS — reports no sight rather than a
      broken one. The Pantsir cannot show this: its turret roof carries one.
- [ ] Two directors on one craft are two heads, each pointed independently.
- [x] **Mouse aim.** The ring holds the head inside it and follows outside it, the speed builds
      from the ring's edge rather than from the middle of the view, and resting the cursor leaves
      the head where it is rather than parking it.
- [ ] Known and not yet built: a head's settings are **not persisted**, so magnification and
      viewport reset on reload.

### 7.6c The LITENING pod — the same sight on a roll-nod gimbal

**Never flown.** Nothing below has been seen in game. The maths is pinned by
`RollNodGimbalTests`, the geometry by `validate-parts.py` against the mesh, and the mesh by
`checkmesh.py` — but none of them can see what KSA does with three subparts on one pivot, and this
is also the **first authored asset** in the mod, so its atlas, its three materials and its baked
maps are all unproven paths.

- [ ] `LITENING Targeting Pod` appears under **Sensors** in the editor and surface-attaches to a
      wing or fuselage. It cannot root a craft, which is right for a store.
- [ ] **It renders at all.** Its own `<MeshAtlas>` and one `<PbrMaterial>`; a mesh Id that does
      not resolve is a *silent* failure. An untextured or magenta pod means the material Id, not the
      geometry.
- [ ] It reads as a Litening: 2.2 m long, the ball nearly as fat as the body, the lugs on top.
- [ ] **The nose rolls and the ball nods.** Watch it while the head tracks a crossing target: the
      shroud and its cheeks sweep round the centreline, the ball tilts within them, and the ball
      never parts company with the shroud. That last is the one thing the tests cannot see.
- [ ] **The slot faces the way the sight looks.** If the pod is looking out through a cheek or
      the closed side of the nose, the roll mesh's slot is on the wrong side of +X.
- [ ] **It hangs on the ejector it brings, and clicks into the Weapon Mount.** The lugs sit in the
      ejector's hooks and the sway-brace arms rest on the skin.
- [ ] The **Camera** row says `roll-nod gimbal`, with a roll and a nod that move as it tracks.
- [ ] Looking dead ahead it says **in the keyhole** and holds ~4° off the centreline rather than
      spinning the nose. This is the alt-az-at-zenith singularity and is expected, not a fault.
- [ ] Looking aft and down it says **at the nod stop** at 147°, where the slot's slanted floor
      meets the sightline from the ball's centre.
- [ ] **Parked, the ball goes blank.** With nothing to look at it turns to look down through the
      slot, then nods on until its windows face up and aft inside the nose. Given a target it nods
      back before it slews, about a second at 140°/s.
- [ ] **Derotation.** Roll the aircraft, or track a target right round the pod: the picture keeps
      the airframe at the top rather than turning with the nose.
- [ ] The pod stows looking **out of its mounting face** — straight down under a wing — rather
      than dead ahead, because dead ahead is its keyhole.
- [ ] **Shimmer at range.** `checkmesh` reports 451 near-coplanar pairs on the authored mesh, at
      gaps of 0.3–4 mm and up to 75 cm² — panel steps, decals and the shroud's shell wall. There
      are no *exact* coplanar overlaps, and KSA's reverse-Z depth buffer should hold sub-millimetre
      gaps apart, so this is expected to be fine. **Look at the pod from a few hundred metres
      anyway**; if its panels crawl, the gaps want opening up in Blender rather than in the import.
- [ ] A craft carrying a pod *and* an EO director runs both, each on its own gimbal, and the
      panel describes each in its own terms.
- [ ] Not modelled: the airframe masks nothing, so the pod can look up into the wing it hangs
      from. The sensor cone points out of the mounting face, which keeps it off that direction
      without forbidding it.

### 7.6c-2 The YAL-1 nose turret — the roll-nod head, stacked

**Never flown.** The art is authored, baked into one 2048 atlas and checked by `checkmesh.py`
and `validate-parts.py`; the C# is the LITENING's profile with other numbers.

- [ ] `YAL-1 Nose Turret` appears under **Weapons** and stacks on a 3 m node like the CIWS.
- [ ] **It points forward.** The base subpart carries a quarter turn about Z so its own +Y is the
      stack axis. If the turret lies sideways or faces into the stack, that sign is wrong.
- [ ] The shell rolls about the stack axis and the ball nods in its slot, never through the shell.
- [ ] Looking dead ahead it says **in the keyhole**, as the pod does.
- [ ] It parks with the window **sideways** (the mount's normal), not hidden. The real one stows
      the window behind the shell; nothing models a stow.
- [ ] `SlewRateDeg = 30` is a guess, not a published number.
- [ ] The beam draws a green line from the window to the spot (`KSArmoryBeam.comp`): a whitish
      core in a green glow, a glow at the window and an orange-white spot on what it burns. It fades
      into terrain rather than ending on it, thins to a faint thread far away instead of vanishing, is
      brightest looking back along it toward the turret, and dims in thin air. With the pass off, a thin
      orange gizmo line. The chemicals count down from 100 s only while firing, and not while paused.
- [ ] **The laser is a weapon.** "YAL-1 laser" appears in the weapons panel with its chemicals as
      `n s/100 s`, and the director's row keeps the turret's camera. FIRE holds the beam on for 5 s at
      the shift-clicked craft or place, or the set's lock, waiting while the director slews; with
      nothing to aim at it lases where the director looks. The header strip says why it holds: out of
      chemicals, MASK, slewing, IFF, cloud, out of reach.
- [ ] Auto-engage burns a hostile on its own, holds on a friendly or a team-mate, and stops when the
      chemicals run out. Reload refills them. Its `live` tick box stops it.
- [ ] Shift-clicking with a HARM rail selected still points the YAL: the beam follows its director's
      designation when it has none of its own.
- [ ] The director's own **Fire laser** is the designator only: it marks a spot for laser-guided
      weapons and never fires the beam.
- [ ] **Directors find nothing by themselves.** With nothing shift-clicked, the YAL-1, the LITENING and
      the EO mast bracket nothing and **Track** leaves them at rest. Shift-click a craft and each
      director on the craft swings onto it and brackets it; auto-engage on the laser then burns it if
      it is hostile, whether or not it is closing.
- [ ] The Pantsir's roof director still follows the Pantsir's radar with **Track** on, and stops
      with it off.
- [ ] **Spot search.** An EO mast lases a hilltop on code 1688. A LITENING on another craft, also on
      1688 with **Spot** ticked, swings onto the hilltop by itself and reads `Watching: the laser spot`;
      on another code it does not, and a spot behind a ridge or past its 20 km is not found. A head
      never locks onto the spot its own craft is making.
- [x] Held on a craft, the line says `burning <part>` with its health falling; at the end that part
      breaks off (or the whole craft goes, with per-part damage off). Logged as `beam burnt through`.
- [x] The ground stops it: nodded 10° and 25° below the horizon on the pad, the beam ended 27 m and
      23 m out, on the ground the depth buffer shows.
- [x] A deck in front of it hides it: fired up through broken cumulus and watched from 4 km, it
      climbed in front of the far clouds, went out where it entered the deck and showed again in the
      gap above. Broken cloud only hides it: past a puff it still flies on.
- [x] Overcast stops the beam (the panel's "stopped by cloud" line is unseen). Fired up at
      27.9N 81.9W by day and 30N 112E by night, it ended 1.93 and 1.96 km up at the deck's base, a
      white-green core with a halo flat along the cloud base: a soft disc on the ceiling from 9 km, and
      at night a green patch following the drawn cloud, dark in its gaps. Earth's cirrus, `ThinCloud`,
      stops nothing.
- [ ] A target above an overcast is safe from a beam fired from under it, and one under it from above.
- [ ] It will not fire through its own airframe (the laser's MASK). Not reachable on a turret stacked
      on top of a tank, whose nod stops 30° below the horizon; it wants one mounted lower on a hull.

### 7.6c-3 The IRST — a search set of its own, feeding the craft's picture

Flown 2026-10-20 on the `IRST TEST` save (the `LITENING POD` craft with four IRSTs on its lower
tank, each looking a different way round it) at 24.0S 62.0W, a stock Rocket parked 9.1 km east and
flown straight up, read back with the bridge's `search`.

- [x] Four `KSArmory_Prefab_Irst` load from a save and crew (`crewed IRST on NewRocket_1` x4); the
      four boresights come in opposite pairs, as fitted.
- [x] A craft parked with its engines out is not held: it is under the set's 15 m/s, as for every
      search set.
- [x] **A rocket under power is seen.** The east-facing set held `Target` at 9.1-9.5 km as it
      climbed, at 413-422 kW/sr, not a threat (climbing away); the other three had it outside their
      cones. The craft's picture handed it out.
- [x] **The picture reaches a director.** The LITENING, with **Track** on and nothing shift-clicked,
      read `aimed: Track`, `watching: Target`, on target with no drive error.
- [x] The heads sweep with nothing held (four different directions, changing between reads) and the
      one holding the rocket stopped sweeping and held 40 deg up out of its window, towards it. No
      write was refused.
- [x] The window draws as KSA glass: dark tinted panes with the facet seams showing, on the part,
      from 4-6 m.
- [x] **The head shows behind the glass** from 4-5 m, rebaked with a pale head and a gold lens
      against the dark bay: the lens and the outline read through the panes. A dark head over that bay
      read as one black window. Turning is still confirmed by readback only, never by eye.
- [x] **The panel shows it.** Seen 2026-10-20 on `YAL1 IRST TEST` with both rockets climbing: four
      rows numbered 1 to 4 of 4, the south-facing one "holding 1 / TargetSouth 7.84 km 410 kW/sr
      threat", the west-facing one TargetWest at 8.58 km, the other two holding nothing and
      sweeping, and the YAL-1's director "Watching: TargetSouth - from the craft's picture". With
      the rockets 70 deg up all four said holding nothing, which is right: every IRST looks along
      the horizon. The scope's `IR` mark is not seen: this craft has no search radar, so no scope.
- [ ] The editor: `Infrared Search and Track Sensor` under **Sensors**, surface-attaching, unrootable.
- [ ] Engines-out and look-down ranges, a fighter-sized target, and a range against the 1 MN booster
      in thin air: none flown.
- [x] **The YAL-1's laser on auto-engage burns a contact from the picture.** Flown 2026-10-20 on the
      `YAL1 IRST TEST` save: a YAL-1 and four IRSTs on one 3 m tank, and two stock Rockets parked
      7.8 km south and 8.6 km west, flown straight up. With nothing designated, the laser took the
      picture's best and burnt through five parts of the southern rocket in 0.15 s at 7.8 km, then
      four of the western one at 8.6 km four seconds later. Its pieces were then left alone: the
      picture went empty and auto-engage held on "nothing detected". The pieces lased after that
      were each shift-clicked.

### 7.6d The suspension rail — carriage gear the builder cannot place

**Hidden rather than deleted.** A bare rail carries nothing and is registered as no launcher, so
placing one would do nothing at all — but the asset is shared with the stores that ship, and a part
removed outright stops every saved craft carrying it from loading. It therefore carries
`EditorTag Value="Hidden"`, which `PartTemplate.IsHidden` reads and `VehicleEditor` checks in the
part list, the diameter filter and the root-part test. It has no definition in
`src/KSArmory/KSArmory/` at all: it neither shoots nor sees. It is the **Weapons Pylon**
(`KSArmory_Prefab_Rail`); the **Weapon Mount** is what a player places now.

- [ ] It is **absent** from the editor's part list, and a saved craft carrying one still loads.
- [ ] It renders and is textured on a craft that has one. Its atlas and material are its own; a
      magenta or untextured rail means the Ids, not the mesh.

### 7.6e The terrain map

**Never flown.** The frame maths is pinned by `TerrainMapTests`, but nothing has sampled a real
height field — so the two numbers that matter most, what the ground looks like and what a scan
costs, are both unmeasured.

- [ ] **Map** on a director's row opens a window; the button tints while it is open.
- [ ] The square shows recognisable relief — a hill reads as a hill. Flat, banded or noise means
      the height field is answering differently from how `TerrainMask` uses it.
- [ ] **The scan cost.** The legend prints `scan N ms`. That is the number
      `SensorProfile.TerrainSamples` has never had, so **write it down**: at 64×64 it is 4096
      lookups. If it is tens of milliseconds the cell count wants dropping; if it is under one,
      terrain masking is far cheaper than assumed and that is worth knowing on its own.
- [ ] Moving the craft a short way does **not** re-scan; moving a tenth of the span does. Watch the
      log with **Verbose** on — a line per frame means the cache is not working.
- [ ] Zoom: **+ shows less ground**, - shows more. Steps 500 m to 10 km, and the range rings stay
      honest against known distances.
- [ ] **The heading arrow points where the craft is going over the ground**, and the legend agrees
      with it: heading clockwise from north, ground speed, and climbing or descending. Fly a known
      compass direction and check the arrow matches the world rather than being mirrored or 90°
      out. Hovering shows no arrow, which is right — there is no heading without ground speed.
- [ ] In orbit the arrow should read as orbital motion over the surface, not 29.8 km/s of the
      planet's own travel. A heading that never changes wherever you point means the ecliptic
      velocity is leaking in.
- [ ] North is up and matches the world. A map rotated by ~23° means the axis is being read as the
      ecliptic pole somewhere.
- [ ] Contacts sit where they are. An off-map contact shows as a triangle on the rim it left, not
      dropped and not clamped into the corner.
- [ ] The blue line runs from the craft to where the sight meets the ground, and tracks with the
      pod.
- [ ] Over ocean or unstreamed terrain: cells go **dark**, and the legend counts them. Flat grey at
      0 m would mean an unreadable field is being read as sea level.
- [ ] At a pole: it says there is no bearing rather than drawing a rose pointing anywhere.
- [ ] Not built: no structures, no ground clutter, and no memory — a contact the pod stops seeing
      leaves the map.

### 7.6 The gunner's sight — symbology, zoom and the two reticules

**Flown once. Zoom works and hands the view back; two faults found, both addressed and neither
re-flown.**

- The overlay was a full-screen ImGui window submitted after the panel, so it drew **over** the
  panel. It is now on `ImGui.GetBackgroundDrawList()`, which renders beneath every window and is
  what the game uses for its own main-viewport overlays.
- At 16× the bracket sat **off the target**, which was also jittering up and down. The sight
  projected `track.PositionEcl` — the analytic position — while the craft is drawn at the physics
  one. `KsaWorld.TryVehicleEgo` documents that exact mistake ("lines drawn to it visibly miss the
  craft"); at 3° of field the gap is tens of pixels rather than the noise it is at 50°. The
  bracket and the pipper now both come off the drawn position.

  **The jitter is a hypothesis riding on the same change**, not a separate fix: the analytic
  sample is the mod's and one step old, the camera is placed by the engine this frame, and the
  display's 8.33/25.0 ms pacing makes that difference alternate. If it still jitters after this,
  the cause is elsewhere and the measurement to take is the bracket's screen position per frame.

The maths is covered by `SightZoomTests` and `SightPictureTests`, and the maths is not what is in
doubt: every item below is a question about whether KSA honours a write or draws what the mod
thinks it drew.

- [x] The zoom narrows the picture through the detents, and the readout agrees.
- [x] Switching the optic off puts the field back.
Second flight: the overlay is under the panel and the bracket is closer, and two more faults.

- The reference **vanished whenever the head moved or elevated**. Its two ends were placed a fixed
  ±40° off the look direction and both had to project inside the viewport or the line was dropped.
  At 3° of field they are most of a right angle outside it, and at 50° they sit right on the
  horizontal edge — which is why it survived only while the head was still. The span now tracks
  the camera's own field, the projection keeps out-of-bounds coordinates and lets the draw list
  clip, and only a point *behind* the camera is dropped.
- It is an **arc rather than two ends** for a reason that only appears once the span is wide:
  level places lie on a circle, and a straight chord across ±40° sags 3.4 km below level at 30 km.
- The bracket was still **off centre at 16×**. Not the bracket this time — the head is *commanded*
  at the target's analytic position, so the camera boresights a few metres off where the craft is
  drawn. It now takes the drawn position, the same as the bracket.

Third flight settled the centring fault by measuring it at two ranges, which is the only thing
that could have: the boresight cross sat far above the target at **0.72 km** and almost on it at
**9.03 km**. A fixed distance subtending a shrinking angle, so the cause is geometric and not
screen-space — and the direction is right too, because the displacement is mostly the 4.10 m
*up* the traverse axis, which is why the cross is above rather than beside.

The optical head was commanded a bearing measured from the launcher part's origin while the head
itself stands 4.14 m away from it, so it was laid *parallel* to the right bearing and displaced
off it. `WeaponSystem.AimOriginEcl` already carries that whole diagnosis in a comment — for the
tube drives, which were fixed for it. The optic never was. Predicted 9.9% of the vertical field at
0.72 km against 0.8% at 9.03 km, a ratio of 12.5.

**What this retires:** the framebuffer-versus-viewport-pixels theory, which predicted an offset
that is a constant fraction of the screen at every range. It is not that, and the algebra said so
too — a scale error there would displace the *bracket* and leave the cross correct.

- [x] The overlay stays **under** the panel.
- [x] The reference survives the head slewing and elevating, and only disappears looking straight
      up. **Confirmed in flight.**
- [ ] The target sits at **screen centre** at 16× once the head has settled — check it at **both**
      long and short range, because only the short one could ever have shown this.
**Then a second fault underneath it, separated by the one experiment that could:** with the
simulation **paused** the cross sits exactly on the target, and the offset grows with simulation
speed. Geometry does not care about time, so that residue is a lag, and pausing is what proved the
parallax fix had landed.

The mod's whole update and draw is a postfix on `OnDrawUiViewports`, which runs *after* the
viewport pass that builds the frame's matrices. So a camera aimed from there is consumed on the
**next** frame: the view is drawn along a direction solved one frame ago while the target is drawn
where it is now. One frame of the target's angular motion, times the simulation speed — 1.8% of
the field at 1× for a 42 m/s target at 0.65 km, and 30% of it at 16×, which is what was seen.

`LevelHorizonController.OnFrame` is the only mod code that runs *inside* that pass, so the pose is
asked for again there through `IViewPose`. While the head is settled on what it follows — a
designation, or the set's pick with tracking on — the view is re-solved onto the target's own
position at that instant; while it is still slewing, or held by the mouse or the sliders, the
head's own axis is used, because a target sliding towards the middle is what slewing looks like.

- [x] Paused, at 1×, and at high warp: the cross stays on the target at all three. **Confirmed in
      flight** — both centring faults are closed.
- [ ] **Mouse aim** with a contact tracked: drag the head off it and let the cursor come to rest
      inside the ring. The picture stays where the head is rather than jumping back onto the
      contact, and the contact's bracket reads `MOUSE AIM`.
- [x] Start a chase transition **from 16×**. It flies at the player's own field, not down a
      three-degree straw, and the magnification comes back when the chase stands down.
      **Confirmed in flight.**
- [ ] It holds still. Still unconfirmed either way, and now separable: with both systematic offsets
      gone, anything left moving is the epoch question rather than either of these.
- [ ] Known and not yet fixed: `PointingDrive.OnTarget` is a fixed 1° window, which at 16× is a
      third of the vertical field. The brackets close and `SLEWING` clears while the head can
      still be visibly off, so "settled" is not evidence of anything at magnification. At the
      YAL-1's x932 the field is 0.057°, so that 1° window is about seventeen pictures wide.

**Zoom is the one with a crash behind it.** `Camera.SetFieldOfView` does not clamp and
`UpdateProjection` throws for a field of zero or more than half a turn, out of the frame hook.
`SightZoom.MinFovDeg` guards it, at 0.05°.

- [x] The YAL-1 at x932, a 0.057° field just over that floor, seen 2026-10-20 on `YAL1 IRST TEST`
      on a rocket climbing from 7.8 km, in a camera window and on the main view: no problems.

- [ ] Put the optical head on the **main view** and step the magnification 1× → 16×. The picture
      narrows each time. If it snaps back to something wide within a frame, the mod's write is
      losing to KSA's own and the field is being reset rather than kept.
- [ ] At 16× the readout says `x16` and a field of about 3°. If it says 3° and looks unzoomed, the
      write is being ignored; if it says 172° the radians-versus-degrees conversion has come back.
- [ ] Press the game's own zoom keys while magnified. Expected: the picture jumps to 15° for at
      most a frame and the mod puts it back. A permanent jump means the per-frame rewrite is not
      running.
- [ ] Switch the optic **off**. The field returns to whatever it was before — not to 50°, and not
      left at 3°. Left narrow is the failure that strands a player: their own keys clamp at 15°
      and cannot widen past it.
- [ ] Take the view back through KSA's **View → Orbit Camera**. Same again: the field comes back
      with it. This is the `StandDown` path rather than the release one, and they restore
      separately.
- [ ] Let the chase camera take the view mid-salvo while the sight is magnified, then let it
      finish. The sight's zoom is still there afterwards.

**The two reticules.** Only visible on a target inside the cannon's 200–4000 m envelope, which is
the same band section 7.1b needs — fly one engagement and check both.

- [ ] Inside the band, a **second ring** appears away from the target bracket, with a line joining
      them. That gap is the lead. Outside the band there is one reticule and no line.
- [ ] The ring sits where the shells actually go. Fire and watch: tracers should pass through it.
- [ ] The status block says `GUN HAS THE RING` while it does, and `MSL HAS THE RING` otherwise.
      Missiles are held in the first state by `FireGate.MissilesMayFire`, so the two must agree.
- [ ] The ring grows as the target closes. It is sized to what the shell covers, not to an icon.

**Symbology.**

- [ ] The horizontal reference crosses the picture and **tilts** as the head elevates, rather than
      lying flat across the screen. Flat means it is being drawn in screen space, which is right
      only at the one pose anyone checks first.
- [ ] Looking straight up, the reference disappears rather than drawing a stroke in an arbitrary
      direction.
- [ ] Slew onto a target hard enough to lose it off the edge at high magnification: a **chevron**
      appears at that edge pointing after it, with the range beside it. Behind the camera counts —
      the chevron must point backwards correctly, not at its mirror image.
- [ ] Missile count and belt count in the top-left track the panel.
- [ ] **Sight symbology** off leaves the target bracket and takes everything else away.

### 7.6f The chase camera — the turn onto the target, and letting go

`ChaseViewTests` and `ChaseInterestTests` hold the arithmetic; none of this has been flown.

- [ ] Take a chase from the orbit camera with the craft in the middle of the screen. The view turns
      onto the missile at the take — the one cut left — and then, as the eye travels in behind it,
      turns onto the target, arriving on it as the transition ends. Nothing whips round in the
      last few frames.
- [ ] Take one through the sight. The turn is small: the sight was already on the target and the
      missile leaves towards it.
- [ ] Fire two at one drone and chase the second. When the first kills it the chase stays about
      two seconds — the burst should be ahead of the round, in frame — then hands the view back.
      The log says `chase: <tube> has nothing left to arrive at, handing the view back`. It must
      not cut to another missile.
- [ ] A missile that misses: the view comes back about two seconds after it passes the target, not
      when it expires.
- [ ] Pause inside those two seconds. The chase stays until the world runs again.
- [ ] Drop a B61 on nothing. The chase rides it all the way down and holds on the burst.
- [ ] Drop a B61 designated on the ground below, from a hover and from level flight. The chase closes
      in steadily for the whole fall: no lunge in the first seconds, and no pull back out before the
      burst.
- [ ] Drop a B61 onto a point almost straight below the craft, so the chase looks nearly straight
      down. The bomb never appears to turn half a round as the view passes over the point, and the
      log has no `chase: the eye swung ... deg round the round in one frame` warning.
- [ ] Drop a B61 and lose the craft that dropped it before the bomb lands. The log says
      `pinned platform lost` but no `chase: released the main view` until after the burst: the chase
      rides the fall to the ground, the bomb still drawn, holds on the burst, and then leaves the view
      over it where it can be orbited, rather than off in space. The explosion and the cloud still
      appear, with no `no explosion ... no celestial to hang it on` warning.
- [x] The same drop's explosion and cloud are **on the ground where the bomb hit**. Flown 2026-12-27 with
      `drop:1500,30,dumb,8`: `burst drawn` read 0.0 m from the ground it reached and 0.1 m over the
      terrain, against 274.7 m and 116.1 m with the burst left uncarried, and 0.4 m and 0.2 m with the
      craft alive. Photographed 1.6 s after each burst: the uncarried fireball hangs clear of the ground.
- [x] Riding a B61 onto its mark, the ground carries a blue patch, a solid white ring with a dot and the
      seconds left over it, and none of the pipper, the designation mark or the red brackets. The patch
      shrinks inside the ring as the bomb falls, does not tint the bomb, and all of it is gone before the
      cut to the observer. Flown 2026-12-27, `drop:3000,30` with the clouds and the chase on.
- [x] Sent 9 km off 20 s into the fall (`drop:6000,30,guided,,,20@9000`), the ring moves there and turns
      red with `out of reach` beside the seconds.
- [x] Riding an unguided Mk 82 (`MK82 DROP`, `drop:1500,30,dumb`), the ring is where it lands, inside
      brackets while it is a few pixels across, with no patch; the countdown at 23, 13 and 6 s all named
      the second it hit.
- [ ] By hand: shift-click inside the patch while riding the bomb, and the ring moves there. Shift-click
      well outside it, and the ring stays with an amber `(next shot)` mark where you clicked.
- [ ] The patch over the sea, at night, and in a camera window, where nothing says which pixels are ground.
- [ ] Right-drag while a chase rides a bomb. The camera swings round it the way the orbit camera
      does — drag down to look from above — with the bomb staying where it was on screen and the
      cursor hidden while dragging. Let go: it stays a moment, then eases back behind the bomb in
      about a second. The wheel moves in and out and eases back the same way.
- [ ] Pause while a chase rides a round, right-drag and let go: the view stays where it was put for
      as long as the game is paused, and eases back behind the round only once it runs again. Pause
      during the hold on a burst: the view stays on the burst until the game runs, rather than
      being handed back three seconds later. Through slow motion both still take their usual
      second or three.
- [ ] End a drag with the cursor over the panel. The view still eases back rather than staying
      turned. End one over a craft: no part window opens. A plain right-click on a part, with no
      drag, still opens its window.
- [ ] Drag the view under a bomb falling onto a designated point. The eye stops short of the
      ground rather than going into it.
- [ ] A chased round that expires while still closing hands the view straight back, logging
      `chase: the round expired, nothing to hold on`, rather than holding three seconds on nothing.
- [x] Switch vessels with `[` or `]` while a chase rides a round, and again while it holds on the
      burst. The view is back in the orbit camera on the craft switched to and the mouse rotates
      it; the log says `chase: the view was taken over by hand (vessel), standing down`. A view
      that will not rotate is still in Fixed, and the mode was not put back.
      **Confirmed in flight.**
- [ ] Take the view back through **View → Orbit Camera** during a chase. The camera orbits the
      launching craft rather than the spot the round was at, and the log says `(camera mode)`.
- [x] Chase a shell low over the ground at 1x. The view holds steady rather than flipping up and
      down several metres a frame. **Measured in flight on 2026.9.10.5438** with
      `KSARMORY_SCENARIO_CHASE=1 KSARMORY_SCENARIO_SPEEDS=0.05,0.1,0.25,1 ./tools/scenario.sh gunnery:1,ground,,,12000`:
      203 frames at 1x jumped by up to 60 m while the camera was under about 175 m, then none with
      it down to 10 m.
- [ ] The same by eye at 0.1x and 0.25x, chasing a Mk 42 shell at BIG BOOM's tank stack on the
      machine that showed it at 34 fps. The scenario measured the camera; nobody has watched the fix.
- [ ] Chase a Mk 42 shell onto the ground, and again onto a craft. About 60 m before it arrives the
      camera stops where it is, turns after the shell as it flies on, and holds on the burst from
      there, logging `chase: stopping short of where <shell> arrives, to watch it go in`. The view
      never ends up inside the explosion.
- [ ] Chase a B61 onto the ground. The camera stops about a kilometre short and watches the burst
      from there.
- [ ] The shell is chased from its own lengths away: it fills about as much of the picture as a
      Pantsir missile does, rather than being a speck 26 m ahead, and the closing log line's
      stand-off agrees.
- [x] Chase a Mk 42 shell on a long shot, 60 km out with `gunnery:1,ground,,,60000`. The shell stays in
      the picture the whole way down, and the log says once how far from the camera the mount went under
      a pixel and that it is being drawn anyway. Before, on 2026.9.10.5438, it vanished part-way while the
      mod went on placing it 3.7 m ahead of the camera: `Vehicle.UpdateRenderData` draws none of a craft
      under a pixel across, and the shell's body is one of the mount's parts. **Confirmed on
      2026.9.10.5438** with the hook: `NewRocket_1 is 1.00 px across 20.1 km from the camera ... drawing it
      anyway`, and screenshots 12 s and 58 s later show the shell's body ahead of the camera, at 1440p.

### 7.6g The switcher — the panel's list, one row per craft

`GuardStateTests` and `IffTests` hold the rules; none of this has been flown.

- [ ] Craft sit under their team's name in its colour, in the declared order, with "No team" last.
- [ ] Clicking a name flies it, and the craft being flown is tinted. Right-clicking a name turns
      the view to it and pins its label without taking the seat.
- [ ] The shield is grey when nothing is guarding, amber when some weapons are, green when all
      are. One click from grey or amber turns auto-engage on for every weapon on the craft; one
      click from green turns it off. The craft's own window agrees afterwards, FIRE works in every
      state, and a craft carrying only stores has no shield.
- [ ] The camera icon chases that craft's rounds once it is flown or its window is open.
- [ ] Clicking the flag opens a menu: the declared teams in their colours with the current one
      ticked, then **No team**, then a **New team** box. Picking one moves the row to that team's
      group at once, tints the flag and closes the menu.
- [ ] Typing a name in **New team** and pressing Enter creates the team, puts the craft on it and
      closes the menu. With no teams declared the box has the cursor as soon as the menu opens.
- [ ] Right-clicking the flag steps to the next declared team, wrapping and never through none, so
      with two teams it switches between them.
- [ ] "..." opens the craft's full window.
- [ ] The icons draw cleanly at the UI scale in use: nothing clipped, nothing off-centre.

### 7.6h Shift-click locking onto a craft

Unflown. The pick is the hull the cursor ray meets, then a craft's centre within 24 px.

- [ ] Shift-click a craft close enough to fill a good part of the screen, **near its edge** rather
      than its middle, wherever KSA outlines it in orange. The log says
      `lock: <craft> is under the pointer` and then `tracking <craft>`, never
      `tracking Earth <lat>, <lon>`.
- [ ] Shift-click a distant craft only a few pixels across. It still locks, through the centre
      grace, with no `is under the pointer` line.
- [ ] Shift-click open ground beside a craft. It designates the ground.
- [ ] Shift-click a craft standing behind a ridge from the camera. The ridge wins: ground, not
      the hidden craft.
- [x] Shift-click a hill seen side-on from low down. It designates the hill under the pointer, not
      the terrain behind it. **Confirmed by hand on 2026.9.10.5438.**
- [ ] The same pick sets a craft down with **Move craft with the mouse**, sets off a burst with the
      burst tool and aims click-to-shoot. Set a craft down on a hillside, and on a plateau well above
      sea level seen at a shallow angle: it lands under the pointer on the first click, where before
      it took several clicks walking in towards the spot.

---

## 12. The ballistic computer — flown, and landing inside a hundred metres

**Six warheads within 20–90 m of the aim**, on a 3,460 km deorbit from a 207 km pick-up. Measured
2026-08-24 as a 6-against-6 interleaved batch, median **0.05 km**, group spread 0.02 km.

It got there from 2.88 km in one day, and every step was a term the round carried and its own
predictor did not:

| | miss | what it was |
| --- | --- | --- |
| where the day started | 2.88 km | |
| + the body's own fall | 0.72 km | a round felt its parent body and nothing else while KSA carried that body along its orbit |
| + gravity aimed mid-frame | 0.45 km | the pull centre sat a whole frame of the body's travel away |
| + gravity aimed per sub-step | **0.05 km** | the rest of the same term |

Each was flown against an interleaved baseline: ratios 0.25, 0.58 and 0.11, all with p under 0.01
and none overlapping. `docs/MIRV-NEXT.md` item 2 is the account.

**The tube cant is no longer what is left.** The tubes were straightened, and the salvo spread is
now 0.02 km — the six warheads land closer to each other than any of them lands to the aim.

**What is left, in order.** The release probe's own miss, about 50 m, which is what the aim
correction leaves behind; the round's own integrator at 5 ms, which a screen priced at tens of
metres and which is now below what one shot resolves; and everything in
`docs/KINETIC-FLOOR.md`, whose irreducible floor at the 7.1° arrival it priced is about 5 m. Since then the
mod arrives at 32° and lands in millimetres; `docs/ICBM-OUTSTANDING.md` has where it stands.

**And accuracy has stopped buying anything.** The Mk 21's lethal radius is 2,000 m, so at 50 m every
warhead is 40× inside it. Further work here is craft rather than capability.

Fit the Heavy MIRV Bus to a rocket — the only part that provides `Guidance`, so the only one that
brings the computer — and open **Ballistic** on that craft's window.

### 12.1 It knows where it is

- [x] The tab says `flying about <body>` with the right body.
- [x] **Designate by clicking the world** on: a ring follows the cursor over the ground, and
      vanishes over the sky. Clicking sets a latitude and longitude that match what KSA's own
      readouts say for that place.
- [ ] The ring greys out over a body that is not the one being flown around.
- [ ] A target on another body is refused: the tab says `designated on <body>, which is not the body this
      vehicle is flying around`, and nothing is flown at it.
- [ ] With the tool off, world clicks do nothing to the target. A click on the panel never does,
      either way.
- [ ] Typing coordinates and pressing **Designate** works independently of it.
- [ ] With no target: `Holding: no target designated`, and nothing lights.
- [ ] With a target and the computer disarmed: `Holding: not armed`. **The vehicle is still
      yours** — attitude, throttle and staging all respond to the keyboard.

### 12.2 It solves a shot

- [x] Armed, on the pad, with a target a few thousand kilometres away: an apogee and a flight time
      appear, and both are plausible (hundreds of kilometres, tens of minutes).
- [ ] A target on the far side of the planet says `not enough in the tanks` with two numbers, or
      solves — either is fine, a wrong-looking apogee is not.
- [ ] Before the burn, `Delta-v: needs N m/s, has M m/s` sits under the reach lines, with *has* the
      stack's figure on the craft being flown and close to the sum of its stages in the editor.
- [ ] The **Loft** slider moves the apogee and the flight time together, and 1.00 is the lowest
      *To gain* of any setting.
- [ ] The trajectory is drawn in the world as an arc, with a ring on the aim point.

**Steepest arrival — nothing here has been flown.** It is off at zero, so leaving it alone is the
behaviour every tick above was taken against.

- [ ] At zero the line under it says `off`, and the arc's own arrival angle is printed beside it.
- [ ] Raising it to 15–20 deg raises *To gain* and the arc's arrival angle together, and the
      printed achieved angle reaches the minimum rather than stopping short of it.
- [ ] It beats **Loft**: with the minimum at 15, dragging Loft from 0.6 to 1.8 never drops the
      achieved arrival below 15. That is the whole defect it was built for — off, the same 556 km
      shot arrives at 33.9 deg at loft 1.0 and 6.2 at loft 1.8.
- [ ] A minimum nothing can reach says `NO ARC ARRIVES AT n DEG OR STEEPER` and names the steepest
      it found, rather than reading as an unreachable target.
- [ ] Flown at 15–20 deg, the group is tighter than the 433 m – 1.7 km above. **This is the point
      of the whole control** and is the one line here worth a flight.

### 12.3 It flies

**This is the one to watch closely.** The likeliest failure is the attitude convention: a wrong one
is a rocket holding a perfectly steady attitude in the wrong direction.

- [ ] It lifts off vertically and holds vertical for the first few hundred metres.
- [ ] It pitches over **toward the target**, not away from it and not sideways.
- [ ] The nose stays near the airflow through max Q. The vehicle should not be visibly flying
      across its own slipstream at any point below 40 km.
- [x] It stages when a stage runs out, once, without repeatedly firing sequences.
- [x] `Phase` runs Rising → PitchProgram → ClosedLoop → Coast and never goes backwards.
- [x] *To gain* falls steadily to zero. It must not stall in the single digits and sit there.
- [x] The engines stop. If they hunt — thrusting, reversing, thrusting again — say so: that is the
      cutoff-timing path and it is the one that took the longest to get right headlessly. Flown:
      stopped 1.1 m/s short, no hunting, once the cutoff was timed to the frame boundary.

### 12.4 It arrives

- [x] *Predicted impact* converges on the target as the burn ends, and reads under a kilometre at
      cutoff. Flown at **0.1 km**, and the six warheads landed 433 m to 1.7 km from the aim.
- [ ] The drawn arc's far end sits on the ring.
- [x] The warheads release on their own during the coast, one at a time, above the release
      altitude — and they go **at the target**, not straight ahead.
- [ ] With **Release warheads automatically** off, nothing leaves until the button is pressed.
- [ ] A shot deliberately short of propellant says `burn ended N m/s short of the solution` and
      **holds its warheads**.

### 12.5 It picks up from anywhere

The phase machine no longer assumes a pad. Each of these should join at the right point rather than
trying to fly a vertical rise.

- [x] Arm it **in orbit** with a target ahead on the ground track: it goes straight to a deorbit
      burn, not a vertical rise.
- [x] Arm it with a target the craft has just **passed over**: it says
      `holding for the burn window, H:MM:SS away` and does **not** burn. Warp through the wait —
      the mod should let you, then slow the world down as the window approaches. **Flown by the
      scenario on 2026.10.13.5602** (2.2's grid, the "passed" target at 200/400/800 km and three
      inclinations): holds of 1-11 h warped through, every one burned and landed in millimetres.
- [x] **The bus still has its jets after a long hold.** A craft picked up holding KSA's own attitude
      fired them through the warp and emptied 133.8 kg over 11 h, so the trim could not fly (797 m).
      Fixed in `dcdb5a70`; re-flown, the tank read 133.8 kg at the burn and the shot landed 2.6 mm.
      The phase and turn lines in the log say `bus jets N kg`.
- [ ] Arm it **halfway up an ascent** already under way: it takes over without pitching back to
      vertical.
- [ ] Arm it on something already **on a ballistic arc**: it corrects rather than starting over.
- [x] `IMPACT IN` counts down and keeps counting through the burn, the cutoff and the coast.
- [ ] The mark on the target stays on screen, and points from the edge when it is out of view.
- [ ] A target the stack cannot afford reads `TARGET UNREACHABLE` with a shortfall in m/s.
- [ ] With `IcbmConfig.KickAtTheRelease` on (the default now, with no panel control), a target far off the
      plane from `ORBIT 300` (40 N, 10 E: a four-hour coast) keeps a steady predicted miss through the coast and
      lands inside 5 mm, where off it walked 0.35 -> 4.4 -> 1.35 km and landed 1.93 km out
      (`docs/ICBM-OUTSTANDING.md` 1.14).

### 12.7 It lets go of its stack

Separation, the handover and the deployment are flown. No shipped part declares a decoupler, so it
needs a craft built with a stock 3 m decoupler between the launcher and the stack below it.

Re-pointing each tube before it fires was flown, lost and removed — see §12.7a — so the rest
of this section is the only path.

- [ ] A vehicle that cannot point releases anyway after a minute and says so, rather than holding
      warheads until the release altitude closes.
- [x] **With a decoupler fitted**, the launcher separates at cutoff, once, and the log names both
      craft. Flown twice: `separating the launcher from the stack before deploying`, then
      `launcher decoupled onto Rocket_1 as launcher 1, 12 m away - 6 round(s) aboard, 0 in flight`.
- [x] The weapon follows onto the separated craft carrying its magazine, its rounds in flight, its
      arm state, its teams and its IFF policy. Six aboard after the handover, not refilled.
- [x] The ballistic computer follows with it and keeps deploying — all six released.
- [ ] The spent stack is left in `Manual/None` with its engine off, and is not still being pointed.
- [ ] The spent stack drifts clear rather than staying alongside the bus. **Not always**: with the
      release already due, a large first aim correction backs the bus into it (ICBM-OUTSTANDING
      1.22) -- six of six on the 15 deg floor from orbit, no damage, all landed within 9 mm.

**Accuracy, flown 20 August.** With the trim in and tube re-pointing off, six warheads landed
**431 m, 537 m, 607 m, 1.1 km, 1.2 km and 1.4 km** — against 3,100-4,100 m before the trim existed.
All six left within 67 ms and landed within 32 ms of each other, off a cutoff the mod's own
prediction called `0.0 km off`.

What is left is two terms. The ~1 km *spread* is the tube cant, which re-pointing was for and could
not remove — §12.7a. The ~900 m *bias* is that every round landed beyond its own release probe —
`docs/MIRV-NEXT.md` item 2.

**The trim itself is flown and working.**

- [x] The panel and log show `trimming N m/s on the tail` with `thrusters measured at N m/s2`
      beside it. Measured **0.9-2.2 m/s2**, so KSA's translation flags do reach the bus's nozzles.
- [x] It settles rather than hunting: `trimming 1.23 m/s` → `trimmed to 0.010 m/s` in 1.8 s.
- [x] Nothing leaves the bus until it has. Split at `00:05:59.352`, first `round 1 away` at
      `00:06:02.002`.
- [x] Timewarp is held down through the trim as well as the burn.

**What is new since those flights, and unflown.** The trim no longer re-solves a transfer; it
carries the guidance's own cutoff state forward and subtracts what the vehicle is doing, so its
answer no longer depends on when it runs. The clearance wait is sized off the discarded stage's own
bounding sphere and capped at 20 s rather than 90, because holding a salvo back was measured to cost
kilometres.

- [ ] After the split: `waiting to clear the spent stack, N m of M` where **M now comes from the
      stage** rather than being 50, then either `clear of the spent stack at N m` or
      `going ahead ... after 20 s`.
- [ ] **The two numbers in the annotation should now agree**: `owed X m/s at the split, Y after N s
      of clearing`. X and Y within a few per cent of each other is the whole point of the change.
      They read 0.21 → 228.97 before it.
- [ ] The trim runs and ends `trimmed to 0.0N m/s` rather than
      `more than a separation could have cost`.
- [ ] Release follows within a few seconds of cutoff, not a minute and a half. The release probe
      should read close to what the cutoff line said (`own prediction 0.1 km off`), not kilometres
      more — that gap is item 2b and is the thing this shortening is working around.
- [ ] Write down the standoff it settled for and whether it timed out. Twenty seconds at the flown
      0.26 m/s of decoupler shove is about five metres, so expect a timeout and a small number;
      the question is whether that is visibly a problem.
- [ ] The bus still visibly comes off the booster rather than sitting on it.
- [ ] Impacts. Anything worse than the 431 m - 1.4 km best means the shortening did not buy what it
      was meant to.

**Never yet exercised:** whether the bus's ~183 kg of MMH/NTO lasts. Nothing has spent it.
*Superseded: the Heavy MIRV Bus carries about 500 kg (`KSArmoryGameData.xml`), and a long hold once
emptied the jets' 133.8 kg (12.5).*

### 12.7a Turn re-pointing — flown, and it lost

**Settled, and there is nothing to fly here.** Flown on a separated bus with the sequencer on and
the axes latching properly: commanding six degrees off the held line made the vehicle *hunt*, the
six tubes releasing at 5.2, 2.1, 8.2, 12.8, 14.1 and 11.7 degrees off it — against the six degrees
of cant the turn exists to remove. The sweep never came under the gate, every release was a
timeout, and the salvo took three minutes, against 1.7–0.3 km on the same shot without it. So
`RepointBetweenReleases` stayed **off** and was removed on 2026-10-06; the ~1 km spread is the cant.

Reopening it means a different bus — finer RCS, more inertia, or thrusters placed for translation
— which is a craft design change rather than a mod one. `docs/MIRV-NEXT.md` §5 and §5a carry the
numbers and the engine reason.

**Reopened 2026-10-17 for one large turn, and that one works.** A single commanded turn after the split,
not one per tube: on the post-boost bus 90 deg off the held line settled within 0.35 deg in 5.1 s on
1.04 kg, and back in 7.3 s, nothing owed and the shot landing 7 of 7 within 5.1 mm. The real turn onto the
entry airflow (`IcbmConfig.PointRvsAtEntry`) is 160-165 deg and settles in 7.3-9.1 s on both buses. The
six-degree hunt above stands for re-pointing between releases. `docs/RV-POINTING.md`.

### 12.7b A director that rides away on a split

Unflown, and **the case cannot be built from shipped parts alone** — nothing that separates carries
a director. To construct it: root a stack on something that stacks, put a decoupler in it, surface-
attach an **EO director** to the tank above the decoupler, and put a command part above so the upper
half stays a live craft after the split.

- [ ] Before staging, give the head something to lose: a distinctive magnification, tracking on, and
      a shift-clicked designation.
- [ ] Stage the decoupler. Expect **one** director in the panel afterwards, on the upper craft, still
      at that magnification and still watching what it was told to. The bug being fixed looks like
      *two* — the second parked at default zoom watching nothing.
- [ ] The log names both craft, as the weapon roster's handover already does.
- [ ] With **two** directors on the separating half: both follow, and their ordinals stay in part
      order. This is the path the handover's ambiguity rule was changed to open, and it has no
      in-game evidence at all.
- [ ] Control: split a stack whose director stays on the *lower* half. Nothing should move and
      nothing should log.
- [ ] A Pantsir on a decoupler exercises both rosters at once, since its roof director shares the
      launcher's part Id. They search independently and must agree — a disagreement shows as the
      sight and the weapon reporting different craft.

### 12.7c Shell labelling and the overrun warning

Both unflown.

- [ ] Fire the CIWS at something and confirm all four events — shot down, expired, arrived,
      detonated — read `shell from barrel N` and never a negative number. **Seen in game on 2026.9.22.5482**: shot down, expired and detonated all read `shell from barrel N`; `arrived` was not produced.
- [x] Confirm missiles still read `round 1..12`. The tube path is unchanged but shares the call.
- [x] Load a scene and confirm the ~48 s first frame produces **no** warning about rounds lagging,
      with an empty sky. It should appear under **Verbose log** only. **Seen in game on 2026.9.22.5482**: KABOOM loaded with nothing in the air, no lag warning.
- [x] Then warp hard with a salvo in the air and confirm the warning still fires on the *first*
      such frame. That is what the per-kind rate limit exists to protect: with one shared counter
      the load frame spends the slot and the real overrun is silent. **Seen in game on 2026.9.22.5482**: the first frame at 1000x with a 57E6 up warned.

**And the site shot two of them down.** The Pantsir at the target detected a warhead at 20 km, fired
two interceptors, killed it at 11 m, re-laid on the next at 4.1 km and killed that at 15 m. The two
it picked were the most accurate of the salvo, because flying accurately means flying at the
defended point.

### 12.7d The aim correction is allowed to walk past its own best

Unflown, and headless only. The predicted miss is not a monotonic function of the aim, so
`AimCorrection.WorseBeforeStopping` is 12 rather than 3 and the loop crosses a patch of cycles that
make it worse before it improves again. Headless at 7,645 km that is 15.74 km of flown miss down to
1.15; 2,000, 3,459 and 5,000 km are unchanged. Read it off the `aim: bias N km, predicted miss N km`
lines under **Verbose log**.

- [ ] Fly a long shallow shot and watch those lines. The predicted miss **rising for a few seconds
      and then falling again** is the loop crossing the hump, not a failure.
- [ ] The bias stops moving before cutoff and the arrival commits. A loop still walking when
      `IcbmProgram.LatchArrivalWithinSeconds` runs out is frozen wherever it happens to be, which is
      the one thing more patience can cost.
- [ ] Impacts at the flown 3,459 km geometry are no worse than the 431 m - 1.4 km group. Nothing
      about that range changed headlessly, so anything that did move is the extra patience.

### 12.7e The bus's pointing band — three changes, flown as one arm

The separated bus held a **9.63 degree** pointing band and it was almost all one artefact. KSA
widens `AngleDeadband` to what one control period of the minimum thruster impulse can produce — a
stability guard, so the tracker is not asked to settle inside its own quantum — but it takes a max
against the standing value and nothing lowers it. At the frame the bus becomes its own vehicle its
mass properties resolve and the rate bit momentarily reads **55 deg/s**; `0.2 x 55 = 11.04`, and
that one frame set the guard for the entire deployment.

Measured, same aim point, arms interleaved:

| | base | with all three |
| --- | --- | --- |
| `AngleDeadband` | 11.40° | **0.20°** |
| pitch/yaw rate bit | 0.393 °/s | **0.027 °/s** |
| **pointing band, separated bus** | **9.63°** | **0.37°** |
| band while attached | 0.70° | 0.31° |

- [ ] **The band holds at ~0.37°.** Read `Rocket_N control:` under **Verbose log**. One reading of
      a few hundred degrees at the separation frame is the transient and is expected; a *second*
      one, or a band that stays wide afterwards, means the profile assignment is not landing.
- [ ] **No chatter.** A deadband below what the thrusters can settle inside is a limit cycle rather
      than precision. `0.2 x rate bit` is 0.005° against a 0.20° floor, so the guard is not binding
      — but watch the bus for buzzing, and watch RCS propellant to the last release.
- [ ] **The ascent is unharmed.** `SetAttitudeProfile` also sets `RateLimit`, and Strict's is
      30 deg/s against Balanced's 5. The commanded direction is still limited by the ascent
      profile's angle-of-attack limiter, so this should only make small corrections quicker.
      Anything that looks like a snap or a slew off the pitch programme is this.
- [ ] **The trim still converges.** Nozzles at ~394 N give 0.25 m/s², so a direction moves 1.0 m/s
      inside the 4 s it has to prove itself. Watch for `nothing left aboard moves the bus` or
      `the trim stopped closing`, either of which means the cut went too far. First flight trimmed
      to 0.032 m/s against a baseline 0.010, which is worth watching over a batch rather than one
      shot.
- [ ] **Warheads leave on the line.** `warhead away from tube N, X deg off the salvo's line` — the
      first flight read 0.00 for all six. That number is the band converted into what it was
      costing.

### 12.7f The bus's divert reach — nothing here has been flown

Headless only. `ReachDisplayTests` pins that the outline and the refusal are the same ellipse and
that the axes are carried back from the arrival, but no flight has drawn one — and the two things
only a flight can settle are whether the region lands on the right ground and what it costs the
frame.

Fly a MIRV shot, and once the burn is over and the bus is coasting:

- [ ] With **Designate by clicking the world** on, an outline appears on the ground around where the
      warheads are going, a few kilometres across. It sits *around* the aim ring rather than beside
      it — a region drawn a planet's turn out of date lands hundreds of kilometres downrange.
- [ ] The cursor ring is the designation colour inside it and grey outside, with **outside reach**
      beside the cursor. A click outside does nothing at all: no new row on the panel, no line in
      the log.
- [ ] A click inside adds a target. Its ring is drawn dimmer than the lead's, numbered to match the
      panel's list, and it does not move when the planet turns under it.
- [ ] The panel's `Divert reach:` line agrees with the picture — the metres it quotes are about the
      radius of the outline, not four times it.
- [ ] **The frame cost.** `icbmdraw` in the mod-frame line was 11.1 ms of a 15.1 ms frame before
      this; the worst frame is the number to read. The outline and the rings are painted by the
      ring pass now (`Ksa/GroundRings.cs`), not draped. And `reach on <craft>` in a verbose log carries
      what one pricing flight took.
- [ ] Turning **Show what the bus can still divert to** off stops both: no outline, and no
      `reach on <craft>` lines.

### 12.7g A walk between targets, priced at what the bus spends — flown 2026-10-10

Hops are priced at what the trim pays on the bus's own axes and at the reach of the slot each is flown in, and the
stack wait holds only the split. `docs/MIRV-TARGETS.md`, "six stops to the ground".

- [x] Six targets 4 km apart from the pad: every bus plans the stops it can pay for (four), keeps the other warheads
      aboard, and releases every stop it planned, millimetres from each target. Scenario, two worlds, 16 of 16.
- [x] Seat 1 walks like the rest: nothing holds a hop off the spent stack once the first warhead is away.
- [x] At 12,900 km the stack wait no longer holds the first correction: 2.3 mm median against 26 mm, and from orbit
      every bus still keeps to its keep-out.
- [ ] By hand: with six targets placed, the panel says how many stops the walk will fly and that the rest stay
      aboard, before launch.
- [ ] The reach ring on the ground is smaller than it was before the per-axis price, and a click inside it is a stop
      the walk then flies rather than one it drops mid-flight.

### 12.7h The heavy post-boost bus -- flown 2026-10-17

`KSArmory_Prefab_PostBoostBus`, flown on its nozzles as the old bus; nothing commands its engine. `docs/POSTBOOST-BUS.md`.

Since 2026-10-20 it is the **Heavy MIRV Bus**, the only bus, under the six-RV bus's Id `KSArmory_Prefab_MirvBus`,
with the old bus's 27 subparts first in their order and the engine and seventh RV appended.

- [ ] It shows in the editor as "Heavy MIRV Bus", and no other bus is listed.
- [ ] A save carrying the old bus (`tools/scenario.sh mirv`'s, a shot-batch save) loads with nothing thrown, and the
      rocket carries the new bus: seven RVs, the engine, its propellant carried over.
- [ ] That rocket flies a shot from the loaded save.
- [ ] Saves made with the interim `KSArmory_Prefab_PostBoostBus` (`TEST PBB GeoSat FAT`, `PBB SCALE 8`) lose that craft
      and are rebuilt with `tools/make-rocket.py`.

- [x] One target at 6,180 km on `TEST PBB GeoSat FAT`: 7 of 7, twice, 3.8 and 6.2 mm worst; the engine idle pad to impact.
- [x] Seven targets 2.5 km apart: each warhead on its own target, worst 5.6 mm.
- [x] Each RV's base motors light for 0.6 s on release and spin it at half a turn a second.
- [ ] In the editor: listed under Weapons, stacks on a 3 m tank without sinking, seven RVs seated, colliders right.
- [ ] By hand: switch the engine on and off from the popup's Active boxes, then prograde and retrograde still hold.
- [x] The bus turned onto its RVs' entry airflow after the split (`PointRvsAtEntry`, on since 2026-10-18): every RV meets the air
      0.1-0.3 deg off it against 162-164 deg without, on both buses, one target and the seven-target walk; paired over
      96 buses at 6,181 km it is no worse on the worst warhead (0.82x, 0.86x). `docs/RV-POINTING.md`.
- [x] The same at 2,000 km with a walk: on and off walk the same two stops of four, 0.9-2.1 mm, the bus turning 28 s
      after the gate (2026-10-18). Paired, the worst warhead is 0.92x [0.64, 1.33] -- the one cell the declared bar fails.

### 12.6 It gives the vehicle back

- [ ] **Abort** stops the engines and returns attitude control. Flying by hand works immediately
      afterwards.
- [ ] Disarming mid-flight does the same. *Half seen 2026-11-18 on `SOLVER SCALE 1`: armed, disarmed 20 s into the climb,
      and KSA's attitude hold read back `Manual` on every frame after; before the hand-back was queued for
      `AttitudeHook`'s window it stayed `Auto`, and a save made after one kept KSA's hold firing the RCS on the pad.
      Flying by hand afterwards was not tried.*
- [ ] Destroying the craft mid-flight does not throw, and nothing in the log complains afterwards.

### 12.6a It survives a save — flown 2026-10-11

- [x] Designate two or three targets, give them warheads, move the lead, change a setting (loft or
      **Warp the coast**), save, and reload: the targets, their counts, the lead and the setting are
      all back, and the log says `settings and N target(s) restored from the save, disarmed`.
      `saves/<save>/KSArmory/ballistic.json` holds them under the craft's name.
      *2026-10-11: two targets, Loft 1.15 and ArrivalPreference 0.4, saved under a new name mid-burn and
      loaded in a fresh game: all back, "2 target(s) restored from the save, disarmed". It found that the
      open save was never known (`Ksa/SaveHook.cs`).*
- [x] The computer comes back **disarmed** even if it was armed when saved. *Saved armed and burning.*
- [ ] Save mid-coast with the computer armed, reload: nothing throws, the computer is idle and
      disarmed with its targets, and nothing fires the engines.

### 12.8 Timewarp

A burn now asks `WarpPolicy` to hold the world down, the same way rounds in the air do. This is the
section that proves it, and it is the failure that produced a 3,255 km miss before it existed.

- [ ] Arm a shot and wind the timewarp up hard. The mod should hold it down and log
      `timewarp held at Nx`. It must not sit at 1000x while the engine burns.
- [ ] Move the speed yourself while it is held: the mod stands down and logs
      `timewarp not held`, rather than fighting you for the control frame by frame.
- [ ] If a slowdown is refused outright, the burn is **abandoned** and the log says why. Check the
      vehicle is handed back rather than left pointing at a target it can no longer reach.
- [x] After cutoff the hold is released — the coast is not integrated by anything, so warping
      through it is fine and should be allowed. *2026-10-11: it was not -- the post-boost loop read as
      correcting for the whole coast and held it at 6.8x; fixed, a four-hour coast now warps in nine seconds.*
- [ ] `Config.LimitWarpInFlight` off restores the old behaviour. Expect a large miss; that is the
      point of the setting, not a bug.

- [x] **A target's burst height puts the burst over it.** Flown 2026-11-18 on `SOLVER SCALE 1` to 24S 62W with
      `fuse=1500`: seven of seven burst 1,501 m up and 0.86 m from straight over the aim.
- [ ] Two targets of one bus at different heights, one on the ground: each warhead bursts at its own target's.
- [ ] A target's height set on the Ballistic tab survives a save and a reload, and "default" gives back the
      Tuning tab's.
- [x] **A bus engine staging lit is held off.** The same flight: lit by the first stage at liftoff, switched off,
      logged once; the shot went on as before. The Ballistic tab's line was not looked at.
- [x] **Under `HopsBurnTheEngine` a hop lights the bus engine through the hold.** Flown 2026-11-18 on
      `SOLVER SCALE 1` once its tank was repaired: six hops of 58.6-145 m/s, each stopped with 1.01 m/s for the nozzles.
      A bus saved with its tank as `Thruster` alone burns nothing (`tools/repair-saves.py --fix`).
- [x] **The pad plans no more stops than the bus.** Flown 2026-11-18 on `SOLVER SCALE 1`, seven targets 300 km apart from
      12,902 km with every walk flag on: the pad planned 2-3 on the bus's 134 kg, the bus 3 after the split.
- [ ] A click on the pad outside the outline at that spacing is refused, and one inside it is taken.
- [x] **The wide walk ships on.** Flown 2026-11-18/19 from 12,902 km: seven 300 km apart on 24 of 24 buses,
      400 km on 16 of 16, 500 km on 8 of 8, every warhead within 4.3 cm; a `KSA Real SRB4` stack seven 300 km
      apart within 2.4 cm. `docs/WIDE-SPREAD.md` step 7.
- [ ] The Ballistic tab's expected walk on the pad reads "estimating the walk" and then the pad's count, not 0 -> 1 ->
      7, and says "the coast is too short for more" on a short shot. Logged in flight; not looked at.
- [ ] A short shot with several targets offers a loft before launch, and **Fly it** sets it. Logged 2026-11-19 at
      2,000 km: loft 1.65 for 3 of 7. The button not pressed by hand.

---


## 13. The Mk 15's authored art

The CIWS moved off the generator onto an atlas of its own, `Meshes/KSArmory_Ciws.glb`. Same part Id,
same three subparts; the pivots, muzzles and colliders moved with the geometry.

- [x] It loads, crews, traverses, elevates and fires from all six barrels — flown on
      2026-09-19, and judged by eye to look right.
- [ ] A save holding the old CIWS loads with the new art and nothing in either log complains. The
      subpart Ids did not change, so it should.
- [ ] Nothing on the head passes through the cheeks from −25° to +85°, the FLIR included. That was
      swept in Blender.
- [ ] Tracers leave from the muzzle clamp, not from inside the barrels or ahead of them.
- [ ] No speckle or flicker on the truss plates at range — they are the thinnest geometry in the
      atlas and the likeliest place for a mip to find the background.

## 14. Air bursts, Tsar Bomba and bursts over the atmosphere

Flown through the bridge and the drop scenario on 2026.9.22.5482; `docs/NUCLEAR-EFFECT.md`, *The
air burst, and Tsar Bomba*, has the numbers.

- [x] A 20 kt burst 900 m up stands its cap clear of the ground over a short column that stops well
      under it, and the blast front bends the view as a dome reaching down to the ground.
- [x] Tsar Bomba, 50 Mt at 3-4 km, is a flat anvil about 65 km high and 97 km across ten minutes in,
      and neither blooms white nor reads as a hollow ring.
- [x] 1 Mt at 40 km grows no mushroom: a fireball five times its dense-air size and a ball of debris
      climbing away with nothing under it.
- [x] 50 Mt at 100 km leaves no cloud: a white-hot glow, then an orange shell stretched along the field,
      red and fading within two minutes.
- [ ] **The debris shell from the ground, by eye**, day and night -- only flown from 400-900 km off.
- [x] 1.4 Mt at 400 km turns a night sky red for minutes, and leaves only a lavender cast by day.
- [x] An air burst's report is heard twice from well above its Mach stem, once from the ground in it.
- [x] Against the rocket on the NUKE pad a surface burst dents more than it did, and the same yield
      higher up dents less; an air burst's stem pushes level, 12° off the line from the burst.
- [x] A B61 with a 1,000 m fuse and a 25 m/s chute, dropped from 3 km, bursts 1,000 m up 4 m from the
      sight's ring.
- [ ] **The cloud lighting, by eye.** A cloud now scatters only the light each step blocks, with the sun
      gain doubled: a 20 kt cloud is about as bright as before and softer in its billows. Is it a look
      to keep?
- [ ] **The burst tool's height slider and Tsar Bomba button**, and the B61's Tuning rows -- burst
      height, parachute, Tsar Bomba -- used by hand.
- [ ] **A low air burst over land from the ground**, looking up: no burned patch or fallout, a thin
      column, the collars round it rather than floating.
- [ ] **A 50 Mt burst on the frame rate** from where a player would watch it.
- [x] 50 Mt 70 km over the 5"/54 mount loads none of its parts, where it loaded two before the blast
      went by the air at the burst; at 33 km it still breaks one.
- [x] 50 Mt at 37 km over the camera is heard and shakes the view 59 s later at 11 kPa, where it was
      silent; 3.8 Mt at 77 km is faint at 150 Pa. **By ear**: [ ] the delay and the loudness sound right.
- [x] A burst on the Moon is a half-second flash inside its thrown dust, not a fireball glowing for
      seconds; Teak's ball is 27 km across and gone in under 4 s.
- [x] 20 kt at 21 km raises no white cap and no Wilson cloud, and glows faintly purple at night; the
      same at 5 km condenses white. **By eye**: [ ] the purple's strength at dusk.
- [x] Starfish, 1.4 Mt at 400 km, fills the night sky at 1 s and stands on the limb as a bubble stretched
      along the field, gone by 16 s. **By eye**: [ ] from the ground under it.
- [x] Teak, 3.8 Mt at 77 km, sends a faint red sphere out over the limb, a hollow ring by six minutes.
      **By eye**: [ ] from the ground a thousand kilometres off, and the Display switch.
- [x] 50 Mt 4.8 km up leaves no black blobs round its stem: the Wilson shell's density is set against its
      radius, where it had drawn as dark smoke at every size. **By eye**: [ ] how strong the shell should read.
- [x] Three bursts at 400 km each show their glow and shell, and the two newest their aurora, where one of
      each kind was drawn and the aurora jumped between bursts.

---

## 15. Gun tracers and shell smoke

Tracers are the mod's own compute pass now (`Shaders/KSArmoryTracer.comp`), one round in
`TracerEvery`, and the rest of a belt a faint grey streak. The particle trail and the gizmo line per shell
are gone; the line stays as the fallback when the shader pass is off. Everything ticked here was
played through by the owner on 2026-09-29.

- [x] A Phalanx burst draws as a string of glowing tracers, brightest at the head, thinner and
      dimmer downrange, with the ground and trees behind them. **Seen through the bridge's `watch`
      at 0.1x and 0.2x on 2026-09-29.** 0.02 ms of GPU a frame with a burst in the air.
- [x] At 1x each streak is about 44 m. Not captured: the bridge's calls are slower than a CIWS shell
      lives, so look by eye.
- [x] Paused, a tracer is a glowing dot rather than a rod.
- [x] The rounds between tracers show as faint grey streaks against the ground and the sky, and
      are never mistaken for a tracer. **Settings → Display → Rounds between tracers** sets how
      bright, 1.5 by default against a tracer's 24. The first version darkened instead, and was
      reported invisible in play on 2026-09-29.
- [x] Tracers stay up with the UI hidden (F2), and switch back to lines with **Shader pass** at zero.
- [x] With the UI hidden (F2), a click on the world still fires with **Fire at the mouse** on, and
      shift-click still locks. Reported broken in play on 2026-09-29; the click now also runs from
      the step when the UI pass does not.
- [x] With the UI hidden (F2), load a save holding a weapon: the log says `crewed <craft> launcher 1 of
      1` with the UI still hidden, and auto-engage fires at a drone. Flown on 2026.12.7.6067: the
      Pantsir in TARGET PRACTICE was crewed 0.2 s after the load and fired six missiles.
- [x] With the UI hidden, drop the stage a launcher is not on: the weapon and its ballistic computer
      follow the piece that carries it, and the panel lists that piece when the UI comes back. Flown on
      2026.12.7.6067 with TEST HOT SINGLE staged in orbit; the load restored its settings with the UI
      hidden too.
- [ ] The same split with a round in the air and the chase or the sight on: the view stays with the
      piece that carries the launcher.
- [x] A burst fired by hand runs to its end while the mouse flicks the gun around with mouse aim on,
      spraying along the sweep. Reported stopping mid-burst in play on 2026-09-29: the lay moves with
      the cursor and the burst was cut the moment the drives fell behind it. An automatic burst
      still stops when the gun swings off its target.
- [x] A Phalanx firing through a long string of kills stays audible. Reported going silent in play on
      2026-09-29: its sounds had no priority, so at FMOD's 128 they lost every real voice to Core's
      explosions at 123–124. Now 110. Watch KSA's Audio Debug window, where a silenced sound is
      marked `(virtual)`.
- [x] At night the rounds between tracers are not seen at all, and at dusk they fade rather than
      switching off: they are sunlight off the round, full with the sun 10° up and gone at 6° below.
      Only the tracers should show in the dark.
- [x] The glow ends where the tracers burn out, just short of where the shells expire, and the burnt-out
      tracers carry on as faint grey streaks with the rest.
- [x] The Pantsir's and the M197's belts look right at 1 in 4 — and a Pantsir tracer 30 mm wide.
- [x] A tracer passes behind a hill or a hull rather than over it.
- [x] A 5"/54 shell bursting in the air leaves a black puff that grows and hangs for 20–30 s. The log
      says `shell smoke` at every burst, 4 km up in the gunnery scenario, and the first version was
      seen as faint smudges beside KSA's white explosion smoke; it was then made larger (12 m,
      growing to 36 m) and that has not been looked at.
- [x] No puff from a shell bursting on the ground, and none on the Moon.

## 16. Built-in weapon families as data, and switching one off

Every built-in now registers from `src/KSArmory/KSArmory/<Family>.xml` (`docs/BUILTINS-AS-DATA.md`).

- [x] **16.1** Each family flew after its move: rails (`head-on`), guns (`gunnery` on the Mk 42, CIWS and
      M197), sensors and countermeasures and the YAL-1 through the bridge, strategic (`drop`, `mirv`).
- [ ] **16.2** Untick **Guns** under KSArmory > Built-in weapons, restart, and load `CIWS`: the craft is
      there with its Phalanx as plain structure, the Phalanx is gone from the editor's list, and the log
      says "family Guns switched off".
      *Flown 2026-10-21 with Guns off in `builtins.json` rather than the menu, on `5inch_gun`: the log
      said it, hid 3 parts, the save loaded with all six vehicles and crewed nothing, no exceptions. The
      menu and the editor list not yet seen.*
- [ ] **16.3** With Guns off, a craft carrying a Phalanx and a B61: the B61 keeps the settings it
      had (its team and the rest of its `SystemConfig`), not the Phalanx's.
- [ ] **16.4** Tick it back, restart: the Phalanx is a weapon again and both keep their settings.
      *Flown 2026-10-21: switched back on, Guns registered 8 and `gunnery` passed, 4 of 4 drones. The
      settings half not yet checked.*
- [x] **16.6** With Guns off, a pack defining `KSArmory_Prefab_Ciws` again owns the part: flown
      2026-10-21 with a 99-round belt on `CIWS`, `gunnery:2,head-on` PASS, 99 shells, 2 of 2 drones, and the
      Phalanx left in the editor (2 parts hidden, not 3). With Guns on, the pack is refused and told which
      family to switch off (`ArmouryTests`).
- [x] **16.5** `KSARMORY_NO_BUILTINS=1`: the log says none registered, and every KSArmory part loads as
      structure. *Flown 2026-10-21 on `5inch_gun` (through `WSLENV`): "none registered", the example mod's
      Mk 82 the only weapon, the save loaded and crewed nothing, no exceptions.*
- [x] **16.7** Every weapon flies as a pack. The example mod's copy (`tools/export-example-copy.py`, every Id
      renamed to `ExampleCopy_`) with every family off, on saves turned onto its parts by `tools/copy-save.py`,
      flown 2026-10-21: `gunnery` on `5inch_gun (copy)` 4 of 4 drones; `gunnery:2,head-on` on `CIWS (copy)` PASS;
      `head-on` on `rocket missile (copy)` 15 m from the drone; `drop` on `B61-13 (copy)` 0 m from the ring;
      `mirv` on `TEST PBB GeoSat FAT (copy)` 7 of 7 within a millimetre. No exceptions. Found and fixed on the
      way: a pack's files were read one at a time (`Sim/PackFiles.cs`).
- [ ] **16.8** The copy's sights, IRST, dispensers and YAL-1 in flight. *All off* and *All on* were clicked
      in game on 2026-10-21: the 22:02 session started with every family off and no weapons, and the switch
      file was then left at `"Disabled": []` in the menu's own format.

## Reporting back

Most useful, in order:

1. `Logs/KSArmory.log` — the whole file. Especially `ERROR` lines with stack traces.
   the newest `Logs/KittenSpaceAgency.*.log` too if the part or XML is misbehaving.
2. Which checklist item failed and what you saw instead.
3. A screenshot for anything visual (2.2 especially).
4. For guidance misses: the fuse trigger ranges off the `detonated` lines and the closest
   approaches off the `expired` ones, plus whether it lagged behind or overshot.
