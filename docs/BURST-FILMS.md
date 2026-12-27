# Burst films: the nuclear cloud played back from a simulation

A nuclear cloud over a body with air is drawn from one of two simulations the mod ships, rather than from a
formula. `tools/burstsim/` runs the simulation and bakes it; `Sim/BurstFilm.cs` reads a film and says which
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

Two films, `BurstSurface` and `BurstAir`: a ball that clears the ground lifts far less of it, which is a cloud of
its own.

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

The two films and the detail noise are about 26.5 MB in the archive and 124 MB on the card. They are unpacked on a
background thread the first time a nuclear weapon is crewed or a burst goes off, never at startup, and uploaded as
soon as that is done: 21 ms, which on the frame of the flash would be a hitch.

**Keyframes are joined along the drift**, not faded into each other: each is looked up where the flow took it from
or takes it to. Fading makes a cloud pulse between keyframes.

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

## Tuning it

Seven numbers through the bridge's `tune` (`docs/VISUAL-TESTING.md`): `BurstSun`, `BurstSky`, `BurstFire`,
`BurstFireMost`, `BurstShadow`, `BurstWhiteness` and `BurstThickness`. `DebugView` swaps the picture for one term.
