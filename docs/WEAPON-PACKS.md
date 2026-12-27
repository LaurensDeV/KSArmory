# Making a KSArmory weapon pack

A weapon pack is an ordinary KSA mod. It ships parts and art the way any mod does, plus one or more
XML files that tell KSArmory which of those parts are weapons. There is no code to write and nothing
to compile.

KSArmory looks for a folder called `KSArmory/` inside every enabled mod and reads every `.xml` file
in it. Installing a pack is the same as installing any other mod, and uninstalling it removes its
weapons.

The [example mod](https://github.com/LaurensDeV/KSArmory-example-mod) is a pack to start from. Its
own weapon, a Mk 82 bomb rack, is the smallest complete pack: one part, its art and the definitions
in the Quick start below. It also carries a generated copy of every weapon KSArmory ships, for
reference.

Coming from Kerbal Space Program? Read [Coming from KSP modding](FROM-KSP-MODDING.md) first. There
is no `PartModule` here, and that explains the layout below.

The definition format is version 1 (`<WeaponPack Schema="1">`).

## Quick start

### 1. The folder

```
mods/MyWeaponPack/
    mod.toml
    MyWeaponPackAssets.xml     your parts, meshes and materials (read by KSA)
    MyWeaponPackGameData.xml   your parts' mass and colliders (read by KSA)
    Meshes/
    Textures/
    KSArmory/
        Weapons.xml            your weapons (read by KSArmory, never by KSA)
```

### 2. mod.toml

```toml
name = "My Weapon Pack"
assets = [ "MyWeaponPackAssets.xml", "MyWeaponPackGameData.xml" ]
```

Do not list `KSArmory/Weapons.xml` in `assets`. KSA would try to load it as an asset file and fail.
There is no `[StarMap]` section and no assembly.

### 3. The part

Declare the part in your asset files as you would for any KSA part. Two things matter to KSArmory:

- The `<Part Id>` is what your weapon definition names as its `PartId`.
- Each moving or drawn piece (a turret, a round's body) is a `<SubPart>`. KSArmory finds them by
  name, using the markers you give it (see [How markers match](#how-markers-match)).

The example mod's `ExampleModAssets.xml` is a working part with a round seated on it.

### 4. The weapon

This is the example mod's `KSArmory/Weapons.xml`, which defines a bomb, a bombsight and the rack
that carries them:

```xml
<WeaponPack Schema="1">

  <Munition Name="Mk82" DisplayName="Mk 82 500 lb bomb"
            BodyMarker="Mk82" BodyLength="2.22"
            BurstEffect="ExampleMod_Mk82Burst"
            Guidance="None"
            LaunchSpeed="4" BoostSeconds="0" BoostAccel="0"
            MinRange="0" MaxRange="20000" MaxFlightSeconds="120"
            DragK="1.25e-4"
            FuseRadius="0" FuseArmSeconds="1.5"
            ChargeKg="87" HitsTerrain="true" />

  <Sensor Name="BombSight" DisplayName="Mk 9 bombsight"
          Range="8000" ConeDeg="60" BoresightSource="MountNormal"
          ThreatRadius="3000" ThreatHorizonSeconds="20" LockSeconds="0.8" />

  <Launcher PartId="ExampleMod_Prefab_BombRack" DisplayName="Mk 82 bomb rack"
            Munition="Mk82" Sensor="BombSight" TubeArmamentLabel="Bombs"
            MuzzleForwardOffset="0.407" MuzzleOffset="2"
            LaunchAlongTube="true" LaunchLoft="0"
            EjectAwayFromMount="1.2"
            ReloadSeconds="0" SettleSeconds="0">
    <Tube Position="0.40650, 1.11000, 0.00000" Direction="0, 1, 0" />
  </Launcher>

</WeaponPack>
```

`BodyMarker="Mk82"` matches the subpart `ExampleMod_Rack_Mk8200` on the rack, which is the bomb's
mesh. `BurstEffect` names an explosion declared in the example's `ExampleModEffects.xml`; leave it
out and KSArmory picks one to suit the charge.

### 5. Try it

1. Enable the mod. KSA adds a new mod to `manifest.toml` with `enabled = false`, so copying the
   folder in is not enough.
2. Start the game. Your part should be in the editor. If it is not, the problem is in your asset
   files, not in the weapon definition.
3. Read `<KSA user dir>/Logs/KSArmory.log`. Every definition KSArmory refuses gets one line naming
   the pack, the definition and the reason.

## Rules for every definition

- **Leave out what you do not change.** A missing attribute takes the default listed in the tables
  below, or the base's value if you [start from another definition](#starting-from-another-definition). A
  default is not necessarily zero.
- **Unknown attributes are errors.** A misspelt attribute (`NavConstnat="6"`) refuses the whole
  definition, and the log names it.
- **Numbers use a dot as the decimal separator** on every machine, whatever the system locale.
  Exponents are fine (`3.0e-5`). `TracerEvery`, `FinsPerRound` and `TerrainSamples` take whole
  numbers only.
- **Vectors are three numbers separated by commas:** `"0, 0, 0.9"`. Positions are in part space,
  in metres.
- **Angles are in degrees.** Every attribute ending in `Deg` is degrees.
- **Flags are `true` or `false`.**
- **A missing required attribute refuses the definition.**
- **The Values column says what an attribute takes.** *text* is any string, such as a subpart name or
  an asset Id; *name* is the `Name` of a definition, with an owner in front for someone else's (see
  below); *degrees* is a number in degrees; a list in backticks is every value accepted.

You can split a pack over as many files as you like, with any names. All the files in one mod's
`KSArmory/` folder are read together, so a launcher in one file can name a round in another. Files
in subfolders are not read. A file whose root is a bodies file is read as body data, not as weapons.

## Names and references

Every `Name` you declare is filed under your mod's Id, which is the `id` KSA gives it in
`manifest.toml` (the name of its folder under `mods/`). `Name="AIM-9X"` in the mod `MyWeaponPack`
is registered as `MyWeaponPack:AIM-9X`, so two packs can both ship an `AIM-9X` without clashing.

Inside your own files, a bare name means one of yours:

```xml
<Launcher ... Munition="AIM-9X" Sensor="Seeker9X">
```

To use a round, sensor or decoy from somewhere else, put the owner in front. `KSArmory:` means the
built-ins:

```xml
<Launcher PartId="MyWeaponPack_Prefab_Gun" DisplayName="My mount"
          Munition="KSArmory:20MM" Sensor="KSArmory:VPS2" GunMunition="KSArmory:20MM">
  <Muzzle At="0, 0.1, 1.2" />
</Launcher>
```

That launcher declares no rounds or sensors of its own.

Built-in names you can use:

| | |
| --- | --- |
| Munitions | `57E6`, `30MM`, `AIM9J`, `AIM120C`, `AGM88`, `20MM`, `MK244`, `5IN54`, `B61`, `MK21`, `ZUNI`, `MK82` |
| Sensors | `1RS1`, `AIM9SEEK`, `AIM120SEEK`, `AGM88SEEK`, `VPS2`, `MK68`, `TSU`, `EO`, `Litening`, `Irst`, `Yal1BeamDirector`, `BOMBSIGHT`, `MIRVBUS`, `ZUNISIGHT`, `MK82SIGHT`, `APG68` |
| Decoys | `MJU7` (flare), `RR170` (chaff) |
| Armour materials | `RolledSteel`, `Aluminium7039`, `Titanium64` |

References are checked when the file is read, not at the first shot. A name that matches nothing
is refused. So is a name that is already taken, including by your own pack if it is registered
twice. A name from another pack resolves only if that pack registered first, which for packs
without code is the order of `manifest.toml`.

## Starting from another definition

`Base` names a definition of the same kind to start from, so a variant lists only what differs:

```xml
<Munition Name="AIM120D" DisplayName="AIM-120D" Base="KSArmory:AIM120C" MaxRange="160000" />

<Launcher PartId="MyWeaponPack_Prefab_Rail" DisplayName="AIM-120D rail"
          Base="KSArmory_Prefab_Aim120C" Munition="AIM120D" />
```

- The base is one of your own, one of KSArmory's, or another pack's that registered first. A round,
  sensor, decoy or armour material is named as it is anywhere else. A launcher, sight, search set,
  dispenser, plate or carriage is named by its `PartId`.
- Everything the base sets is inherited except `Name`, `PartId` and `DisplayName`, which the variant
  gives itself.
- A name the base uses keeps its meaning: KSArmory's `Sensor="AIM120SEEK"` is still KSArmory's.
- Child elements are inherited one kind at a time. Write one `<Tube>` of your own and none of the
  base's tubes come along; write none and all of them do.
- To drop something the base has, write it empty: `BurstEffect=""` goes back to the default, and an
  empty `<Stage />` drops the base's stages.
- A base may have a base of its own.
- The base's subpart markers come along too, and have to match subparts of your part. Restate the ones
  that do not.
- A family that is switched off can still be started from, so a replacement for the Phalanx is one line:
  `<Launcher PartId="KSArmory_Prefab_Ciws" Base="KSArmory_Prefab_Ciws" DisplayName="Phalanx" GunAmmo="3000" />`.

## Replacing a built-in weapon

A pack may define a weapon on one of KSArmory's own parts. While that part's built-in family is
switched on, KSArmory keeps the part and the log says which family holds it. Once the player turns
the family off under *KSArmory > Built-in weapons* (and restarts), your definition is used and the
part stays in the editor. The family's rounds, sensors and decoys stay available either way, so your
replacement can still name `KSArmory:20MM`.

## The root element

```xml
<WeaponPack Schema="1"> ... </WeaponPack>
```

`Schema` is required and must be `1`. Any other attribute is reported in the log, and the rest of
the file is still read. (KSArmory's own files carry a
`Family` attribute, which is refused on a pack.)

Inside it you can put any number of `<Munition>`, `<Sensor>`, `<Decoy>`, `<Launcher>`, `<Optic>`,
`<SearchSet>`, `<Dispenser>`, `<ArmourMaterial>`, `<Armour>` and `<Carriage>` elements, in any order. Any other element is refused and logged.

## `<Munition>`: a round

How a round flies and what it does when it arrives. **Required:** `Name`, `DisplayName`.

**Drawing**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `BodyMarker` | text | none | Subpart on the launcher that holds the round's mesh. A gun round with no body is drawn as a streak. |
| `BodyLength` | number | `3.10` | Length of the round in metres. Used for drawing and for how far the chase camera sits back. |
| `BodyModel` | text | none | For a gun round: the Id of a `<SubPart>` template to draw for each shell in the air. It does not need a subpart on the launcher, so any number of shells can be shown. |
| `FinMarker` | text | none | Subpart holding one fin blade, or a round's whole fin set. With a [`<FoldingFin>`](#folding-fins) it is the set folded, shown while the round is in its tube. |
| `FinsPerRound` | whole number | `0` | Number of fin blades. `0` treats the fin subparts as one set per round. |
| `FinDeflectionDeg` | number | `0` | How far the fins visibly swing when steering. |
| `FinHingeStation` | number | `0` | Where the fins hinge, in metres along the body from its centre. |
| `TracerEvery` | whole number | `0` | For a gun round: one round in this many is a tracer. The others are drawn as faint grey streaks that fade out at night. `0` means no tracers. |
| `TracerBurnSeconds` | number | `3` | How long a tracer glows. The round keeps flying after it goes out. |
| `TracerColour` | three numbers, `r, g, b` | orange | The tracer's colour, linear and unclamped: above `1` glows brighter through bloom. |
| `TracerWidthMetres` | number | `0.12` | How wide the tracer burns. A blaster bolt is wider than a 20 mm tracer. |
| `TracerLengthMetres` | number | `0` | A fixed streak length, whatever the speed. `0` draws the streak the eye would see at that speed. |
| `BurstEffect` | text | picked from the charge | An `<Explosion>` declared in your asset files. Changes only the look of the burst, not its damage. |
| `PlumeEffect` | text | KSArmory's | A `<ParticleEmitter>` declared in your asset files, shown at the nozzle while the motor burns. |
| `MotorSoundId` | text | KSArmory's | A `<Sound>` or `<CompoundSound>` from your asset files, looped while the motor burns. A `Throttle` parameter on it is held at full. |
| `MotorSmokeWidth` | number | `1` | How wide the smoke trail is, against KSArmory's own. `0` is a smokeless motor. |

**Motor and flight**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `LaunchSpeed` | number | `45` | Speed added at release, m/s. A rail adds very little. |
| `SeparationSeconds` | number | `0` | Time the round flies straight before it starts steering, counted from when its motor lights. It does not delay the motor; a launcher's `MotorDelaySeconds` does that. |
| `BoostSeconds` | number | `2.4`, or `0` for `Guidance="None"` and `"Inertial"` | Motor burn time (first stage). On an unguided round it makes a rocket: fired without a lock and pushed along the velocity it has gained since release, and the launcher's sight flies the burn. The Zuni in KSArmory's `KSArmory/Rockets.xml` is one. |
| `BoostAccel` | number | `520`, or `0` for `Guidance="None"` and `"Inertial"` | Acceleration while the motor burns, m/s². |
| `MaxFlightSeconds` | number | `30` | The round self-destructs after this. For a round with `HitsTerrain`, only time on a path that might not land is counted, so a long fall is never cut short. |
| `MinRange`, `MaxRange` | number | `0`, `20000` | Engagement range in metres. Automatic fire stays inside it. |
| `MassKg`, `CalibreMm`, `DragCoefficient` | number | none | Drag worked out from mass in flight (kg), diameter (mm) and a shape coefficient (about `0.3` for a supersonic shell). Give all three or none. |
| `DragK` | number | `3.0e-5` | Drag set by hand: k in a = k·v² in sea-level air. Use it when no fixed coefficient fits, such as a bomb passing the speed of sound. Ignored when the three above are given. |
| `NeutralDensityRatio` | number | `0` | Density at which the round floats, as a multiple of sea-level air (1.225 kg/m³). Around `840` makes it behave like a torpedo in water. |

A motor with more than one stage lists the extra stages as `<Stage>` children. `BoostSeconds` and
`BoostAccel` describe the first stage; each `<Stage>` follows in order. `Seconds` is required,
`Accel` defaults to `0`.

```xml
<!-- 520 m/s² for 2.4 s, then 90 m/s² for 8 s, then coasts -->
<Munition Name="TwoStage" DisplayName="Two-stage" BoostSeconds="2.4" BoostAccel="520">
  <Stage Seconds="8.0" Accel="90" />
</Munition>
```

**Guidance**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Guidance` | `Seeker` or `AntiRadiation` or `SemiActive` or `LaserHoming` or `CommandLink` or `Inertial` or `None` | `CommandLink` | What steers it. `Seeker` finds the target itself, `AntiRadiation` homes on a radar that is transmitting, `SemiActive` on the launcher's own transmission reflected off the target, `LaserHoming` on a laser spot anybody is holding on the weapon's code, `CommandLink` is steered by the launcher, `Inertial` flies at a point it was given, `None` does not steer. |
| `NavConstant` | number | `4` | Proportional navigation gain. `0` flies straight. |
| `MaxLateralG` | number | `35` | Hardest turn the round can pull, in g. |
| `LateralGPerKpa` | number | `0` | Turn the air gives per kPa of dynamic pressure, in g, capped by `MaxLateralG`: the maximum normal-force coefficient times the reference area, over the weight. `0` ignores the air, so the round turns as hard in vacuum as at sea level. |
| `AirframeLagSeconds` | number | `0` | How long the body takes to come to a commanded turn, in seconds, as a first-order lag. `0` turns at once, which leaves proportional navigation perfect against any manoeuvre. |
| `MaxAngleOfAttackDeg` | number | `0` | The angle of attack, in degrees, at which the body reaches what `LateralGPerKpa` gives. A turn then costs its own size times the tangent of the angle holding it in drag. `0` makes turning free; needs `LateralGPerKpa`. |
| `GravityCompensation` | number | `1` | How much of gravity the guidance cancels. An `Inertial` tail kit ignores it. |
| `SeekerFovDeg` | number | `55` | Half-angle off the round's flight direction within which a seeker still sees its target. Not used by `CommandLink`. |
| `SeekerBand` | `Radar` or `Infrared` or `None` | `Radar` | What the receiver aboard the round sees with. Chaff decoys radar seekers, flares decoy infrared ones, nothing decoys `None`. Read when `Guidance` is `Seeker` or `SemiActive`, which are the two that hold the target on a receiver of their own. A `LaserHoming` round is decoyed by nothing, whatever it declares here. |
| `CountermeasureResistance` | number | `0` | From 0 to 1: how much of a decoy's chance of pulling the seeker away is ignored. |
| `ReacquiresAfterDecoy` | `true` or `false` | `true` | Whether a decoyed seeker looks for its target again once the decoy burns out. |
| `DopplerGateMps` | number | `0` | A radar seeker only sees chaff within this many m/s of the target's closing speed, which in practice means only when the target flies at right angles to it. `0` turns the gate off. |

**Fuse and warhead**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `ChargeKg` | number | `20` | Explosive charge in kg. Lethal radius, blast radius and fireball size are all worked out from it, by the cube root: doubling the charge multiplies the reach by 1.26. |
| `MaxChargeKg` | number | `0` | Top of the yield slider in the panel. `0` uses the slider's own maximum. |
| `FragmentCount` | whole number | `0` | Fragments the warhead throws. They break parts past the few metres the blast reaches. `0` throws none. |
| `FragmentMassGrams` | number | `5` | One fragment's mass, g. |
| `FragmentSpeed` | number | `1800` | How fast a fragment leaves the warhead, m/s. |
| `SprayAngleDeg` | number | `90` | The middle of the fragment band, in degrees from the nose. `90` is straight out of the side. |
| `SprayHalfWidthDeg` | number | `10` | Half the band's width either side of `SprayAngleDeg`. |
| `IgnitionChance` | number | `0` | From 0 to 1: the chance the round sets fire to a part holding propellant when it strikes it, in air. About `0.35` for an incendiary filling. |
| `FragmentIgnitionChance` | number | `0` | From 0 to 1: the same for each of its fragments that hits such a part. About `0.08` for a warhead's steel fragments. |
| `FuseRadius` | number | `15` | Proximity fuse distance, m, beyond the target's own radius: how near a round must pass to go off. A missile inside it bursts where it passes nearest, or on the target's skin if it reaches that first. `0` means no proximity fuse. |
| `FuseArmSeconds` | number | `0.6` | Time after release before the warhead can go off. A shell, bomb or rocket that hits something or the ground earlier stops there as a dud: what it hit takes the impact, but nothing explodes. Before it arms a missile stops only on the ground, also as a dud. |
| `TimedFuse` | `true` or `false` | `false` | For flak: also burst at the flight time the gun's aiming solution asked for. The proximity fuse still works. |
| `HitsTerrain` | `true` or `false` | `false` | A shell, bomb or rocket stops at the ground. Missiles always do. Costs a terrain lookup per round per frame. |
| `BurstHeightMetres` | number | `0` | Air burst: go off this high above the ground on the way down. `0` bursts on impact. Needs `HitsTerrain`. |
| `BurstDepthMetres` | number | `0` | Depth charge: over water, sink and go off this far down, or on the bottom if that comes first. `0` bursts at the surface. Needs `HitsTerrain`, and a `NeutralDensityRatio` above about `840` to sink rather than float. |
| `ChuteSinkMetresPerSecond` | number | `0` | A parachute, given as the sea-level sink speed once it is open. `0` means no parachute. Needs `HitsTerrain`. |
| `ChuteOpensSeconds` | number | `1.5` | When the parachute opens after release. It takes about a second to fill. |

**Simulation step** (rarely needed)

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `MaxFaithfulStepSeconds` | number | `0.32` | Longest game frame the round can be simulated across accurately. Longer frames slow time warp while it flies. |
| `PreferredStepSeconds` | number | `0` | Frame length time warp is held to while this round flies. `0` uses `MaxFaithfulStepSeconds`. |
| `SubStepSeconds` | number | `0` | The round's own integration step. `0` means 5 ms. |

### `<Terminal>`: changing guidance on the way in

A round that flies on one mode out to the basket and another from there carries a `<Terminal>`,
which is what a two-phase missile is: steered on the launcher's track, then on its own seeker. Once
it hands over it stays handed over.

```xml
<Munition Name="Slammer" DisplayName="Example AMRAAM" Guidance="CommandLink" SeekerBand="Radar">
  <Terminal Guidance="Seeker" RangeMetres="16000" />
</Munition>
```

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Guidance` | `Seeker` or `AntiRadiation` or `SemiActive` or `LaserHoming` or `CommandLink` or `Inertial` or `None` | **required** | What it flies on from the handover. Refused if it is the mode the round already flies. |
| `RangeMetres` | number | `0` | Range to the target it hands over at. `0` never hands over by range. |
| `AfterSeconds` | number | `0` | Age it hands over at. `0` never hands over by time. |

Either bound alone hands over, so a weapon can be described by whichever of the two its manual
states; one with neither is refused, since nothing would ever reach it. Everything that asks what a
round in flight is — whether it needs its launcher, what a decoy can take, what the panel says it is
holding for — reads the mode it is on now, so a datalinked round has no seeker to fool until it has
one.

### Folding fins

Each `<FoldingFin>` child is one set of fins that rides folded in the tube and swings open on its
hinges as the round leaves (visual only). Without one, a `FinMarker` set is
drawn open all the time, so fins wider than their tube show through its wall.

A blade is a `<SubPart>` template, like `BodyModel`: no part needs to carry it, and each blade is drawn
from it in flight. Model it **open**, in the round's own frame (nose +X, origin at the body's centre),
pointing along +Y. On a round still in its tube the mod shows the `FinMarker` subpart instead, which
should be the same fins folded. Distances are in metres.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Model` | text | required | The Id of the `<SubPart>` template to draw for each blade. |
| `Count` | whole number | `4` | Blades in the set, spaced evenly round the body. |
| `RollDeg` | number | `0` | Where the first blade stands, turned about the nose from +Y. `45` makes four fins an X. |
| `Hinge` | `Across` or `Along` | `Across` | How the hinge pin lies. `Across` the body, the blade folds back behind the round; `Along` it, the blade folds round the case. |
| `HingeStation` | number | `0` | The pin's place along the body from its centre. Required with `Across`. |
| `HingeRadius` | number | required | How far the pin sits off the body's axis. |
| `StowedDeg` | number | required | How far a folded blade is turned from open. |
| `OuterModel` | text | none | A second template for the part of the blade beyond a crease, for a fin too wide to lie against the case in one piece. |
| `CreaseRadius` | number | `0` | How far off the axis that crease is on an open blade. It must be outside `HingeRadius`. |
| `OuterStowedDeg` | number | `0` | How much further the outer part folds about the crease. |
| `AftStation` | number | required | The aft end of a folded blade, along the body from its centre. The set opens when this leaves the tube, so a forward set opens before an aft one. |
| `OpenSeconds` | number | `0.04` | How long the swing takes. |

```xml
<Munition Name="Rocket" DisplayName="Folding-fin rocket" Guidance="None" BodyLength="1.75"
          BodyMarker="Rocket_Body" FinMarker="Rocket_FoldedFins">
  <FoldingFin Model="MyPack_RocketFin_SubPart" Hinge="Across" HingeStation="-0.87" HingeRadius="0.039"
              StowedDeg="70" AftStation="-1.25" />
</Munition>
```

A round's fins either fold or steer: `<FoldingFin>` with a `FinsPerRound` is refused. KSArmory's
`KSArmory/Rockets.xml` folds its fins back, and `KSArmory/Pantsir.xml` folds two sets round the case,
one of them creased.

### Retarding tails and arming vanes

A `<Retarder>` child draws a tail that opens into an airbrake, as a Mk 82 Snakeye's does (visual
only). Its blades open as the parachute does, off `ChuteSinkMetresPerSecond` and `ChuteOpensSeconds`,
which is the drag that actually slows the store; a `<Retarder>` without a parachute is refused.
Every body is modelled at roll zero with the tail closed, in the round's own frame (nose +X), and
the numbers are the linkage it was modelled on, in metres.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `BladeMarker` | text | required | Marks the blade subparts, `Blades` per round in tube order. A blade's mesh origin is on the round's axis at the hinge station. |
| `StrutMarker`, `CollarMarker`, `SpringMarker` | text | none | Optional linkage. A strut's origin is its foot pin, the strut lying along +X; the collar's is its centre; the spring's its forward end, running aft at its closed length. |
| `Blades` | whole number | `4` | Blades round the body, the first on +Y. |
| `HingeStation`, `HingeRadius` | number | required | Where the blades hinge: along the body from its centre, and out from its axis. |
| `OpenDeg` | number | required | How far a blade turns out, above 0 to 180. |
| `StrutAnchor`, `StrutLength`, `FootRadius` | number | `0` | The strut's pin on the blade, measured along the closed blade from its hinge; its length; and how far both pins sit off the axis. A `StrutMarker` needs a `StrutLength`. |
| `CollarHalfLength`, `SpringStop` | number | `0` | Half the collar's length, and the station the spring's aft end bears on. |

An `<ArmingVane Marker="..." RevsPerSecond="..." />` child turns a fuze's propeller about the nose
from release (visual only); its mesh is in the round's own frame. Both attributes are required.

```xml
<Munition Name="Snake" DisplayName="Retarded bomb" Guidance="None" HitsTerrain="true" FuseRadius="0"
          ChuteSinkMetresPerSecond="85" ChuteOpensSeconds="0.3">
  <Retarder BladeMarker="Snake_Blade" StrutMarker="Snake_Strut" CollarMarker="Snake_Collar"
            SpringMarker="Snake_Spring" HingeStation="-1.045" HingeRadius="0.058" OpenDeg="85"
            StrutAnchor="0.2" StrutLength="0.225" FootRadius="0.055"
            CollarHalfLength="0.02" SpringStop="-1.015" />
  <ArmingVane Marker="Snake_Vane" RevsPerSecond="6" />
</Munition>
```

KSArmory's `KSArmory/Bombs.xml` is the worked example.

## `<Sensor>`: what a launcher or sight sees

**Required:** `Name`, `DisplayName`.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Range` | number | `36000` | Detection range, m. |
| `ConeDeg` | number | `90` | Half-angle of the search cone around the boresight. `90` is a hemisphere. |
| `BoresightSource` | `LocalUp` or `PartForward` or `TurretAxis` or `MountNormal` | `LocalUp` | Where the cone points: `LocalUp` (straight up from the planet), `PartForward` (along the part's +Y, use this for a rail), `TurretAxis` (follows the turret) or `MountNormal` (out of the part's mounting face). |
| `LockSeconds` | number | `1.5` | How long a contact must be tracked before it can be engaged. |
| `MinTargetSpeed` | number | `15` | Contacts moving slower than this relative to the system, m/s, are ignored. |
| `ThreatRadius` | number | `8000` | A contact predicted to pass closer than this, m, counts as a threat. |
| `ThreatHorizonSeconds` | number | `40` | How far ahead that closest approach is predicted. |
| `Emits` | `true` or `false` | `false` | Whether the sensor transmits. Anti-radiation missiles can only home on a sensor that does. |
| `Scope` | `None` or `Search` or `Emitters` | `None` | Which display the operator gets: `None` (no scope tab, right for a seeker or a sight), `Search` (a radar scope) or `Emitters` (a list of who is transmitting, for an anti-radiation seeker). `Search` on a set that is not `CuedOnly` also feeds what it holds to the craft's picture for its directors. |
| `CuedOnly` | `true` or `false` | `false` | The sensor finds nothing by itself and holds only the contact it is given, which then counts as a threat whether or not it is closing. The built-in directors' sensors set it. |
| `Infrared` | `true` or `false` | `false` | Passive heat detection. `Range` then only sets a maximum. |
| `IrThresholdWPerM2` | number | `6e-7` | Faintest heat an `Infrared` sensor detects, W/m². |
| `LookDownPenalty` | number | `1` | Multiplies that threshold for a contact seen against the ground. |
| `ReferenceCrossSectionM2` | number | `0` (off) | Scales range by target size. Range goes with the fourth root of size, so a target a hundredth the size is seen at a third of the range. |
| `NotchSpeed` | number | `0` (off) | Doppler notch, m/s. Rejects ground clutter, but also loses a target crossing exactly side-on. |
| `ChaffNotchMps` | number | `0` (off) | A target closing slower than this, with a bigger chaff return next to it, breaks the track. |
| `ChaffReacquireSeconds` | number | `3` | Time to find a target again after chaff broke the track. |
| `OpticalBackup` | `true` or `false` | `false` | After reacquiring, an optical channel keeps the track while the target stays in the notch, so chaff only breaks it once per pass. |
| `ClutterFloorMetres` | number | `0` (off) | Contacts below this height are lost in ground return. |
| `HorizonMasking` | `true` or `false` | `true` | Whether the planet blocks line of sight. |
| `TerrainMarginMetres` | number | `0` | Adds this much to the planet's radius when checking line of sight. |
| `TerrainSamples` | whole number | `0` (off) | Height-map lookups allowed per contact for real terrain masking. Costs frame time. |
| `TerrainClearanceMetres` | number | `30` | How far terrain must rise above the line of sight to block it. Keeps a site on a slope from being blind along the ground. |

## `<Launcher>`: the weapon part

Ties a part to a round and a sensor. **Required:** `PartId`, `DisplayName`, `Sensor`, and
`Munition` (except when `FiresBeam="true"`). `PartId` must be a `<Part>` declared in your asset
files.

A launcher must be able to fire something: at least one `<Tube>`, a `GunMunition`, or
`FiresBeam="true"`. Otherwise it is refused.

**What it uses**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Sensor` | name | required | The `<Sensor>` it searches and tracks with. |
| `Munition` | text | required, except with `FiresBeam="true"` | The `<Munition>` its tubes fire. |

**Tubes and release**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `<Tube Position="x, y, z" Direction="x, y, z" />` | child element |  | One per tube. `Position` is required. Without `Direction` the tube points along the pod axis. Splayed tubes, vertical launch cells and rocket pods are all just lists of tubes. |
| `<MuzzleCover>` | child element |  | What shuts each tube until its round leaves: [Muzzle covers](#muzzle-covers). |
| `MagazineDepth` | whole number | `0` | Rounds carried. `0` means one per tube. |
| `SalvoSpacing` | number | `0.45` | Seconds between launches. |
| `ReloadSeconds` | number | `0` | Seconds after the last round before the launcher refills itself. `0` means never; only the panel's Reload button refills it. |
| `LaunchAlongTube` | `true` or `false` | `true` | `false` throws the round off-axis toward a target well off the boresight. |
| `LaunchLoft` | number | `0.35` | Bias toward the launcher's boresight. Only used when `LaunchAlongTube` is `false`. |
| `EjectSpeed` | number | `0` | An ejector: m/s the round is pushed out of the mounting face (+X), in place of the munition's `LaunchSpeed` along the tube. `0` slides it off the tube as a rail does. |
| `MotorDelaySeconds` | number | `0` | Seconds from release until the motor lights, so an ejected round falls clear first. On the launcher, so one munition can be carried on a rail that lights at once and an ejector that waits. |
| `CarriageMarker` | text | none | A store that brings its own rail or ejector: every subpart whose `Key` contains this is shown only while the part is attached to something, so the part list and a part being dragged show the store alone. Declare those subparts at full size: KSArmory parks them on the part's template when the game loads, so the part list's picture starts without them, and a tool reading your part files draws the carriage where it hangs. One declared at `<Scale>` 0.001 works too. A part may carry several carriages under different markers, and this picks the one that shows: the built-in missiles carry an ejector (`Carriage`) and a launch rail (`LaunchRail`). Declare a carriage this does not pick at `<Scale>` 0.001, since nothing ever shows it. |
| `EjectorArmMarker` | text | none | Subparts an ejector pushes its round off with: every one whose Id contains this. They run out of the mounting face on release and come back. Drawn only; `EjectSpeed` is what throws the round. |
| `EjectorStrokeMetres` | number | `0` | How far the arms push, m. The round is accelerated evenly over it and leaves at `EjectSpeed` as the arms reach the end, so they stay on it the whole way: 0.10 m at 6 m/s is 33 ms. `0` moves no arm and pushes the round all at once. |
| `EjectorReturnSeconds` | number | `0.8` | Seconds for the arms to come back, after holding at full travel for 0.3 s. |
| `EjectAwayFromMount` | number | `0` | Tilts the launch direction toward the launcher's boresight: a fraction of the tube axis, not a speed. Only applies with `LaunchAlongTube`, and does nothing where the boresight is the tube axis, as on a rail whose sensor uses `PartForward`. |
| `MuzzleOffset` | number | `8` | Fallback only: distance along the boresight from the mount where a round appears if no launcher part is found, m. |
| `MuzzleForwardOffset` | number | `0` | Fallback only: distance from the part origin to the muzzle ring along the boresight, used with `TubeRingRadius` when the subpart carrying the tubes cannot be found, m. |
| `TubeRingRadius` | number | `0` | Radius of the ring launch positions fall back to if the subpart carrying the tubes cannot be found, m. |
| `StoreMassKg` | number | `0` | Mass of one tube round as carried, kg. Declare the part's mass with the full load; each round fired subtracts this and a reload adds it back. `0` changes nothing. |
| `<ReleaseSpin>` | child element | none | See [Spinning rounds](#spinning-rounds). |

**Panel**

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `TubeArmamentLabel` | text | `Missiles` | What the panel calls the tube weapon. A rack might say `Bombs`. |
| `FireControlLabel` | text | DisplayName + " fire control" | Name of the part's fire-control row. |
| `MintRows` | `true` or `false` | `true` | `false` shows only the rows your `<Provides>` children declare, with no sensor, gun or fire-control row added. |
| `FiresBeam` | `true` or `false` | `false` | Fires the beam of an `<Optic>` on the same part. Needs no `Munition`. Refused unless an `<Optic>` in your pack on this part has a `<Beam>`. |
| `BeamArmamentLabel` | text | `Laser` | What the panel calls the beam weapon. |

**Turret** (leave all of these out for a launcher that does not move)

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `TurretMarker` | text | none | Subpart that traverses. |
| `PodsMarker`, `GunsMarker`, `RadarMarker`, `OpticBaseMarker` | text | none | Subparts that ride the turret. Pods and guns also elevate. A `TurretMarker` needs at least a `PodsMarker` or a `GunsMarker`. |
| `TurretPivot` | three numbers, `x, y, z` | `0, 0, 0` | Point the turret turns about, in part space. |
| `PodPivotFromTurret`, `GunPivotFromTurret`, `RadarPivotFromTurret`, `OpticBaseFromTurret` | three numbers, `x, y, z` | `0, 0, 0` | Where each assembly hinges, measured from the turret pivot. Pods and guns need a non-zero pivot. |
| `PodReferenceElevationDeg`, `GunReferenceElevationDeg` | degrees | `0` | Elevation the mesh was modelled at. |
| `SlewRateDeg`, `ElevationRateDeg` | number | `70`, `45` | Traverse and elevation speed, °/s. |
| `SettleSeconds` | number | `0.35` | Time both axes must be on target before firing. |
| `MinElevationDeg`, `MaxElevationDeg` | number | `0`, `82` | Elevation limits. |
| `ForwardMinElevationDeg`, `ForwardArcDeg`, `ForwardPlateauDeg` | number | `15`, `80`, `62` | A raised elevation floor over a forward arc, so the guns do not swing through the vehicle's own bodywork. |
| `RestElevationDeg` | number | modelled pose | Elevation when stowed. |
| `TraverseLimitDeg` | number | `180` | Traverse either side of the modelled bearing. Below 180 the turret goes the long way round instead of through whatever is behind it. |
| `SearchRadarRpm`, `SearchRadarFaces` | number; whole number | `20`, `1` | Spin rate of the search array on `RadarMarker`, and how many faces it has. `0` faces: no spinning array. |

**Cannon.** Add `GunMunition` and at least one `<Muzzle At="x, y, z" />` (`At` is required). A
launcher can have tubes, cannon, or both.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `GunMunition` | name | none | The round the cannon fires. |
| `GunAmmo` | whole number | `480` | Rounds in the belt. |
| `GunRoundsPerMinute` | number | `2500` | Rate of fire. |
| `GunBurstRounds`, `GunBurstGapSeconds` | whole number; number | `12`, `0.55` | Rounds per automatic burst, and the pause between bursts. |
| `GunReloadSeconds` | number | `0` | Seconds after the belt runs out before it refills. `0` means never. |
| `GunRoundMassKg` | number | `0` | Mass of one complete round in the belt, kg. Subtracted from the part as it fires, like `StoreMassKg`. |
| `GunDispersionDeg` | number | `0` | Spread: the half-angle of the cone eight rounds in ten stay inside. A gun published as 8 mrad across at 80% is `0.23`. `0` puts every round down the middle. |
| `GunSpinUpSeconds` | number | `0` | How long the barrels take to reach speed before the first round leaves. They run down in `GunRotorSpinDownSeconds`, and a burst fired before then waits less. |
| `GunHeatPerShot`, `GunHeatLossPerSecond`, `GunMaxHeat` | number | `0` | Overheating, in any unit you like. Each round adds heat, some is lost every second, and at `GunMaxHeat` the gun stops until it has cooled to a third of it. `0` for `GunMaxHeat` never overheats; anything else needs a `GunHeatLossPerSecond`. |
| `GunArmamentLabel` | text | `Cannon` | What the panel calls the cannon. |
| `GunSoundId` | text | KSArmory's cannon loop | A `<CompoundSound>` from your asset files, looped while firing. |
| `GunshotSoundId` | text | none | A `<Sound>` played once per round, for a slow-firing gun. On its own it replaces the loop. |
| `MuzzleFlashEffect` | text | KSArmory's | A `<ParticleEmitter>` from your asset files, shown at the muzzles. |

**Several kinds of ammunition.** `GunMunition` and `GunAmmo` are the first belt. Each `<Belt>` child is
another the operator can switch to on the cannon's row under **Components**. Auto-engage never switches.
A belt that runs dry refills after `GunReloadSeconds` whether or not it is the one in use.

```xml
<Launcher PartId="MyGun_Mount" GunMunition="HE" GunAmmo="300">
  <Belt Munition="AP" Ammo="150" />
</Launcher>
```

**Moving gun parts (visual only).** These ride the elevating gun and do not affect where rounds
go. The ram, feed and rotor markers each need their pin or pivot, measured from the turret pivot, or
the launcher is refused.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `GunBarrelMarker`, `GunRecoilMetres`, `GunRecoilSeconds`, `GunReturnSeconds` | text; number; number; number | none, `0`, `0.08`, `0.6` | A barrel that recoils when the gun fires and then returns. |
| `GunCylinderMarker` + `GunCylinderPinFromTurret`, `GunRodMarker` + `GunRodPinFromTurret` | text; three numbers, `x, y, z`; text; three numbers, `x, y, z` | none | An elevation ram: a cylinder on the turret and a rod on the gun. |
| `GunFeedMarker` + `GunFeedPivotFromTurret`, `GunFeedRatio` | text; three numbers, `x, y, z`; number | none, `0` | A body on the turret that turns by this fraction of the gun's elevation about its own pin: an ammunition feed, or a tracking radar. |
| `GunRotorMarker` + `GunRotorPivotFromTurret`, `GunRotorSpinUpSeconds`, `GunRotorSpinDownSeconds` | text; three numbers, `x, y, z`; number; number | none, `0.2`, `1.0` | A rotary barrel cluster that spins while firing. With a `GunSpinUpSeconds` the cluster comes up in that time instead. |

**Post-boost bus.** For a missile bus that carries warheads to several targets, as the built-in
Heavy MIRV Bus does. Read only when the matching ballistic-computer setting is on: the hop engine
under *Hops burn the engine*, the trim figures under *Hops size their own slots*. Both are off by
default.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `TrimAccelerationMetresPerSecond2` | number | none | Acceleration the bus's attitude thrusters give it when loaded. |
| `TrimWorstAxisExhaustVelocity` | number | none | Exhaust velocity of the weakest thruster axis. |
| `HopEngineThrustNewtons`, `HopEngineExhaustVelocity`, `HopEngineAccelerationMetresPerSecond2` | number | none | The bus's main engine, used to move between targets. Without these it never fires. |

### Spinning rounds

A `<ReleaseSpin>` child spins each round as it leaves (visual only). `RateDegPerSecond` and
`SpinUpSeconds` are required; `IgnitionSeconds` defaults to `0`. Add one `<Nozzle Mouth="x, y, z"
Exhaust="x, y, z" />` per spin motor, in the round's own frame (both attributes required). A
launcher may have only one `<ReleaseSpin>`.

```xml
<ReleaseSpin RateDegPerSecond="-180" SpinUpSeconds="0.6" IgnitionSeconds="2.0">
  <Nozzle Mouth="-0.876,  0.10607,  0.10607" Exhaust="-0.70711, -0.5,  0.5" />
  <Nozzle Mouth="-0.876, -0.10607, -0.10607" Exhaust="-0.70711,  0.5, -0.5" />
</ReleaseSpin>
```

### Muzzle covers

A `<MuzzleCover>` child shuts each of the launcher's tubes with a thin disc. As a round leaves, its own gas
blows that tube's cover off whole: it is thrown ahead, tumbles clear to one side of the round, falls and stays
on the ground (visual only; it hits nothing). A reload shuts the tube again. A launcher has one kind of cover.
On grass or gravel it can lie a few centimetres over or under the ground you see, as KSA draws those rougher than they are.

Give the launcher part one `<SubPart>` per tube, in the same order as the `<Tube>` elements, all using the same
template. Model the cover about its own middle, facing +X, with a back as well as a front, since both are seen.
The mod places them, so their positions in the part XML matter only in the part list and the editor. The tube behind
needs an inside: once its cover has gone, you can see in.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Marker` | text | required | Every subpart whose `Key` contains this is a cover, one per tube. |
| `Radius` | number | required | The disc's radius, m. |
| `MassKg` | number | required | Its mass, kg. The lighter it is for its size, the sooner the air stops it. |
| `Inset` | number | `0` | How far inside the tube's mouth its middle sits, m. |
| `Speed` | number | `60` | How fast it is thrown, m/s. It has to be faster than the round's `LaunchSpeed`, or the round catches it before it is clear. |

```xml
<MuzzleCover Marker="MuzzleCover" Radius="0.0926" Inset="0.0112" MassKg="0.13" Speed="70" />
```

KSArmory's `KSArmory/Pantsir.xml` is the worked example.

### `<Gun>`: more cannon on one mount

Each `<Gun>` inside the `<Launcher>` is another cannon on the same
mount, after the launcher's own. It needs `Munition` and at least one `<Muzzle>`, and it has its
own belt, rate, burst, reload, sound, flash and switcher row. Every cannon rides one mount, so one
fires at a time. Auto-engage picks the first cannon, in the order written, that has rounds and whose
round's `MinRange` to `MaxRange` holds the target, and keeps it for the burst. Otherwise the cannon
picked in the switcher fires. List the short-range cannon first, so a close target gets it.

```xml
<Launcher PartId="MyWalker_Head" Munition="Bolt" GunMunition="Bolt" GunArmamentLabel="Blasters">
  <Muzzle At="-2.0, 6.3, -2.7" />
  <Muzzle At="-2.0, 6.3, 2.7" />
  <Gun Label="Heavy lasers" Munition="Lance" Ammo="60" RoundsPerMinute="40" BurstRounds="2">
    <Muzzle At="-3.5, 6.3, -1.1" />
    <Muzzle At="-3.5, 6.3, 1.1" />
  </Gun>
</Launcher>
```

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Label` | text | `Cannon` | What the panel calls this cannon. |
| `Munition` | name | required | The round it fires. |
| `Ammo` | whole number | `480` | Rounds in its belt. |
| `RoundsPerMinute` | number | `2500` | Rate of fire. |
| `BurstRounds`, `BurstGapSeconds` | whole number; number | `12`, `0.55` | Rounds per automatic burst, and the pause between bursts. |
| `ReloadSeconds` | number | `0` | Seconds after its belt runs out before it refills. `0` means never. |
| `RoundMassKg` | number | `0` | Mass of one round in its belt, kg. |
| `DispersionDeg` | number | `0` | As `GunDispersionDeg`. |
| `SpinUpSeconds`, `SpinDownSeconds` | number | `0`, `1` | As `GunSpinUpSeconds`, and how long the barrels take to run down. |
| `HeatPerShot`, `HeatLossPerSecond`, `MaxHeat` | number | `0` | As the launcher's `GunHeatPerShot`, `GunHeatLossPerSecond` and `GunMaxHeat`. |
| `SoundId` | text | KSArmory's cannon loop | As `GunSoundId`. |
| `GunshotSoundId` | text | none | As the launcher's `GunshotSoundId`. |
| `MuzzleFlashEffect` | text | KSArmory's | A `<ParticleEmitter>` shown at this cannon's muzzles. |

### `<Belt>`: another belt for a cannon

A child of a `<Launcher>` with a cannon, or of a `<Gun>`.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Munition` | name | required | The round in it. |
| `Ammo` | whole number | `480` | How many. |
| `RoundMassKg` | number | `0` | Mass of one, kg. |

### Gear inside the launcher part

KSArmory lists a craft's weapons by walking its parts. Equipment that is a subpart of your launcher
(a sight on a turret roof, for example) is not seen unless you declare it with a `<Provides>` child.
The sensor, gun and fire-control rows are added for you; do not declare those.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Role` | `FireControl` or `Launcher` or `Sensor` or `Camera` or `Gun` or `Guidance` or `Countermeasures` | `Sensor` | `FireControl`, `Launcher`, `Sensor`, `Camera`, `Gun`, `Guidance` or `Countermeasures`. |
| `DisplayName` | text | required | The row's name in the panel. |

```xml
<Provides Role="Camera" DisplayName="1TPP1 director" />
```

`Guidance` gives the craft a ballistic computer. The built-in MIRV bus uses it.

## `<Optic>`: a sighting head

A camera head that can be its own part, with no weapon on the craft. **Required:** `PartId`,
`DisplayName`, `Sensor`, `BaseMarker`, `HeadMarker`. Give it a sensor with `CuedOnly="true"`.

An `<Optic>` on its own part gets a camera row in the panel. One on a launcher's part does not; the
launcher declares it with `<Provides Role="Camera">`, as the Pantsir does.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Sensor` | name | required | The `<Sensor>` it looks with. |
| `BaseMarker` | text | required | The subpart for the fixed flange and mast. |
| `HeadMarker` | text | required | The subpart for the head that turns. |
| `Gimbal` | `Mast` or `RollNod` | `Mast` | `Mast`: a ball that elevates over its mounting face. `RollNod`: a targeting pod whose whole nose rolls about the pod's axis while the sight nods within it. |
| `HeadPivot` | three numbers, `x, y, z` | `0, 0, 0` | Point the head turns about, in part space. |
| `RollMarker` | text | none | The subpart that rolls. Required for `RollNod`, unused on `Mast`. |
| `EyeForward` | number | `0.30` | Distance from the pivot to the lens, m. |
| `SlewRateDeg` | number | `90` | Turn speed, °/s. |
| `MinElevationDeg`, `MaxElevationDeg` | number | `-20`, `85` | Elevation limits of a `Mast` head. |
| `MaxOffBoresightDeg` | number | `135` | Nod limit of a `RollNod` head, its only travel limit. |
| `KeyholeDeg` | number | `4` | A `RollNod` head will not aim within this angle of its roll axis, where tracking would need impossible roll rates. |
| `StowTuckDeg` | number | `0` | How far a parked `RollNod` ball nods past its rest once settled, so its windows face into the nose. It untucks before it slews. |
| `CarriageMarker` | text | none | A pod that brings its own ejector, as a `<Launcher>`'s `CarriageMarker`: every subpart whose `Key` contains this shows only while the part is attached. Declare those subparts at full size; KSArmory parks them at load. |
| `MaxMagnification` | number | `16` | Maximum zoom against KSA's 50° default view. Zoom steps ×1, ×2, ×4 and so on, ending at this value. `53` gives a 1° field. The limit for any optic is `1024`. |
| `LevelHorizon` | `true` or `false` | `false` | Whether **Level the horizon** starts on. Without it a `RollNod` head keeps the host's nose at the top of the picture, so a target above the nose is upside down and one abeam is on its side. |
| `HasLaser` | `true` or `false` | `false` | A laser rangefinder and designator, fired with the LASER button in the camera window. Another director with Spot on can lock onto its spot by code. |
| `LaserRangeMetres` | number | `20000` | Maximum laser range, m. |

### `<Beam>`: a high-energy laser

A `<Beam>` inside an `<Optic>` turns the head into a laser weapon. It fires along the sight's line
of sight when a `<Launcher FiresBeam="true">` on the same part triggers it. One `<Beam>` per optic.
An empty `<Beam />` gives the YAL-1's values.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `PowerWatts` | number | `1e6` | Beam power, W. |
| `WavelengthMetres`, `ApertureMetres` | number | `1.315e-6`, `1.5` | Together these set the smallest spot the beam can focus to. |
| `JitterRad` | number | `2e-7` | Pointing wobble, which spreads the spot. |
| `BurnThroughJoulesPerM2` | number | `6e7` | Energy per square metre that destroys a part from full health. |
| `ExtinctionPerMetre` | number | `2e-5` | Fraction lost to the air per metre at sea-level density. |
| `ChemicalSeconds`, `ShotSeconds` | number | `100`, `5` | Total lasing time in a full load, and how long one press fires. |
| `Colour` | three numbers, `r, g, b` | KSArmory's green | What it is drawn in, each from 0 to 1. The core and the cloud it lights up are whiter. The glow on what it burns is hot metal whatever this says. |

## `<SearchSet>`: a search-only sensor part

A part that only searches, such as an IRST on a hull. What it finds is shared with the sights and
any beam weapon on the same craft. **Required:** `PartId`, `DisplayName`, `Sensor`. It gets a
sensor row in the panel.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Sensor` | name | required | The `<Sensor>` it searches with. |
| `PanelName` | text | DisplayName | Name of its row in the panel. |
| `HeadMarker` | text | none | A head that turns behind the window. Visual only: the set sees its whole cone wherever the head points. |
| `HeadPivot` | three numbers, `x, y, z` | `0, 0, 0` | Point the head turns about, in part space. |
| `HeadTravelDeg` | number | `60` | How far the head may turn off the part's +Y, °. |
| `HeadSlewDegPerSecond` | number | `90` | Head turn speed, °/s. |
| `ScanHalfWidthDeg`, `ScanPeriodSeconds`, `ScanNodDeg` | number | `45`, `6`, `8` | The figure-of-eight the head sweeps when it has nothing to look at. |

## `<Decoy>`: a flare or chaff

What a dispenser throws. **Required:** `Name`, `DisplayName`, `Kind` (`Flare` or `Chaff`). Flares
decoy infrared seekers; chaff decoys radar seekers.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Kind` | `Flare` or `Chaff` | required | `Flare` decoys infrared seekers, `Chaff` radar seekers. |
| `PeakSignature` | number | `0` | Flare: heat in kW/sr. Chaff: radar return in m², on a scale where a craft of 11.3 m mean radius reads 400. |
| `RiseSeconds` | number | `0` | Time to reach peak signature. |
| `LifeSeconds` | number | `4` | Time until it has faded out. |
| `MassKg` | number | `0` | Mass of one decoy, subtracted from the dispenser part as it is thrown. |
| `DragPerMetre` | number | `0` | Quadratic drag at sea-level air, per metre: deceleration is this times speed squared, scaled by air density. |
| `Effect` | text | KSArmory's | A `<ParticleEmitter>` from your asset files. For a flare, an `Endless` one, held while it burns and shrunk as it burns down; for chaff, a one-shot that goes off as it blooms. |
| `SmokeWidth` | number | `1` | Flares: how wide the smoke trail is, against KSArmory's own. `0` is none. |

## `<Dispenser>`: a decoy launcher part

**Required:** `PartId`, `DisplayName`, `Decoy`. It gets a countermeasures row in the panel. Its
kind comes from its decoy. You may also write `Kind`, but it is refused if it does not match the
decoy. Every dispenser of the same kind on a craft fires when the button is pressed.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Decoy` | name | required | The `<Decoy>` it throws. |
| `Kind` | `Flare` or `Chaff` | its decoy's | Refused if it does not match the decoy's kind. |
| `Count` | whole number | `30` | Decoys loaded. |
| `SalvoSize`, `SalvoIntervalSeconds` | whole number; number | `2`, `0.25` | Decoys thrown per press, and the time between them. |
| `EjectDirection` | three numbers, `x, y, z` | `1, 0, 0` | Direction they leave in, part space. |
| `EjectSpeed` | number | `30` | Ejection speed, m/s. |

## `<ArmourMaterial>`: what a plate is made of

**Required:** `Name`, `DisplayName`, and a `DensityKgPerM3` and `LambertCoefficient` above zero. A round
against a plate is judged by Lambert's ballistic limit (BRL-MR-3960); `docs/ARMOUR-PLAN.md` has the law.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `DensityKgPerM3` | number | required | The material's density. |
| `LambertCoefficient` | number | required | The constant `a` in Lambert's ballistic limit, with lengths in cm, mass in g and speed in m/s: 4,000 for rolled steel armour, 1,750 for aluminium. Higher stops more. |
| `ResistanceMPa` | number | `0` | Tate's target resistance, which decides whether a round that does not get through glances off. `0` means nothing glances. |

## `<Armour>`: an armour plate part

**Required:** `PartId`, `Material`, and a `ThicknessMm` above zero. A plate gets no row in the panel and does
not make a craft a weapons system. Its mass is the part's own, from its part definition; make it the plate's
area times its thickness times the material's density. `validate-parts.py --mod-root` checks that: the
part's `SolidCuboidMass` is the thickness thin, its mass is between half and all of its face times the
thickness and density, its name states the thickness, and the part is one the pack declares — a plate on
somebody else's part would stop rounds and weigh nothing.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `Material` | name | required | The `<ArmourMaterial>` it is made of. |
| `ThicknessMm` | number | required | The plate's thickness, square to its face. |

## `<Carriage>`: what a store hangs from

A part whose own rack or rail is hidden while something hangs on it, because the store brings the same
one. It is not a weapon and gets no row in the panel. **Required:** all three. The built-in Weapon Mount
is one.

| Attribute | Values | Default | Meaning |
| --- | --- | --- | --- |
| `StoreConnector` | text | required | The `Key` of the part's `<Connector>` a store mates to. |
| `CarriageMarker` | text | required | Every subpart whose `Key` contains this is shown only while nothing is on that connector. |

## Your own effects

A burst, a motor plume, a muzzle flash, a flare and a chaff bloom are ordinary KSA assets. Declare an
`<Explosion>` or a `<ParticleEmitter>` with your own Id in an asset file listed in `mod.toml`, then name
it with `BurstEffect`, `PlumeEffect`, `MuzzleFlashEffect` or a decoy's `Effect`. KSArmory's own effects in
[`KSArmoryParticles.xml`](../src/KSArmory/KSArmoryParticles.xml) are good starting points.

If no mod declares the Id you name, `KSArmory.log` says so when the world loads. The weapon then uses
KSArmory's own, and a burst goes off as KSA's own explosion for its charge.

## Bodies.xml: describing a planet

Any mod, such as a solar-system mod, can tell KSArmory what a nuclear burst or a laser needs to know
about a body. Put a file with a `<Bodies>` root in your `KSArmory/` folder. It is read from every
enabled mod.

```xml
<Bodies>
  <Body Id="MyMoon" FieldTesla="5e-6" FieldTiltDeg="10" Airglow="CarbonDioxide" Gamma="1.3"
        Condensation="false" Surface="true" XRayOpacity="1" />
</Bodies>
```

| Attribute | Values | Meaning | If left out |
| --- | --- | --- | --- |
| `Id` | text | The body's Id in KSA's system. | required |
| `FieldTesla` | number | Magnetic dipole strength at the surface equator, T. Used only for a body KSA gives no field. Not negative. | no field, so no aurora |
| `FieldTiltDeg`, `FieldAzimuthDeg` | degrees | The dipole's tilt from the spin axis, and the longitude it tilts toward. Used only with `FieldTesla`. | `0` |
| `Airglow` | `OxygenNitrogen` or `CarbonDioxide` or `Hydrogen` or `Neutral` | Case-sensitive. | `Neutral` (dim, uncoloured) |
| `Condensation` | `true` or `false` | Whether a burst raises white condensation. | follows the body's weather and ocean |
| `Gamma` | number | The air's ratio of specific heats, for the speed of sound. Greater than 1 and less than 2. | `1.4` |
| `Surface` | `true` or `false` | Whether the body has solid ground. | `true` |
| `XRayOpacity` | number | X-ray stopping per kg of air, relative to nitrogen and oxygen. Not negative. | `1` |
| `ThinCloud` | Ids, comma-separated | The body's cloud layers that a laser passes through. | none |

Pressure, density, scale height and the top of the atmosphere come from KSA and are not repeated
here. If two mods describe the same body, the later one wins and the log says so. After the world
loads, the log lists any entry whose Id matches no body, which is how a misspelt Id shows up.

## When something does not appear

**Before starting the game**, run KSArmory's validator over your folder. It is in the
[KSArmory repository](https://github.com/LaurensDeV/KSArmory), so you need a copy of that:

```bash
./tools/validate-parts.py --mod-root ../MyWeaponPack     # add --offline without a KSA install
```

It catches problems the game would otherwise fail on without a message: `mod.toml` listing a
missing file or a weapon file, an asset file `mod.toml` does not list, a texture or mesh path that
differs only in upper/lower case, a `<Launcher>` or `<Optic>` `PartId` no `<Part>` declares, a drive
or sight marker that matches no subpart or more than one, a stacking connector with no `<Scale>`, and
a round's body or fin marker that matches nothing on its launcher or both match the same subpart. It does not check attribute values; the
log does that.

**In game**, every refusal is written to `<KSA user dir>/Logs/KSArmory.log`, one line each, with
the pack, the definition and the reason. Check in this order:

1. **Is the mod enabled?** KSA adds new mods to `manifest.toml` with `enabled = false`. KSArmory
   logs a warning when it finds definitions in a disabled mod.
2. **Is the file in a `KSArmory/` folder inside your mod folder?** If the log never mentions your
   pack, KSArmory did not find it.
3. **Is your part in the editor?** If not, the problem is in your asset files.

After the world loads, KSArmory also warns about a `PartId` that no part declares, and a marker
that matches no subpart or more than one.

### How markers match

A marker such as `PodsMarker="Pods"` matches any subpart whose Id contains that text, ignoring
case, and the first match wins. Against subparts `Rail_Pods` and `Rail_PodsCover`, `Pods` drives
whichever is listed first in your XML, and reordering the XML changes which one moves. Name your
subparts so that no marker is contained in another subpart's name. The example mod names its bomb
subpart `Mk8200` so that `BodyMarker="Mk82"` matches it and nothing else.

## Part rules that come from KSA

- **Never remove a `<SubPart>` from a part you have released.** KSA matches a saved part's subparts
  to the current definition by position, so after a removed one every later subpart loads with its
  neighbour's saved state. Adding subparts at the end is safe. To retire one, leave a stub in its place.
- **Do not rename a released `<Part>` Id.** A save refers to parts by Id, and KSA drops any craft
  that names a part that no longer exists. Treat `<SubPart>` template Ids the same way.
- **Do not give your part instances their own names.** KSArmory recognises a part by `Part.Id`,
  which is the instance name if there is one and the template Id otherwise.
- **Give a stacking connector its diameter as `<Scale>`.** Otherwise the part sinks onto a Core
  tank's internal node, and the validator fails it.
- **A part with any `ToSurface` or `FromSurface` connector cannot be the first part of a craft.** A
  part either stacks or surface-attaches.
- **Core's `Radial` editor tag stops anything being mounted on the part carrying it.** Leave it off a
  launcher that a sight should fit onto.
- **An engine's throttle floor goes inside `<Rocket>`.** Since KSA 2026.11.16.5901 `MinimumThrottle` and
  `MinimumPulseTime` belong to the rocket, after its `<Nozzles>`; on a `<Combustor>` they are dropped
  silently and the engine runs at full throttle or not at all.
- **Every `<Rocket>` on a part needs a controller.** Since KSA 2026.11.25.5949 a rocket that no
  `RocketEngineController` or `RocketThrusterController` names throws when the part is created, unless it
  sits on a subpart; it used to load with a warning and never light.
- **A craft flown by its own computer needs a signal.** Since KSA 2026.12.7.6067 a probe is fully
  controllable only with a signal where the save's rules require one, which they do by default, and a
  signal needs an `<Antenna>`. A part carrying `<Control/>` and no antenna, flying a rocket with nobody
  aboard, takes no commands and has its main engine shut down every frame. Since 2026.12.16.6121 a craft
  also has to stand 5° above a station's horizon to link with it, unless the save's rules say otherwise.
- **A convex-hull collider's mesh comes from an atlas marked `HostOnly="true"`.** Since KSA 2026.12.7.6067
  an ordinary `<MeshAtlas>` skips every mesh whose name starts with `_Col`, so a `<ConvexHull>` naming
  `_ColMesh_...` out of the part's own `.glb` resolves to nothing and the part is hidden from the editor.
  Core keeps them in a separate collision atlas; declaring the same file a second time, `HostOnly` and with
  a `<Meshes>` list of the `_Col` names, does the same (the F-16 in `KSArmoryAssets.xml`).
  `validate-parts.py --mod-root` checks it.
- **File names are case-sensitive on Linux.** A path that differs only in case works on Windows and
  fails on Linux.

## Changing a part you did not write

Since KSA 2026.11.10.5801 any mod can change any part, KSArmory's, Core's or another pack's, without
copying it. Write a row with the part's `Id` and a `Modify` verb in one of your asset files:

```xml
<Assets>
  <!-- The Phalanx at half its mass, and named so you can tell. -->
  <Part Id="KSArmory_Prefab_Ciws" Modify="Patch" DisplayName="Mk 15 Phalanx (light)">
    <InertMasses Modify="Replace">
      <SolidSphereMass>
        <Mass Kg="3100" />
        <Radius M="1.20" />
      </SolidSphereMass>
    </InertMasses>
  </Part>

  <!-- Core's capsule with a 12 mm oxygen bottle, where Core's is 8.3 mm. -->
  <Part Id="CoreCommandA_Prefab_MediumCapsuleVariantA" Modify="Patch">
    <Components Modify="Extend">
      <Tank Key="OxygenBottle" Modify="Patch">
        <SphericalTank>
          <LocationAsmb X="-0.3601690873" />
          <Material Ref="Aluminum.2014" Phase="Solid" />
          <OuterRadius M="0.175" />
          <WallThickness Mm="12" />
          <RoleAffinity>Air</RoleAffinity>
        </SphericalTank>
      </Tank>
    </Components>
  </Part>
</Assets>
```

Flown on 2026.11.10.5801: the `CIWS` save's Phalanx craft went from 6,820.7 kg to 3,720.7 kg, and its
Gemini 7 from 37,386.7 kg to 37,392.2 kg, with nothing in KSA's log.

- **`Patch`** merges into what is there, **`Extend`** opens a list to add to or to change items in by their
  `Key`, **`Replace`** swaps the whole element, **`Remove`** deletes it. `PatchIfExists`,
  `ReplaceIfExists` and `RemoveIfExists` do nothing when the target is missing, where the plain forms
  are a content error in KSA's log.
- **A list item is found by its `Key`, or by its `Ref` when it has none, never by its position.** So
  only keyed items can be changed one at a time: connectors, colliders and keyed components such as
  that oxygen bottle. A part's masses take no `Key`, and putting one on makes KSA refuse the part, so a
  mass is changed by `Replace` on the whole `<InertMasses>`, restating every mass in it. Core's fuel
  tanks' `<Tank>` has no key either; change one with `Replace` on the part's `<Components>`.
- **An element inside a patched item is replaced, not merged.** Patching the bottle with a
  `<SphericalTank>` holding only `<WallThickness>` throws away its material and size, and KSA refuses the
  capsule. Restate the whole element, as above.
- **A patch applies after what it changes.** Mods load in the order of KSA's `manifest.toml`, and files
  in the order of each `mod.toml`'s `assets`. List your mod after the one whose part you patch.
- **A patch changes every copy of the part**, on every craft in every save. There is no patching one
  craft's part.
- **KSArmory's weapon definitions do not take `Modify`.** They are KSArmory's own format, read by its
  own reader. To change a weapon, declare it again (see [Replacing a built-in weapon](#replacing-a-built-in-weapon)).

A patch KSA cannot apply is reported in its log by file and part, and a part it refuses takes every
craft holding it out of the save being loaded.

## Registering from code

Most packs do not need this. A pack that has to build its definitions at runtime can ship an
assembly instead:

1. In `mod.toml`, add a `[StarMap]` section with `ModDependencies = [ { ModId = "KSArmory" } ]`, and
   `EntryAssembly = "<your assembly>"` if your DLL is not named after your mod's Id.
2. From a `[StarMapBeforeMain]` method, call `KSArmory.Armoury.Register(xml, "MyWeaponPack")`,
   using your mod's Id as the second argument.

Because of that dependency, StarMap loads your mod after KSArmory, and KSArmory registers its own
weapons first, so `KSArmory:20MM` is already available when your code runs, unless the player has
switched that built-in family off.

If one text names something another declares, register them together so they are read as one
unit, the way a folder is:

```csharp
Armoury.Register([("rounds", roundsXml), ("launchers", launchersXml)], "MyWeaponPack");
```

Register by code or by folder, not both. If your mod has registered from code under its own Id,
KSArmory skips its `KSArmory/` folder and logs a line saying so.

`Register` takes XML text rather than C# objects, so your assembly needs only `KSArmory.dll` and
`StarMap.API.dll` to compile, and no KSA game assemblies. `Armoury.Schema` returns the format
version this KSArmory reads. `Register` returns a `PackResult` saying how many definitions
registered and why each refusal happened, and `Armoury.IsOpen` says whether there is still time to
register.

## Using weapons from code

A mod with an assembly can also be told what weapons do, and use them. It depends on KSArmory and
references `KSArmory.dll` as above. Craft are named by their KSA Id, weapons by the part Id of their
launcher and rounds by their registered name, so none of this needs KSA's assemblies either.

| Event | Raised when | Carries |
| --- | --- | --- |
| `Armoury.Fired` | a round leaves a weapon, each shell of a burst included | `ShotFired`: the round's number, the craft, the weapon, the round's name |
| `Armoury.Hit` | a round damages a craft, once for each craft one burst reaches | `CraftHit`: the craft hit, who fired what, parts damaged and broken, and whether the whole craft went |
| `Armoury.Over` | a round stops flying | `RoundOver`: the same number as its `ShotFired`, whether it burst, was a dud, expired or was shot down, the craft it ran into, its age |

```csharp
Armoury.Hit += hit =>
{
    if (hit.Destroyed) Score(hit.Craft);
};
```

- Events come together at the end of KSArmory's step, on the game's own thread: shots, then hits, then
  rounds that are over. A handler may do anything a StarMap hook may.
- A handler that throws is logged and not called again.
- A laser throws no rounds, so it raises none of these, and damage that follows a hit later, such as a
  fire, a leak or a blast wave still on its way, is not reported.
- A big gun battle raises thousands of `Fired` and `Over` events a minute. Keep the handlers cheap.

| Call | Does |
| --- | --- |
| `Armoury.WeaponsOn(craft)` | Lists the weapons fitted: part Id, name, stations, rounds left, and why the trigger would be refused now. |
| `Armoury.Aim(craft, weapon, target, answer)` | Points a weapon at another craft, as a shift-click does. An empty `target` lets go. |
| `Armoury.Fire(craft, weapon, answer)` | Presses the trigger once, as the FIRE button does. |

```csharp
Armoury.Aim("Site", "KSArmory_Prefab_Ciws", "Drone 1");
Armoury.Fire("Site", "KSArmory_Prefab_Ciws", why =>
{
    if (why.Length > 0) Console.WriteLine($"not fired: {why}");
});
```

`Fire` is refused for everything the button is refused for: nothing locked, still turning, empty,
overheated. Both calls are carried out after the next step, and `answer` is then given the reason, or
an empty text when it was done. A gun fires its burst over the steps after the answer.

## What a pack cannot do

A pack can set every number for flight, warhead, sensor and optics, tube positions and directions,
magazine and belt, moving parts, and which round and sensor a launcher uses. It cannot add new
behaviour:

- New weapon kinds. Every weapon fires discrete rounds, except the laser beam.
- New guidance laws. A pack can tune the five that exist.
- New sight mechanisms beyond `Mast` and `RollNod`.
- Launcher movement other than traverse and then elevate. There is no way to describe a drum, a
  sliding rail, tubes that move on their own, or a radar aimed separately from the turret. The visual
  parts above (recoil, rams, feeds, rotary barrels, ejector arms, a spinning search array) and the
  sight and search-set heads are supported.
- What a part other than a plate or a tank is made of. A plate's material and thickness are a pack's,
  and a tank's wall is KSA's; every other part takes damage by its mass and crash tolerance alone.

These need changes to KSArmory itself. See [MODULARITY.md](MODULARITY.md),
[EXTENSIBILITY.md](EXTENSIBILITY.md) and, for porting from a KSP weapon mod,
[PACK-PORTING.md](PACK-PORTING.md).

KSA has no part modules, so a part cannot declare what it is. KSArmory recognises it by its part
Id, which is why the Ids in your asset files and your weapon file have to match.

## Not built yet

- There is no in-game list of refused definitions. They are only in the log.

For KSArmory's developers: [PACK-API-SURFACE.md](PACK-API-SURFACE.md) is this contract generated
from the code, and the build fails if it changes without being acknowledged, or if a table here
names an attribute the reader does not take or gives it the wrong Values. `Bodies.xml` is not in
it.
