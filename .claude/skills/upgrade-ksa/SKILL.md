---
name: upgrade-ksa
description: Move this mod onto a new Kitten Space Agency build. Use when KSA has updated, when the ksa-version workflow opens an issue, when check-assemblies.sh reports the install no longer matches the lock, or when the user asks to upgrade/retarget KSA. Refreshes the assemblies and the decompiled corpus, finds the breaking changes, fixes them, and updates every place the build number is written down.
---

# Upgrading to a new KSA build

KSA is pre-release and has **no official code-modding API**. The surface this mod compiles
against genuinely moves between builds — members get renamed, and, worse, members keep their
name and change their meaning. This skill exists because the second kind is invisible to the
compiler and has to be read out of the decompiled sources.

Read `docs/KSA-MODDING-NOTES.md` and CLAUDE.md's *After a KSA update* before starting.

## What you need

- The new KSA build **installed**, wherever the launcher keeps it -- `./tools/ksa-game-dir.sh`
  finds it, and `KSA_DIR` overrides the search.
- A checkout of the private **`LaurensDeV/ksa-game-assemblies`** repository. Clone it next to
  this one so `Directory.Build.props` finds it: `git clone git@github.com:LaurensDeV/ksa-game-assemblies.git ../ksa-game-assemblies`
- `ilspycmd` (`dotnet tool install -g ilspycmd`). **Do not upgrade it as part of an upgrade** —
  a different decompiler version rewrites the whole corpus and buries the real diff.

Everything below needs `source tools/env.sh` or the `tools/*.sh` wrappers; bare `dotnet` is 8.0
and cannot build this.

## Order matters

The private repository must be pushed **before** this one, or CI here fails against a lock it
cannot satisfy yet.

## 1. Confirm the update is real

```bash
./tools/check-ksa-version.sh          # what RocketWerkz publish vs what we pin
./tools/check-assemblies.sh --game    # what is installed vs what we pin
```

If both say we are up to date, stop — there is nothing to upgrade, and the issue that sent you
here can be closed.

Write down the new build number. It is needed in up to ten places later.

## 2. Refresh the binaries and the corpus

```bash
./tools/sync-import.sh                                    # local Import/
./tools/sync-assemblies.sh      ../ksa-game-assemblies    # the mirror's DLLs
./tools/decompile-assemblies.sh ../ksa-game-assemblies    # the mirror's sources
```

Then, **in the private repository**, set `current/KSA_BUILD` to the new build number and commit
the DLLs and sources **together** in one commit. Committing them apart makes the next diff
straddle two commits for no reason.

Do not push yet if you want to inspect the diff first — it is local either way.

## 3. Find what actually broke

```bash
./tools/ksa-api-diff.sh ../ksa-game-assemblies
```

This reads `docs/KSA-API-SURFACE.md` — the members this mod genuinely binds to, extracted
from the compiled assembly's metadata — against the new corpus, and answers two questions:

**Missing members.** Mechanical and precise. Each one is a break you must fix. `MOVED` means it
is no longer declared on the type we use it through, which usually means a refactor into a base
class and usually still compiles — check, do not assume.

**Changed files.** The decompiled files defining types we use that this update touched. **Read
these.** This is the whole reason the corpus exists: a method that kept its name, its
parameters and its return type, and changed what it means, compiles perfectly and is wrong in
flight. This repository's own history is full of that class of bug — offsets measured from the
wrong origin, velocities carrying 29.8 km/s of ecliptic motion, a launch direction that ignored
the tube it came out of. A KSA update can reintroduce any of them silently.

Read the actual diff for each hit:

```bash
git -C ../ksa-game-assemblies diff HEAD~1 -- current/src/KSA/KSA/Vehicle.cs
```

Pay particular attention to anything touching:

- **Reference frames** — `Ecl`, `Ego`, `Asmb`, `VehicleAsmb`, `ParentAsmb`. A change in what a
  property is relative to is catastrophic and completely silent.
- **Units** — metres vs kilometres, radians vs degrees, seconds vs ticks.
- **`Part` transform plumbing** — `Asmb2ParentAsmb`, `PositionParentAsmb`, `Scale`, and
  especially `ResetCachedPosMatrixValues`. The mod writes subpart transforms every frame and
  depends on the cache being invalidated exactly as it is now.
- **Anything the mod calls once per frame** — the cost model matters as much as the semantics.

### The named contracts

These are the specific behaviours the mod is built on that **no tool can check**. Each is a fact
about what the engine does rather than what it declares, so `ksa-api-diff.sh` sees nothing, the
build succeeds and the tests pass. Read the cited file when the diff touches it, and confirm the
claim still holds.

| Contract | Where | What breaks if it moves |
| --- | --- | --- |
| `SetFieldOfView` takes **degrees**, `GetFieldOfView` answers in **radians** | `Camera.cs` | A factor of 57.3 between the two directions. Both are wrapped in `KsaWorld` for this reason. |
| `SetFieldOfView` does not clamp, and the projection **throws** outside `(0, π)` | `Camera.cs`, `ReverseDepthBufferUtils.cs` | An exception out of the frame hook. `SightZoom.MinFovDeg` is the guard. |
| `ChangeFieldOfView` clamps to 15–120° | `Camera.cs` | The player's zoom keys silently discard any narrower field. The whole reason the sight rewrites the field every frame. |
| `OnFrameViewports` runs **before** `OnDrawUiViewports` | `Program.cs` | `LevelHorizonController.OnFrame` stops being in phase with the frame, and `IViewPose` goes back to aiming the camera a frame late — which scales with simulation speed. |
| `FixedController` reads no input; `NextCameraMode` has no `Fixed` case | `FixedController.cs`, `Viewport.cs` | The panel's advice on reclaiming the view becomes wrong. |
| `EditorTag` is an open string, and `EditorTagDefinition` registers itself | `EditorTag.cs`, `EditorTagDefinition.cs` | The Weapons category silently disappears and the parts fall back to *All*. |
| Core's flags on `Radial`, `NoFaceSnapping` | `Content/Core/CoreEditorTagsGameData.xml` | Attachment behaviour changes with nothing failing. |
| `GetTerrainHeightFromDirCce`, `Terrain.MaxTerrainHeightApprox` | `Celestial.cs`, `CelestialTerrain.cs` | Terrain masking and the bomb's ground test both answer against the wrong surface. |
| `GetPositionEgo` returns the **drawn** position, not the analytic one | `Camera.cs` | The sight's bracket and the head's aim go back to missing the target by metres. |
| `Vehicle.UpdateRenderData` draws no part of a craft under one pixel across, by `GetObjectDiameterPixels` on `MeanRadius` | `Vehicle.cs`, `Camera.cs` | `RoundBodyDrawHook` re-asks a test that no longer matches: a long shot's body vanishes again, or a craft's parts are drawn twice. |
| A particle feels gravity times `1 - airDensity / Density`, with no air below 100 Pa, and an unknown XML element is dropped without a word | `ParticleEmitter.cs`, `ParticleEmitterReference.cs` | Every smoke stage in `KSArmoryParticles.xml` sinks instead of rising, and the tracers fall. |
| `ExplosionSystem.SpawnPreset` sizes a burst by `IntensityJ / 5e10`, floored at 0.05, and Core's presets keep their Ids and fireball radii | `ExplosionSystem.cs`, `ExplosionIntensity.cs`, `Content/Core/ExplosionAssets.xml` | Warheads go off at the wrong size, or not at all. `Sim/WarheadExplosion.cs` copies the floor and two radii, and the load log's `warhead explosion ... DID NOT RESOLVE` names a lost Id. |
| `Part.CrashTolerancePascals` is derived from collider volume against `PartStructuralLimits.BaseStrength` | `Part.cs`, `PartStructuralLimits.cs` | `BlastDamage.ReferencePascals` stops being KSA's `BaseStrength`, and every warhead's reach against every part moves by the cube root of the difference. Move the constant with it. |
| Drag is `AerodynamicCdABody` against the body-frame airflow, plus `0.1 × TotalSurfaceArea`, times ½ρv² over the mass — **since 5901 only for a craft whose aerodynamic mesh has no faces**; a craft in air is flown per panel by `ComputeAerodynamicLoads`, with Mach, lift and a moment | `PhysicsStates.cs` (`ComputeDrag`, `ComputeAerodynamicLoads`), `BoundingBoxCdA.cs`, `KSA.Aero/` | `Ksa/AeroTables.cs` calls `LocalInclinationLaw.ComputeLoads` on its own `AeroSurfaceFlow`; a changed signature is a build error, a changed meaning shows as the gunnery check's `aero` lines parting from the accelerometer. |
| A trail segment swells as an entraining jet, `r₀·∛(1 + t/T)` with `T = r₀ / (3·0.2·v)` on its release speed, laid at 1.65 nozzle radii, and at rest creeps linearly to its expanded radius over 120 s at full heat | `PlumeVertex.cs`, `PlumeTimingProfile.cs`, `PlumeTrailEmitterTracker.cs`, `PlumeTrailSettings.cs` | `PlumeSmoke` derives a release speed from these to swell in 5 s; move them and every motor and flare trail changes width or glows. |
| A non-Auto throttle is capped at `0.9 × MaxGLoad × g` | `FlightComputer.cs` (`SolveGLoadThrottleCap`) | It coincides with `IcbmProgram.StructuralMarginFraction`; a different factor makes the engine and the ballistic computer's caps disagree. |
| A part tree's derived data is rebuilt once a frame by `PartTree.FlushDirtyDerived`, before the vehicle solvers, or on `EnsureDerived`; `SequenceList.Sequences` does not ask for it | `PartTree.cs`, `Program.cs` (`PrepareFrame`) | `LauncherSeparation` reads a staging list from before a split. It calls `EnsureDerived(DerivedData.Sequences)` for this reason. |
| `ResetCachedPosMatrixValues` also marks the tree's `PartTreeRenderData` dirty, and part matrices are packed to `float` per term and multiplied there | `Part.cs`, `PartTreeRenderData.cs` | A subpart write without the reset is never drawn, not just drawn stale; and a round far from its launcher shivers however close the camera is. |
| The gauge and the crew dose read `Radiation.ComputeDoseRates`, and its `Cosmic` share is the one a hull stops least | `Program.cs` (`UpdateDoseGauges`), `Vehicle.cs` (`ComputeCrewDoseRates`), `RadiationShield.cs` | `DoseRateHook` postfixes it; a gauge or crew path that moves to another call drops the bursts silently, with the hook still reporting installed. |
| Orbit dose averages are cached until the orbit, the sun's direction or the field state moves, in `Program` and on every `Vehicle` | `OrbitDoseAverageCache.cs`, `Program.cs`, `Vehicle.cs` | `Radioactivity.ForgetOrbitAverage` clears each by reflection; a new cache holder keeps dosing on a belt that has gone, or misses one that arrived. |
| Since 2026.12.7.6067 the opaque pre-pass is a G-buffer in the scene's own depth: `PrePassData.NormalTextureForSampling` (the normal, packed `n·0.5+0.5`) and `RoughnessTextureForSampling` (the PBR target, roughness in red) hold craft, structures, terrain and clutter; terrain and clutter write a red of one there and light themselves forward; the alpha is clutter's shadow flag since 6121 | `PrePassData.cs`, `OpaquePrePassData.cs`, `PrePassRenderer.cs`, `Common/GBuffer.glsl`, `PlanetDepth.frag`, `GroundClutter/SolidDepth.frag`, `MeshNormalIndirect.frag`, `StaticObjectNormalIndirect.frag` | `KSArmoryFireLight.comp`, the ring's splats and the holes test roughness = 1 for the ground and unpack the normal; a part writing one, or a new layout, lights the ground twice, paints a craft, or leaves a craft dark. |
| KSA storm-scales the belt with the largest L, by exact equality, in `ComputeBeltDoseRate` and the overlay | `Radiation.cs`, `RadiationBeltPass.cs` | `DoseRateHook` splits a burst's belts out of the call; if the rule moves, the split is pointless or wrong. |
| A gas mole's pressure is `m/V·T·R` at its storage temperature, and `ConsumeStored` drains a gas | `Mole.cs` | `Leaks.MeasureGas` vents by it and `TankLeak.GasDrawn` assumes the held temperature. |
| `SpatialAudio` takes the listener's pressure in **atmospheres**, and `Camera.ComputeAtmosphericPressure` answers in **pascals** | `SpatialAudio.cs`, `Camera.cs`, `ExplosionSoundSystem.cs` | `SoundChannels.PressureAt` converts; drop it and every sound is low-passed as though under 100,000 atmospheres. |
| A feed wiring reaches only the core on the subpart its `SubPart=` names, compared exactly | `ConsumerFeedWiring.cs` (`Wires`), `PartTemplate.ResolveConsumerFeedPoints` | The bus's twenty thrusters each need their own wiring; one without `SubPart=` feeds none, with an error in KSA's log only. |
| An atlas not marked `HostOnly` registers no mesh named `_Col...`, and `<Meshes>` limits an atlas to the names it lists | `MeshAtlasFileReference.cs` (`GetMeshId`) | The F-16's hulls resolve to nothing and the part is hidden from the editor. `validate-parts.py`'s collider check copies the rule. |
| `MinimumThrottle` and `MinimumPulseTime` are read off `<Rocket>`, and an unset floor is **1.0** | `RocketTemplate.cs` | Moved off the cores in 5901; one left on a `<Combustor>` is dropped silently and the bus's engine cannot throttle. |
| `RocketCore.MaxMassFlowRate` is cached at creation and the resource graph draws on it | `RocketCore.cs`, `Rocket.cs`, `PartTree.cs` | `DamagedEngines` refreshes it after capping a chamber; without that a hurt engine burns propellant at full flow. |
| Cloud shadows: `Program._cloudShadowsRenderer` (private, no getter since 5901), its `PlanetToCloudShadowData`, and `StaticLayerData` as `bottomRadius`, a pad, …, `topRadius` | `Program.cs`, `CloudShadowsRenderer.cs`, `CloudShadowRenderData.cs`, `ShaderStructs/StaticLayerShadowData.cs`, Core's `Clouds/CloudShadows2D.glsl` | `KSArmoryCloud.comp` mirrors the struct by hand; a moved field compiles and lights every burst as if under a clear sky. |
| `Vehicle.IsControllable` needs an able crew or a powered probe core, and since 6067 a signal where the save's `RequireSignal` (default true) asks; short of it the engine drops the held input and shuts the main engine down every frame. Since 2026.12.16.6121 the craft also has to stand `StationMinElevation` (5°) above a station's horizon | `Vehicle.cs` (`ComputeControl`, `ComputeAuthority`, `HoldWithoutSignal`), `GameRules.cs`, `CommsNetwork.cs` | An armed ballistic computer flies on without a signal by saying its controls again after `HoldWithoutSignal` has dropped them (`IcbmComputer.RestateControls`), so a drop moved to after `PrepareWorker` stops its engine and trim; scenario and bridge craft need a powered probe core and an antenna in sight of a station. |
| Command delay and refusal apply only inside a `CommandDelay.From(vehicle)` scope, and `Vehicle.ProcessInput` asks neither | `CommandDelay.cs`, `InputEvents.cs`, `Vehicle.cs` | `VehicleCommand` and the bridge command a craft from outside any scope; a check moved into `ProcessInput` or the buffers' `Add` would delay or drop the ballistic computer's throttle and staging under `SignalDelay`. |
| `AeroShapeSetBuilder.TryAdd` answers whether it added a shape, and `AeroVoxelSourceGatherer` reads the newest shape on true | `KSA.Aero/AeroShapeSetBuilder.cs`, `AeroVoxelSourceGatherer.cs` | `WingLoadsHook.BeforeShape` must answer false for a collider it keeps out, or KSA's frame throws on an F-16 that is part 0. |
| A secondary viewport's `Camera.ScreenSize` is its `DisplaySize`, latched from KSA's own window content, not its render size | `GameViewport.cs` (`UpdateScreenSize`, `ApplyResize`) | Since 6067; a director window's sight projects through `EclToScreen` against the render size, so a stale display size scales it off target. Not flown. |

Add a row whenever a fix depends on the engine *doing* something rather than *declaring* it.

## 4. Diff Core's XML, because the compiler never sees it

`ksa-api-diff.sh` reads compiled metadata. The mod also binds to KSA's **XML serialisation
contract** — `PartGameData`, `EditorTagDef`, `Connector`/`Flags`, `MeshAtlas`, `PbrMaterial`, the
particle and sound definitions, the character attachment. None of that compiles against anything,
so a renamed element or attribute produces no error at all: the part loads with the field at its
default, or does not load, and the only trace is a line in KSA's own log.

Core's own content is the reference schema, and it ships in the install:

```bash
diff -ru "<old install>/Content/Core" "$(./tools/ksa-game-dir.sh)/Content/Core" \
    --include='*.xml' | head -200
```

No old install to hand? The mirror's previous commit has the assemblies but not Core's content, so
the fallback is to read the deserialised types directly — `PartGameDataReference.cs`,
`PartTemplate.cs`, `EditorTagDefinition.cs` — and compare their `[XmlElement]` and `[XmlAttribute]`
names against what `src/KSArmory/KSArmory*.xml` actually writes.

What to look for, in order of how quietly it fails:

- **A renamed or removed attribute** the mod sets. Silently defaults.
- **A new required element** on a type the mod declares. Usually a load error, so at least loud.
- **A renamed Core Id** the mod references — a mesh, a material, an editor tag.
  `./tools/validate-parts.py` catches this class, but **only run against the install**; with
  `--offline` it cannot see Core at all and passes regardless.
- **A renamed or new body in `Astronomicals.xml`.** `src/KSArmory/KSArmory/Bodies.xml` is keyed by body
  Id; a renamed body silently loses its field and airglow. The game logs "names no body in this solar
  system" once the world loads -- read for it, and give any new body an entry.
- **A different aerodynamic model.** Since 2026.11.16.5901 a craft in air is flown on its
  aerodynamic mesh (`PhysicsStates.ComputeAerodynamicLoads`), and the gun lead samples it through
  `Ksa/AeroTables.cs`. Re-fly the gunnery check in `docs/BLOCKED-ON-KSA.md` after an update.
- **A different atmosphere model.** Since 2026.11.10.5801 KSA's air is a layered profile:
  temperature linear in geopotential between `<TemperatureProfile>` points, pressure hydrostatic
  through each layer (`PhysicalAtmosphere`). `Sim/AtmosphereProfile.cs` restates that arithmetic, and
  `KsaWorld.BodyAirOf` logs once per body how far the mirror lands from the engine's own density
  (`air: ... worst density error`, a warning past 1e-9). Read that line after an update.

## 5. Build, fix, test

```bash
./tools/build.sh
./tools/test.sh
```

Fix compile errors against the decompiled sources rather than by guessing — the definitive
answer to "what is this now" is in `../ksa-game-assemblies/current/src`. `tools/apidump` is the
faster way to ask a narrow question:

```bash
cd tools/apidump && dotnet run -- ../../Import members KSA.Vehicle
```

The tests do not touch KSA, so they passing proves the simulation still works, **not** that
the game binding does. Step 8 is where that is settled. Anything found in step 3 that survives
into runtime behaviour needs a line in `CHECKLIST.md`.

## 6. Record the new build everywhere it is written down

```bash
./tools/check-assemblies.sh --update      # rewrites the digests in ksa-assemblies.lock
```

Two the tooling owns:

- `ksa-assemblies.lock` — the `build` line, **by hand**. Every other check reads it, so it is the
  source of truth for the rest.
- `../ksa-game-assemblies/current/KSA_BUILD` — in the private repository.

Then **the prose files `check-docs.sh` lists**, every one of them enforced. `tools/check-docs.sh` fails if a file
mentions any build number and does not mention the lock's, so a missed one is a red CI run rather
than a quiet lie — but only if you run it, which is step 7.

- `CLAUDE.md` — the **KSA build** line under *Environment*
- `README.md`
- `docs/KSA-MODDING-NOTES.md`
- `docs/KSA-CAMERAS.md`
- `docs/BLOCKED-ON-KSA.md`
- `docs/LAYOUT.md`, `docs/WEAPON-PACKS.md` and this skill, but only while they name any build at all — a
  "since build X" line passes on the build it names and fails on the next. Give each a true line about the
  new build, or none.

The three after `README.md` each name the build they were read against, which is what makes their claims
datable. Do not sweep the number through with `sed` and call it done: a doc that says it was read
against the new build is asserting someone read it against the new build.

`CHECKLIST.md` also carries build numbers, in the status lines recording what was flown. Those are
**history and must not be updated** — "confirmed against 2026.8.5.5168" stays true. It is not in
the enforced list for exactly that reason.

`docs/KSA-CAMERAS.md`, `docs/KSA-FRAME-ORDER.md`, `docs/KSA-TERRAIN.md` and
`docs/BLOCKED-ON-KSA.md` cite `file:line` throughout, and line numbers move on every update.

**Leaving them stale does not work, because the build number cannot date them.** `check-docs.sh`
requires those prose files to name the build in the lock, so the moment the number is updated
the file claims to be current and its citations are not — which is how `KSA-CAMERAS.md` came to
carry 191 dead citations out of 375, against two builds it no longer named. Either re-derive the
citations in the file you touched, or say in the file which build its citations are against and
why it differs from the header.

Then regenerate the surface, because fixing breakages usually changes what the mod binds to:

```bash
./tools/api-surface.sh
```

## 7. Verify the whole chain

```bash
./tools/check-all.sh                 # every check CI runs; the pre-push hook runs it anyway
./tools/validate-parts.py            # against the install, NOT --offline, so Core is readable
```

`check-all.sh` is the one that matters and is easy to skip in favour of the handful of checks that
feel related. It carries `check-docs.sh`, which is what proves step 6 was done properly — fixing
five build numbers and never running the check that reads them is the obvious way to get this
wrong.

Then work through the recheck list at the top of **`docs/BLOCKED-ON-KSA.md`** and tick what has
changed. Nothing else in this procedure will surface those: they are calls the engine does not
make and modules it does not have, so `ksa-api-diff.sh` sees nothing, and a build that succeeds
proves nothing about them. This is the one moment any of them can become possible.

## 8. Fly it

**A green suite is not evidence.** The tests link `Sim/` and reference no KSA assembly at all, so
they pass identically whether the game binding works or is completely broken — which is the exact
failure an upgrade produces. Nothing above this line has run a single line of KSA.

```bash
./tools/scenario.sh head-on          # a whole engagement, unattended, pass/fail
```

That flies search, lock, slew, salvo, guidance, fuse and kill against the real game and exits
non-zero if the target survives. It is the cheapest proof the binding still works, and it needs
nobody at the keyboard.

Then look at it, because a scenario checks the outcome and not the picture:

```bash
./tools/run.sh                       # build, deploy, launch, follow the mod's log
```

Worth a minute each, because each rests on a contract from step 3 that no tool checks: the turret
traverses and the pods elevate (subpart transform writes); round bodies leave the tubes and are
not stuck at the launcher (the anchor); the overlay sits on the craft rather than beside it (the
draw anchor); the optical head centres its target at 16× (the frame ordering and the camera
basis); the parts still appear under **Weapons** in the editor (the editor tag).

Anything that misbehaves goes in `CHECKLIST.md` as a finding against the new build, not in the
retarget commit as a silent fix.

## 9. Push, private repository first

```bash
git -C ../ksa-game-assemblies push        # MUST be first
```

Then commit here. Use Conventional Commits — semantic-release parses them, and a message that
does not parse silently produces no release:

```
build(ksa): retarget 2026.9.1.5200
```

`build` is a patch bump. If the upgrade changed mod behaviour a player would notice, that part
belongs in its own `fix` or `feat` commit — do not bury it in the retarget.

**Release promptly, because reporting is off until you do.** The panel hides **Report bug** and
**Feedback** whenever the KSA build stamped into the assembly differs from the one running, and
the moment RocketWerkz ship a new build that is everyone. It is a silent switch: nobody can report
that reporting is missing. The mod's log says so at load —

```
KSArmory 0.8.13 built for KSA 2026.8.5.5168, running 2026.9.1.5200 - reporting off
```

— and shipping a release built against the new lock restores it, for players who update.

The endpoint has the matching rule from the other side: it refuses reports from mod versions older
than the newest release, resolved at deploy time, and `release.yml` redeploys it as part of
publishing. Neither needs touching here.

## If it goes wrong

- **Compile errors mentioning types that clearly still exist** — `Import/` and the mirror have
  drifted. `./tools/check-assemblies.sh` says which folder the build actually resolved.
- **A huge, unreadable corpus diff** — either ilspycmd was upgraded or the mirrored assembly set
  changed. Both rewrite everything. Redo the corpus with the pinned ilspycmd and the same set.
- **CI fails on the lock but it builds locally** — the private repository was not pushed, or was
  pushed after this one.
- **Tests pass and the game misbehaves** — expected, and exactly what steps 3 and 8 are for. The
  tests never load KSA, so they cannot tell you anything about it either way.
- **`check-docs.sh` fails on a build number after you updated them** — the list is in
  the script, not here. `README.md`, `docs/BLOCKED-ON-KSA.md` and the files that only say "since build X" get forgotten.
- **A part loads but behaves differently, with nothing in any log** — an XML attribute was renamed
  and is now sitting at its default. Step 4.
