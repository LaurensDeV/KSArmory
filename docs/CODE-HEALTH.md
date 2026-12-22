# Code health — modularity and comment hygiene

**A living list, unlike `docs/AUDIT-2026-08.md`.** Items are ticked as they land and deleted once
the fix and its reasoning are in the code. What is left unticked is the backlog.

Taken 2026-08-17 against `de61f85`, from three independent reviews of `Sim/`, `Ksa/` and the
comments. Every item below was checked against the source before being written down; where a claim
was reported and did not survive that check it is recorded under
[Did not survive](#did-not-survive) rather than dropped, because a finding that looks right and is
not will be found again by the next reader.

---

## Modularity

- [~] **`Interceptor` and `Slug` duplicate the frame and epoch bookkeeping.** The physics is done:
  buoyancy and drag were character-for-character identical and are now `Sim/Medium.cs`, so a third
  round asks for both terms rather than being copied from one of these two.

  **What is left is deliberate.** The trail, `ShootDown`, `VelocityLocal` and the
  `OffsetFromPlatform` phase rule are two or three lines each, and sharing them means a base class
  under `IProjectile` — which is a change to how every round is constructed and stepped, in the one
  place a mistake is a round that leaves the world. `ProjectileContractTests` already runs the frame
  and epoch rules against *every* `IProjectile`, so a third type is checked whether it inherits the
  lines or copies them. Worth doing behind a flight, not alongside a comment sweep.

- [x] **Emitter pooling and held sounds are shared.** `Ksa/EmitterPool.cs` holds the take, point
  and give-back that `MotorPlume`, `MuzzleFlash` and `DecoyEffects` each copied, with the
  Kill-before-`RemoveEmitter` rule in one place, and `Ksa/SoundChannels.cs` holds the listener,
  pressure, move and stop that `MotorSound` and `GunSound` copied. Leaf functions, not a base class:
  the keys, cardinality and lifetimes genuinely differ. The one-shot sets -- blast dust, ejecta, flak
  smoke and the chaff puff -- point and tune before they register, which `Take` cannot, so they share
  `EmitterPool.Fire` beside it.

  Flown on 2026-09-29: an AIM-9J's flame and trail at the nozzle, a Mk 42 flash after twenty-odd
  separate shots, and flare cores lit again after sixteen had burnt at once against the twelve-core
  cap -- no `no free emitters` line, no sound warning, no exception in KSA's log.

Added 2026-10-21 against `df6549a0`, from a second review of the same shape.

- [x] **`Ksa/KsaWorld.cs` was one static class of 6,278 lines that a hundred files call.** Most of it
  is a thin wrapper round one engine call each, which is what it is for, so it is split by concern
  into twelve partial files and no call site moved.
- [x] **The Ecl-to-Ego conversion through the draw anchor answers only after `BeginDraw` that
  frame**, and is now `TryAnchoredEgo` so a call site says so.
- [x] **`KsaWorld` carried two copies of project-or-clamp and two rules for the nearest body.** The
  edge fallback is one helper under both projections, and the ring's body walk asks `NearestBody`'s
  depth rule.
- [ ] **`KSArmoryMod` copies `Config` fields into static managers every frame** (`BulletHoles.Enabled`,
  `Leaks.Enabled`, `ShellTracers.BallBrightness`, `NuclearClouds.RedWaves`), where every other
  consumer is handed the `Config`. Each copy is a setting that can be added and never forwarded.
- [ ] **`Sim/WeaponFit.cs` reads the global `Catalogue`** for what a craft is fitted with, so a
  value-shaped answer depends on registry state the tests have to serialise around.
- [ ] **The panel holds the concrete `WeaponSystem` and writes through it** —
  `_system.Radar.ManualDesignation` from `UiSystem` — and `UiScope` merges the search sets' tracks
  itself, which `CraftPicture` already does.
- [~] **The turret mode ladder** — the ring claims are `Sim/TurretMode.cs`, decided from each frame's
  rung, and the order stays in `Ksa/`; see `docs/BATTERY-SPLIT.md` item 7. Flown 2026-10-21: a Pantsir
  switched to manual after its cannon had the lead held "the cannon has the bearing" for 2.3 s before
  the change and cleared it within 0.3 s after.


## Copies that disagree

Found 2026-10-21 by a duplicate sweep: places where the same job is written twice and the copies
have already drifted apart. Each is read from the source and none is flown; each is a behaviour
change, so each wants a flight before it is fixed.

- [x] **`CloudPassHook` is installed with the other nine hooks and removed by neither teardown**, so
  after the fault limit disables the mod its compute pass is still dispatched inside KSA's renderer.
  Flown with the bridge's `disable`: a 0.3 kt cloud stayed drawn after the trip before the change and
  was gone after it, with nothing in KSA's log either way.
- [ ] **A director re-finds its part by ordinal every frame** (`OpticalHead.SampleWorld` through
  `OpticParts.FindNth`) — the pattern that swapped two racks' magazines, which is why `WeaponSystem`
  holds its part by reference. Two pods, the first dropped: the second is likely driven by head 0, with
  its settings and a YAL-1's chemical seconds. `OpticalHeads` also carries its own copy of the
  decoupled-part follow, without the held-part match, the `HasPlatform` filter or the
  survived-on-a-fragment case `WeaponSystems` has since gained. `OpticParts.FindAll` and
  `LauncherPart.FindAll` say opposite things about whether the ordinal survives a split.
- [ ] **A handover made in the step is cleared before anything reads it.** `RetireDestroyed` runs in
  `StepSimulation` and `MoveTo` records the handover; `WeaponSystems.Sync` at the end of the step then clears
  `_handovers` in `FollowDecoupledLaunchers` before `IcbmComputers.Sync` and the panel's selection
  read them, so neither follows a launcher that survived its craft on a fragment.
- [ ] **A world click adds a target with no warheads; a map click gives it one**
  (`SiteDesignator` against `GroundTrackDesignator`), where both are meant to decide alike. Which is
  right is the owner's call.
- [ ] **A director's settings are not saved.** `SettingsStore` writes `systems.json` and
  `ballistic.json` and nothing carries an `OpticConfig`. Flown: a LITENING set to 8x, tracking off and
  white-hot, saved and reloaded, came back at 1x, tracking and TV.
- [ ] **`SensorPass.ViewFor` replaces its 1x1 image and its pipeline without disposing either**, on
  every camera-window resize. `CloudPass`'s graveyard is the fix it could share.
- [ ] **The director's hold reason is derived twice** — `OpticalHead.AimPartFrame` takes seven rungs,
  `OpticFollow.Why` re-derives five — so a head held by a beam's cue reads "NOT TRACKING". The
  turret's version of this is `Sim/TurretMode.cs`.
- [ ] **The rosters disagree about an empty part read.** `WeaponSystems` reads one as a tree
  mid-rebuild and searches 120 times; `Countermeasures` and `SearchSets` drop the entry at once, so a
  dispenser may come back with a full magazine after staging. Flown: two stagings that split nothing
  kept the magazine (18/30 flares, then 14/30); a staging that splits the craft is the case still open,
  and no save carries dispensers on a craft with a decoupler.
- [x] **`PostBoostAim` prints its misses as fixed-width km**, so 30 m reads `0.0 km`; `Distance.Say`
  is what the rest of the log uses. Flown on `mirv:24S,62W`: "3 passes without beating 0.4 m".

## The ballistic computer

- [~] **`Ksa/Icbm/IcbmComputer.cs` was 4,337 lines and about 120 methods**, and everything after cutoff -- the split,
  clearance, trim, post-boost passes, aim correction and release -- is orchestrated there, out of the tests' reach.
  It is split into twelve partials by concern, 1,408 lines left in the main file. `docs/ICBM-OUTSTANDING.md` 5.3. A rig that flies past cutoff (2.5) is the
  other half: whatever of that orchestration is arithmetic belongs in `Sim/`, where it can be flown headlessly.
- [x] **`Sim/Icbm/IcbmProgram.cs` was 1,966 lines**, the phase machine and every phase's rules in one class. Split by
  phase into eight partials, 1,196 lines in the main file today. `docs/ICBM-OUTSTANDING.md` 5.3.
- [~] **`Sim/IcbmConfig.cs` carries 108 public fields** (65 settings when this was written). Thirteen with flown or judged verdicts were removed on
  2026-10-06 (5.1), and every doc comment is now its verdict and a pointer (5.2, 452 lines from 1,065; 784 lines today, as flags were added). Several
  that remain are off and unflown, and each is either flown and decided or removed.
- [ ] **The body fall is summed over one link** (`KsaWorld.BodyFallEcl`): a round over the Moon keeps most of
  Earth's fall around the Sun as an error. Unflown; `docs/MIRV-NEXT.md` 2g.

## Comment hygiene

The ratios are fine — `Sim/` is a data-and-contracts layer and its comments carry engine contracts
and flown numbers. What is left is prose duplicated between a file and the doc it cites, which goes
stale in two places at once.

- [x] **`Sim/MushroomCloud.cs` duplicates `docs/NUCLEAR-EFFECT.md`** — the near-verbatim passages
  (drawn scale, flash against the rise, base surge, ember, stem lag, cap proportions, born width, the
  front holding the life) are cut to a sentence and a pointer, and the Glasstone and test-shot numbers
  kept: 731 comment lines to 599 of code, now 689 to 599.


## Known gaps, recorded rather than fixed

- **`KsaWorld.TrySnapToGround` answers with the seabed under the sea.** It reads the height field
  alone, where `GroundTest` puts a round on the waterline through `GroundSurface.Height`. So a decoy
  over the sea (`Countermeasures.LandIfUnderground`) sinks to the bottom before it lands, and the
  scenarios and the bridge read the seabed as the ground. Its near-ground gate also uses
  `Terrain.MaxTerrainHeightApprox`, which is not a sphere containing the terrain (`docs/ACCURACY-PLAN.md`
  3z). Unflown; wants a flare dropped over water before anything changes.

- **Hand-copied counts in prose drift, and nothing checks most of them.** `check-docs.sh` reads
  back the API totals, the KSA build and the layout table's coverage; every other figure in
  `CLAUDE.md` and `README.md` is copied from output that moves. The consumer count has now been
  found wrong twice — "ten of the thirteen" when it was 11 of 17, then "ten of the seventeen" when
  it was 12 of 20 — and the same pass found the mirror's size, the subset's assembly count, the
  corpus line count and the check count all stale. The fix is not a bigger `check-docs.sh` for
  every number: it is preferring a figure a tool prints on demand over one written into a sentence.

- **A coasting round that outlives its launcher is not fully carried over.** It keeps its tracer
  (a shell, for its whole flight) and its plume (a missile, while the motor burns), because both
  hang on the celestial body rather than on the craft, and its body mesh, which
  `Ksa/LooseBodyDrawHook.cs` draws as an instance of the part model taken off the subpart at
  `GoLoose` (a shell's is not carried). What it loses:

  - **Its motor sound.** `MotorSound` needs a camera-relative position and gets it from
    `camera.GetPositionEgo(vehicle)`. Whether that call has a celestial overload, and what it means
    for a body 6,000 km across, is unverified — worth an hour with the game rather than a guess.
  - **The diagnostic gizmo overlay.** `KsaWorld.BeginDraw` takes a `Vehicle`, and its own comment
    explains why `EclToEgo` is not a substitution: `GetPositionEgo(vehicle)` is the engine
    answering per case, and `EclToEgo` only agrees with the rendered scene while the followed
    craft's analytic and physics positions coincide. Off by default, so the lower priority of the
    two.

- **`KsaWorld.CentreOfMassEcl` may count the centre-of-mass offset twice.** It is
  `GetPositionEcl() + Asmb2Ego * CenterOfMassAsmb`, and on a floating hull whose `MassToGeometryAsmb`
  was zero, KSA's buoyancy sphere and `GetPositionEcl()` agreed to a centimetre while
  `CentreOfMassEcl` read the whole 12.48 m offset higher — so the position already *is* the centre of
  mass, at least there. It feeds lever arms: blast shoves and a store's release. Wants a flight on a
  rocket or a rack before anything is changed, because one craft is not the rule.

- **A gun's lay flip-flopped when the mount was on a moving craft, and the target is what did it.** A Mk 42 on a ship
  doing 13 m/s and heaving ±3 m, laying on wreckage rolling on a beach 10 km off, alternated every half second between
  "laid on it" and "laid to its longest reach". Separated on 2026-10-14: headlessly (`MovingMountLayStudy`) the moving
  mount lays steadily, and a target with a jumpy acceleration flips 124-136 times in 600 frames at 20 km; in game,
  KSA's ground contact on a rocket sitting on a slope flips 2-6 times a second, and the lay swapped between the
  ground's acceleration and the craft's own on every flip. **Held a second past the last contact now
  (`Sim/ContactHold.cs`)**: in game the lay's contact flipped 0 times a second against 2-5 raw. The flip-flop itself was
  never reproduced in game -- the rocket on the slope lays steadily either way, having no acceleration of its own --
  so the ship case is the one re-flight that would close this.


## Found by the comment review, 2026-10-25

Places where a comment and the code disagree and the code looks wrong, from the review that trimmed
every comment against HEAD (`ca7ca31d`). Each was re-checked before being written here. None is fixed.
The first three change behaviour and want a flight; the rest are tests, tooling and data.

**Behaviour**

- [ ] **`KsaWorld.ArrivalCeilingRadius` reaps against a ceiling that can be too low.** Its job is to err
  high, because it decides whether a round is destroyed, but it takes `body.Terrain.MaxTerrainHeightApprox`,
  a sampled maximum that can sit under the real terrain (5.7 km against 8.0 km on Earth before
  2026.12.7.6067, which now samples it with the modifiers and has not been measured;
  `docs/KSA-TERRAIN.md`). On an airless body a store over high ground could be reaped before it lands.
  `KsaWorld.MaxTerrainHeightMetres` is the bound the terrain mask already uses. Fly on Luna.
- [ ] **Nothing calls `Turret.Reset()`** (`Sim/Turret.cs`), so a system re-crewed onto a new platform
  keeps its old bearing, commands and travel map.
- [ ] **`PlumeSmoke.Tune` still sets the shared trail renderer's globals** (erosion, shadow steps, sky
  ambient) that were chosen for the nuclear cloud, which no longer draws through it, so every
  booster's contrail differs from stock.
- [ ] **Marker labels are ImGui windows named by craft name** (`Ksa/Markers.cs`), which craft from one
  blueprint share, so two such craft draw into one label window.
- [ ] **`BallisticScenario.Find` repeats `CouldReachTheAim`'s test inline**, and the two disagree when the
  craft's surface point cannot be read: `Find` accepts the craft and `CouldReachTheAim` refuses it.

**Dead or contradictory**

- [ ] **`IContact.TeamKey` has no reader** (`Ksa/Contact.cs`, `Ksa/RoundContact.cs`). IFF reads
  `DeclaredTeam` alone and `UiScope` says never to use `TeamKey`; delete it or give it a use.
- [ ] **`TargetSet.Shift` says a returned warhead "rides to the lead"**, while the class summary,
  `ReleasePlan`, `Describe`, `ReleaseWalker`, `ReleaseLoop` and `IcbmComputer.Walk` all keep a spare
  warhead aboard. Settle which is meant and fix the other.
- [ ] **The Heavy MIRV Bus sheds `StoreMassKg="250"` per release; the Mk 21 is `MassKg="270"`**
  (`KSArmory/Strategic.xml`). `StoreMassKg` is the round as carried and deliberately separate, so this
  may be right; check it.

**Tests that cannot fail, or may not**

- [ ] `ThreatModelTests.ThreatGeometryIgnoresCommonMotion` calls `TryAssess` twice with the same
  arguments, so it compares a value to itself. It should add one offset and one velocity to both inputs.
- [ ] `TurretTests.ElevationTo_ReadsTheAngleAboveTheHorizon`'s last assertion is the same expression on
  both sides.
- [ ] `FrameRegressionTests.TrailPoints_DoNotSmearWithFrameVelocity` advances the platform after the
  update, the phase CLAUDE.md says these tests must not use. Check it fails against a wrong form.
- [ ] Output strings left behind by changed defaults: `ErrorBudgetTests` ("impact at the cutoff epoch"),
  `GroundQueryEpochTests`' assertion message ("the shipped one" for the centre-only point),
  `MirvBudgetTests.WhatHoldingGravityForAWholeFrameCosts` ("held" and "freshGravity" now fly the same
  configuration), `ProbeGapTests` ("all four together" over three terms), and `PostBoostAimTests`'
  "forty shots ... twenty-three ... thirty-seven", which does not add up.

**Tooling and data**

- [ ] `docs/PACK-API-SURFACE.md` omits `SearchSet`, `Decoy`, `Dispenser`, `Beam`, `ReleaseSpin` and
  `Nozzle`, so `pack-api.py --check` passes while one of their attributes is renamed.
- [ ] The example mod's copy is stale (`export-example-copy.py --check`, the Zuni textures) and has no
  `Rockets.xml`.
- [ ] `listing.py -h` prints no description: it reads `__doc__.splitlines()[1]`, a blank line.
- [ ] `screenshot.sh` tells the user to pass `--force`; it reads only `FORCE=1`.
- [ ] `shot-batch.sh` and `scenario.sh` print usage as a fixed `sed -n` range that stops mid-list, and
  `scenario.sh`'s misses the `KSARMORY_SCENARIO_*` options below line 40.
- [ ] `checkmesh.py` run bare prints the last example line, not the basic usage.
- [ ] `ksa-user-dir.sh` searches the Linux folders in a different order from `Log.cs`.
- [ ] `tools/model/pantsir.py` prints the tube block as C# under a heading saying it goes into
  `Pantsir.xml` as `<Tube>`, and its `cyl()` docstring disagrees with the code about the hexagon spin.
- [ ] `repair-saves.py` says renaming a subpart is free; CLAUDE.md says a `SubPartRef` rename is untested.

## Did not survive

Reported and checked; leave these alone.

- **Duplicates that are not.** From the 2026-10-21 sweep: the three density-to-altitude inversions
  share one expression under three different guards; the Harmony hooks share six lines each and
  differ in targets, state and failure wording on purpose; the compute pipelines differ in their
  image sets, buffers and specialization; `ChaseView.AnyPerpendicular` re-normalised through `Vec`
  would move a camera direction by an ulp; `BombSight`, `ImpactPredictor` and `BallisticLead` integrate
  different questions in different frames; and the lag filters run on different clocks.

- **`Ksa/GroundTest.cs` walking the system itself rather than through `KsaWorld`.** It is asked
  once per round per sub-step, and its shared cache of the body underfoot, with the runner-up
  guard, is what keeps that from walking the system thousands of times a frame. Routing it through
  the uncached walk would undo the reason it exists.

- **`PlumeSmoke`'s reflection.** One site in the whole mod, not a family, and the file says why it
  must stay visible.

- **`WatchCamera` outside the claim ladder.** It borrows nothing and restores nothing; folding it
  in would need the takeover its design note rules out.

- **`tools/model/pantsir.py` at 1,194 lines.** CLAUDE.md already declares the headless generator
  frozen.
