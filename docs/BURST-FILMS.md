# Burst films: the nuclear cloud played back from a simulation

A nuclear cloud over a body with air is drawn from one of four simulations the mod ships, rather than from a
formula: a burst on the ground, one clear of it, and two under water. `tools/burstsim/` runs the simulation and bakes it; `Sim/BurstFilm.cs` reads a film and says which
instant of it a burst is at and how large; `Ksa/BurstVolumes.cs` puts it on the graphics card; and two compute
shaders draw it. **Settings → Display → Clouds from a simulation** switches between this and the older cloud in
`Shaders/KSArmoryCloud.comp`, which is also what draws when a film cannot be loaded.

## Why a simulation

What a formula cannot give is the folding: a fireball rolls into a ring, the ring sheds smaller rolls, and each
of those is a cauliflower head with its own lit side and shade. That is the whole look of the test films, and a
fluid simulation produces it unasked. It cannot be run while the game does — a run takes minutes — so it is run
once and played back.

## The simulation

`tools/burstsim/solver.py`: buoyant air on a 288 × 288 × 216 grid whose box grows with the cloud, solved with an
exact pressure step on the GPU. Lengths are in fireball radii and time in the root of radius over gravity, so one
run serves every yield. It carries the fumes, the soil the inrush lifts, and the heat; stratification stops the
climb and flattens the top.

Two films over dry land and the sea's surface, `BurstSurface` and `BurstAir`: a ball that clears the ground lifts
far less of it, which is a cloud of its own. Two more under water, [below](#under-water).

**A correction that leaves its range is dropped, not held at the edge.** The transport is second order by
MacCormack's correction. Held at the limit where it overshoots, it builds stairs along the grid, and a stem then
shows horizontal ribs in game. A shorter step makes that worse, not better.

**What reaches the side of the box is cut off, and shows as a square skirt.** The ring of dust the blast sends out
has to stay inside the box for as long as it is thick (`gust`, `gust_at`, `gust_wide`), and the box's edge fades in
a circle for what still gets there. Dust is measured against its own thick part, which before any has been lifted is
the layer on the ground: measured against the air above it, the thinnest film counted as solid.

To bake again (an NVIDIA card, `warp-lang`, `torch`, `scipy` and `brotli`):

```bash
python tools/burstsim/film.py surface src/KSArmory/Volumes/BurstSurface.ksfilm
python tools/burstsim/film.py air src/KSArmory/Volumes/BurstAir.ksfilm
python tools/burstsim/film.py shallow src/KSArmory/Volumes/BurstShallow.ksfilm
python tools/burstsim/film.py deep src/KSArmory/Volumes/BurstDeep.ksfilm
python tools/burstsim/film.py noise src/KSArmory/Volumes/BurstDetail.ksfilm
```

## What a film holds

32 keyframes, spaced evenly in the log of time, side by side in 3D textures compressed to blocks:

| Volume | Cells a keyframe | Holds |
| --- | --- | --- |
| density | 128 × 128 × 144 | how much cloud |
| matter | 64 × 64 × 72 | soil against fumes, and heat |
| light | 64 × 64 × 72 | how much of the sky is seen from here, and the fire's light through the cloud |
| drift | 32 × 32 × 36 | the flow against the growing box, and the distance to the nearest cloud |

The first two films and the detail noise are 26.4 MB in the archive and 123.7 MB on the card, and the two under
water, which hold no matter, 13.6 MB and exactly 100 MiB. They are not alternatives: the detail noise is shared and
the two pairs are not, so a session with a burst on land and one under water holds **227.5 MB** on the card. All five
add 40.0 MB to the archive. They are unpacked on a background thread the first time a nuclear weapon
is crewed or a burst goes off, never at startup, and uploaded as soon as that is done -- 18 ms for the dry pair,
measured in game, which on the frame of the flash would be a hitch. The water pair waits for a store set to go off at a depth, or for such a burst.

**Keyframes are joined along the drift**, not faded into each other: each is looked up where the flow took it from
or takes it to. Fading makes a cloud pulse between keyframes.

**And the share of the way between two of them is a curve through the keys, not a straight line.** The keys are
spaced in log time and a cloud decelerates, so a straight line gives each segment its own climb rate and the rate
steps down at every key. Measured on the shallow water film, that step reached 42.5% of the rate in one frame at
the 6.7 s key, and 24 to 41% across the whole of the first ten seconds, which reads as a column rising in pulses
— worst on water, where the column slows hardest early, and hidden on the dry films because their first seconds
are the analytic fireball rather than the film. `BurstFilm.Smoothed` reads a monotone cubic (Fritsch–Carlson)
through the keys' heights instead, which is continuous in the rate as well as the height and, being
shape-preserving, cannot bulge between two of them: the same crossings now step 0.0 to 2.6%. It is returned as a
*share* rather than as a height because the shader mixes the two keyframe volumes by that same number, so
smoothing the box alone would leave the field inside it stepping. The width and the drift ride that share, so
they are smooth in the height's terms rather than in their own.

## Drawing it

`KSArmoryBurstShade.comp` works out the sunlight reaching each part of each cloud, once a frame, into a coarse
volume. `KSArmoryBurst.comp` marches the view ray through the film, carves the skin with detail finer than the
film's cells, and lights it: the sun with several scatterings, the sky as baked, light off the ground, and the
fire as a black body at the temperature `BurstFilm.Kelvin` gives. The result goes into the same layer, temporal
blend and weather compositing as the older cloud.

- **An overcast is not dark.** It passes on about three tenths of the sunlight spread over the whole sky
  (`DeckPasses`). Without that a cloud under a deck is black.
- **The weather's shade is read at four heights**, because a tall cloud stands through the deck.
- **The temporal blend follows the cloud's growth.** History is reprojected as the smaller cloud it was, and the
  faster the film is changing the less of it is kept (`NewPerLogTime`). Without that a growing cloud smears.
- **The film is read a little off centre in its cell, differently for each pixel and frame** (`withinCell`). The
  history averages that into a smooth filter; read straight, the grid shows as contour lines on every lump.
- **The fire's light, its glare and the radar blackout ask the film where the cap is**
  (`NuclearClouds.CapHeight`), so the glow sits on the fireball whichever cloud is drawn.
- **The fire lights the dust it stands over**, or at night the skirt is a flat silhouette. Its glare is added
  round the ball rather than painted over it, and fades as the smoke closes (`BurstFilm.FireShows`).

What it costs, at 1280 × 720 on an RTX 3060: 1.7 ms of graphics time a frame with a 20 kt cloud across the middle
of the view and 3.6 with one filling it, against 3.8 and 4.0 for the older cloud from the same places.

The size is the measured cloud's: `BurstFilm.At` grows it from the fireball's radius to the height
`MushroomCloud.DrawnStandingTop` gives, and a cloud flattened by the stratosphere is widened by what it loses.

Its pace is `BurstFilm.UnitSeconds`, some 40% quicker than the real one: about 7 km up after 30 s and 11 after a
minute at a megaton, where Glasstone and Dolan (§2.12) give 4.8 and 8. Slower is truer and tedious.

**The cloud's whole life runs on that clock**, not on the march's: `BurstFilm.StandsSeconds` is the climb and
`Lasts` is 5.5 of them, so 0.3 kt is gone in 5.4 minutes and 50 Mt stands for 26. The march's own `LifeSeconds` is
a flat 537 s, so reaping a film on it left a 50 Mt cloud standing 3.0 of its climbs — blown away part-grown — and
a 0.3 kt one 9.1, hanging on for three and a half minutes after it had dispersed. Flown: a 0.3 kt cloud goes
between 300 and 350 s of its age, against 537 before. `BurstFilm.Fade` thins it over the last 0.6 of a climb,
squared, so it goes as a cloud disperses rather than as a light switches off.

**And on the body's pull, as the water films already did.** One unit of the clock is the root of a fireball radius
over gravity, so it stretches by `sqrt(g_Earth / g)` — 2.69x on Titan, where a dry cloud used to play at Earth's
speed over a sixth of Earth's pull.

**Thin air is judged against the body's scale height** (`MushroomCloud.ThinAirRatioFor`), not against a flat
hundredth of Earth's sea level: a mushroom needs a fireball small beside the scale height, and the ball grows as
the cube root of the thinning air, so the density it stops at goes as the cube of the ratio. On Mars that is
13.8 km rather than the 2.9 km Earth's own number claims, which is where the film gives way to the ball of debris
`Sim/DebrisShell.cs` draws.

## Tuning it

Seven numbers through the bridge's `tune` (`docs/VISUAL-TESTING.md`): `BurstSun`, `BurstSky`, `BurstFire`,
`BurstFireMost`, `BurstShadow`, `BurstWhiteness` and `BurstThickness`. `DebugView` swaps the picture for one term.

## Under water

`Sim/SeaBurst.cs` holds every law here, fitted to what was measured of the two American tests its films are of:
**Crossroads Baker**, 23 kt 27 m down in 60 m of water, and **Hardtack Wahoo**, 9 kt 150 m down in deep water. The
depth over the cube root of the yield says which film a burst plays:

| Depth, m/kt^⅓ | What comes up |
| --- | --- |
| under 4 | the surface burst: the fireball breaks through at once |
| 4 to 46 | `BurstShallow`, Baker: a hollow column of water, a crown, and the base surge it falls into |
| over 46 | `BurstDeep`, Wahoo: a white dome, plumes through it, and a lower surge |

`tools/burstsim/water.py` throws the water as parcels into the same air solver: they drag on the air, spread, fall
back and leave mist, and the mist is heavier than the air round it, which is what rolls the surge out. Its films are in
hundreds of metres and in seconds of the test's own yield, and a burst is scaled from them by gravity rather than by the
air (`SeaBurst.Size`, `Slowness`): everything here is thrown up and falls.

**A film of water has its edge softened once more than a dry one.** A surge's top slopes so little that a cell going
from solid to nothing is drawn as a flight of steps, and no reading off centre hides it.

**A surge's detail spreads evenly from the middle** (`SurgeSpread`) and not along the baked drift. The drift changes
sharply across the front, which squeezes the lumps into rings.

**The sea itself is not the film: `KSArmorySea.comp` repaints KSA's ocean from `SeaBurst.SurfaceAt`.** There are two
terms, and for a long time only the second was there — which measured, with the world paused and the burst cleared in
place, as **0.0% of the near water changed** by a megaton burst 1.6 km away.

**The hole.** The water is thrown out and the sea closes on it. Its radius is 0.4 of the wavelength, which is Baker's
measured 600 m across, and the two are one length because the hole is what sets the first wave. Its depth is that
first crest's own height at the rim, `WaveHeight(CraterRadius)` — 28.3 m for Baker against 28 m measured 300 m out —
so the hole and the train join without a second calibration. `Bowl` is its shape: one deep at the middle, level at the
rim, and 0.135 proud a root of two further out, where the water went. `CraterShows` opens and closes it over a fixed
share of a **wave period**, because the hole and the wave fall under the same gravity, so that share is the same
whatever the yield or the body. That is also what lets the shader read the clock off how far the first crest has run
(`pc.Wave.w`): the push constants are full at the 128 bytes Vulkan promises, so there is no room for a time of its own,
and deriving one from the wave is exact rather than a stand-in.

**The train.** `TrainHalfWidth` stretches in step with how far the packet has run rather than with the root of its age.
A burst raises a broad band of wavelengths at once and the long ones outrun the short, so the packet spreads with
distance; as the root of age it held about one crest however far it went, which is why the sea read as a single ring.
Baker's train is 2.1 km across two minutes on and holds seven crests by 500 s. What it does not change is the peak
height, which is `WaveHeightTimesRange`'s measured law — so a wider train shows more crests rather than more water.

**What that leaves.** The hole reaches 2.6 radii and no further, so from much over a surge away there is nothing of it
in the picture, which is right. And the yields whose waves are tall enough to read at range are the ones whose base
surge is still covering the sea when the train gets there: a megaton burst's sea is under its own surge at 200 s.

`Shaders/KSArmorySea.comp` draws the sea it disturbs, over the ocean KSA has already drawn: each ray is met with the
heaved surface, and the ocean is read from where that water lay at rest. It adds the white disc the shock lifts, the
foam where the column stood, and for a few frames the fireball's light in the water. KSA's own ocean is not touched, so
**nothing floats on the waves**, and a camera window, which draws no ocean, shows none.

- **A wave is shaded steeper than it stands.** Baker's largest at 2 km is 5 m high and 760 m long, a slope of 2%, which
  no light shows. Ripples gather on the face of a real swell; the shading stands in for that.
- **At night only the flash shows**: it comes up through the water and lights the foot of what it throws up
  (`WaterLight`), for a fifth of a second at 23 kt. After that the column is black against the stars.
- **A swell breaks only where it is steep**, near the column. Further out it runs smooth.
- **The mist behind the front** is marched with the film (`MistAlong`): a dome, then a shell, then a ring. Baker's hid
  its column for the first seconds. Only damp air gives any.

**What it does to a craft.** `GroundReflection.Sea` splits the blast. What is in the water takes the shock through it,
Cole's law, at 1,500 m/s; what is over it takes only the share of the yield that gets out, 41% at Baker's depth and
about 1% at a dome's; and a hull at the waterline takes the worse of the two. A conventional charge under water is still
judged as though in air. The flash does not reach out of the water, and a tenth of the fallout comes down with the
surge.
