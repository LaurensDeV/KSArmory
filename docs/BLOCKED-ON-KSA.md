# Blocked on KSA

Things this mod wants and **cannot build**, because the game does not expose what they need. Not a
backlog — `CLAUDE.md`'s *Not done* section is the backlog, and everything in it is this mod's own
work. Everything here waits on RocketWerkz.

Each entry cites what the decompiled corpus says, so a claim can be rechecked after a KSA update
rather than taken on trust. **Recheck this file when the game moves** — the whole point of it is
that some of these will quietly become possible.

Findings are against KSA **2026.12.16.6121**, read from the decompiled source, not flown entry by entry;
citations are against 2026.11.10.5801 unless an entry names a later build, since only the drag and light pre-pass entries' files moved. Paths are relative to
`../ksa-game-assemblies/current/src`, and shaders to the install's `Content/Core/Shaders`. A line number is
where the member was on the build its entry cites; search for the member it names.

## Recheck after a KSA update

Tick when rechecked against the new build, then untick for the next one. `tools/ksa-api-diff.sh`
will not surface any of these — none is a signature change, and most are a call that does not
happen rather than a member that moved.

- [x] Secondary viewport gets the planet, atmosphere and lighting passes — **partly**: terrain, sky,
  clouds and ground clutter, not the ocean, trails or clustered lights; unchanged in 6121; see the entry below
- [x] A secondary viewport's terrain is shadowed by cascades fitted to its own camera, not the main one's
  — **partly, in 2026.10.13.5602**: not shadowed at all unless `PlanetRenderer.ViewportShadows` is set,
  which is the picture the entry below asked for; unchanged in 6121
- [x] `Camera.NearbyCelestial` is set per camera rather than only for the frame viewport — **partly,
  in 2026.10.7.5541**: the field is still the frame camera's, but `Camera.GetEffectiveNearbyCelestial`
  (`KSA/KSA/Camera.cs:166`) resolves one for any camera, and the planet and atmosphere passes read that
- [x] Wheel, suspension or steering module exists — no, still none in `ModuleList.CreateModules` in 6121 (6067 added `Antenna`)
- [x] Custom part modules can be registered without patching — no
- [x] An exhaust bends the light behind it — no: `VolumetricExhaustRenderer._hasRefractionInstances` is only ever set
  false in 6121, so no engine shimmers
- [x] Public accessor for the volumetric trail renderer — no, still `Program._volumetricTrailRenderer`
- [x] **A hook that hands a mod the frame's command buffer** — none; the day it exists, `Ksa/CloudPassHook.cs`'s
  prefix on `SunbloomRenderer.Render` can go
- [x] **A hook between applying the vehicle solvers and snapshotting them** — none; delete `Ksa/AttitudeHook.cs`'s
  patch the day this exists
- [x] **A menu a mod can add a submenu to** — StarMap's Mods menu takes a button only; the `BeginMainMenuBar`
  append in `Ui.DrawMenuBarEntry` goes the day it takes more
- [x] **`DistanceReference.IsValid()` stops requiring 100 km** — unchanged in 6121, and **moot since 5801**: neither
  the atmosphere nor the ocean has an `IsValid()` any more; see the entry below
- [x] **`PhysicsStates.ComputeDrag` is still a body-fixed drag box over the mass, with no lift, no
  Mach term and no restoring torque** — **no longer, in 5901**: a craft in air is flown on its
  aerodynamic mesh, per panel, with Mach, lift and a moment, and the box is the fallback. The lead now
  samples the engine's loads and flies the moment; see the entry below. And
  `IcbmConfig.FlyAnyRange` lets a short shot steer at any angle of attack because nothing here can
  tip a stack over: an aerodynamic moment would make that a way to lose the rocket. 5949, 6067 and 6121 keep the same laws,
  only passing the bubble origin into `PhysicsStates.ComputeDerivatives` rather than moving it between RK stages
- [x] **`RecomputeImmersion` rotates `MassToGeometryAsmb` into the planet's frame**, or buoyancy
  gets a centre of its own — not yet; see *A floating craft's waterline depends on where it is* below
- [x] **A kitten can walk on a vehicle** — `IsGroundSurfaceFor` accepts something other than a
  static handle — not yet; see *Walking on a craft* below
- [x] **KSA bursts a tank on `RatedPressure`, or gives a liquid a pressure** — neither yet. The rated
  pressure and stored gas arrived in 2026.10.25.5707 and gas venting is built; for a liquid the mod would
  rather read the game's bar values than its own 0.2 bar leak and 2–4 bar ram prestress. 5949's pressure-fed
  and gas-generator rockets state a design feed pressure (`RocketFeedSystem.TANK_PRESSURE_MAX`, 3 bar), but no
  tank holds one yet, in 6121 either. See *A tank's
  pressure and its walls* below
- [x] **KSA's destroy runs warm the first time it is called** -- its assemblies compiled ahead
  (ReadyToRun), or a debris split that no longer does first-time work -- **delete
  `JitWarmup.EngineTypes` the day it does**; 6121's `KSA.dll` is still IL-only; see the entry below
- [ ] **A round's fin lift can come from the engine's aero** — a subpart in the aerodynamic mesh,
  pressure below Mach 1.3, and a control surface that deflects; none yet in 6121; 6067's aero voxels are a debug view of colliders or part meshes. See *A round's turn
  from the engine's aerodynamics* below
- [x] **A body declares what its air is made of** — **partly, since 5801, 5901 adds its viscosity and 5949 an equilibrium table nothing calls yet**: a gas mixture with mole
  fractions and a γ by temperature; see *A body's magnetic field and what its air is made of* below

**Rechecked against 2026.12.16.6121, from the source only.** Nothing on the list moved. `Program.OnFrame` and the
phases under it keep their order, `PrepareFrame` gaining a wait on the new comms job and a shadow-map resize;
`_volumetricTrailRenderer`, `ViewportShadows`, the immersion maths, the pre-pass early-out and `KSA.dll`'s IL-only
header are as 6067 left them. What moved is the signal rule (`docs/KSA-MODDING-NOTES.md`).

**Rechecked against 2026.12.7.6067, from the source only.** Nothing on the list moved. `PrepareWorker` and the
order around it, the command-buffer hook, `_volumetricTrailRenderer`, the immersion maths, `IsGroundSurfaceFor`,
tank pressures and `KSA.dll`'s IL-only header are as 5949 left them. The opaque pre-pass became a G-buffer drawn
into the scene's own depth (*A bright light far away* below), and a probe now needs a signal to be fully
controllable (`docs/KSA-MODDING-NOTES.md`).

**Rechecked against 2026.11.25.5949, from the source only.** Nothing on the list moved. The flight order around
`PrepareWorker`, the command-buffer hook, the module list's contents, the immersion maths, ground contact,
tank pressures and `KSA.dll`'s IL-only header are as 5901 left them. What did move is the light pre-pass,
which now keeps roughness in a target of its own (*A bright light far away* below), and a save of another
solar system, which now rebuilds the system's renderers mid-session (`Program.SwapSystem`).

**Rechecked against 2026.11.10.5801, from the source only.** Two things moved. The atmosphere is no longer
isothermal: `PhysicalAtmosphere` (`KSA/KSA/PhysicalAtmosphere.cs`) is built from a sea-level pressure, a
layered temperature profile and an `AtmosphericMixture`, and `PhysicsEnvironment` now carries the air's
temperature and speed of sound — which leaves the 100 km `IsValid()` trap with nothing to bite, and gives a
body a composition and a γ. And each craft gets an aerodynamic mesh built from its colliders
(`PartTree.AeroMesh`), which so far is only drawn and dumped: `PhysicsStates.ComputeDrag` is unchanged and
`Sim/DragShape.cs` still matches it. Everything else is as 5707 left it, with citations re-derived.

Earlier builds' recheck notes are in this file's git history.

---

## A tank's pressure and its walls

**Arrived in 2026.10.25.5707, and taken up; unchanged in 5801.** `AsmbTankTemplate` derives a
`RatedPressure` from the wall material's yield stress over a safety factor of two and thin-wall hoop and
dome-crown formulas (`AsmbTankTemplate.cs:23`, `TankGeometry.PressurePerWallStress`), and
`Tank.RatedPressure` carries it (`Tank.cs:79`). `Tank.CanHold` (`:808`) takes a gas only into a rated tank,
as a single-reactant mix, and a gas mole's `ContainerPressure` and `GetPressure(mass)` (`Mole.cs:15`, `:87`)
give its pressure; `GetPressure` is zero for anything but a gas. Liquids are still unpressurised, and nothing
in KSA reads `RatedPressure` but `CanHold` and the moles it builds, so KSA bursts nothing on it. `Ksa/Leaks.cs`'s write path still
mirrors `Vehicle.DepleteConsumables`, and since this build a holed gas tank vents by that pressure
(`TankLeak.GasFlowKgPerSecond`).

**What the mod does with it** (`Sim/TankWall.cs`, flown 2026-10-30). A dart or a fragment holes a tank only
with more energy than shearing a plug its own size out of what is left of the wall there; a dart that stops
dents it (`Sim/WallCraters.cs`), so hits on one spot add up, and a burst holes it regardless. A holed gas
tank bursts where its pressure beats the hoop stress a through-crack of the opening's radius stands, read
off the wall's thickness and yield against `Tank.RatedPressure`, with one aluminium-like toughness since KSA
declares none. Fragments still make no holes, so only a shell's opening can burst a tank.

**What is still a guess.** A liquid has no pressure in KSA, so `Sim/TankLeak.cs` holds every liquid tank at
its own 0.2 bar, low enough that the depth of a hole and the pull the craft feels still decide a leak, and a
liquid tank going up is still a flat one fire in five (`PartFire.FlashoverChance`). A part's toughness
against a hit stays its mass to the two thirds (`Sim/PartToughness.cs`); the wall decides only whether a hit
gets through. KSA itself bursts nothing on `RatedPressure`.

**Waiting on KSA: a liquid tank's pressure.** Because a liquid has none in KSA, the mod invents two: the
leak's 0.2 bar above, and a flight tank's 2–4 bar of operating pressure for the planned hydrodynamic ram's
prestress (`docs/HYDRODYNAMIC-RAM.md`) — the load in the skin that lets a round's push through the liquid
split a tank. **We would rather model the actual bar values the game gives**: the pressure a tank is run at,
and how it changes as the tank drains or is topped up. Both of the mod's numbers go the day KSA has them.

## The first kill of a session pays for KSA's destroy running cold

**What it costs:** the frame a session's first craft is destroyed. On the Mk 42, 2026.9.22.5482,
`Universe.DestroyVehicleFromEvent` took **28 ms** the first time and 4-11 ms after, nearly all of it
`PartFailure.ShedDebris` building up to twelve debris pieces as vehicles. The mod's own detonation on
the same frame was 12.8 ms cold.

**What the mod does about it.** `Ksa/JitWarmup.cs` compiles the path on a thread of its own at load:
this mod's assembly, which takes its detonation to 2.6 ms, and `EngineTypes`, the engine's half,
which takes the destroy to 23. The rest is not compilation -- with all of `KSA.dll` compiled it stayed
at **21.9 ms** -- so it is first-time work inside the debris split that only the engine can do earlier
or cheaper. The frame went from 44-45 ms to 33-34, flown twice with `gunnery:2`.

**Re-measured on 2026.10.25.5707, still worth keeping.** The engine has been built with the JIT optimiser
on since 2026.10.19.5638, but `KSA.dll` is still IL-only — on 5801 too (its CLI header has `ILONLY` set and
no managed native header), and the destroy still goes through `PartFailure.ShedDebris(vehicle, 12)`
(`Universe.cs:2018`). Flown on 5707, once each with `gunnery:2`, `fire` worst on
the first kill against the second: **31.1 ms against 5.6** with `EngineTypes`, **46.8 against 5.2** without.
Not re-flown on 5801.

**When to delete `EngineTypes`.** When KSA ships its assemblies compiled ahead, or its first destroy
costs what a later one does. The check: comment out the `EngineTypes` loop, fly
`KSARMORY_SCENARIO_VERBOSE=1 ./tools/scenario.sh gunnery:2`, and read the `fire` worst on the first
kill's `mod frame:` line against the second kill's. Within a few milliseconds of each other, the list
is buying nothing and goes. The mod's own assembly stays warmed either way: that half is this mod's
code, and no KSA change touches it.

## Aerodynamics have landed, and the gun's lead samples them

**Not blocked — the opposite.** In 2026.11.16.5901 a craft in air is flown on its aerodynamic mesh, and
the gun's lead now flies a target on the engine's own loads and turns it under their moment.

**What the engine does.** In air, `PhysicsStates` (`:1055`) takes the craft's published surface flow and
flies `ComputeAerodynamicLoads` (`:1173`): per panel, a pressure coefficient by the **Local Inclination
Law** (`KSA.Aero/LocalInclinationLaw.cs`) from the panel's inclination to the airflow, Mach (clamped to at
least 1.3, so the same at any subsonic speed) and the air's γ, plus skin friction by Reynolds number
(`SkinFrictionLaw.cs`). The force is **not along the airflow** -- there is lift and side force -- and the
moment about the centre of mass is the whole aerodynamic moment. `ComputeDrag` (`:1138`), the drag box
`Sim/DragShape.cs` copied on 2026.9.7.5402, is left for a mesh with no faces and for the ocean.

**What the lead does.** `Ksa/AeroTables.cs` runs that same `ComputeLoads` on a surface flow of its own --
never the engine's, which the vehicle worker updates during the mod's pass -- over 642 airflow directions
8° apart, at the craft's Mach and air, a millisecond a frame, and rebuilds every 10 s. `Sim/AeroTable.cs`
interpolates them linearly within the sphere's triangles onto a 5° grid read bilinearly, and
`DragShape.DragAcceleration` flies the force per q from it, turned with the body. Until a table is in,
the box stands in, as it does in the engine for a craft with no mesh. Flown on
`gunnery:1,overhead,30,300,1500`: a table took 0.5–2.5 s and 34–155 ms of sampling; the lead's
acceleration then matched the drone's accelerometer to about 0.05 m/s² on every axis, where the box had
predicted 26 m/s² of drag against 11 and no lift. The median burst came in from **216 m to 44 m** and the
drone was killed.

**And its rotation.** The moment turns the target -- the test drone went from 4 to 40°/s in five seconds --
and with its rates held the lift was predicted along the wrong axis: shells flying 6–11 s burst 40–175 m off.
So the table also carries the moment and how force and moment change with the body rate over the airspeed
(four `ComputeLoads` a direction, which is the engine's rate damping), and `Sim/AttitudeTrack.cs` flies the
body under them with the craft's own inertia, on the airflow the lead's own flight of the target reaches it
with. Flown on 5901: `gunnery:3,overhead,30,300,1500` killed 3 of 3 drones with all 7 bursts inside the
lethal radius, median 5.7 m and worst 8.0 m, every one past 6 km; `gunnery:3,passing,15,200,500` on `CIWS`
3 of 3 at 0.0 m. The ballistic computer flies a real stack through this air too, and is unmoved: on 5901
the Chaco shot (`mirv:24S,62W`, `SOLVER SCALE 8`) put 56 of 56 warheads within 10.3 mm and the 200 km
short shot 7 of 7 within 2.3 mm.

**What it still assumes.**
- The engine's implicit saturation of force and torque is left out; at a drone's mass and the engine's
  step it is under a tenth of a per cent.
- Whatever accelerates a target besides gravity and this is its **engine**, held fixed to the body and
  scaled up as its mass burns away (`DragShape.ExhaustVelocity`, `PropellantMass`). Lift no longer reads
  as thrust, because the table carries it.
- A **round's** drag is `Medium.Drag`, a coefficient on airspeed squared with no Mach term -- this mod's
  own model, not the engine's.

**How to check it after an update.** `KSARMORY_SCENARIO_VERBOSE=1 ./tools/scenario.sh
gunnery:1,overhead,30,300,1500` logs every half second the drone's felt acceleration and the lead's,
each split along the airflow, up and sideways, and says `aero` or `box` for which the lead is using. If
they part on an `aero` line, the engine's loads moved under the table.

**And it is not a real fire-control system either.** The lead reads the target's mass, fuel, drag box
and body rates straight out of the engine — nothing a radar could measure. It hits because it knows
the game's true state under the game's simple physics. A realistic director would estimate all of
it from the track and miss more, especially against a target that manoeuvres.

---

## A round's turn from the engine's aerodynamics

**What the mod wants.** A missile's or tail kit's turn authority read off the engine's own aerodynamic
loads on the round's mesh, as the gun's lead already reads a target's (*Aerodynamics have landed* above),
so a round steers on the same air the craft around it fly in.

**What it does instead.** `MunitionProfile.LateralGPerKpa` caps the steering laws (`Interceptor.GuidanceAccel`,
`TailKit.Command`) at a normal-force coefficient times the dynamic pressure, under `MaxLateralG`. Its numbers
are estimated from each round's published geometry, about ±30%. `Sim/Airframe.cs` lags the body behind the
command (`AirframeLagSeconds`) and charges the turn the drag of the angle of attack holding it
(`MaxAngleOfAttackDeg`), normal force taken as linear in the angle; no Mach term, and the lag and the angle
are estimates.

**Why the engine's loads cannot stand in, on 5901.**
- `AeroMeshSource.Gather` (`KSA/KSA.Aero/AeroMeshSource.cs:30`) builds the mesh from the colliders of
  parts that are not subparts. A round's body and fins are subparts of its launcher, so they have no
  panels, and a round has no collider of its own.
- `LocalInclinationLaw` floors Mach at 1.3 (`:106`), so it gives the same pressures at any subsonic
  speed, which is a bomb's whole fall and every missile's endgame.
- It is an inclination law. A slender body at a few degrees of incidence gets almost no normal force
  from it, and nothing in `KSA.Aero` deflects a control surface.

**What would unblock it.** A subsonic pressure law and a deflecting control surface, and either a way to
sample the loads on a mesh that is no vehicle's, or rounds that are vehicles (which `CLAUDE.md`'s
*Design decisions* rules out for the fuse). Sampled offline, the loads could already give the supersonic
missiles their `LateralGPerKpa`.

## A menu bar a mod can add to

**Partly unblocked by StarMap 0.5, and taken up.** StarMap's `IModMenuService.AddModMenuItem(label,
onClick)` puts an item under a **Mods** menu StarMap draws itself, and `KSArmoryMod`'s constructor takes
it: **Mods > KSArmory** toggles the panel. So the panel is always reachable, and the floating button and
the copied ModMenu attribute are gone. The menu item itself has not been looked at in game yet.

**What is still missing.** The item is a button. The built-in families' switches need a submenu, so
`Ui.DrawMenuBarEntry` still appends a top-level **KSArmory** menu with `ImGui.BeginMainMenuBar()`,
called *before* KSA's GUI pass because after it the bar has been ended for the frame. That works
because ImGui's menu bar is immediate-mode, not because anything supports it.

**What would unblock it.** A menu item that can hold children, from StarMap or from `Program`. Then the
append goes and the switches move under Mods > KSArmory.

## Full-screen passes inside KSA's frame

**Solved by patching — recorded so the trade stays a deliberate one.** KSA has no post-processing chain
a mod can join (`KSA.Rendering.PostProcessing` is `Cmaa2Renderer`, `HableFilmicToneCurve` and `HdrPresentPass`,
wired into `Program`) and no StarMap hook carries a command buffer. `Ksa/CloudPassHook.cs` prefixes the public
`SunbloomRenderer.Render` (`KSA/KSA/SunbloomRenderer.cs:324`; called for the main view at `Program.cs:5289`
and for each secondary viewport at `:4913`), which hands over the command buffer while the scene colour is
storage-writable, the depth is sampled and bloom and the tonemap are still to come; every compute pass
the mod has — cloud, shock, tracers, rings, holes, leaks, beams, the sensor look, the flash — records
there. A patch that does not apply leaves those effects undrawn and nothing else.

**What would unblock it properly**, and let the patch go: any hook that hands a mod the frame's command
buffer at a stated point in the render. AMPW's ShaderExtensions (`<GlobalPostShader>`, on tsholmes'
KittenExtensions) is the community's other route, and taking it would mean two framework dependencies.

## A camera window: no ocean, trails or clustered lights

**Wanted.** A director's camera window drawing the same picture as the main view, so a site can be
watched while flying something else.

**What a window draws now.** Since 2026.10.7.5541 a secondary viewport runs the planet renderer and the
sky for its own slot, with its own LOD off its own camera (`PlanetViewportData.OnPreRender`), and
`Camera.GetEffectiveNearbyCelestial` keeps the grey distant sphere out of it; 2026.10.19.5638 added a
terrain depth pre-pass and the radiation belts; 2026.10.25.5707 the clouds
(`ViewportOptionFlags.RenderClouds`, `CloudRenderer`'s `ViewportResources`), seen in a director's window on
5707. Ground clutter is generated, culled and drawn per viewport too (`Program.RenderViewport` calls
`PlanetRenderer.UpdateGroundClutter`, `Program.cs:4798`, and `PlanetRenderer.Render` draws it, `:2161`) —
read from the source, not looked for in a window. Since 2026.10.13.5602 its terrain is drawn **unshadowed**
unless `PlanetRenderer.ViewportShadows` (`PlanetRenderer.cs:195`) is set (default false), where it was
shadowed through cascades fitted to the main camera and moved whenever that camera did; the shadow maps are
still built for the main view alone. `RenderViewport` (`Program.cs:4786`) is unchanged in 5801.

**What it still does not.** The ocean (`Program.cs:5240`), volumetric trails (`:5110`) and the clustered
light pre-pass (`:5105`) stay in the main-only half of `RenderGame`; a secondary viewport lights forward only
(`ViewportPresets.LightModeFor`). Detail textures stream round the main camera alone
(`PlanetRenderer.OnFrame` is called for the frame viewport, `Program.cs:2968`), so a window looking far from the player may
see coarser ground. `Ksa/SightCamera.cs` borrowing the main view is still the full picture.

**Don't build a second renderer for it.** One was built and flown before 5541: a second
`PlanetRenderer` bound to a window's target drew no terrain and made the main view's flicker, because
the terrain mesh belongs to the `Celestial` (`PlanetRenderer.GetMesh` answers `celestial.GetLodMesh`, whose
segment buffers `GenerateMeshData` writes) and was regenerated every frame for one camera.

**What would unblock the rest.** The ocean, trail and lighting passes run per viewport as the planet,
clutter and cloud passes now are, and shadow cascades fitted per viewport.

## Commanding a vehicle's attitude from a mod hook

**Solved by patching, like the full-screen passes entry above — recorded so the trade stays a
deliberate one, and so it can be given up the day KSA offers a hook.**

**Wanted.** To point somebody else's rocket, which is the whole of `Ksa/VehicleCommand.cs` and
everything the ballistic computer does with it.

**The engine reason.** `FlightComputer` is double-buffered across the frame, and every hook StarMap
offers lands on the wrong side of it. In `Program.cs`, `OnFrame` running `PrepareFrame` first:

```
2411   Universe.ApplyVehicleSolvers()          // vehicle.FlightComputer.CopyFrom(worker result)
2464   Universe.ExecuteNextVehicleSolvers()    // PrepareWorker snapshots vehicle.FlightComputer
2512   OnDrawUiViewports()                     // [StarMapBeforeGui] / [StarMapAfterGui]
```

A write made at 2512 is not in the snapshot taken at 2464, so the result applied at 2411 of the
*next* frame — computed from that snapshot — overwrites it. Then 2464 snapshots the overwritten
value. `[StarMapAfterOnFrame]` is later still. There is no hook between 2411 and 2464, which is the
only window where a write survives. Same order in 5801.

Confirmed in flight rather than inferred. A probe reading the flight computer either side of the
write reports, every frame without exception:

```
aimed=True dir=set | before Manual/None -> after Auto/Custom | error <0,0,0> rates <0,0,0>
```

The write lands and is gone by the next frame, and the engine's own error angles stay at zero
because it is not tracking anything. `FlightComputer.CopyFrom` does copy `AttitudeMode`,
`AttitudeTrackTarget` and `CustomAttitudeTarget`, so the round trip is not lossy — the write is
simply on the wrong side of it.

**What is done instead.** `Ksa/AttitudeHook.cs` puts a Harmony prefix on `Vehicle.PrepareWorker`
(`Vehicle.cs:2618`),
the one thing inside that window a mod can reach. cairn5's **PoweredGuidance** does the same, and
its own comment gives the same reason: the prefix runs "right before the sim snapshots the flight
computer".

**Why this is a much weaker thing than a transpile.** A transpile rewrites the IL of a game method. This one patches a **`public virtual`** method — declared API, not an implementation
detail. `AttitudeHook.PinTheSignature` is never called and exists only to emit a reference to it, so
it appears in `docs/KSA-API-SURFACE.md` and a signature change in KSA is a build error here rather
than a silent break. Harmony ships with StarMap, so nothing is asked of a player. The one real cost
is that a prefix runs inside the engine's frame loop, where an exception is the game rather than a
log line — so it is wrapped, stands down on the first failure, and says so once.

**What would unblock it properly**, and let the patch be deleted. Any hook between applying the
solver results and taking the next snapshot: a `[StarMapBeforeVehicleSolvers]` would do it, and so
would a public `Vehicle.SetAttitudeCommand(...)` writing into the pending snapshot rather than into
the live object.

## Custom part modules

**Wanted.** Rounds as real part-based vehicles, with the engine integrating them.

**Why it is blocked.** Registering a custom module type means getting it into engine-internal
update lists, which is not reachable without Harmony patching the engine: `ModuleList.CreateModules`
(`KSA/KSA/ModuleList.cs:115`) is still a fixed list of `X.CreateComponents` calls in 5801.

**Consequence in the mod.** Rounds are simulated by the mod and drawn as subparts whose transforms
are written each frame. That is not purely a loss — it gives sub-frame accuracy for free and cannot
corrupt a save — but it is a workaround, not a choice made freely.

---

## Plume trails on mod-simulated rounds

**Solved by reflecting one private field — recorded so the trade stays a deliberate one, and so it
can be given up the day KSA exposes an accessor.**

**Wanted.** Smoke trails behind the missiles, using the game's own volumetric trail renderer
rather than the mod's gizmo tracers.

**The declarative route is closed.** The XML tag is real — `<PlumeTrail Id="DefaultPlumeTrail"/>`
inside a `<ReactionPlume>` — but the emitter only produces anything when
`current.State.DutyCycle > 0f && current.State.ExhaustVelocity > 0f` (`KSA/KSA/Vehicle.cs:6244`), where `DutyCycle` is
accumulated by a **burning rocket core**. The mod's rounds have no motor, no propellant and no
staging, and a real motor would apply real thrust to the launcher, since the round bodies are its
subparts.

That gate is the `isFlowing` argument rather than a property of the renderer, so a caller passing its
own never meets it. `VolumetricTrailRenderer.SubmitEmitter` (`VolumetricTrailRenderer.cs:324`) is `public` and
`PlumeTrailEmitterState` is a public class, so `Ksa/PlumeSmoke.cs` holds one cursor per round and submits it each frame — no
nozzle, no propellant, no thrust. The single obstacle is that `Program._volumetricTrailRenderer`
(`Program.cs:189`) is a private field with no accessor — its only public reach is `ExplosionVolumes` (`:534`) — where its sibling exhaust renderer got one, so that one field is
reflected and everything after it is an ordinary call inside `docs/KSA-API-SURFACE.md`.

The emitter follows a moved subpart correctly either way: its position comes from
`state.FxExhaustLocationVehicleAsmb = FxLocationAsmb.Transform(matrix)` where `matrix` is
`Parent.MatrixAsmb2VehicleAsmb` (`KSA/KSA/RocketNozzle.cs:281-286`) — exactly the matrix this mod
already writes each frame.

**What would unblock it properly**, and let the reflection go. A public accessor for the trail
renderer, of the shape `Program.VolumetricExhaustRenderer` already has.

**Outstanding with RocketWerkz.** blackrack (KSA graphics programmer) suggested the XML tag.

## An exhaust that shimmers

**Wanted for** the F-35B in the hover, whose real exhaust is mostly heat shimmer.

KSA has the whole of it: `<RefractionIntensity>` on every exhaust template, `ExhaustRefraction.frag`, and a step in
`Compose.comp` that bends and blurs what is behind the plume. The pass runs only while
`VolumetricExhaustRenderer._hasRefractionInstances` is true, and in 2026.12.16.6121 the one write to that field sets it
false, once a frame (`KSA/KSA/VolumetricExhaustRenderer.cs:780`; read in the shipped `KSA.dll` too). So no engine in the game
shimmers, whatever its template asks for. Setting the field from a mod would turn it on for every engine, with
RocketWerkz having left it off for a reason nobody here knows.

**What would unblock it.** That field being set when an exhaust with a `RefractionIntensity` is submitted. The F-35B's templates already
ask for it, so nothing here has to change.

## A thermal picture that knows what is hot

**Wanted.** A director's thermal channel showing a hot engine bright against a cold sky **because it is
hot**.

**What the mod does instead.** `Shaders/KSArmorySensor.comp` makes white-hot and black-hot off the scene's
brightness with the sky read cold — a look, not a temperature. A screen-space pass reads the composited
colour and has no idea what any pixel was, so anything dark in daylight stays dark in thermal. The hot
things that matter here are ones the mod simulates — motors, fireballs, flares — and their positions and
intensities are known, so compositing them as bright sources is open to it without any engine change.

**What would unblock the physics.** A per-object temperature reaching a shader: a material hook or a second
render target. KSA computes no such temperature as of 5801: the air has one now (`PhysicsEnvironment.AtmosphericTemperature`),
a part does not, and `FxTemperature` is an emissive glow effect, not a temperature.

## Configuring a part in the vehicle editor

**Wanted.** What a fuel tank gets: a section in the editor's part inspector with the part's own
settings, saved with the craft. For a launcher that would be a loadout — which round a rail
carries, how many, what the fuse does.

**Why it is blocked.** Three layers, and the third is the one that decides it.

- **The inspector has no extension point.** Its sections are written out longhand against concrete
  module types — `part.SubtreeModules.Get<Tank>()` then a Propellant block
  (`KSA/KSA/VehicleEditor.cs:7392`), the same shape for decouplers and the rest. There is no
  registry, no per-module draw callback, nothing keyed on a mod.
- **A mod cannot register a module type** to be drawn for in the first place. See *Custom part
  modules* above.
- **A saved craft has nowhere to put it.** `PartTree` (`KSA/KSA/PartTree.cs`) keeps a typed
  `ModuleStateful<…>.StateList` field per module type the engine knows. **Since 5638 it carries a
  `ModuleList Modules` and a `ModuleStateList States` keyed on the module's `Type`**, which is open to any
  type — but both ends that feed it are closed. `ModuleList.CreateModules` (`KSA/KSA/ModuleList.cs:115`) is
  a fixed list of `X.CreateComponents` calls; the XML element map for `PartInstance.Components` is built
  by `XmlHelper.BuildAttributeOverrides` from `Assembly.GetExecutingAssembly()` alone (`XmlHelper.cs:18`),
  into a static field initialised on first use (`:13`) that the universe-save and craft-file serializers
  are built from (`GameSaves.cs:135`, `VehicleSaves.cs:181`); part files are read through a
  `ContentTagTable` built from a fresh copy (`GameContentTags.cs:9`). A save entry with no matching module
  is dropped with a warning (`PartTree.WarnSaveDataDropped`, `PartTree.cs:451`); an unknown element is
  dropped silently. `PartInstance` has no free-form field.
  So per-part mod state rides a vehicle file only by patching: a postfix on `ModuleList.CreateModules`
  adding the module, its `SaveData` type appended to `XmlHelper.AttributeOverrides` before the craft-file
  serializer is built (`VehicleSaves.cs:181`, which may or may not be after StarMap's earliest hook —
  unchecked), the part-file table patched the same way and the universe one replaced, and a postfix on `VehicleEditor.DrawPartUi` for the window.

**What is not blocked, and why it is still not built.** The editor itself is readable:
`Program.Editor` is a public static (`KSA/KSA/Program.cs:231`) and `VehicleEditor.Selected`,
`Highlighted` and `EditingPart` are public `Part?` (`VehicleEditor.cs:660-666`); the part window is
`VehicleEditor.DrawPartUi` (`:6913`). So the mod could
detect the editor, see the selected part and draw its own window beside KSA's.

It would be a window whose settings cannot be saved with the craft, which is worse than no window:
a loadout chosen in the editor and silently gone on load is a bug report waiting to happen. The
mod's own store keys per *craft* by display name, and there is no per-part key that survives the
round trip.

It also has nothing to configure yet. Weapon *performance* lives on shared profiles, so a per-part
control there would be the wrong scope, and per-installation *policy* — auto-engage, IFF —
is a flight decision the panel already covers and already persists. The day a rail can carry more
than one kind of round, that is an editor decision and this becomes worth solving.

**What would unblock it.** An extensible per-part blob in the vehicle save that survives a
round trip, or a registerable module type — either one makes the rest follow. It would also turn the planned family of armour
plates (`docs/ARMOUR-PLAN.md`) — a part per thickness — into one plate with a thickness setting. The
editor's scale gizmo is the one per-part setting KSA does save (`Part.Scale`, written as the part's
`Transform`, 0.5x to 2x), and it is uniform: a plate scaled to 2x is twice as thick as well as four times the
area, so it cannot stand in for a thickness.

## Filtering the part picker by mod or manufacturer

**Wanted.** A shared **Weapons** category that several weapon mods can put parts into, with a way
to narrow it to one maker — "Kessler Armory Systems" — so a player running three of them can find
this mod's nine parts among thirty.

The category half is already possible and is built: `EditorTag` is a string-wrapping record struct
rather than an enum, `EditorTagDefinition.OnDataLoad` calls `VehicleEditor.RegisterTag`, and the
picker draws a row for every registered tag not flagged `NotaCategory`. Core's own
`Content/Core/CoreEditorTagsGameData.xml` says so in a comment addressed to modders — this mod
registers **Weapons** and **Sensors**. It is the *filter within* a category that has nowhere to go.

**Why it is blocked.** Three things are missing and none has a workaround:

- **No manufacturer, vendor or author field** anywhere on `PartTemplate` or `PartGameData`
  (`KSA/KSA/PartTemplate.cs`). The only text a part carries is `DisplayName` and its `Id`.
- **No search box.** The picker's only input is a *diameter* combo, keyed on the selected tag
  (`KSA/KSA/VehicleEditor.cs:355`). The grid filter is the selected tag, whether the template is a
  subpart or a hidden variant, and whether it is hidden — nothing that a mod or a maker could key on (`:396`).
- **The owning mod is known and never used.** `SerializedId.Mod` is set on every asset at load
  (`KSA/KSA/SerializedId.cs:21`), so the data exists — but `VehicleEditor` never reads it. The
  category state is a `private EditorTag _selectedTag` on the private nested `PartWindow` (`:86`),
  so a mod cannot drive the selection either.

The only mechanism available is *more tags*: a second `EditorTagDef` per maker, giving a
"Kessler Armory Systems" row beside "Weapons". That is not built, deliberately. Everything it would
contain is already reachable from the two rows this mod registers, so it is a third category
earning nothing; it starts earning the day a second weapons mod ships and a player has both.

**What would unblock it.** A manufacturer or maker attribute on `PartGameData` that the picker
filters on, or a search box over `DisplayName`, or simply exposing the owning mod the engine is
already tracking.

## Where a structure's surface is

**Wanted.** A cursor over the launch pad to resolve to the top of the pad, so a craft set down
there lands on it rather than through it — and so pointing at the pad's corner is not answered
with the ground beside it.

**Mostly unblocked in 2026.8.22.5348, and the mod has not taken it up.** A `LocationReference` carries a
`StaticObjectReference` (`KSA/KSA/LocationReference.cs:21`; on `LandmarkReference` before 5801) and resolves
it through a public `GetStaticObject()` (`:84`) to a public `StaticObject` with declared `GroundOffset`,
`SurfaceHeight` and `FootprintRadius`, its own models, and a Bepu compound built from real
colliders. Core's `CoreLaunchPadA_Prefab_LaunchPadA` is 0.2 m + 1.5537 m over a 108.3 m circle
(`CoreLaunchPadAGameData.xml`), and
`Vehicle.GetInitialKinematicStateForLocation` stands a craft on exactly those numbers.

Terrain itself was never the problem — `Celestial.GetTerrainHeightFromDirCcf` is public and
accurate, and the cursor already uses it. Earth's height field is also decal-levelled to a fixed
altitude within 275 m of each launch site, so the ground the pad stands on is flat before the pad
is added.

**What is left.** The footprint is a *radius*, so a square pad's corner still answers with the
ground beside it, and the height it gives is one number for the whole disc rather than the surface
under a particular point. Nothing here has been built into the mod: `KsaWorld` resolves the cursor
against terrain alone, because a pad modelled as a thicker planet swung the bearing from the mount
through 168° between two adjacent pixels at the pad's edge.

**Placing a craft already stands it on the pad.** `Vehicle.TeleportToLocation`, which Move craft with
mouse uses, goes through `GetInitialKinematicStateForLocation` (`Vehicle.cs:4817`), and that adds
`GroundOffset + SurfaceHeight` inside an `IsLaunchPad` landmark's `FootprintRadius` (the private
`GetLaunchPadHeightAtDirCcf`, `Vehicle.cs:4872`). What is wrong is the marker and the cursor, which say the
terrain.

**Not blocked on KSA, and not taken up.** No engine raycast reaches a structure from afar: nothing calls
Bepu's `Simulation.RayCast`, and the pad's collider exists only while a vehicle is within 300 m of it, in
bubble coordinates (`ConstraintSim.cs:585`). But the meshes are public: `StaticObject.Template.Models[i].Mesh.Value`
is a `MeshReference` whose `PositionCompare` (`MeshReference.cs:50`) is the de-indexed triangle list
`Ray.RaycastWatertight` takes, as `Part.RayCastEgo` uses it (`Part.cs:2941`). The pose is the landmark's
(`LocationReference.GetAxesCcf`: assembly X up, Y east, Z north) at its terrain height plus `GroundOffset`,
and placed objects are found by walking `BodyTemplate.Locations` (`CelestialTemplate.cs:43`) as the engine does. So the cursor can stop on
the pad: a bounding-sphere reject per landmark, then the mesh test; or the flat top disc alone, which is the
model placement already uses.

## A bright light far away, on craft and structures

**Wanted.** A fireball's point light on every surface it reaches, as the terrain has it.

**What stops it.** Every light goes to two places (`ClusteredLightSystem.CreateLightInstance`,
`KSA/KSA.Rendering.Lighting/ClusteredLightSystem.cs:892`). Terrain takes it through the forward
loop (`Lighting/PunctualLighting.glsl` `SampleForwardLights`), which has no cut. Craft parts, static
objects such as the launch pad, and every other pre-pass mesh take it only through
`Lighting/LightPrePass.comp`, whose first test (`:323` in 5949, 6067 and 6121) is

```glsl
if (subgroupAll(dotNL * rangeAtt < ATT_EPSILON))   // 1e-7, rangeAtt = falloff / d^2
    continue;
```

before the light's intensity is multiplied in. So a light is dropped from those surfaces beyond
3.16 km times the square root of `dotNL`, however bright it is. That is right for a lamp and wrong
for a 50 kt fireball, which lit the ground round the pad at night and left the pad and the rocket
on it black -- and, at 2.1 km, lit the pad in a pattern of rectangles, one per subgroup that voted
it out. No light flag keeps a light out of either path.

**What the mod does instead.** `Shaders/KSArmoryFireLight.comp` reads what the pre-pass wrote
(`ClusteredLightSystem._diffuseIrradianceImage`, private) and, on each pre-pass pixel the eye sees
whose irradiance holds less than half the fireball's, adds the forward loop's diffuse term. Since
2026.10.25.5707 terrain and ground clutter are drawn into the pre-pass too (`PrePassRenderer.Render`)
while still lighting themselves forward (`Planet.frag`, `GroundClutter/Solid.frag`), so they are told
apart by roughness. Since 2026.12.7.6067 the opaque pre-pass is a G-buffer (`Common/GBuffer.glsl`: the scene
colour, a normal packed `n·0.5+0.5`, a PBR target and an albedo target) drawn into the scene's own depth, and
`PrePassData.RoughnessTextureForSampling` is the PBR target, RGBA8 with the roughness in red: terrain and clutter
write one there (`PlanetDepth.frag`, `GroundClutter/SolidDepth.frag`, and since 6121 `SolidImpostorDepth.frag`; clutter that casts no
shadow says so in the alpha), where a part or structure writes
its filtered roughness (`MeshNormalIndirect.frag`, `StaticObjectNormalIndirect.frag`). A structure texel exactly fully rough is then left as KSA draws it, and so
are a structure with no PBR texture and a kitten's fur, which both write one. The colour is the G-buffer's
albedo target (the base `ColorTargets[2]`, linear), lit as `SampleLightPrePass` lights a part from the pre-pass:
`(1 - F)(1 - metallic) x albedo / pi x irradiance`, metallic from the PBR target's green. Before 6067 the pre-pass
kept no colour and it was recovered from the pixel, dividing out the sun's direct term, with the planet's mean
albedo where the sun did not reach. The exception is a surface lying flat: a terrain-sampled static object, the
pad's apron, writes its bare texture to the G-buffer (`StaticObjectNormalIndirect.frag`'s `SAMPLE_TERRAIN` branch is an
`#error TODO`) while `StaticObject.frag` draws it in the planet's colour map, so a lying surface takes that map. The
ground showing beside it on screen was tried for that and copied the trees there across the apron. The rectangles at 2.1 km fade
rather than vanish. 0.04 ms a
frame while a fireball glows. Without the field the fill is off and the pad is dark again.

**What would unblock it.** `intensity` in that early-out, which is one float load the loop makes three
lines later anyway.

## A body's magnetic field and what its air is made of

**Wanted.** Every body's magnetic field, and its air's composition, for the aurora and the debris a
high burst leaves (the field holds it) and for the colour its excited air glows.

**Partly unblocked in 5801: KSA now declares the composition, and the mod has not taken it up.**
`PhysicalAtmosphereReference` (`KSA/KSA/PhysicalAtmosphereReference.cs`) names an `AtmosphericMixture`
(`AtmosphericMixture.cs`, Core's `Atmospheres.xml`): gases by mole fraction — Earth's N₂ 0.781, O₂ 0.209,
Ar 0.0093, CO₂ 0.0004 — a molar mass, and γ, heat capacity and conductivity by temperature. With a layered
temperature profile it builds a `PhysicalAtmosphere` (`PhysicalAtmosphere.cs`): pressure, temperature and
density by altitude, lapse rate per layer, `ComputeGamma` and `ComputeSpeedOfSound`. What it still does not
say is how excited air glows; that is an emission model, and a mod's to build on the composition.

**The field.** `AstronomicalTemplate.MagnetosphereReference`
(`KSA/KSA/MagnetosphereReference.cs`) is an eccentric, tilted dipole: a pole latitude and longitude, an
offset of the centre, the equatorial field in µT, radiation belts and an aurora band in `L`, with
`ToMag`/`FromMag` between the body's fixed frame and the dipole's. Core gives Earth a 30 µT dipole toward
80.7° N 72.7° W centred about 570 km off (`Astronomicals.xml`), and several other bodies one too. KSA draws
its own aurora from it (`AuroraRenderer`).

**What the mod does instead.** `KSArmory/Bodies.xml` in any mod, keyed by body Id (`Sim/BodyReader.cs`),
carries the field, the airglow, whether water condenses, γ and whether there is a surface; KSA's own
bodies ship with entries, and a body with none gets no field and a neutral glow. `Sim/BodyAir.cs` mirrors
KSA's layered profile (`Sim/AtmosphereProfile.cs`, read off the built atmosphere's gas constant and the
declared profile), but its sound speed is one number per body and its γ is the file's, where KSA now has
both by temperature.

**What is left to do, all on this side.** Read γ and the airglow's gases off the mixture rather than
`Bodies.xml`, and the sound speed off the temperature. The field is read now:
`KsaWorld.DipoleOf` takes the template's dipole, tilt and offset included, ahead of `Bodies.xml`, so the
aurora, the debris held along the field and the belt a burst fills all follow KSA's own field. The file's
field is only for a body KSA declares none on.

## `IsValid()` on a distance is an astronomical-scale check

**Moot in 5801.** `DistanceReference.IsValid()` still wants 100 km (`KSA/KSA/DistanceReference.cs:162`),
but neither composite the mod asked has an `IsValid()` any more: `PhysicalAtmosphereReference` lost its
scale height and density for a temperature profile and a mixture, and a body's air is the built
`Astronomical.GetPhysicalAtmosphere()` (`Astronomical.cs:413`), null where there is none; `OceanReference`
(`KSA/KSA.Rendering.Water.Data/OceanReference.cs`) dropped its `IsValid()` too. The trap is left only for a
direct call on a `DistanceReference` under 100 km, such as `OceanReference.Level` or a tank's wall
thickness, which `Ksa/KsaWorld.Parts.cs` reads as the number it is for that reason. The rest of this entry is the 5707 account.

**This was not a missing feature — it was a predicate that does not mean what it is named**,
which is worse, because the code reads correctly and is silently wrong.

**Wanted.** To ask KSA whether a body's atmosphere and ocean are usable, with KSA's own
`IsValid()`, rather than second-guessing it.

**The engine reason.**

```csharp
// KSA.DistanceReference
public override bool IsValid()
{
    return !double.IsNaN(_value) && Math.Abs(_value) > 100000.0;
}
```

A distance is "valid" only above **100 km**. That is a sane check for the orbital distances the
type mostly carries and nonsense for anything planetary-surface sized — and two of the references
this mod needs are exactly that:

| Reference | Earth's value | `IsValid()` |
| --- | --- | --- |
| `PhysicalAtmosphereReference.ScaleHeight` | 8 km | **false** |
| `OceanReference.Level` | 0 m | **false** |
| `OceanReference.TransparencyDepth` | 100 m | **false** |

Both composites fold those in — `PhysicalAtmosphereReference.IsValid()` is
`ScaleHeight.IsValid() && SeaLevelDensity.IsValid() && SeaLevelPressure.IsValid()`, and the
ocean's is the same shape — so **`air.IsValid()` is false for every realistic atmosphere and
`sea.IsValid()` is false wherever there is water.** `DensityReference` and `PressureReference` are
fine; they test `_value > 0`. It is the distance that is wrong.

**What it cost here.** `KsaWorld.MediumDensityRatioAt` gated on `air.IsValid()` and so reported
**vacuum at ground level, on Earth, always**. Nothing in the mod has ever had atmospheric drag,
and a released store never weathervaned, because `BodyAttitude` needs `q = rho*v^2` over 4 before
the airflow has any authority and `rho` was pinned at zero. Confirmed in flight: a B61 at 81 m
and descending, over an atmosphere reporting a correct 1.225 kg/m3 sea level, an 8 km scale
height and a 167 km top — with `valid=False`. `Ksa/GroundTest.cs` had it too, so `hasSea` was
always false and a round fell through the waterline to burst on the seabed.

**The workaround, in both places.** Do not call `IsValid()`. Check the terms actually divided by
— `SeaLevelDensity > 0` and `ScaleHeight.InMeters() > 0` — and use a **null** ocean reference as
the discriminator for a body with no water, which is what `Astronomical.GetOceanReference`
returning `BodyTemplate.OceanReference` already means.

**What would close it.** `DistanceReference.IsValid()` dropping the 100 km floor.

## A floating craft's waterline depends on where it is

**Still in 5801.** `PhysicsEnvironment.RecomputeImmersion` (`KSA/KSA/PhysicsEnvironment.cs:148`, the line
at `:156`) finds the centre of the sphere it floats a craft on as
`(positionCcf + double3.Unpack(props.MassToGeometryAsmb)).Length()`: a planet-frame position plus
an assembly-frame offset that is never rotated, where `PhysicsStates.cs:766` and `:828` rotate the same
offset through `Body2Phys`. So wherever the centre of mass is off the bounding
box's centre, how high a craft floats changes with where on the planet it is and which way it
points. Flown with a 134 m hull whose centre of mass sat 6.7 m under the box's centre: the sphere's
centre landed 3.87 m above the centre of mass rather than 6.7, and the keel rode 2 m above the sea
instead of 4.6 m below it. Putting the centre of mass on the box's centre removes it, and is the
workaround until the offset is rotated (`Transform(Asmb2Ccf)`) or buoyancy stops being a sphere.
`docs/KSA-MODDING-NOTES.md` *A vehicle in the sea* has the rest of the model.

## Walking on a craft

**Still in 5801.** A kitten's walk mode needs ground, and ground is a static contact only
(`ConstraintSim.IsGroundSurfaceFor(VehicleUpdateState, StaticHandle)`, `ConstraintSim.cs:169-180`):
terrain, terrain blocks, clutter and launch pads. On a vehicle's deck a kitten stands on the
colliders but is airborne to its locomotion — no walking, no jumping, and no frame that carries it
with the craft. What works today is a `<Grab>` rail from the ground to an `EVADoor`
(`docs/KSA-MODDING-NOTES.md`). Unblocked by vehicle contacts counting as ground, with the kitten
servoing its speed against the deck rather than the planet (`KittenServoPrecomp.cs:75-81`).

Nor is there anything that pushes in water: a rocket nozzle reads atmospheric pressure alone and
thrusts underwater as at sea level (`Rocket.cs:184`, `:211`), and no propeller or propellant-free
engine exists, so a boat is a mod writing velocity every frame.

