# F-35B: the research, the model sized for a kitten, and how it flies

**In the mod as a craft and four stores, and flown in KSA.** The shape was signed off on 2026-12-26.
The sources live outside this repository, in `Documents\KSArmory-art\F35B\`: `F35B_modelling.blend`, the
shape as signed off (`F35B_signed_off.blend`), the scripts that build, paint, bake, export and declare it
(`scripts/`), the export (`export/`), the drawings and photographs it was measured from (`reference/`) and
the renders (`review/`). The mesh is our own; the drawings and photographs were only measured.

## The aircraft

### Size

| | Published | Model | Source |
| --- | --- | --- | --- |
| Length | 15.6 m | 15.55 m | [Lockheed F-35B card][lm] |
| Span | 10.7 m | 10.70 m | [Lockheed][lm] |
| Wing area | 42.7 m² | 42.1 m² | [Lockheed][lm] |
| Height | 4.36 m | 4.40 m | [RAF][raf] |
| Tail span | 6.65 m | 6.65 m | a search-result table, not a primary source |
| Internal fuel | 5,942 kg | | [Lockheed][lm] |
| Payload | 6,800 kg | | [Lockheed][lm] |
| Limits | 7.0 g, Mach 1.6 | | [Lockheed][lm] |
| Combat radius | over 450 nmi | | [Lockheed][lm] |

The body's side profile sits within about 3 cm of the [F-35B side drawing][side] from the nose to the
swivel doors. Plan and front were checked against an [F-35A three-view][a3v], because no B drawing of
either was found; the wing and nose are common to both. That sheet draws the tail 7.2 m across, so the
tail's span follows the published figure instead.

### Lift system

One F135-PW-600 drives everything ([Lockheed][lm], [Rolls-Royce][rr], [Wikipedia][lift]):

- **Lift fan** behind the cockpit: 1.27 m across, two counter-rotating stages, 20,000 lbf, turned by a
  29,000 shp shaft through a clutch and gearbox, out through a box of vanes.
- **Three-bearing swivel nozzle**: 18,000 lbf, through 95° in 2.5 s. It also gives yaw in the hover.
- **Two roll posts** in the wings, 1,950 lbf each.
- **Doors**: one lift-fan door hinged at the back, two auxiliary inlet doors behind it, and doors under
  the fan and the nozzle.

### Weapons

- **Two bays, two stations each.** The inboard station takes an air-to-air missile. The outboard takes a
  bomb: the B's bay is about 14 in shorter than the A's and C's, which limits it to the 1,000 lb class,
  so a GBU-32 rather than a GBU-31 ([bay comparison][bolt], [2010 loads chart][ndia]).
- **Launchers**: LAU-147/A for the missiles ([L3Harris][l3]), a bomb rack on the outboard station
  ([Marvin][marvin]). Six internal missiles needs the Sidekick adapter, which is in development
  ([TWZ][twz6]).
- **Six wing stations**: 5,000 lb inboard, 1,500 lb in the middle on the B, and a canted rail for a
  short-range missile outboard ([loads chart][ndia]).
- **No internal gun.** The B carries a GPU-9/A pod on the centreline with a four-barrel 25 mm GAU-22/A
  and 220 rounds ([TWZ][twzgun], [The Aviationist][avi]).

### Sensors

AN/APG-81 radar, AN/AAQ-40 EOTS in the seven-pane window under the nose, AN/AAQ-37 DAS with six infrared
windows round the airframe, AN/ASQ-239 electronic warfare ([Wikipedia][wiki]).

### Cockpit

One 20 x 8 in touchscreen and a small standby display, no head-up display since the helmet does that job,
side stick on the right and throttle on the left ([simulator report][sim]). The canopy is one piece with an
internal bow and hinges at the **front**, because the lift fan sits where a rear hinge would go. The seat is
a Martin-Baker [US16E][mb].

## The kitten's cockpit

Measured off KSA's own kitten, seated:

| | Kitten | What it set |
| --- | --- | --- |
| Seat to ear tips | 0.97 m | canopy crest 3.5 cm above the real one |
| Across the ears | 0.68 m | canopy sill 0.64–0.67 m each side, against the real 0.59 |
| Eyes above the seat | 0.67 m | display centred 0.32 m below them, its top leaning toward them |
| Feet ahead of the seat | about 0.2 m | pedals hung off the panel, 0.26 m ahead of the seat |

- **The outside barely moves.** The canopy is 3.5 cm taller and about 13 cm wider in all; the rest of the
  aircraft is at real size.
- **Clearance** is 7.5 cm from the nearest ear to the glass, and the kitten touches nothing in the cockpit.
- **View over the nose** is about 8° down, worked out from the eye to the front of the canopy frame, which
  is what limits it. The nose and the glare shield are both below that line.
- **The displays are 1.3 times real size**, 0.66 x 0.26 m as two halves, with a smaller standby below.
- **The paws do not reach the stick and throttle** in KSA's stock seated pose: they rest about 10 cm
  inboard of both. An animation or a move of the consoles would close that.

## What moves

43 bodies, each on its own pivot and keyed on one timeline: frame 1 clean, 40 gear down, 86 hover,
133 weapon bays, 180 canopy open.

Flaperons, leading-edge flaps, rudders, stabilators, lift-fan door and exit doors, auxiliary inlet doors,
the nozzle's three sections and its doors, roll-post doors, bay doors, gear, gear doors, canopy, stick and
throttle.

## Checks

| Check | Result |
| --- | --- |
| Open edges | none, but for the canopy glass and the three screens, which are single sheets |
| Gear through its whole travel | touches nothing but its own mount |
| Stores, bay doors shut, half and open | clear |
| Doors against each other, all open | clear |
| Nozzle from 0 to 95° | clear, with its doors opening first |
| Holes between bays and into the cockpit | none |
| Coplanar faces | one, inside the gap round an outer bay door; the mod seats those doors 3 mm deeper |
| Triangles | 60,987, and 1,820 more for the external stores |

## Not from a source

- **Fin cant**, about 21°: measured off the front view.
- **Gear**: that the nose leg goes forward and the main legs forward and inward was read off a cutaway. The
  legs' shape, and the main gear's two doors, are plausible rather than copied.
- **Gun pod**: 4.0 x 0.47 x 0.42 m, by eye. No published size was found.
- **The AIM-9X's fins**, and the spacing of the wing pylons.
- **Panel lines and tape**: laid out by eye from photographs, not traced from a drawing.
- **Markings**: invented on purpose. A paw roundel, tail code KA and the number 07 stand in for a real air
  force's; the warnings are generic.
- **Left out**: refuelling probe, lights, and the reflectors on the fuselage.

## The export

In `export/`, to the contract in `.claude/skills/ksa-blender/SKILL.md`:

| File | What |
| --- | --- |
| `KSArmory_F35B.glb` | 58 bodies and a `_VM` twin of each, 60,195 triangles, 4.1 MB. +X up, +Y nose, the tyres at X = 0 |
| `KSArmory_F35B_{Diffuse,Normal,PBR}.png` | one 4096² set for every painted body, 11.4 MB in all; about 6 mm of skin a texel |
| `KSArmory_F35BScreen_Diffuse.png` | the cockpit displays, 2048 x 1024: a painted picture, not live readings |
| `KSArmory_F35BScreen_Glow.png` | their glow, grey, since KSA reads a part's emissive from the red channel alone |
| `KSArmory_F35BScreen_PBR.png` | their matt finish, 8 x 8 |
| `KSArmory_F35B_rig.json` | where each body stands, its hinge axis, its travel and the angle its pose uses |

- **Nine bodies have a track instead of a hinge**: the gear legs, the wheels and the nozzle's three sections
  turn about more than one axis, or ride something that does. The rig file has them frame by frame, gear
  from 1 to 45 and the hover from 45 to 112.
- **One mesh serves both sides** for the GBU-32, AIM-120 and AIM-9X. The right-hand AIM-9X is the left one
  turned 30° about its nose axis, because the rails are canted 15° each way.
- **The canopy glass and the three screens are outside the atlas.** KSA draws glass with its own model type.

| Check on the exported file | Result |
| --- | --- |
| `checkmesh.py --near-max 0` | clean: names pair, no zero UV area, no shared planes |
| Bodies placed by the rig file against the Blender rig, five poses | within 0.01 mm |
| Rendered with back faces culled, 14 views | nothing missing, no marking or display mirrored |

What the bake depends on:

- **Bake one joined copy, not the bodies one by one.** Blender rebuilds its scene for each object: the
  colour pass took 11 minutes over 54 bodies and 7 seconds joined. For occlusion the bodies are spread
  apart first, or each shades its neighbours.
- **A boolean's sliver can fold back over the skin** and turn its neighbours' normals inside out, which shows
  as a chipped edge. `mend_normals` repairs those corners, and has to run before every pass, since the paint
  picks its view by normal.

Seen and left: the tape edges are slightly ragged below the canopy sill, where the paint changes from the top
view to the side view. It shows inside about two metres.

## In the mod

`scripts/to_mod.py <checkout>` writes the F-35B's blocks in `KSArmoryAssets.xml` and `KSArmoryGameData.xml`
and the whole of `Sim/F35BRig.Generated.cs` from the export. Change the script, never those.
`Ksa/F35B.cs` drives it and `Sim/F35BRig.cs` holds what can be tested.

### How it flies

KSA flies it: its own rockets, its aerodynamics off the hulls, and sixteen attitude jets. It shares
nothing with the F-16's flight code, which is temporary.

- **Two groups of rockets, one lit at a time.** Cruise is 178 kN, the engine in reheat. Lift is 251 kN from
  the fan (100), the nozzle (129) and two roll posts (11 each), against the real jet's 186: the real one comes
  back to hover with its tanks nearly empty, and this one weighs about 205 kN full before any store.
- **V converts**, in 8 s and as fast as the airspeed allows. The doors open first, and the lift engines take over
  at a fifth of the way, with the nozzle still aft. The fan and the roll posts are then run at whatever share keeps
  the four from pitching the jet as the nozzle turns (`F35BRig.FanShare`). So the push forward dies away as the
  lift comes up.
  - **To forward flight it keeps enough nozzle down to carry what the wing does not** (`F35BRig.LeastHover`), more of it
    while it sinks, and goes all the way at 115 m/s. Its nose rides at 11° of incidence, 8° climbing and 14° sinking.
    Flown at full throttle over a 3,700 m plain: 32 s clean, never sinking faster than 0.7 m/s, and 55 s with all eleven
    stores, sinking at 2.9 m/s at worst and dropping about 15 m. On a timer alone it was at 30 m/s with no lift, and
    tumbled; on airspeed alone a full load sank 100 m into the ground.
  - **To the hover it waits until it is below 130 m/s**, with its doors shut and its throttle brought back to idle unless the
    player's hand is on it, since only the attitude jets steer it once the cruise engine is out. It holds its height for
    that, with **T** on or off: from 200 m/s it takes 47 s, within 1.8 m/s of level. Converting at 150 m/s it
    tumbled; begun at 130 it stays level and within 4° of its heading. Its nose then rides only as high as its weight needs: at
    a fixed 11° a light jet near the sea gained 47 m by calculation.
  - **The stick changes its meaning between the two**, so a pitch key held through the changeover does nothing until it is let
    go. Once its wing has it the throttle goes to dry thrust, about what its lift nozzle pushed it along with.
  - **While it switches, the screen says how far it is**, the speed it is waiting for and what **V** would do
    (`Sim/SwitchReadout.cs`). Without it a pilot at half throttle waits at 40 m/s for a switch that never ends.
- **It is steered for the player**, on KSA's own flight computer, whenever an engine burns in the air, and from its own
  cockpit with none. KSA's own holds do not do: one follows the velocity, which stands a
  hovering jet on its tail, and with none a held key turns the craft for as long as it is down, which takes it past its
  stall and into a spin. So **T**, KSA's stability key, never lets go of it: it switches only what is kept when the
  stick is let go, on in the hover and off in forward flight to begin with. Any other hold the player picks replaces it, until **T**.
  - **Hovering, the keys do what the real one's controls do**: the stick pulled back climbs, up to 8 m/s, and pushed sinks, up
    to 6 and slower near the ground; the throttle keys lean it 10° forward and back; sideways is sideways and the pedals
    turn it ([one law for the hover and for forward flight][canin], and [pull for up, push for down][updown]). Let go, it stops,
    and goes back to the place and the height it stopped at (`Sim/HeightHold.cs`, `HoverHold.cs`). The mod works its throttle for that, by the push
    its nozzles have pointing up, and feels off how the jet moves what its wing still carries. **Near the ground it is let
    down at a metre a second until it has stood still for 0.8 s**, and only then goes to idle: KSA calls a craft touching from
    0.8 m above where it stands at 1.5 m/s, and from about 6 m at 6 m/s. Standing, it answers a pull and nothing else. With **T** off the stick leans it, the
    throttle is the player's and it drifts on.
  - **In forward flight** (`Sim/PathHold.cs`), pitch asks for g and roll for a roll rate, as a fly-by-wire jet's stick
    does. Let go, it keeps its climb and its bank, and in a bank pulls what a level turn needs. A bank the wing cannot
    hold height in, at most 70°, opens out until it can; within 6° of level it levels; past 110° it is left over.
    **It holds a path and not where the nose points**: held by its nose it settles into a sink, 13 m/s at 240 m/s, and
    a jet rolled over and let go loses its lift, 68 m/s down after seven seconds. The real stick asks for g
    at speed and for a pitch rate slower ([a test pilot][canin]), and no source found says it holds a path let go: with **T**
    on this is nearer an autopilot, and so **T** starts off.
    Flown: level hands off within 1.5 m/s from 113 to 250 m/s, and a 57° bank within 2 m/s.
  - **The yaw keys turn it**, and it levels when they are let go. The real pedals ask for sideslip, which on a key held down
    is a nose a few degrees to one side and a jet going straight on. So a yaw key banks it, at most 78°, to the tightest
    turn the engine keeps its speed in (`FlightHold.Lasting`). It weighs its own drag and lift for that, off how its velocity
    changes (`PathHold.Weigh`): eleven stores double the drag and take 15% of the lift, and a turn worked out for the
    clean jet took them from 236 to 205 m/s in nine seconds.
  - **A pull goes to the wing's limit and then eases**, after a second and over a second and a half, to what the engine
    can keep up. Drag grows as the square of the incidence, and at 17° it is nearly twice what the engine pushes with.
    Flown clean on full tanks at 15,000 ft from level: 7.0 g at first, then about 3 g as it climbs, 271 to 204 m/s in eight seconds.
    **Shift** with the key pulls to 7 g and stays there, or slow to 50°, which the real one is [flown to][aoa50]: at 148 m/s it
    reached 46° in under a second and let go came back to 20° in one. It does not ease in a
    dive, 10° or steeper, where the ground matters more than the speed: 6.5 to 6.7 g all the way out of a 45° one.
  - **It sustains the real one's 4.5 g**, [cut from 5.0][gs] as a requirement. No official source found gives the
    conditions; forum posts say Mach 0.8 at 15,000 ft, and none its fuel or its load. So it is matched there, clean on half
    its fuel. Flown at that height on the yaw key, for eight seconds of level turn each:

    | | load | speed | bank |
    | --- | --- | --- | --- |
    | clean, half its fuel | 4.4 to 4.7 g | 290 to 297 m/s | 78° |
    | clean, full tanks | 3.9 to 4.2 g | 284, held | 76° |
    | all eleven stores, full tanks | 1.9 to 2.0 g | 250, held | 59° |

  - **With T off** it flies the same, but let go it only lifts its own weight and keeps neither its climb nor its bank, as a
    trimmed aircraft does: banked 78° it drops away gently. A yaw key still turns it level.
  - **Below 75 m/s**, or 60 once it is holding a path, the wing carries too little to hold one with, and `Sim/FlightHold.cs` keeps the nose where it was
    left.
  - **The keys ease on and off**, on over 0.35 s and off over 0.4, and small inputs count for less than their share, so a
    roll runs on a little before it stops.
  - **Either way** it stays between 7 g and −3 g and above −8° of incidence, and its nose follows its turn. It works its
    incidence out from KSA's own lift and drag on its hulls, tabled in `FlightHold`: past 20° the wing gives less for each degree. It rolls at
    about 120° a second, and from 70% of its g limit less, to 25 at 80%. The real figure is a rule [its pilots][canin] keep. Flown with pitch, roll, yaw and Shift all held for nine seconds with **T** off: 50° at most clean and 47° with eleven stores, no
    spin, and let go it is under 17° again in three seconds, clean and loaded.
- **G works the gear**, and is refused while the jet stands on it. **The doors open all the way before a leg moves**
  and shut only once it is up (`F35BRig.GearDoors`, `GearLegs`), and the leg doors stand at 88°, since short of 80°
  the wheel catches them. Measured on the exported meshes, no leg or wheel crosses a door in 81 steps of the travel.
  The tyres are fixed pads: **it stands, and does not roll**, so it takes off and lands vertically.
- **It burns fuel like a turbofan.** KSA works a rocket's thrust out from its pressure and throat alone, and its flow from
  the gas's molar mass too, so two reactions of the mod's own, `KSArmory_F135Burn` and `KSArmory_F135Lift`, burn
  kerosene to an impossibly light gas: the same thrust for a sixth of a rocket's fuel in reheat and a twentieth in the
  hover. The afterburner's appetite is a third, `KSArmory_F135ReheatBurn`, swapped in with its flame. Flown: about 10 kg/s in reheat and 3.2 kg/s hovering. So the real 5,942 kg lasts about ten minutes in reheat, half an hour in the
  hover, and by calculation 37 minutes at the most dry thrust. The dry figure is an F135's
  0.886 lb/lbf/h ([All-Aero][allaero]); the reheat figure is an estimate. Its engines stop at the last 60 kg, which the
  attitude jets draw on, so it can be glided down: 20 s of stick took 18 kg.
- **Hit, its engine weakens and then stops.** The jet is one part, so no engine is lost alone: from 80% health the thrust
  falls to nothing at 20% (`EngineDamage`), the fan and roll posts with it, so the hover stays level while it sinks.
- **Its drag is KSA's own, off the hulls it collides with**, and KSA charges every shape the drag of Mach 1.3 or more,
  whatever its speed. So those hulls taper long and evenly at the nose and the tail (`RINGS` in `parts.py`), a thin plate
  along each intake edge carries lift, and the tail's are small: 2.0 m² of drag area before any lift, by KSA's own code
  run outside the game. No shell asks them: `Ksa/HullTest.cs` casts against the drawn meshes.
  - **KSA keeps the shape it first built** until told a part has moved. The tyre pads are hulls too, and stowed with the
    gear they went on costing 1 m² until `F35B.MovePads` marked the shape stale. A store that leaves is the same
    (`Ksa/StoreDrag.cs`). Flown gliding at 220 m/s: 5.0 m² with eleven stores, and 3.95 with ten of them gone and their racks left.
- **Its engine fades with height as a turbofan's does** (`F35BRig.Lapse`), where a rocket's thrust does not fall. The mod lowers its
  chamber pressure to a textbook turbofan's thrust for its speed and the air, lit or not. It fades faster from 14 km and
  is out by 18. No figures for the F135 are published: how fast it fades without the afterburner is set by the
  Mach 1.2 it is said to dash at, and the fading by its 50,000 ft: flown on half its fuel at full throttle it still gains speed at 15.2 km and loses it at 16. The hover loses thrust with the air alone.
- **It stops at Mach 1.6 or 630 knots**, the limits the Pentagon's testers [give for it][dote]: past them the engine eases
  off (`F35BRig.SpeedShare`), and says so once. Flown level at full throttle: 330 m/s near the sea, on 75% of its thrust, 380 m/s 4 km up, and 477 m/s
  11.5 km up, on 30%.
- **Its exhausts look like the real jet's.** The real one steers its hover with the fan, the nozzle and the roll posts
  and has no jets on its nose or wing tips, so the sixteen attitude jets have no plume, light or sound. The hover and dry
  thrust show a faint grey haze by day, seen over salt and over forest, and nothing in the dark. The real one is mostly heat shimmer,
  which no engine shows in KSA (`docs/BLOCKED-ON-KSA.md`). Above 65% throttle, the engine's 28,000 lbf dry of 43,000 with reheat, the cruise
  nozzle swaps to the afterburner's flame (`F35BRig.Reheat`).
- **A lamp in the cockpit lights the displays' colours at night**, since a texture's own glow is grey.
- **The attitude jets are placed in couples.** KSA fires every jet with leverage on the axis asked for, so one
  out of line with the centre of mass turns the jet about another axis or shoves it.
  `tools/model/checkring.py` checks it.
- **Their smallest pulse is 0.2 ms, set by the mod** (`F35B.SteadyTheJets`). KSA leaves a craft as far off its attitude as ten
  seconds of that pulse turn it, and raises any shorter than 1 ms in a definition to 1 ms, which on jets this strong was
  5.8° of roll and 2.9° of pitch: it stopped short of every bank and pull. Now it settles at 16.2° aimed at 17°.
- **The attitude jets stand in for the tail**, whose drawn surfaces move and push nothing. The cruise engine has no
  gimbal: given one, KSA steers on it alone as soon as it has a tenth of the jets' leverage, and this one had a quarter.
- **A save keeps only which engines were lit.** A jet saved hovering loads hovering, and the gear loads down.

### Where it differs from the real jet

Flown on 2026-12-27, clean. Its weight, fuel, 7 g, Mach 1.6, 630 knots, 50,000 ft, thrust at sea level and the speeds it
converts at match the published figures, and in the hover its controls do what the real one's do and let go it
[stays where it was put][letgo]. Hover fuel, roll and pitch rates, climb rate and limits with stores are not published.

| | real | ours |
| --- | --- | --- |
| Mach 0.8 to 1.2 | 16 s longer than first required ([testers][dot12]); 65 s first, by a blog | 51 s at 30,000 ft, full tanks |
| Without reheat | Mach 1.2 for a 150-mile dash ([a briefing][dash]) | Mach 1.13 at 9 km, for as long as the fuel lasts |
| Supersonic in reheat | 80 s at Mach 1.2 or 40 s at 1.3 ([Defense News][sonic]) | the screen says when that is up, and nothing breaks |
| Incidence | flown to 50° ([Lockheed][aoa50], the A) | 28° on the pull key, 50° with **Shift** |
| Pedals | point the nose aside | turn it |
| Heaviest hover | 38,850 lb, 17.6 t ([a pilot][twzhover]) | 25.6 t by the sea and 24.1 at 500 m, or it could not hover on full tanks |
| Take-off | a short run, or straight up | straight up: its tyres do not roll |

**What it gets wrong of its own:**

- **It cannot hover with all eleven stores and full tanks above a few hundred metres**: 24.2 t at 500 m sinks at 3 m/s on full
  throttle, and the screen says it is too heavy. It still converts out of that, losing 68 m.
- **Its engine cut in the hover for four seconds and relit costs 250 m**: it stays upright, falls at 33 m/s, and on full tanks has
  little push to spare to stop with.

### Stations and stores

| Station | Takes | Drawn by the jet |
| --- | --- | --- |
| Bay, inboard, each side | AIM-120C on its ejector | the bay's rack |
| Bay, outboard, each side | GBU-32, or a second AIM-120C | the bay's rack |
| Wing, inner and middle, each side | GBU-32, AIM-120C | a pylon, only while something hangs on it |
| Wing tip, each side | AIM-9X, canted 15° out | a rail, only while something hangs on it |
| Centreline | GPU-9/A gun pod | nothing; the pod has its own fairing |

- **Any store fits any station**; the table is what the real one carries. A store's own rack is hidden on every
  station but the centreline, since the jet draws one.
- **A trigger press at a shut bay opens it, and the store leaves once it is open**, 1.2 s later. The bay shuts
  2 s after the last store asked. Auto-engage waits for the doors the same way.
- **In the editor the bays stand open**, or nothing could be hung in them. KSA joins two nodes only where they face
  each other, and a store is picked up with its node facing down, as a station's is, so `Ksa/StoreCarriage.cs` turns
  a store over while it is held over a station. Where several stations are within 50 pixels of it KSA takes the
  first on the part's list and not the nearest: look from where they stand apart.
- **The radar** is the AN/APG-81 as a search set on the airframe. It feeds the craft's picture, transmits, and
  so can be homed on; **Radar silent** on its row stops both. **The EOTS** is a cued director that follows
  that picture under **Track**, and carries a laser.

| Store | From a source | Estimated |
| --- | --- | --- |
| GBU-32 | 460.5 kg, 3.04 m, 24 km ([US Navy][jdam]) | its lift and drag; 202 kg of filler is the figure usually given for a Mk 83 |
| GPU-9/A | 220 rounds ([TWZ][twzgun]), 3,300 a minute ([General Dynamics][gau]), 1,000–1,085 m/s ([Wikipedia][gau12]) | the round's 184 g, 30 g of filler and fragments |
| AIM-9X | 3.02 m, 85 kg, 90° off the nose ([Global Military][aim9x]); the 9M's motor and warhead ([US Navy][navy9x]); a motor that vanes its thrust ([US Air Force][acc9]) | 50 g, the 5 s burn, its decoy resistance, 26 km |
| AN/APG-81 | | 150 km against a fighter |

## What is left

`CHECKLIST.md` §0.3 has what was flown and what is left. With all eleven stations loaded it weighs 24 t, and
switching to forward flight costs it about 15 m of height, so begin that above 50 m. Two known flaws in the art were left: the
ragged tape under the canopy sill, and the kitten's paws, which rest about 10 cm inboard of the controls.

[canin]: https://www.codeonemagazine.com/f35_article.html?item_id=187
[dot12]: https://www.globalsecurity.org/military/library/budget/fy2012/dot-e/dod/2012f35jsf.pdf
[sonic]: https://www.defensenews.com/smr/hidden-troubles-f35/2020/05/22/the-inside-story-of-two-supersonic-flights-that-changed-how-america-operates-the-f-35/
[dash]: https://www.airandspaceforces.com/article/1112fighter/
[aoa50]: https://sldinfo.com/2012/11/the-f-35-and-high-angle-of-attack-flight-testing
[letgo]: https://sldinfo.com/2011/08/the-f-35-pilot
[updown]: https://aviationweek.com/defense/pilot-reaction-flying-f-35b
[twzhover]: https://www.twz.com/no-the-f-35b-does-not-use-afterburner-in-vertical-landing-mode
[dote]: https://www.dote.osd.mil/Portals/97/pub/reports/FY2017/dod/2017f35jsf.pdf
[gs]: https://www.flightglobal.com/pentagon-lowers-f-35-performance-bar/108424.article
[lm]: https://www.f35.com/content/dam/lockheed-martin/aero/f35/documents/FG19-00608_002%20Product%20Card%20F-35B%20media.pdf
[raf]: https://www.raf.mod.uk/aircraft/lightning/
[rr]: https://www.mylearning.rolls-royce.com/~/media/Files/R/Rolls-Royce/documents/defence/VCOMB-4202-Rolls-Royce-LiftSystem-datasheet.pdf
[lift]: https://en.wikipedia.org/wiki/Rolls-Royce_LiftSystem
[wiki]: https://en.wikipedia.org/wiki/Lockheed_Martin_F-35_Lightning_II
[ndia]: https://ndia.dtic.mil/wp-content/uploads/2010/armament/TuesdayLandmarkADougHayward.pdf
[bolt]: https://boltflight.com/f-35-internal-weapons-bay-capacity/
[l3]: https://www.l3harris.com/sites/default/files/2026-09/l3harris-ae-sell-sheet-%20lau-147-a.pdf
[marvin]: https://marvineng.com/product/f35-internal-weapons-bay-adapter/
[twz6]: https://www.twz.com/adapter-for-f-35-internal-carriage-of-six-aim-120-missiles-is-progressing
[twzgun]: https://www.twz.com/air/f-35b-and-f-35c-use-different-25mm-gun-pods-unique-to-each-variant
[avi]: https://theaviationist.com/2026/10/01/italian-f-35bs-25mm-gun-pod/
[sim]: https://worldofaviation.com/2018/08/jump-jet-flying-the-f35b-simulator/
[mb]: https://martin-baker.com/wp-content/uploads/2023/06/US16E-2026-Data-Sheet.pdf
[side]: https://commons.wikimedia.org/wiki/File:F-35B_Side.jpg
[a3v]: https://commons.wikimedia.org/wiki/File:Lockheed_Martin_F-35A_Lightning_II_3-view_drawing.png
[jdam]: https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2166820/
[gau]: https://gd-ots.com/wp-content/uploads/2024/09/400001948-GAU-22-A-2024-09-V04.pdf
[gau12]: https://en.wikipedia.org/wiki/GAU-12_Equalizer
[aim9x]: https://www.globalmilitary.net/missiles/aim-9x
[navy9x]: https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2168989/aim-9x-sidewinder-missile/
[allaero]: https://all-aero.com/2025/03/21/pratt-whitney-f135
[acc9]: https://www.acc.af.mil/About-Us/Fact-Sheets/Display/Article/199168/aim-9-sidewinder/
