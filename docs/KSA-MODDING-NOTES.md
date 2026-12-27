# KSA modding notes

Everything here comes out of the shipped assemblies of **KSA build 2026.9.10.5438**, read with
`tools/apidump`, or out of the StarMap sources, and was rechecked against **2026.9.22.5482**
and again against **2026.10.7.5541**, **2026.10.10.5554**, **2026.10.13.5602**, **2026.10.19.5638**, **2026.10.25.5707**, **2026.11.10.5801**, **2026.11.16.5901**, **2026.11.25.5949**, **2026.12.7.6067** and **2026.12.16.6121** wherever those builds changed a type this mod uses. KSA is pre-release and unofficially moddable:
none of this is documented by RocketWerkz, and **it will drift between game builds**. Re-run
the dumper rather than trusting this file after an update.

## The stack

| Thing | Value |
| --- | --- |
| Language / runtime | C#, **.NET 10** (the game ships `mscordaccore_..._10.0.*`) |
| Engine | **Brutal** — RocketWerkz's in-house engine (Vulkan renderer, FMOD audio, GLFW windowing) |
| Physics | **BepuPhysics v2** |
| Game assembly | `KSA.dll` (~1100 public types in the `KSA` namespace) |
| UI | Dear ImGui via `Brutal.ImGui.dll`, namespace `Brutal.ImGuiApi` |
| Maths | `Brutal.Numerics` — `double3`, `float3`, `float4`, `doubleQuat`, System.Numerics-style statics |
| Code mod loader | **StarMap** (community) — <https://github.com/StarMapLoader/StarMap> |
| Patching | Harmony (`Lib.Harmony` 2.4.2) |

There is **no official code-modding API**. Part/asset mods are the supported path (XML + GLB +
DDS); everything else goes through StarMap.

## StarMap

Mods live in `Documents/My Games/Kitten Space Agency/mods/<ModName>/` or
`<install>/Content/<ModName>/`. The game must be launched via `StarMap.exe`, not `KSA.exe`.

`mod.toml` beside the DLL:

```toml
name = "KSArmory"

[StarMap]
EntryAssembly = "KSArmory"     # StarMap loads "<EntryAssembly>.dll"
```

StarMap loads that assembly and instantiates **the first type carrying `[StarMapMod]`** — the
class name is irrelevant. It then dispatches to attributed methods. Signatures are validated,
and a mismatch means the hook is silently skipped:

| Attribute | Required signature | When |
| --- | --- | --- |
| `[StarMapImmediateLoad]` | `void M(KSA.Mod mod)` | as this mod finishes loading |
| `[StarMapBeforeMain]` | `void M()` | before the game's main |
| `[StarMapAllModsLoaded]` | `void M()` | after every mod has loaded — do Harmony patching here |
| `[StarMapAfterOnFrame]` | `void M(double currentPlayerTime, double dtPlayer)` | postfix on `OnFrame`, **the per-frame tick** |
| `[StarMapBeforeGui]` / `[StarMapAfterGui]` | `void M(double dt)` | prefix on `OnDrawUiFrame` / postfix on `OnDrawUiViewports`, both inside `if (DrawUI)` |
| `[StarMapUnload]` | `void M()` | teardown |

Mods are loaded into separate `AssemblyLoadContext`s, so dependencies do not collide.

`Console.WriteLine` reaches the KSA console.

### Porting to a different loader

The bound surface is small — six attributes and a `KSA.Mod` parameter, all in one entry class, so
a different loader is a new entry point calling the same methods rather than a rewrite. What does
not port automatically is **when the hooks fire**, and that is load-bearing:

| Requirement | Why |
| --- | --- |
| A hook **between the gizmo reset and the render** | `GizmosRenderer.ResetInstances()` runs near the top of `OnFrame`. Anything submitted outside that window is cleared before it is drawn. `[StarMapAfterGui]` sits there; a hook that only fires after the render draws nothing at all. |
| A hook that can run **on the main thread mid-frame** | Destroying a vehicle mutates a list KSA's solver jobs enumerate on workers, so the barrier in `KsaWorld.WaitForVehicleSolvers` has to be taken from somewhere the scheduler can be joined. |
| Simulated, not player, time available | Everything steps on `Universe.GetLastSimStep()`. A loader that only offers a wall-clock delta is not sufficient — see `SimClock`. |

The first is the dangerous one: a loader without a pre-render hook leaves the mod **compiling,
loading and silently drawing nothing**, with no error anywhere. The fallback there is
Harmony-patching `Program.OnDrawUiViewports` directly, which is what StarMap does for the mod.

**Only the code half needs a loader.** `mod.toml`'s `assets` array, the part XML, meshes and
textures are KSA's own content system: without any loader the part still appears in the editor and
renders, it simply does nothing. A package manager — a CKAN equivalent — sits above all of this
and distributes the archive; it neither loads code nor changes any of the above.

## Key types

### Entry points into world state — `KSA.Program : App`

All static:

```csharp
public static Vehicle? ControlledVehicle { get; set; }     // the vessel the player flies
public static ReadOnlySpan<Vehicle> VehiclesInFrame { get; }  // every loaded vehicle
public static GizmosRenderer GizmosRenderer;              // field; debug line/sphere drawing
public static IGameViewport MainViewport { get; }
public static Camera GetMainCamera();
public static Program Instance { get; }
```

### `KSA.Vehicle : Astronomical` — a vessel

```csharp
double3 GetPositionEcl();  double3 GetVelocityEcl();      // ecliptic, inertial, metres
double3 GetVelocityCce();  double3 GetVelocityCci();      // other frames
IParentBody Parent { get; }                               // body it is bound to
PartTree Parts { get; set; }
float TotalMass { get; }  double MeanRadius { get; }
bool IsDisposed { get; private set; }                     // check before touching a stored ref
string Id { get; }                                        // via IObjectId
doubleQuat Body2Cce { get; set; }
Span<Vehicle> NearbyVehicles { get; }                     // same physics bubble only
static Vehicle CreateVehicle(CelestialSystem, VehicleTemplate, IParentBody, string id);
Vehicle? Split(Part.Connector, double impulse, out PoseChange, string? id = null);
void Teleport(Orbit, doubleQuat?, double3?);
```

### Viewports — an interface and a registry, not a list

**`KSA.Viewport` no longer exists.** As of 2026.9.4.5400 it is split three ways, and a mod binds to
the interfaces rather than to a class:

```csharp
interface IViewport      // Id, ShaderSlot, Type, State, Visible, Mode, Size, Position, GetCamera()
interface IGameViewport : IViewport   // BaseCamera, MapCamera, the five controllers,
                                      //   GetActiveController(), SetCameraMode(), NextCameraMode()
abstract class ViewportBase : IViewport
class GameViewport : ViewportBase, IGameViewport
class PartThumbnailViewport : ViewportBase          // not an IGameViewport
```

`Program.MainViewport` is an `IGameViewport`. What replaced the rest:

| Was | Now |
| --- | --- |
| `Program.Viewports` (a `List<Viewport>`) | `ViewportRegistry.Views` / `.GameViews`, both `ReadOnlySpan` |
| `Viewport.Index` | `IViewport.Id` (a `ViewportId`), and `ShaderSlot` for the render path |
| `Viewport.IsOffscreen` | gone — the thumbnail viewport is simply not an `IGameViewport` |
| `EViewportLightMode` | `ViewportLightMode` |
| `Viewport.FixedController` (public **field**) | `IGameViewport.FixedController`, **get-only** |

That last one is the one that bites: installing a custom `FixedController` was ordinary field
assignment and is now impossible through the public surface. `GameViewport.FixedController` is an
auto-property with a `protected` setter, so the backing field is the only way in — which is what
`KsaWorld.LevelTheHorizon` does, and why it warns and falls back rather than assuming it worked.

Secondary viewports are also **leased** now rather than simply existing:
`ViewportRegistry.TryOpenSecondaryViewport` / `TryClaimSecondaryViewport(IViewportOwner)` hand one
out, `ReleaseSecondaryViewport` gives it back, and `AvailableSecondaryCount` says how many are free.

### `KSA.Universe` — statics

```csharp
static CelestialSystem? CurrentSystem { get; private set; }
static void DestroyVehicle(Vehicle, CrewDisposition = EndMission);
static void DestroyVehicleFromEvent(Vehicle, VehicleDestructionEvent);   // how you kill something; KSA adds its own explosion
static UniverseTime GetElapsedTime();
```

`UniverseTime` is the engine's clock type — an `Int128` of **nanoseconds**, not a `double` of
seconds, so `Seconds()` is a conversion rather than a field read. It has no NaN and no infinity:
`new UniverseTime(double.NaN)` **throws**, and arithmetic saturates at `MinValue`/`MaxValue`
instead of overflowing. Anything carrying a "no time yet" sentinel needs its own flag.

`VehicleDestructionEvent { VehicleDestructionCause Cause; float PeakGLoad; float PeakDynamicPressure; }`
with `Cause ∈ { GroundImpact, OceanImpact, Collision, ExcessiveGForce, AerodynamicForces, HydrodynamicForces }`.

There is **no public call that damages part of a craft.** The engine's own part failures are a
`PartFailureEvent` written into the vehicle's private `VehicleUpdateState` (`PartFailure.Detect`)
and applied by `ApplyRenderEventsToVehicles`; `KsaWorld.TryQueuePartFailure` reaches that state by
reflection — `docs/KSA-FRAME-ORDER.md` §1 has why it queues rather than applies.

### Spawning a vehicle at runtime

`Vehicle.CreateVehicle(...)` alone is **not enough** — it constructs the object but does not put
it in the world. The vehicle registers into `CurrentSystem.All` (so it shows up in enumerations)
yet stays at the frame origin, never moves, and is invisible. Copy what `Vehicle.Split` does:

```csharp
Orbit orbit  = Orbit.CreateFromStateCci(parent, Universe.GetElapsedTime(), posCci, velCci, colour);
Vehicle v    = Vehicle.CreateVehicle(system, body2Cce, bodyRates, parent, id, rootPart, orbit);
parent.Children.Add(v);        // orbiter tree -- without this UpdatePerFrameData never runs
v.AddToBubble(platform.PhysicsBubble);   // physics bubble -- without this it is never simulated
v.UpdatePerFrameData();        // optional: populate the cache now instead of next frame
```

Why the first matters: `CelestialSystem.UpdatePerFrameData()` walks `_all.OfType<IParentBody>()`
and calls `UpdatePerFrameDataTree()` on each **non-orbiter**, i.e. it descends the parent→children
tree. A vehicle that is not in `parent.Children` is never visited, so `Vehicle.UpdatePerFrameData`
never runs, and `GetPositionEcl()` keeps returning its default `_positionEcl` of zero. The symptom
is a vehicle apparently sitting at the solar system barycentre.

`IParentBody.Mu` is a plain property — no need to hunt for the gravitational parameter.

### Spawning a kitten on EVA, with a velocity of your choosing

A kitten outside a craft is a `KittenEva`, a `Vehicle` subclass, and the game flies it like any
other: gravity, drag, tumbling on landing and getting back up, all without the mod touching it
again. `EVADoor.CreateKittenEva` is private and spawns at the door with the craft's own velocity,
but everything it calls is public, so a mod can build one anywhere, moving any way:

```csharp
using ShapesUnlock shapes = ConstraintSim.UnlockShapesBlocking();   // see TestTarget
Orbit orbit = Orbit.CreateFromStateCci(parent, Universe.GetElapsedTime(), posCci, velCci, colour);
KittenEva eva = new(system, roster.Character, body2Cce, bodyRates, parent, roster.Name, backpack, orbit);
craft.RemoveCrew(seat.AssignedKittenHash);                 // after the constructor, so a throw
roster.TransferToVehicle(KittenRosterEntryData.EvaAssignmentId);   // leaves the kitten seated
parent.Children.Add(eva);
eva.UpdateAfterPartTreeModification();
eva.UpdatePerFrameData();
```

- **Pass the orbit to the constructor; do not `Teleport`.** `Vehicle.Teleport` recomputes the whole
  trajectory and, if that fails, logs an error and drops the new orbit without applying it — which a
  state already intersecting the ground can do.
- **The vehicle Id must be the roster name.** The game links a kitten on EVA to its roster entry
  only through that (`KittenRosterWindow`, `Vehicle.KillCrew`, `CrewPortraitPanel`, `Dispose`), and
  a second vehicle with the same Id is refused by `LookupCollection.Register` and left half-built.
- **The backpack** is the `KittenBackPackPart` template: `ModLibrary.Get<PartTemplate>` (the
  `AllParts` list `EVADoor` uses is internal), `new Part(id, template)`, `CreateOwnTree()`,
  `ReinitializeDerivedValues()`, then `ResourceGroupList.CalculateStages(reconfigureTankContents:
  true)` in place of the internal `RecreateResourceManagers`, then `RefillConsumables()`.
- **Nothing moves the camera or the controls.** `EVADoor.SpawnEva` does that itself afterwards
  (`camera.SetFollow`, `Program.ControlledVehicle = eva`). It also multiplies the kitten's orbit
  distance by the craft's radius over the kitten's, which from a large craft leaves the view
  kilometres off; keep the kitten's own `OrbitView.DistancePower` instead.
- **A kitten dies at 125 g**, filtered over `radius / 200` seconds: `EffectiveMaxGLoad` is 50 g for
  anything under 5 m, times 2.5 for a kitten (`PhysicsBubble.DetectStructuralFailure`). It is then
  marked KIA and kept on the roster's LOST tab. `PartFailure` ignores kittens entirely.

### Per-frame buffers are not readable from a StarMap hook

`Program.VehiclesInFrame` reads back **empty** from `[StarMapAfterOnFrame]`. It is a `FrameSpan`
refilled by `RefreshVehiclesInFrame()` at a point in the tick that does not line up with a Harmony
postfix on `OnFrame`. Enumerate `Universe.CurrentSystem.All` and filter to `Vehicle` instead —
that collection is authoritative and always valid.

Gizmo submission from the same hook does not work either. KSA's whole frame runs inside `OnFrame`:
`GizmosRenderer.ResetInstances()` near the top, then the UI, then the render. A postfix on
`OnFrame` therefore lands *after* the render, and what it submits is cleared by the next frame's
reset before it is ever drawn. `[StarMapAfterGui]` is a postfix on `OnDrawUiViewports`, which sits
between the reset and the render, and is the hook to submit from.

### Reference frames

Suffixes on positions and velocities mean the frame:

| Suffix | Meaning |
| --- | --- |
| `Ecl` | ecliptic, inertial, metres — the common frame, use this for cross-vehicle maths |
| `Cce` / `Cci` / `Ccf` | centred on the current celestial body (equatorial / inertial / fixed) |
| `Bub` / `Phys` | physics-bubble local, used by the Bepu step |
| `Asmb` / `Body` | vehicle assembly and body frames |
| `Ego` | **camera-relative render frame** |

`Ego` is a **pure translation** of `Ecl` — `Camera.EclToEgo(p)` is literally `p - camera.PositionEcl`,
with no rotation. That means you can do all your maths in `Ecl` and convert once at draw time.

Absolute `Ecl` coordinates run to ~1e11 m; `double` still resolves ~20 µm there, so differencing
two world positions is safe.

#### Ecl is absolute

Near Earth, ecliptic **position** sweeps past at ~29.8 km/s and ecliptic **velocity** is dominated
by that same solar orbit. Anything that treats an Ecl value as local is wrong, and the failures
look nothing alike:

| Mistake | What it looks like |
| --- | --- |
| `VelocityEcl` used as airspeed and as a heading | Drag sees Mach 87 and the seeker compares line-of-sight against Earth's orbital vector, so a missile flies 84 km in a straight line, drag-limited to ~1.1 km/s, with seeker lock broken instantly |
| Distance and speed measured against the absolute frame | Telemetry reads "flew 650 km, speed 29 km/s" |
| An Ecl position captured during the frame update differenced against one re-read at draw time | The two are one frame apart, and 29800/60 = 497 m, so the whole gizmo overlay draws ~500 m from the craft |

Rules that follow:

- **Relative quantities are safe.** `targetVel - missileVel` is frame-independent; use those freely.
- **Absolute velocity is never a heading or an airspeed.** Subtract a local frame velocity first —
  the platform's is the natural choice, since it carries the body's orbital *and* rotational motion.
- **Never difference Ecl positions captured at different instants.** Capture one reference at the
  same moment as everything else and difference against that.

`EngagementIsUnchanged_WhenCarriedByAFastMovingFrame` pins the first two mistakes: an engagement
offset by 29.8 km/s must produce an identical result.

#### Drawing gizmos on a craft

Use `camera.GetPositionEgo(vehicle)` as an anchor and add Ecl offsets to it. Do **not** use
`camera.EclToEgo(vehicle.GetPositionEcl())` as an anchor for geometry captured at another time.

Part-relative geometry goes through the part's own transform rather than being rebuilt from a
boresight and an arbitrary perpendicular — the latter gives a correctly-sized ring at a random
rotation:

```csharp
double4x4 asmb2Ego = platform.GetMatrixAsmb2Ego(anchorEgo);
double3 vehicleAsmb = part.PositionVehicleAsmbOffset(localOffset);
double3 ego         = vehicleAsmb.Transform(asmb2Ego);
```

Compiling against `Vehicle`'s transform/mass signatures needs a reference to `BepuUtilities.dll`
(for `Symmetric3x3`).

### Drawing — `KSA.GizmosRenderer`

```csharp
void DrawSphere(double3 positionEgo, float radiusMetres, float4 colour);
void DrawLine(double3 startEgo, double3 endEgo, float4 colour);
```

Reachable as `Program.GizmosRenderer`. This is the cheapest way to render anything custom —
no asset pipeline, no shaders.

### Particle effects — authored emitters, fired by Id

Emitters are **assets**, declared in XML exactly like meshes and materials, and Core's
`Content/Core/ParticleEmitterAssets.xml` is the only documentation the format has. Copy from it.
`<SpawnMode>Burst</SpawnMode>` is an explosion; `<ParticleEmitters>` nests, so one Id can fire
several emitters together.

```csharp
Program.Instance.ParticleSystem.GetAndInitializeEmitters(id, out var handles);   // ModLibrary.Get
foreach (var h in handles) { var e = h.TryGet(); ...; body.AddEmitter(h); }
```

`GetAndInitializeEmitters` resolves through `ModLibrary`, so **a mod's own emitter Id works as well
as Core's** — no editing Core, no borrowing its assets.

Worth knowing:

- **Host it on a `Celestial`, not on a vehicle,** for anything in mid-air. `Vehicle.AddEmitter` and
  `Celestial.AddEmitter` are both public, and the obvious host for a warhead — the target — is the
  thing about to be destroyed. `Celestial.TrySpawnGroundImpact` is the engine's own worked example
  of placing an emitter at a point with no vehicle.
- **With `BubbleFrame.Ccf` the position is `Origin.PositionBub` and `LocalOffset` is ignored** —
  the engine sets `GpuLocalOffset` to identity on that branch and builds the model matrix from the
  origin alone. Setting a transform there looks like it worked and does nothing. Convert Ecl to
  that frame with `(pointEcl - body.GetPositionEcl()).Transform(body.GetCce2Ccf())`.
- **Colour is HDR.** Core's `ThrusterSparks` runs at `(15, 11, 6)`. Values at or below 1 read as
  flat paint; the bloom is what makes a fireball look like one.
- **`Renderer` decides whether smoke reads as smoke.** `SimpleColor` draws each particle as a solid
  mesh, so a cloud of them is a heap of balls whatever the colour. `Volumetric` with a low
  `<Opacity>` (Core's own uses 0.05) accumulates instead — individual particles stop being visible
  and what is left is the density where they overlap.
- **Nest child emitters inline, not by Id.** Core's `Debug_SphericalBurst` composes with
  `<ParticleEmitters Id="Billboard"/>`, but that form from a mod throws *"Invalid renderer type"* —
  the hardcoded message `ParticleSystem` uses when an emitter in the tree has no renderer, i.e. the
  by-Id child does not resolve back to its definition. Inline `<ParticleEmitters>` blocks are the
  form every emitter Core uses in play, and they work.
- **Nothing gates a renderer but `GameSettings.Graphics.Particles`**, and that stops the whole
  system: an emitter resolves, acquires and registers and still draws nothing while it is off.
- **`Billboard` is the soft renderer for a sprite.** It is an alpha-blended camera-facing quad
  (`BillboardParticleFrag`, `BlendColorAlpha`, no cull) sampling a `<MaterialId>`. With a
  soft-edged sprite a cloud of them cannot read as a ball, however many overlap. Use
  `<Mesh Id="Plane"/>`, and `ParticleColor`'s W is its alpha.
- **`Density` is buoyancy, and a stage without one falls at full local gravity** — about 20 m in
  two seconds. It is an attribute on the `<ParticleEmitter>` or `<ParticleEmitters>` element, and
  `ParticleEmitter.ApplyAtmosphereResponse` scales gravity by `1 - airDensity / Density`, clamped
  to ±1: matching the air floats, lighter rises, and Core's metal debris says 7800. **Below 100 Pa
  it counts no air**, so in vacuum every stage falls at full gravity whatever it says. `Drag`
  beside it decays velocity as `exp(-Drag x dt)`, scaled by air density over 1.225
  (`SimpleMovement.comp`).
- **The pool is finite and shared.** `ParticleSystem.EmitterPool.Get` returns false when not enough emitters are
  free, so a salvo can starve it. Handle the false — an effect is decoration.

`SimpleColor` needs no `MaterialId`; `Pbr` does, and that would be a Core asset Id to keep in step.

### Placing a craft on the ground — `Vehicle.TeleportToLocation`

`TeleportToLocation(Celestial, latDeg, lonDeg)` is public and is how the game moves a vessel. It
builds the kinematic state from the craft's own bounding box and queues it through
`InputEvents.TeleportInputBuffer`, so the hull arrives upright and resting on the terrain. Writing
a position instead puts the craft's *origin* at the point and leaves the rest wherever that falls.

Because it is a buffered engine event that rebuilds the vehicle's orbit and velocity, it is a
once-per-action call. Do not drive it per frame to make a craft follow the cursor.

**Over the sea it sets the craft on the seabed**, not the surface: the terrain it rests the hull on
is the sea floor. A buoyant craft then rises through the water — a 134 m hull set down 4.3 km deep
climbed at 17.5 m/s for four minutes, which from above reads as a ship sinking. Where the sea is
shallow it stands on the bottom instead. **Survey before placing**: `Celestial.GetDirCcfFromLatLon`
plus `GetTerrainHeightFromDirCcf(dir, accurate: true)` against the ocean reference's `Level` gives
the depth anywhere without putting anything there, and the bridge's `ground` command is exactly
that. And **setting a grounded craft down again and again can destroy it**: four teleports of a
ship that had run aground, one after another along a coast, and it did not survive them.

**It silently stands the craft on a pad** — `GetInitialKinematicStateForLocation` calls a private
`GetLaunchPadHeightAtDirCcf`, which walks `Celestial.BodyTemplate.Locations` for a
`LandmarkReference { IsLaunchPad: true }` and adds that landmark's static object's
`GroundOffset + SurfaceHeight` within its `FootprintRadius`. The numbers are declared data rather
than constants — Core's `CoreLaunchPadA_Prefab_LaunchPadA` is 0.2 m + 1.5537 m over a 108.3 m
circle — and `LocationReference.GetStaticObject()` is public, so anything drawing a preview marker
can read the same figures instead of copying them.

**It faces the craft east.** `GetInitialKinematicStateForLocation` builds the attitude with
`ComputeBody2Cce(radial, south)`, which puts the part's +X straight up, +Y east and +Z north. So a
craft cannot be set down facing another way through this call; to aim a fixed launcher in a given
direction, choose *where* it stands instead.

**Very large craft stop being placeable.** Measured on Luna with one part scaled up, at the same
mass: a 383 km base is set down, stands and is drawn; at 1,160 km it is set down but the camera
never frames it; at 3,480 km it is left 1,723 km above the ground. Also measured: that 383 km part
went NaN at 10¹² kg ("unclassifiable orbital energy: NaN" every step) and was fine at 5×10⁷ kg; and
colliders spanning the whole of it held the world at 0.09x real time, where one small box under
its middle ran at full speed. See [How large a craft the engine will take](#how-large-a-craft-the-engine-will-take).

### Aiming the player's camera — `OrbitView`, not `OrbitController`

Writing `Camera.LocalRotation` does nothing lasting: every viewport runs a controller that rebuilds
its camera each frame. `IGameViewport.SetCameraMode(CameraMode.Fixed)` does hold, and is how a
*secondary* viewport is driven — but on the main one it takes the view off the player and hides the
interface, and `FixedController.OnFrame` divides by zero if the camera is following anything, so
`Unfollow(changeControl: false)` has to come first.

To turn the player's own view, move the orbit angles the controller is already reading. They exist
in two places and **only one is writable**:

| | |
| --- | --- |
| `Camera.Following.OrbitView.Azimuth` / `.Elevation` | the stored angles — **write these**; a mouse drag moves the same fields |
| `OrbitController.Azimuth` / `.Elevation` | an **output**, resprung towards the stored pair every frame (`SpringInterpDriven`, 0.12 s) |

Writing the controller's pair survives one frame and then fights the spring, which on screen is
jitter rather than motion. Read them, though: they are what built the camera basis this frame, so
they are the angles to solve against. Elevation is clamped to ±π/2 by the game and should be
clamped on write too.

The frame the angles are measured in is private (`GetFrame2Ecl`), but it need not be — the
controller builds the camera's basis out of it:

```csharp
horizontal = frameX rotated about frameZ by Azimuth;
right      = normalize(cross(horizontal, frameZ));   // == Camera.GetRightEcl()
forward    = horizontal rotated about right by Elevation;
```

so undoing the elevation about the camera's right recovers the horizontal, and `cross(right,
horizontal)` recovers the frame's vertical. That is everything aiming needs. `Sim/OrbitAim.cs` has
the inversion, with the construction above reproduced in `OrbitAimTests` as a round trip.

### ImGui — `Brutal.ImGuiApi.ImGui`

`ImString` has an implicit conversion from `string`, so plain literals work.

```csharp
bool Begin(ImString name, ref bool pOpen, ImGuiWindowFlags flags = None);
bool Begin(ImString name, ImGuiWindowFlags flags = None);
void Text(ImString);  void TextDisabled(ImString);  void TextColored(in float4 col, ImString);
bool Button(ImString label, in float2? size = null);
bool Checkbox(ImString label, ref bool v);
bool SliderFloat(ImString label, ref float v, float min, float max, ...);
bool SliderInt(ImString label, ref int v, int min, int max, ...);
bool TreeNode(ImString label);  void TreePop();
void ProgressBar(float fraction, in float2? size = null, ImString overlay = default);
void Separator();  void SameLine(float offsetFromStartX = 0, float spacing = -1);  void End();
```

### Your own UI: overlays, fonts, windows and the HUD

Read from the source of the Webcast Telemetry Overlay mod (`elevatorctln/KSA-Public-Telemetry`,
commit `fb4c595`) and checked against the decompiled `Program.cs`. **Only the `DrawFps` postfix below is
built here**, as `Ksa/AlwaysDrawnHook.cs`, which draws the F-16's HUD with the UI hidden.

**Something can still be drawn with the UI hidden.** `Program.OnFrame` runs `OnDrawUiFrame`,
`OnDrawUiViewports` and `OnDrawUiThreadSafe` inside `if (DrawUI)`, then calls `DrawFps()` outside
it, still inside the ImGui frame and before `ImGui.Render()` (Program.cs ~2399–2420). A Harmony
postfix on the private static `Program.DrawFps` therefore runs every frame with F2 on or off, and
can draw on the foreground list. That mod checks `Program.DrawUI` inside the postfix and draws
only when it is false, so nothing is drawn twice. Two catches: `ScreenshotCapture` clears
`DrawUI` too, so whatever is drawn there lands in screenshots; and the method is private, so there
is no signature to pin — if it moves, the patch fails to apply and the feature has to switch off
rather than break.

**Screen overlays** go on `ImGui.GetForegroundDrawList()`, laid out against
`ImGui.GetMainViewport().WorkPos/WorkSize`. To stay clear of KSA's menu bar, look the bar up with
`ImGui.Internal.FindWindowByName("Menu Bar"u8)` and read its `Pos`, `Size` and `WasActive`.

**A message's colour is not yours to pick.** `TimedAlert.Create` takes one and keeps only whether it is cyan, which it draws
dimmed. Yellow is `TimedAlert.CreateWarning`. They stack from 150 px down the main viewport.

**Custom fonts load at runtime.** KSA's own fonts carry basic Latin only, but a mod can ship a
`.ttf` and add it: `ImGui.GetIO().Fonts.AddFontFromFileTTF(path, sizePixels, &config, default)`,
then `ImGui.PushFont(font, sizePixels)` / `PopFont()`. That mod loads its fonts lazily from its
first draw call, and falls back to the game font if loading fails. An icon font would replace
hand-drawn symbols.

**A window can be one of KSA's own.** Subclass `KSA.ImGuiWindow` and implement `IStaticWindow`.
The `ImGuiWindow` constructor adds any `IStaticWindow` to a static list, and KSA's
`ImGuiWindow.DrawAllStaticWindows` draws every shown one (`OnDrawUi`) with KSA's window chrome.
Override `DrawContent(IViewport)`, and use `SetShown` and `SetWindowTitle`.

**KSA's flight HUD can be hidden and put back.** Call `SetEnabled(false)` on each entry of
`GaugeCanvas.AllCanvases` that is `Enabled` and not `AlwaysEnabled`, keeping the list of what was
switched off so that exactly those can be restored. Re-scan when the count changes, because
canvases are created lazily.

**Vertex colours are editable after a primitive is added.** Record `drawList.VtxBuffer.Count`
before and after `AddConvexPolyFilled`, then rewrite `vertex.col` over that range in
`drawList.VtxBuffer.Span`. That is a gradient across any convex shape, which `AddRectFilledMultiColor`
only gives for rectangles.

## Parts and the module system

Parts are declared in XML under `<install>/Content/Core/*.xml`, paired as
`<Name>Assets.xml` (meshes, textures) and `<Name>GameData.xml` (simulation). Models are GLB;
textures are `.ktx2` (or `.png`, or `.dds`) with a packed **ORM** map — see below.

The simulation model is unusually physical — engines are real combustion chambers and De Laval
nozzles rather than thrust curves:

```xml
<Part Id="CorePropulsionA_Prefab_EngineA2" Modify="Patch" DisplayName="LR91 Sea">
  <EditorTags Modify="Extend"><EditorTag Ref="Engines" /></EditorTags>
  <Diameters Modify="Extend"><Diameter M="1"/></Diameters>
  <RocketEngineControllers Modify="Extend">
    <RocketEngineController Key="LR91-AJ-3">
      <Rockets><Rocket SubPart="..." KeyRef="Engine" /></Rockets>
    </RocketEngineController>
  </RocketEngineControllers>
  <RocketCores Modify="Extend">
    <Combustor Key="GasGeneratorChamber">
      <Reaction Ref="Hydrolox"><MixtureRatio>5.5</MixtureRatio></Reaction>
      <MaxPressure Bar="49" />
    </Combustor>
  </RocketCores>
  <InertMasses Modify="Extend"><SolidSphereMass><Mass Kg="1500" /><Radius M="0.25" /></SolidSphereMass></InertMasses>
  <Components Modify="Extend">
    <Collider Key="Collider1"><Colliders><Cylinder Key=".." .../><Sphere Key=".." .../></Colliders></Collider>
  </Components>
</Part>
```

### The format since 2026.11.10.5801

The `<Name>GameData.xml` half is a **patch**: `<Part Id="X" Modify="Patch">` merged by Id into the
`<Part Id="X">` the `<Name>Assets.xml` half declares, and `<SubPart Id Modify="Patch">` likewise.
`Modify` takes `Patch`, `Extend`, `Replace`, `Remove` and their `IfExists` forms. The rules this mod
was converted by:

- **`Id` names only a top-level asset.** A child takes `Key`, unique within its parent: a placed
  subpart (`<SubPart Key="K" Ref="Template">`), a connector, a collider shape, a combustor. A
  reference to an asset is `Ref` (`<Mesh Ref>`, `<Material Ref>`, `<EditorTag Ref>`); to a keyed child,
  `KeyRef`, with `SubPart=` naming the placement it is on.
- **Every list is wrapped**: `<SubParts>`, `<Connectors>`, `<EditorTags>`, `<Diameters>`,
  `<InertMasses>`, `<Components>`, `<Gimbals>`, `<Rockets>`, `<RocketCores>`, `<RocketNozzles>`,
  `<ConsumerFeedWirings>`, `<FeedsFroms>`, `<ReactionPlumes>`; a collider's shapes are in `<Colliders>`.
  Control, Battery, Tank, Collider, PartModel, MeshView, IVASeat and EVADoor are all `<Components>`.
- **Textures and sound files are assets**: `<Texture Id Path Category>`, named by a `<PbrMaterial>`'s
  `<Diffuse Ref>`; `<SoundFile Id Path>`, listed by a `<Sound>`'s `<SoundFiles>`, with `<Channel Ref>`.
  A `<MeshAtlas>` takes an `Id`. A particle emitter's children are emitters of their own, named in
  `<ChildEmitters>`.
- **A feed wiring names its subpart exactly.** `ConsumerFeedWiring.Wires` compares the placement's
  Key, so a wiring with no `SubPart=` reaches only a core on the part itself: twenty thrusters need
  twenty wirings.
- **A substance is named with its phase**: `<Material Ref="Aluminum.2014" Phase="Solid">`.
- **Saves did not change**: still `<PartRef InstanceOf>` and `<SubPartRef InstanceOf>`.

Each XML node maps to a C# pair:

- `FooReference : SerializedId, ILibraryData` — the deserialised template, fields typed as
  `RadianReference`, `BoolReference`, `TransformReference`, …
- `Foo : ModuleStateful<...>` — the runtime module, with
  `static void UpdateModules(ref ModuleUpdateContext)`,
  `static void CreateComponents(Part, PartTemplate, PartInstance)` and `CreateStates(...)`.

`KSA.Gimbal` / `KSA.GimbalReference` is the smallest complete example to copy.

**Registering a new module type with the engine's hot-path updater is not solved here.** The
registration lists are internal, so a genuinely new part module needs Harmony patching into
them. Simulating the behaviour from a StarMap hook instead avoids all of that, and is what this
repo does — from `[StarMapAfterGui]` by preference, because a postfix on `OnFrame` lands *after*
the render it was meant to feed, and from `Ksa/PreRenderHook.cs` or the frame hook only on a frame
the UI pass skipped (`Sim/FrameLatch.cs`). See `docs/KSA-FRAME-ORDER.md` §7.

### A subpart is found at runtime by the Key its part gives it

`Part.SubParts[i].Id` is the `Key` on the `<SubPart>` *inside the `<Part>`* (`KSArmory_Ciws_Turret`),
not the template it names by `Ref` (`KSArmory_CiwsTurret_SubPart`). A marker matched against the
template's spelling finds nothing, and a body that is never found is simply never moved — the part
loads and draws at its modelled pose, and no log says why.

### A crew seat on a mod's own part

- **An `<IVASeat Key>` can sit in a part's `<Components>`**, as Core's internal parts do
  (`CoreIVASpaceAGameData.xml`); `IVASeat.CreateComponents` runs for every part and subpart. A crew
  window, the launch menu and a save (`<IVASeatData AssignedKittenName="…" />`) all fill it.
- **Its `PositionAsmb`, `ForwardAxisAsmb` and `UpAxisAsmb` are public fields** in the owning part's
  frame, and the seated kitten is drawn from them every frame, so writing them moves the kitten.
  Up is the direction its head points, forward the way it faces.
- **Seated kittens are only drawn on `Program.ControlledVehicle`** (`Vehicle.UpdateSeatedCrewRenderData`).
- **The model is drawn 0.63 m under the seat point** (`KittenLocomotionTuning.SeatedOffset`), and the
  seated pose rests well above that: a seat point on the surface sinks the kitten to its neck, one
  0.48 m up leaves it hovering, and 0.12 m up looked seated from 50 m away, not checked closer.
- **Boarding needs an `<EVADoor SeatId="…" />`**, which goes in the `<Components>` of a subpart patch of the same
  part. A kitten boards only from within 1 m of that subpart's origin (`KittenEva.CanBoardDoor`), so
  the door belongs on a subpart whose origin a kitten can actually walk up to.

### A kitten walks only on static ground, so a craft is boarded by its grab rail

A kitten on EVA is a Bepu capsule (radius 0.35 m, `PartGameData.xml`'s kitten entry) that rests on
part colliders like anything else — but its walk mode needs a contact the engine calls ground, and
`ConstraintSim.IsGroundSurfaceFor` takes a `StaticHandle`: the terrain patch, terrain blocks,
clutter and launch-pad statics. A vehicle's colliders are dynamic, so on a deck a kitten stands, is
airborne as far as locomotion is concerned, cannot walk or jump, and does not ride along. There is
no "standing on a vehicle" frame.

**The supported way onto a craft is its `<Grab>` nodes**, which the capsule's spine already uses: a
part with any becomes one `GrabRail` of at most 64 nodes in declaration order (`KittenEva.cs`),
snapped to from within 1 m, climbed node to node at 1 m/s, held 0.5 m out along each node's
`<Normal>`, and handed off to another part's rail within 1 m at either end. Core's `LadderA` spaces
its nodes 0.25–0.4 m. A rail that ends within 1 m of an `EVADoor` subpart's origin is a full route
from the ground to a seat, and boarding puts the kitten straight into the seat: nothing has to be
walkable.

### Windows are `PartModelGlass`, and an `<Internal>` model is drawn only in IVA

A subpart declared with `<PartModelGlass>` in place of `<PartModel>` goes through
`MeshGlassIndirect.frag`: alpha-blended at a **fixed 0.75 opacity** rising with Fresnel, tinted by
the material's diffuse, **back faces culled**. So a pane is a single-sided quad facing out, seen
from outside and invisible from inside, and the same atlas and material can serve it.

`<Internal>true</Internal>` on a `PartModel` draws it only in the IVA camera (`PartModel.AddInstance`),
so an interior meant to be seen through a window from outside has to be an ordinary model.

### What lets a part start a craft, and what lets one be bolted to

Three separate gates in `VehicleEditor`, none of which fails loudly. A part that trips one is
simply greyed out or skipped, with nothing in any log.

**Starting a craft** — `IsAllowedAsRootPart`, reached from `editor.IsEmpty && !IsAllowedAsRootPart(part)`,
which is what greys a part out when the editor is empty:

```csharp
if (EditorTag.MatchAny(part.EditorTags, _rootPartWhitelist))
{
    if (part.Connectors.Count == 0) return false;
    foreach (var connector in part.Connectors)
        if (IsSet(connector.Flags, 4) || IsSet(connector.Flags, 2))   // FromSurface | ToSurface
            return false;
    return true;
}
return false;
```

So it needs a tag whose `EditorTagDef` carries `RootPartWhitelist` — `Capsules`, `Engines` and
`Interstage` are the built-ins, and a mod's own tag can set it — **and** at least one connector,
**and** not one single `ToSurface` or `FromSurface` connector among them. The last is absolute
and beats the tag: **a radially-attached part can never be a vehicle root.** Choose one.

**Being bolted to** — `HandleSnapping` skips any candidate where
`!faceSnapTargetWhitelist || faceSnapTargetBlacklist`. **The blacklist wins**, so Core's `Radial`
tag (`FaceSnapTargetBlacklist`) silently cancels a whitelisted tag on the same part and nothing
can be mounted on it.

**Two different routes onto a surface**, and the one taken changes the orientation:

| Route | Taken when | Aligns |
| --- | --- | --- |
| `ToSurface` connector | the part has one | the **connector's −X** to the surface normal |
| face snapping | it has none, and no `FaceSnapBlacklist` tag | the **part's −Z** (`alignDirectionPartAsmb ?? (0,0,-1)`) |

A `ToSurface` connector *suppresses* face snapping — `HandleConnectorConnections` runs first and
the loop after it returns early. So dropping the flag does not stop a part attaching, it switches
it to the other route and a different axis: for a hull modelled with +X up, that lays it on its
side. `NoFaceSnapping` (Core's tag, `FaceSnapBlacklist`) is what turns the second route off.

**A part with both a `ToSurface` connector and a node connector snaps by whichever is declared
last.** `HandleConnectorConnections` walks the grabbed part's connectors in declaration order and
each snap re-places the part, so a node declared first is overridden by the surface snap after it:
a store whose station node came first hung from the Weapon Mount by its rack face instead, turned
round. Declare the `ToSurface` connector first and the node after it, as every store here does.

`Diameter` plus a `DiameterFilterlist` tag is what makes a part appear under a given stack size.

### A saved tank's roles override its template's

A tank feeds only the consumer roles in its `RoleAffinity` (`ResourceManager.QualifiesForOrder`), and
`Tank.ApplySaveData` takes the saved roles over the template's. So adding a role to a shipped tank reaches new
craft only; a saved one keeps what it had. Since 2026.11.16.5901 a combustor on a sub-part counts as an `Engine` when
its rocket is under an engine controller (`PlumbedCore.Role` reads `Rocket?.Controller`), and an engine also draws
only from tanks in its own stage by default (`FurtherestToNearestSameStage`) where a thruster draws from any.
`tools/repair-saves.py --fix` widens a KSArmory tank back to its template's roles.

### Removing a subpart shifts every saved subpart after it

**A saved part is paired with its current definition by *position*** — `KSA.PartTree.Deserialize`,
which since 2026.11.10.5801 is bounded by both lists:

```csharp
for (int i = 0; i < Math.Min(num, nextNode.SubParts.Length); i++)
{
    partTree.ApplyModuleSaveData(nextNode.SubParts[i], nextNode2.SubPartInstances[i].Components);
}
```

So the three edits are not symmetric (read from the 5801 source; not yet flown):

| Edit | Result |
| --- | --- |
| **add** a subpart at the end | fine — the new one starts unconfigured |
| **rename** a subpart | fine — `InstanceOf` is written into the save and never read back |
| **remove** a subpart | no exception: the saved state past the end is dropped with a warning ("runtime-added sub-part(s); their saved state was discarded"), and every subpart after the removed one is given its neighbour's saved state |

Before 5801 a removal indexed past the definition and threw `IndexOutOfRangeException`, which from
2026.10.19.5638 `CelestialSystem.DeserializeSave` caught by dropping the craft. There is no version
field and no name match; a **reorder** silently applies one subpart's saved state to another.

A craft file in the vehicle library can carry `<SubPartRef>` too -- every design `tools/make-rocket.py`
writes does -- so treat a design like a save.

**So a shipped part's subpart list is append-only.** Before removing one, either accept that
every saved craft carrying the part is lost, or leave the `<SubPart>` declared as an inert stub to hold the count.
`tools/repair-saves.py` drops the surplus entries from saves written before a removal, which is
the fix for a mod still in development; it reads the current definitions out of the asset XML, so
it needs no record of what changed.

### A mod's character ends up in nearly every save, and cannot be taken back out

A roster is dressed from every `<Character>` registered, a mod's included — `KittenRosterData`
draws from `ModLibrary.AllCharacters` — so about a quarter of the kittens in any save made while a
mod declaring one was installed wear it. The save records the Id on each `<Kitten>`, and on a
`<Vehicle>` for one out on EVA, and `KittenEva.CreateKittenFromSaveData` resolves it through
`ModLibrary.Get`, which throws on an Id nothing declares. Before 2026.10.19.5638 that was inside the
same uncaught load as above and terminated the game; since then it is caught like a craft's, and the
kitten on EVA is dropped with the alert. A roster `<Kitten>` keeps the Id as a string and is not
resolved at load; it is resolved later, at the latest when the kitten steps out (`EVADoor`
constructing a `KittenEva`), outside that catch — what that does to a running game has not been
checked. `tools/repair-saves.py` re-dresses those kittens in Core's own characters.

### Mods load in manifest order, and Core leads only if the game wrote the manifest

`ModLibrary.LoadAll` loads each mod's asset XML in the order the local `manifest.toml` lists them,
and a `<Character>` resolves Core's `CharacterCore` **while its file loads**
(`CharacterReference.OnDataLoad`). `PrepareManifest` copies the game's `Content/manifest.toml`,
Core first, only when there is no local manifest at all; one that exists without Core gets it
**appended**. A manager that writes a fresh manifest listing only the mods it installed — Borea
0.1.0 does — therefore loads every mod before Core, and a mod declaring a character throws
`CharacterCoreReference is null for 'CharacterCore'` and takes the game down. `mod.toml` has no
dependency or ordering field, so a mod cannot ask to load after Core. A sound's channel and an
exhaust template are resolved later, once every mod has loaded, and survive the reorder.

## Authoring a part with no new art

**Asset Ids resolve in one global library across mods** (`SerializedId` / `ILibraryData`, with
an `_isReference` flag for entries that are pure references). Core loads before user mods, so a
mod's XML can instance Core's subparts and materials by Id — **no mesh atlas, no textures, no
Blender**.

**Confirmed in-game.** A mod's `<SubPart InstanceOf="CoreStructuralA_Subpart_TubeA">` renders
with Core's material, shipping no art at all. That is the right answer for anything that can be
assembled out of Core's kit. `tools/validate-parts.py` checks every reference resolves.

## Shipping your own art

When the part cannot be assembled out of Core's kit, mirror Core's own file exactly:

```xml
<Assets>
  <MeshAtlas Id="MyMod_MeshAtlas" Path="Meshes/MyMod_MeshAtlas.glb" />

  <Texture Id="MyMod_Diffuse" Path="Textures/MyMod_Diffuse.png" Category="Vessel" />
  <Texture Id="MyMod_Normal"  Path="Textures/MyMod_Normal.png"  Category="Vessel" />
  <Texture Id="MyMod_PBR"     Path="Textures/MyMod_PBR.png"     Category="Vessel" />
  <PbrMaterial Id="MyMod_Material">
    <Diffuse Ref="MyMod_Diffuse" />
    <Normal Ref="MyMod_Normal" />
    <AoRoughMetal Ref="MyMod_PBR" />
  </PbrMaterial>

  <SubPart Id="MyMod_Subpart_Thing">
    <Components>
      <PartModel Key="MyMod_Subpart_Thing_Model">
        <Mesh Ref="MyMod_Subpart_Thing" />       <!-- a mesh name inside the atlas -->
        <Material Ref="MyMod_Material" />
      </PartModel>
      <MeshView><Mesh Ref="MyMod_Subpart_Thing_VM" /></MeshView>
    </Components>
  </SubPart>

  <Part Id="MyMod_Prefab_Thing">
    <SubParts><SubPart Key="MyMod_Thing_1" Ref="MyMod_Subpart_Thing" /></SubParts>
  </Part>
</Assets>
```

- **`.png` works** for every material slot — no `.ktx2` encoder needed.
  `CharacterAssets.xml` mixes `.ktx2` and `.png` inside a single `<PbrMaterial>`.

### How the atlas loader reads a `.glb`

From `MeshAtlasFileReference.cs`. None of this is documented anywhere, and three of the four are
silent failures.

- **Mesh Ids are a single global namespace**, shared with Core and with every other loaded mod.
  On a collision the loader keeps whoever registered first and **yours simply never loads** — no
  error, no log line. Prefixing every mesh with the mod's own name is not tidiness, it is the
  only thing standing between your turret and someone else's.
- **The Id is the glTF *mesh* name, not the node name.** Renaming the object in Blender without
  renaming its mesh data changes nothing; renaming the mesh data breaks the XML.
- **The node graph is never walked.** The loader takes mesh data and ignores the scene hierarchy,
  so a parent transform, an armature or a nested empty contributes nothing. Geometry has to be
  *baked* into the mesh — that is a requirement, not a style preference.
- **Every mesh in the file is registered**, including helper geometry, **except** the `_ColPrim_`
  primitives and, since 2026.12.7.6067, any mesh named `_Col...` in an atlas not marked
  `HostOnly="true"` (`GetMeshId`). A `<ConvexHull>` naming a `_ColMesh_` then resolves to nothing and
  the part fails to load, with an `unresolved ref` per hull in KSA's log. A `HostOnly` atlas registers
  the `_Col` meshes on the host only; `<Meshes><Mesh>name</Mesh></Meshes>` limits an atlas to the names
  listed, so the same `.glb` can be declared twice. Other `_` names are still registered.

A consequence worth stating separately: because node transforms are not read, **an atlas is a
library of bodies in their own local frames**, and placement lives entirely in the part XML's
`<Transform><Position>`. That is what makes a pose reconstructible outside the game.
- **`AoRoughMetal` is R=occlusion, G=roughness, B=metalness** (glTF ORM). Core's own
  `Textures/default_pbr.png` is `(255, 180, 0)` and `EmptyAoRoughMetallic.png` is
  `(255, 255, 0)`: unoccluded, rough, non-metal.
- A slot can reference a `<Texture Id>` from `DefaultAssets.xml` instead of a path —
  `<Normal Id="EmptyNormal"/>`.
- **Put the Assets XML at the mod root**, next to `Meshes/` and `Textures/`. Whether relative
  paths resolve against the mod root or the XML's directory is undocumented; at the root the
  two are the same and the question is moot.
- **Bake positions into the mesh** if the part is bespoke — apply transforms, export at
  identity, and place the subpart with no `<Transform>`. Core's meshes are origin-centred
  because they are reusable pieces, which is a different problem.
- **glTF file axes are the game's part axes.** Export with Blender's Y-up conversion *off*, or
  the model arrives with Y and Z swapped.

`tools/model/` in this repo does all of the above from a script; its README has the details.

A mod is a folder with `mod.toml`. The same folder serves as both a content mod and a StarMap
code mod:

```toml
name = "KSArmory"
assets = [ "MyModAssets.xml", "MyModGameData.xml" ]

[StarMap]
EntryAssembly = "KSArmory"
```

**Assets XML** — appearance and layout. `<Part>` places `<SubPart>`s:

```xml
<Part Id="MyMod_Prefab_Thing">
  <SubParts>
    <SubPart Key="MyMod_Base" Ref="CoreStructuralA_Subpart_MountingNodeHalfWA" />
    <SubPart Key="MyMod_Tube1" Ref="CoreStructuralA_Subpart_TubeA">
      <Transform>
        <Position X="0.522" Y="0.26" Z="0" />
        <Rotation Z="3.14159" />        <!-- RADIANS, not degrees -->
        <Scale X="0.5" Y="0.5" Z="0.5" />
      </Transform>
    </SubPart>
  </SubParts>
  <Connectors>
    <Connector Key="_myConnector">
      <Transform><Position X="-0.095" /><Rotation Z="3.14159" /></Transform>
    </Connector>
  </Connectors>
</Part>
```

**GameData XML** — simulation. Minimal is genuinely minimal; `CoreStructuralA_Prefab_StrutA` is
nothing but an `EditorTag`. Mass and colliders are optional and derived from geometry if absent.
It is a patch laid over the Assets half by Id:

```xml
<Part Id="MyMod_Prefab_Thing" Modify="Patch" DisplayName="Shown in the editor">
  <EditorTags Modify="Extend">
    <EditorTag Ref="Structural" />
    <EditorTag Ref="Radial" />        <!-- allows surface attachment -->
  </EditorTags>
  <Diameters Modify="Extend"><Diameter M="0.5" /></Diameters>   <!-- 0.5 / 1 / 2 / 3 / 4 -->
  <Connectors Modify="Extend">
    <Connector Key="_myConnector" Modify="Patch"><Flags>ToSurface</Flags></Connector>
  </Connectors>
  <InertMasses Modify="Extend"><SolidSphereMass><Mass Kg="185" /><Radius M="0.30" /></SolidSphereMass></InertMasses>
  <Components Modify="Extend">
    <Collider Key="MyCollider">
      <Colliders>
        <Cylinder Key="C1">
          <LocationAsmb X="0.522" Y="0" Z="0" />
          <Collider2Asmb X="0" Y="0" Z="1.5708" />   <!-- cylinders are Y-axis; rotate onto X -->
          <LengthY M="0.854" /><Radius M="0.32" />
        </Cylinder>
      </Colliders>
    </Collider>
  </Components>
</Part>
```

Conventions worth knowing:

- **X is the part's forward axis.** Engine exhausts point down −X.
- **Rotations are radians.** `3.14159` = 180°, `1.5708` = 90°.
- **Colliders**: `Cylinder` is Y-aligned by default, `Collider2Asmb` rotates it. Also `Box`
  (`LengthX/Y/Z`) and `Sphere` (`Radius`).
- **Connector flags**: `ToSurface` / `FromSurface` for surface attachment, `Internal` to hide,
  `Capabilities` for `BulkFluid`, `DecouplerJoint`, etc.
- **EditorTag values in use**: `Structural`, `Radial`, `Coupling`, `Engines`, `Fuel Tanks`,
  `Booster`, `Capsules`, `Cargo`, `Electrical`, `Interstage`, `Landing`, `Lights`, `Passage`,
  `RCS`, `Hidden`, `NoFaceSnapping`.
- Sub-meshes named `*_VM` are the editor preview ("mesh view") variants.

Measure atlas meshes before laying anything out — glTF stores per-accessor min/max, so bounds
come for free:

```bash
./tools/meshinfo.py "$KSA/Content/Core/Meshes/CoreStructuralA_MeshAtlas.glb" Tube
```

Handy Core subparts: `CoreStructuralA_Subpart_TubeA` (0.854 × 0.101 tube),
`..._MountingNodeHalfWA` / `_1WA` / `_2WA` (mounting discs), `..._Endcap*`, `..._TrussA`,
`CoreFairingA_Subpart_NoseconeBase{Half,1,2,3}MSkinA` (0.5 / 1 / 2 / 3 m nosecone bases, with
`Nosecone{Ballistic,Blunt}{1,2}MSkinA` for the cones themselves). Materials follow
`<Category>_Material`, e.g. `CoreStructuralA_Material`.

**Rendering a part's mesh at an arbitrary runtime position works** through the part's own
`PartModel`: `PartModel.AddInstance` draws it at any matrix with the part shader, from a prefix on
`PartModelRenderer.UpdateRenderData` once per visible viewport. `Ksa/LooseBodyDrawHook.cs` is the
worked example. A mesh that is not a part's is still unsolved: `KSA.StaticMeshRenderable` has a
public constructor and a `Transform` field, but needs `IMeshRenderer<InstanceData>` instances owned
by the engine's render systems.

## Character attachments

Nothing in this mod ships one any more. These are the engine's rules, and they cost an
afternoon each to find.

### A character attachment is authored in centimetres, a part in metres
 The kitten is drawn
through `CharacterAvatar.Core.Scale = 0.01`, and `GetBoneTransform` returns a bone matrix that
already carries it — so a mesh exported in metres arrives a hundred times too small. Core's own
attachments measure 80.6 glTF units (helmet) and 48.3 (MMU); a mesh at metre scale renders a
hundredth of that and is buried in the fur: it loads, registers, draws every frame, is
invisible, and puts nothing in any log.

**And the scale must be baked into the vertices.** `StaticMeshRenderable.Draw` writes one instance
transform per asset and never reads the glTF's node transforms — `GltfPbrAssetRef.SceneGraph` is
assigned and never read anywhere in the engine. A scale left on the Blender object is silently
discarded. A generator has to apply the scale to the object and then bake it into the
vertices.

**An attachment's axes are composed in a different order from the body's.** The body gets
`RotX(-90) * RotZ(-90)` applied *after* the scale (`KittenRenderable:106`); an attachment gets
`RotZ(-90) * RotX(-90)` applied *before* the bone matrix (`:354`). So a mesh that is the right
size can still arrive rotated, and the `<Rotation>` in the attachment XML is where that is
corrected.

**Keep an attachment to one mesh with one primitive.** `GltfPbrSystem` aliases the index buffer
across primitives and then disposes it (`:102` against `:112`), so the second primitive frees a
list the first still points at. One mesh is the only shape that is not walking on freed memory.

**Nothing else in that pipeline fails quietly.** A bad material Id, a missing bone, a null material
slot and a failed asset load all throw, and `AssetManager.GetOrLoad` rethrows rather than
swallowing. The only silent no-draws are `Visible == false` and a glTF with no mesh primitives. So
an attachment that is present but unseen is a *geometry* problem — wrong units, wrong winding, or
wrapped around the camera — not a materials or registration one.

## Sound: reachable, and shipped the same way art is

A mod can make a noise, on every axis that matters.

**The API is public and imperative.** `KSA.GameAudio` exposes `PlaySound(SoundEvent, SpatialAudio,
out IChannel?, IAudio? parent, float volume, bool startPaused)` as a static, plus `Register(IAudio)`
so a mod object can be driven by the engine's own `UpdateAudio` pass. `CreateFmodSound` takes a
`SoundFileReference` directly. Underneath is **FMOD**, via `Brutal.Fmod`.

**`SpatialAudio` is in Ego, and carries velocity and pressure.** Its constructor is
`(double3 posEgo, double3 velEgo, double atmosphericPressure)`. So it wants the same frame the mod
already converts to for drawing — `KsaWorld.TryAnchoredEgo` — and *needs* the velocity, which makes
Doppler the engine's job rather than the mod's. Pressure is a parameter, so thinning air is
modelled.

**A mod can ship its own audio, by relative path, exactly like a mesh atlas.** `Core/Sounds.xml`
declares `<SoundFile Path="Sounds/EngineDefault.wav">` alongside `<SpatialSoundData>`,
`<SoundGroup>` and `<SoundBehavior>`, and the files are plain `.wav` and `.ogg` under
`Core/Sounds/`. That is the same shape as `<MeshAtlas Path="Meshes/…">`, which works from a user
mod — so the loader contract is known-good.

**The declarative route is for parts only.** Core hangs engine noise off
`<SoundEvent Ref="DefaultEngineSoundBehavior" Action="On" />` on a nozzle in a part patch, driven
by the part's engine module. A self-simulated round is not a part with an engine, so that path is
closed and `GameAudio.PlaySound` is the one to use.

## Explosions — KSA's own, from a point with no vehicle

`ExplosionSystem.SpawnPreset(id, in ExplosionContext)` fires a declared `<Explosion>` with its
flash, sound, volumes and emitters. Core ships `PopSmallExplosion`, `MetalBurst`, `SmallFire` and
`Explosion_Conflagration` in `Content/Core/ExplosionAssets.xml`; `Ksa/Detonation.cs` is the worked
example.

- **Leave `Vehicle` null and set `Anchor`**: a `BubbleOrigin` on a `Celestial`, `BubbleFrame.Ccf`,
  with the body-fixed point as `PositionBub`. With no vehicle the anchor is used as given, and a
  stage whose anchor's parent is not a `Celestial` is dropped.
- **Size is `IntensityJ / 5e10`, clamped to 0.05–100, as its cube root.** A 66 kg warhead is 0.0055
  and goes off at the floor like everything else conventional, so pick the preset for size.
- **`AmbientPressurePa` gates the stages.** Debris has air and vacuum variants split at 500 Pa, and
  `PopSmallExplosion`'s smoke needs 5 kPa. Zero is vacuum.
- **Main thread only**, or the request is dropped with a warning. Above 1200x warp the emitters and
  volumes are skipped, and the flash and the sound still play.
- **A volume needs an atmosphere, clouds and upscaling**, or its `FallbackEmitterId` fires instead.
  The flash takes one of eight point-light slots shared with the engine.
- **`DestroyVehicleFromEvent` and `PartFailureEvent.Apply` spawn their own**, routed by propellant
  mass, so a mod's kill gets an explosion whether or not it asks for one.
- **A missing Id warns in KSA's log, rate-limited, and nowhere else.** Ask
  `ModLibrary.TryGet<ExplosionReference>` at load.

## Particle emitters can follow something that moves

A one-shot emitter pinned to a body-fixed point is the simple case, but the emitter is not limited
to that. `emitter.Context` has `Astronomical`, `Vehicle` **and** `Part` fields, and
`emitter.Origin` is a `BubbleOrigin` carrying `BubFrame`, `PositionBub` **and `VelocityBub`** —
so a continuously-spawning emitter re-anchored each frame is expressible. `SpawnRate`,
`MaximumParticleCount` and `ParticleInfo.Lifespan` are all writable.

**The trap to expect is spacing, not attachment.** A round at 840 m/s covers 14 m per frame at
60 fps, so an emitter spawning once per frame at the round's current position draws a dotted line
of puffs rather than a plume.

`VelocityBub` does **not** smear the spawn and cannot be made to — see the last section of this
file for why. What works is moving the emitter itself: the particles are left behind at the
positions it occupied, and the frame's travel becomes the streak rather than a gap in one.
`Ksa/MotorPlume.cs` is that shape, and pays for it with one pooled emitter per moving thing — which
is why gun tracers are not particles at all but the mod's own compute pass
(`Shaders/KSArmoryTracer.comp`): a particle tracer could only decorate eight shells at a time.

## Threading

Every StarMap hook runs on the main thread. Vehicle physics runs on worker threads via
`VehicleUpdateTask`, and the next frame's run is already queued while a hook runs, so join it
(`JobSystems.VehicleSolver.Wait()`, `KsaWorld.WaitForVehicleSolvers`) before destroying a vehicle,
and never split one from a hook — `docs/KSA-FRAME-ORDER.md` §1. Gizmos submitted from
`[StarMapAfterOnFrame]` are never drawn (see above).

Never destroy vehicles while iterating `Program.VehiclesInFrame` — copy to a list first.

## Every way the engine destroys a craft goes through one call

A hard landing, the ground, the sea, a collision, too much g and too much dynamic pressure are all
raised by `PhysicsBubble.DetectStructuralFailure` as a `VehicleDestructionEvent` and applied by
`Universe.DestroyVehicleFromEvent` (public static), from `ApplyRenderEventsToVehicles` on the main
thread. That spawns the explosion, sheds debris and calls `DestroyVehicle(Kill)`. A Harmony prefix
there returning false is a per-vehicle veto on all of them at once; the event is raised again every
step the vehicle stays in trouble. Installing one works; whether sparing a craft that way leaves it
in a sane state has not been flown.

## How large a craft the engine will take

One part scaled from 12 km to 3,480 km, set down on Luna with `TeleportToLocation`:

| Base length | Mass | Result |
| --- | --- | --- |
| 12–383 km | 5×10⁷ kg | set down, stands, drawn, no errors |
| 383 km | 10¹² kg | NaN from the first step, logged every frame |
| 1,160 km | 5×10⁷ kg | set down, but the camera never frames it |
| 3,480 km | 5×10⁷ kg | left 1,723 km above the ground |

Colliders cost with their size: two boxes spanning a 383 km part held the world at 0.09x real time
(the engine holding every frame, the mod's own work 0.2 ms of it); one 2 km box under its middle ran
at 1.00x. Past a few kilometres a flat base only touches a curved body in the middle anyway.

## A vehicle in the sea

Read off `PhysicsEnvironment`, `PhysicsStates` and `VehicleProperties`, and flown with a 134 m hull
in 2026.9.22.5482.

- **Buoyancy is a sphere, not a hull.** `RecomputeAerodynamicProperties` takes the bounding box —
  of the colliders where a part has any, else of the mesh — as an elliptic cylinder,
  `V = π/4 · Y · Z · X`; `RecomputeImmersion` immerses it linearly by how far the bottom of its
  bounding sphere (radius the half-diagonal) is under the sea, `V · clamp(depth / 2R, 0, 1)`. A part
  cannot declare a volume. For a long, low hull this floats nothing like a ship: at its real mass a
  frigate's box rides with the keel tens of metres above the water, so the only lever is the mass,
  chosen so the sphere puts the waterline where it belongs.
- **The sphere's centre is the position plus an unrotated offset.** It adds `MassToGeometryAsmb`, an
  assembly-frame vector, to a planet-frame position without turning it, so with the centre of mass
  anywhere but the box's centre the waterline moves with where the craft is and which way it
  points — flown, a 6.7 m offset rode the keel 2 m above the sea. Put the centre of mass at the box's
  centre and it cannot matter. `docs/BLOCKED-ON-KSA.md` has it.
- **The force acts at the centre of mass**, so there is no righting moment: a floating craft keeps
  whatever roll and pitch it has, and anything that should come upright has to be given a torque.
- **Water drag is the air's box drag with the ocean's density**, `(CdA + 0.1 × wetted area) · ½ρv²`
  at the centre of mass (`ComputeDrag`). The box's CdA is per axis, so sideways drag dwarfs drag
  along the long axis, and there is no lift. A slow floating craft goes on rails
  (`CanInstantlyFloatOnRails`, about 0.07 m/s) at the same sphere's flotation height.
- **Nothing pushes in water but a rocket engine**, whose nozzle reads only atmospheric pressure and
  so thrusts underwater as at sea level. No propeller, electric drive or propellant-free engine
  exists; a mod pushes a craft through water by writing velocity, as blast shoves do.
- **The sea has waves, sampled at one point.** `OceanRadius` includes the wave height at the craft's
  position: ±3.5 m off Monterey, and a 134 m hull heaved about ±2.8 m following one point where a
  real one averages over its length.
- **A craft's position is its centre of mass.** With the offset above at zero, the buoyancy sphere's
  centre and `GetPositionEcl()` agreed to a centimetre, so a keel or any other point is measured down
  from there by `CenterOfMassAsmb`. `KsaWorld.CentreOfMassEcl` adds that offset again, which reads
  as a double count; `docs/CODE-HEALTH.md` has it.
- **KSA's coastlines are not the real ones, and its shelves can be very shallow.** Its North Sea is
  4–8 m deep for 20 km off the Dutch coast, where the real coast is further east; Monterey Bay has
  24 m of water 2.7 km off the beach. Survey with the height field, never assume the atlas.

**Reading a player's helm off a vehicle** needs no patch: `Vehicle.GetManualThrottle()` is the 0–1
throttle the throttle keys ramp at 0.7/s, and `GetThrusterFlags()` carries `YawLeft`/`YawRight` (A/D),
`TranslateBackward` (N) and the rest while held. Neither needs an engine or a thruster aboard, and
a craft counts as controllable on `Parts.Controls.NumModules > 0`, so a `<Control />` is enough. The
throttle is saved with the craft (`<EngineThrottle>`), so a save made mid-flight starts at whatever
it was. And `Vehicle.PrepareWorker(SimStep)` hands a prefix the step the worker is about to
integrate as `simStep.DeltaTime`.

**Saving the game from a mod** is `GameSaves.MakeUncompressedSave(name)`, the console's `save` —
public, and the way to turn a scenario set up through the bridge into a save somebody can load.

## A manual throttle is capped at 0.9 of the airframe's g limit

Since 2026.10.7.5541 `FlightComputer.ComputeControl` caps a non-Auto throttle at whatever keeps
thrust under `0.9 * MaxGLoad * g` (`SolveGLoadThrottleCap`), and flags `IsThrottleGLoadLimited`.
`MaxGLoad` is `VehicleStructuralLimits.EffectiveMaxGLoad` off the bounding sphere -- the same limit
`IcbmProgram.StructuralMarginFraction` already holds the throttle to 0.9 of, so the two caps
coincide and the engine's should not bind under the mod's. If they ever disagree, the computer
reads the throttle the vehicle reports, so it sees the cap rather than fighting it.

## A rocket's throttle floor and pulse are the rocket's, and the floor defaults to full

Since 2026.11.16.5901 an engine or a thruster holds `Rocket[] Rockets` rather than cores, each a core
and its nozzles, and `MinimumThrottle` and `MinimumPulseTime` belong to `RocketTemplate` -- written
inside `<Rocket>`, after `<Nozzles>`, as Core's `CorePropulsionAGameData.xml` does. Left on a
`<Combustor>` or `<ThermalCore>` they are dropped without a word, and the floor is then
`RocketTemplate`'s default of **1.0**: an engine that cannot throttle at all. The pulse defaults to the
1 ms floor. `RocketCore.MaxMassFlowRate` is now cached from full power at creation, and the resource
graph draws on it, so a core whose chamber pressure is changed afterwards needs it refreshed. Since
2026.11.25.5949 a rocket may have several cores (a gas generator's chamber and generator), so
`Rocket.ComputeCoreConditions(throttle, span)` fills every core's at once and the core's own is
`span[rocket.FindCoreIndex(core)]` -- which throws, rather than answering -1, for a core not on it.
`Ksa/DamagedEngines.cs` does that.
A solid motor has to be declared `<SolidRocket>`; a `<Rocket>` round one throws at load.

## A craft is controllable only with an able crew or a powered probe core, and a signal

**Since 2026.12.7.6067 a probe also needs a signal.** `IsControllable` (`Vehicle.cs:765` in
2026.12.16.6121, as the lines below) is now `Authority == ControlAuthority.Full`, and `ComputeAuthority` (`:3860`) gives Full only to a controllable craft
with an able crew aboard, or with `SignalStatus.Connected` or `NotTracked`, or where the save's rules say
`RequireSignal="false"`. That rule defaults to **true** (`GameRules.cs:14`), so a save written before 6067 gets
it. Short of Full a craft is left `NoSignal`, and every frame `HoldWithoutSignal` (`:4030`) drops the held player
input, thruster and engine flags included, then posts a main-engine shutdown while its engine is on and, under an
Auto attitude with a track target, a rate hold over whatever the flight computer was pointing at — the last two not
while an uploaded Auto burn is flying. `CommsRules.SasHoldsWithoutSignal="false"` lets the attitude go to Manual instead.
A signal comes only through a part with an `<Antenna>` (Core's command pods and probe cores carry one) to a ground
station or a relay in sight (`CommsNetwork`); a craft with none is `NoAntenna` for ever.
Without one, on 6067, a bus-only rocket read `AttitudeOnly, signal NoAntenna` on the pad and its computer gave the
craft up 40 ms after arming, so the Heavy MIRV Bus carries Core's medium probe core's antenna (1,000 km). A link
reaches `sqrt(a x b)` of the two ends' `RangePower` (`RangeAndSightEvaluator`), and a ground station's is 250
million km, so range never binds on Earth; what can is a body's mean sphere between the craft and every station.

**Since 2026.12.16.6121 a craft also has to stand 5° above a station's horizon**: `CommsRules.StationMinElevation`
(default 5) is the elevation over the station's horizon a craft needs to link, applied while `LineOfSight` is on, so
a low craft loses a station sooner than the mean sphere alone would hide it. A craft with an able crew within
`ControlPointReach` (60,000 km along the network) controls a probe with no link home. An `<Antenna>` may carry
`<TransmitPower>` and `<Bands>`, read only under the `LinkBudget` rule, off by default; without them it is read as a
1 W transmitter on the lowest band and keeps its range to the ground.

**A command is delayed or refused only inside a `CommandDelay.From(vehicle)` scope.** `InputEvents`' `ForCommands`
buffers ask `CommandDelay.Sending`, which KSA sets round its own keys, gauges and menus. The mod's hooks run outside
any scope and `VehicleCommand` calls `Vehicle.ProcessInput` directly, so what it commands arrives at once whatever
`SignalDelay` says.

The rest of this section is as 5901 left it.


Since 2026.11.16.5901 `Vehicle.IsControllable` (`Vehicle.cs:703`) is `_control == VehicleControl.Controllable`,
from `ComputeControl(pod, probe)` (`:3820`): a command pod with no able kitten and no powered probe core is
`NoCrew`, and a probe core unpowered, off, failed or rebooting is not controllable either. When a craft
stops being controllable, `UpdateControl` (`:3751`) queues its flight computer back to Manual, once, on
the transition -- applied in `ApplyInputEvents`, before `PrepareWorker`, whose prefix (`Ksa/AttitudeHook.cs`)
writes the mod's `Custom` attitude again on the same frame. Only the player's keys, gauges and part menus
ask `IsControllable`; `ProcessInput`, staging and the flight computer do not, so nothing the mod commands
is lost to that. What a missing signal drops every frame is, and the ballistic computer says it again
(`docs/ICBM-GUIDANCE.md`, *Attitude is driven for every phase*). A `<Control/>` part with no
`PowerConsumer`, as the Pantsir and the bus are, counts as a probe core that is always powered.
`KsaWorld.ControlSaid` puts KSA's reason in the drone and ballistic logs. Read from the source; losing
the signal is flown, on 2026.12.16.6121.

## TVC tracking has an integral term, and the steering period stretches when settled

Since 2026.10.10.5554 `FlightComputer.ComputeTvcControlAxis` tracks an attitude with a third state, the
integrated angle error (`ErrorAngleIntegrals`, clamped to ±1, zeroed on any axis not on TVC, saved
with the vehicle), so a stack with a constant disturbing torque now holds the commanded attitude rather
than a steady offset from it. The fixed 0.1 s control period became `SteeringInterval`, which grows
once both pitch and yaw errors are under 0.001° and their drift allows, and above 0.1 s RCS rotation is
switched off as the old 600 s long-burn hold did. Every `Custom` attitude the ballistic computer
commands goes through this law; the flown effect on the burn's pointing is unmeasured.

## A craft steers forward-right-down from its control part, which defaults to none

The helm frame is **+X forward, +Y right, +Z down**: `ThrusterController` (`:174-196`) maps +X torque to
RollRight, +Y to PitchUp and +Z to YawRight, and thrust along -Z to TranslateUp. `Vehicle.Helm2Body`
(`Vehicle.cs:678`) is the control connector's or the `ControlPart`'s `Asmb2VehicleAsmb`, else identity,
and `ControlPart` is null until a player picks one: so a rocket, whose part +X is up the stack, steers
nose-first for free, and an aircraft modelled +X up steers as if up were forward. `SetControlPart`
(`:2481`) takes any part whose subtree has a `Control`, a subpart included, so the F-16 carries an
undrawn subpart with a `<Control/>` that `Ksa/Airframes.cs` turns onto the nose and hands to KSA. Read
from the source, not yet flown.

## The aerodynamics are the colliders, and a moved subpart is not one

Since 5901 `AeroMeshSource.Gather` builds a craft's aero mesh from its Box, Sphere, Capsule, Cylinder
and ConvexHull colliders alone (`KSA.Aero/AeroMeshSource.cs:30-55`), subparts' at their live pose, and
thin ones become lifting sheets. It is rebuilt only when `DerivedData.AeroMesh` is marked dirty, which
`ResetCachedPosMatrixValues` does not do for a subpart (`Part.cs:1416-1422`); a rebuild nulls the
published mesh and the physics step waits on it (`PartTree.cs:745-757`). So a control surface moved
every frame is drawn only, and there is no per-panel deflection to set instead. Read from the source.
So the F-16's lifting surfaces are left out of it and flown by the mod instead, in a postfix on
`PhysicsStates.ComputeDerivatives` (`Ksa/WingLoadsHook.cs`), which is handed the vehicle's own `PartTree`.
With every collider out of the mesh KSA falls back to a bounding-box drag (`VehicleProperties.RecomputeAerodynamicProperties`),
so the F-16 leaves one collider in the mesh, a sphere on its centre of mass where it has no arm to turn the craft by: with no stores aboard it would otherwise pay that drag too.

A craft spawned in flight comes in with its engine off twice over: the part's Active box and the vehicle's
`ManualControlInputs.EngineOn`. `VehicleCommand.SetEnginesActive` and `SetEngine` are the two switches; a
throttle alone moves nothing.

Ground clutter collides. The green of KSA's Earth is forest 20 to 30 m tall, so a low pass over the Chaco or the
Pampas ends in the treetops, and a landing test needs a site where the clutter is clear.

## Under gimbaled thrust the control frame is the thrust line, not the helm

Since 2026.10.13.5602 `FlightComputer.ComputeControl` picks `Ctrl2Asmb` each control step: `Helm2Asmb`
(the old `Vehicle.Ctrl2Body`, renamed `Helm2Body`), or `Tnm2Asmb`, the helm turned so its +X lies along
the net thrust after `TvcAllocation.SolveTrim` has put it through the centre of mass.
`GetDesiredControlFrame` takes Tnm whenever a gimbaled engine is making thrust, and with thrust
available but none made, under an auto burn or the two track targets after `Custom`. So a `Custom`
attitude during a gimbaled burn points the trimmed thrust line, not the nose, and the error angles
are measured against it. RCS is mapped against the same frame (`VehicleUpdateState` hands it to the
thruster modules as `Ctrl2Body`), so `KsaWorld.TryControlFrameCci`, which reads `Helm2Body`, agrees
with the engine only while no gimbal burns. Coasting and the bus's trim (no gimbals) are Helm. The
flown effect on the ascent is unmeasured.

## The simulation step grows at most twice per frame

Since 2026.10.13.5602 `Universe.GetJobSimStep` caps a step at the larger of `dtPlayer` and
`_maxStepSimSeconds` — twice the last step, and less when the solver is behind — and rewrites
`_achievedSpeedFraction` when the cap binds. A warp raise or an unpause therefore ramps over several
frames instead of landing in one, and `GetLastSimStep` reports the ramp. `WarpPolicy` calibrates on
that step; the effect on a salvo flown through a warp change is unmeasured.

## Held controls are cleared on the controlled vehicle while the UI has the keyboard

`Vehicle.ProcessInput` sets bits — `EngineFlags.ThrottleUp`/`ThrottleDown`, `ThrusterCommandFlags` —
that persist until released, and `Vehicle.PrepareWorker` moves them into the vehicle's manual inputs.
Its first act is:

```csharp
if (Program.ControlledVehicle == this && (!Program.IsControlledVehicleActive
    || ImGui.GetIO().WantCaptureKeyboard || Universe.GetSimulationSpeed() > 30.0))
{
    ClearHeldPlayerInput();   // thruster flags, sprint, grab, engine flags
}
```

So anything written through the keyboard channel is discarded on the craft being flown whenever an
ImGui window has the keyboard, and every other vehicle keeps it. A Harmony prefix on `PrepareWorker`
does not escape it: the clear runs inside the body, after the prefix. It clears the held bits and not
the throttle value, so `Ksa/AttitudeHook.cs` steps the throttle itself in the prefix
(`KsaWorld.TryNudgeThrottle`) and puts held translation jets back in a postfix
(`KsaWorld.TryRestoreJets`).

`VersionInfo.CheckOnLaunch` runs at every launch whatever `[system] checkForUpdates` says — that setting
only gates the menu's "Check for Update" — and a newer server version raises `UpdateAvailablePopup`, a
console modal that stays until a button is clicked. Popups sit on `Popup`'s private static `Popups`
list, `Popup.AnyOpen` is public, and setting a popup's public `Active` to false is how its own buttons
close it.

## Wheels of a mod's own: a resting craft reads as falling, and a landing is judged by area

- **KSA integrates by velocity Verlet**, so a craft held still by forces a mod writes reads half a step of
  gravity, 0.08 m/s at 60 fps. A damper fed that reading pushes against it and a parked craft creeps up any
  slope; `LandingGear.TrueVelocity` takes it out.
- **The same reading keeps KSA from parking it.** It rails a landed craft whose `Props.MotionlessTime` has run
  for a second under 0.07 m/s, which that never is. Setting the timer to 1 parks it at the next step
  (`WheelGround.Park`).
- **A collision breaks a part on pressure**: the momentum taken over 0.01 s, spread over the area of the
  collider boxes that touch. Four 0.17 m² pads broke a 30 t truck set down at 0.5 m/s; one plate the size of
  their footprint stands it on 13° hillsides. Raising `CrashTolerance` instead would also armour the part
  against every warhead, since the blast law reads the same number.

- **`Situation.HasAnyContact()` comes early.** A craft coming down reads as touching from 0.8 m above where it ends up
  standing at 1.5 m/s, and from about 6 m at 6 m/s, and the word comes and goes as it settles. An engine cut on it drops
  the craft the rest of the way: wait until it has stopped (`HeightHold.Rests`).

## Dents are the engine's, and a mod can make one

KSA deforms part meshes itself (`FxDeformation`, `KSA.Deformation.DentField`): up to ten dents a
part, set by the Impact Dent Quality graphics setting, merged when they land on one another, and
saved with the craft. Its collision code reports them through **`FxDeformation.ReportContact(part,
centreOfMassAsmb, pointBody, normalBody, impulsePerArea, area)`**, which is public and static:

- The point is `pointBody + centreOfMassAsmb`, so passing a zero centre of mass takes the point in
  the vehicle's assembly frame. The normal is the push, into the part, in that same frame.
- `impulsePerArea / 0.01` is the pressure (`PartStructuralLimits.AccumulatedPressure`), compared with
  the full part's `CrashTolerancePascals`: nothing under half of it, and a depth of 0.099 of the
  part's scale radius per unit of the ratio, capped at 0.15.
- The footprint's radius is `2.29 · sqrt(area / π)`, clamped to 0.314–0.709 of that scale radius.
- It returns silently if the Impact Dents setting or `FxDeformation.Shared.Enabled` is off. It
  enqueues under a lock and the vehicle's own module update drains the queue, so it can be called
  from a mod hook; `FxDeformation.Shared.TotalReported` counts what it accepted.

`KsaWorld.ReportBlastDent` is the worked example. The mesh editor's **Add test dent** is the other
way in, `FxDeformation.DebugImpact`, and places one at random.

## A compute pass can read KSA's weather shadows, but not through KSA's set

`CloudShadowsRenderer.GetDescriptorSet(body)` is the set the ocean shades by the weather through
(`Clouds/CloudShadows.glsl`; since 2026.11.16.5901 the terrain reads a screen-space pass,
`ScreenSpaceCloudShadows.frag`, instead). The renderer is `Program`'s private `_cloudShadowsRenderer`, which
5901 gave no getter, so it is reached by reflection off `Program.Instance`. Binding the set to a compute pass
compiles, validates nowhere visible and reads **garbage**: its three bindings are declared with
`StageFlags = FragmentBit` alone, so from a compute shader every float came back NaN and the layer
count as a random integer. A set cannot be bound to a pipeline whose layout differs from it in stage
flags, so there is no widening it from outside.

What works is taking its two buffers, not its set — `CloudShadowRenderData._staticShadowDataBuffer`
and `_dynamicShadowDataBuffer`, private, off the renderer's private `PlanetToCloudShadowData` keyed by
`Celestial.Hash`, or `_noShadowData` for a body with none — and handing them to
`ComputePipelineWrapper` as `uniformBuffers` and `uniformDynamicBuffers`, which it declares for
compute in its own set 1, after the images. The dynamic one takes
`ResourceFrameIndex * CloudShadowRenderData.DynamicUboStride`, passed as the first external dynamic
offset because offsets are consumed in set order. The coverage textures are in KSA's bindless set,
`Program.Instance.TextureSystem`, which **is** declared for compute and binds as an external set.
`KsaWorld.TryWeatherShadowBuffers` and `CloudPass.Build` are the worked example; `CloudShadows.glsl`
itself uses derivatives, so the lookup is rewritten at a fixed mip.

## KSA's weather distance is one number for every layer, and the nearest of its neighbours

`CloudRenderer`'s distance image (`GetLowResolutionCloudDistanceTarget`, and the upscaled pair it is
accumulated into) holds **one** distance per pixel, in kilometres, for all the layers together:
`RaymarchCloud.comp` marches them front to back and blends each into the last with
`cloudDistance = mix(previous, current, currentOpacity / (previousOpacity + currentOpacity))`. The
colour's alpha is likewise the layers' transmittances multiplied. So over Earth, where cumulus from
2 km and cirrus from 11.0 to 12.2 km both lie along a downward ray, the distance lands **between**
them, by how opaque each is. Anything standing between the two layers cannot be placed against it:
treated as one sheet at that distance, a mushroom cap poking through the cirrus read as behind the
whole opaque deck wherever there was cirrus, and dropped out in holes.

Then the upscaler (`Upscaling/UpscalingFunctions.glsl`) writes each full-resolution pixel the
**minimum** distance over the 3x3 low-resolution texels round it, and a texel is up to four pixels
(`SetUpscalingMultipliers`, 2x1 to 4x4). A wisp of the near layer therefore pulls a square round
itself forward, which draws as boxes.

What recovers it: the layers' own radii are in the weather-shadow buffers above (`bottomRadius`,
`topRadius`), so each stretch of the ray **inside** a layer's slab can be
placed exactly -- between its bottom and top spheres, not at its middle's crossing, which a ray
skimming the top half never makes. The blended distance then says only how the opacity **divides**
between the two stretches it falls between, measured between their facing edges (a deck seen from
above averages at its tops). Read as the farthest within five pixels, it undoes the minimum.

**And a deck the eye is inside is thickest at the eye.** The stretch then starts at the camera and
near the horizon runs hundreds of kilometres, so its opacity spread evenly along it put most of a fog
bank behind a burst 95 km off, which showed through fog that had hidden the ground. For fog thinning
exponentially the opacity-weighted mean distance is its scale, so that stretch builds up as
`exp(-t / averaged distance)` instead. `PlaceWeather` in `Shaders/KSArmoryCloud.comp` is the worked
example.

## A profiler capture the game runs by itself, for A/B timing

KSA has a capture harness in `KSA.ProfilerCapture`, switched on by environment variables read once
at startup. It loads a save, waits, records 302 frames of the in-game profiler, writes them to CSV
and **exits the game**. Matty (RocketWerkz) pointed it out as the reliable way to A/B performance,
and it is: the same save, the same frame count and no hand on the camera.

| Variable | What it does |
| --- | --- |
| `KSA_PROFILE_CAPTURE` | the save to load, by name; setting it is what turns the harness on |
| `KSA_PROFILE_CAPTURE_OUT` | the CPU CSV; default `<Documents>/My Games/Kitten Space Agency/profilerdumps/ksa_profiler_dump.csv` (`Constants.ProfilerDumpFolderPath`) |
| `KSA_PROFILE_CAPTURE_WARMUP` | frames after the load before recording; default 300 |
| `KSA_PROFILE_CAPTURE_GPU` | any value adds a GPU CSV, if the device has timestamp queries |
| `KSA_PROFILE_SPIKE_MS` | separate mode, used *without* `KSA_PROFILE_CAPTURE`: one CSV per frame over this many ms, as `ksa_profiler_spike_<frame>_<us>us.csv` |
| `KSA_PROFILE_SPIKE_OUT`, `KSA_PROFILE_SPIKE_MAX` | where those go (the dump folder by default) and how many at most (64) |

Beside the CPU file it always writes `<out>_ram.csv` and, where the VRAM sampler is up,
`<out>_vram.csv`; with the GPU on, `<out>_gpu.csv`. Every file has the columns
`frame,wall_ts,index,parent,tag,start_us,dur_us,alloc_bytes`, one row per profiler zone, nested by
`parent`. The log gets one summary line for RAM (fragmentation, GC pause, gen0/1/2 counts) and one
for VRAM.

The save loads 60 frames after startup, and a capture run skips the new-mods confirmation and the
start popup, so nothing waits for a click. Mods load as usual, so this mod's own zones, such as the
cloud pass's GPU region that `Ksa/CloudPassCost.cs` reads, appear in the CSV next to the engine's.

```bat
:: Windows
set KSA_PROFILE_CAPTURE=MySave
set KSA_PROFILE_CAPTURE_GPU=1
set KSA_PROFILE_CAPTURE_OUT=C:\caps\run1.csv
StarMap.exe
```

```bash
# Linux
KSA_PROFILE_CAPTURE=MySave KSA_PROFILE_CAPTURE_OUT=/tmp/run1.csv ./KSA
```

**From WSL a variable does not reach a Windows process unless `WSLENV` names it.** Use
`WSLENV=KSA_PROFILE_CAPTURE:KSA_PROFILE_CAPTURE_GPU:KSA_PROFILE_CAPTURE_OUT/p`, where `/p` translates
the path. Otherwise the game starts normally with nothing captured. Not yet tried here.

## Re-running the research

```bash
./tools/sync-import.sh                                   # refresh Import/ from the game
cd tools/apidump
dotnet run -- ../../Import types                         # every public type
dotnet run -- ../../Import grep Vehicle                  # find types by name
dotnet run -- ../../Import members KSA.Vehicle           # fields, properties, methods
```

For method bodies, `ilspycmd` works but needs a .NET 10 runtime and chokes on `--list-types`
for `KSA.dll`; use `-t <TypeName>` for a single type instead:

```bash
dotnet tool install --global ilspycmd
ilspycmd -t KSA.Camera Import/KSA.dll
```

## Sources

- StarMap loader — <https://github.com/StarMapLoader/StarMap>
- StarMap example mods — <https://github.com/StarMapLoader/StarMap-ExampleMods>
- Community modding wiki — <https://modding.kittenspaceagency.wiki/>
- Official wiki, part modding — <https://kittenspaceagency.wiki.gg/wiki/Help:Modding>
- SpaceDock (KSA mods) — <https://spacedock.info/ksa>
- Forums — <https://forums.ahwoo.com/>

## A body's primary is `IParentBody`, and testing for `Celestial` compiles and answers nothing

`Celestial.Parent` is declared as **`KSA.IParentBody`**, not as `Celestial`. So this:

```csharp
if (body.Parent is not Celestial primary) return Vec.Zero;   // wrong, and silent
```

compiles, reads like a null check, and returns zero for every body in the game. The interface is
where the useful members are anyway — `Mu`, `Mass`, `SphereOfInfluence`, `BodyTemplate`, and it
implements `IPosition`, so the position comes off it too:

```csharp
if (body.Parent is not { } primary) return Vec.Zero;         // IParentBody
double mu = primary.Mu;
double3 toPrimary = primary.GetPositionEcl() - body.GetPositionEcl();
```

**The failure mode is silence, and no gate in this repository can catch it.** The test project
references no KSA assembly by design, so nothing under `Ksa/` is reachable by a unit test; the build
is clean, `check-boundary.sh` is happy, and the API surface does not move because `Celestial` is
already bound. It cost a batch of shots comparing two identical builds, and the only tell was a
diagnostic log line that did not appear.

The general form is worth carrying: **a KSA property's declared type is usually the interface**, and
a pattern-match against the concrete class is a runtime `false` wearing a compile-time tick.

## A BCL property can be missing at runtime, and the assembly is not the reason

`HttpResponseMessage.StatusCode` throws `MissingMethodException` in game:

```
Method not found: 'System.Net.HttpStatusCode System.Net.Http.HttpResponseMessage.get_StatusCode()'
```

Everything about that is checkable, and all of it checks out. The runtime loads
`C:\Program Files\Kitten Space Agency\System.Net.Http.dll` (10.0.0.0) — the mod logs which
assembly it gets — and that file decompiles to `public HttpStatusCode StatusCode`, present and
untrimmed. No second copy is deployed beside the mod, and the game ships
`System.Net.Primitives.dll` too.

So the assembly is right and the member is there. What is left is **type identity**: the exception
names the full signature including its return type, which is what a mismatch on `HttpStatusCode`
between the compile-time reference and StarMap's load context would look like.

**Read it by reflection.** `type.GetProperty("StatusCode").GetValue(response)` asks the object what
it actually has, and works. `Ksa/FeedbackClient.cs` does exactly that and logs the assembly it
found, so if a future build fixes this the log will say so.

The general shape: a BCL member whose **return type comes from a different BCL assembly** is the
one at risk. Nothing about the call site looks dangerous, it compiles against the reference
assemblies without complaint, and it fails only in game.

## Particles

### An endless emitter must be Kill()ed, not just removed from its parent

`Celestial.RemoveEmitter` removes the handle from that body's list and **nothing else**.
`ParticleSystem.UpdateEmitters` walks the whole pool, so a removed emitter is still updated, still
spawns, and still draws. An `Endless` emitter never completes its own simulation, so
`TryUnregisterEmitter` never fires and it is never returned to the pool: it emits for the rest of
the session from wherever its origin was left.

`ParticleEmitter.Kill()` is the stop. It forces spawning complete, after which the engine ages the
last particles out, unregisters and calls `ResetEmitter`, which is what makes the slot acquirable
again. So the release path is `Kill()` **then** `RemoveEmitter`, in that order.

Skipping the `Kill()` shows in game as particles frozen in mid-air along the path the emitter was
following, and as a gun keeping a small fire burning on its muzzles after it stops shooting. The
third consequence of the same fault is invisible until it is fatal: the pool bleeds one emitter
per effect, and eventually nothing in the world can spawn particles at all.

### An emitter cannot throw particles in a direction of your choosing

`ParticleEmitter.EmitterVelocity` is assigned **only** on the vehicle-parented path in
`ParticleEmitter.UpdateUniforms`, and only when `EmitterRelative` is set. A mod emitter parented to
a `Celestial` therefore has `EmitterVelocity == float3.Zero` forever: `InheritVelocity` has nothing
to inherit, and `BubbleOrigin.VelocityBub` never reaches spawning. Particles launched from such an
emitter stay where they were born.

Directional spawn logic is no substitute. The cone is built about a fixed axis of the emitter's
frame, and for a body-fixed bubble that axis is a compass bearing rather than anything that follows
a turret.

So an effect that has to *travel* is built by moving the emitter, one per moving thing, with the
origin rewritten each frame. `Ksa/MotorPlume.cs` is that shape. The
cost model follows from it: an emitter per object, out of a shared pool, so anything spawning tens
of objects a second has to cap how many are decorated.

