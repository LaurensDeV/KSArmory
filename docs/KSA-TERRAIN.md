# Where KSA thinks the ground is

Everything below comes from the decompiled corpus at `../ksa-game-assemblies` against build
**2026.8.22.5348**, its line citations re-pointed at **2026.10.19.5638**, from the shipped `Content/Core/Astronomicals.xml`, and from measurements taken
directly off the shipped `Earth_Height.ktx2`. Nothing here has been flown. The measurements were
taken against 2026.8.19.5261 and still stand: they are sampled well inside a face, and the only
sampling change since is in the seam branch.

> **2026.11.16.5901 changed the terrain modifiers' input** (`ProceduralModifiersRenderData.ModifierInputData`):
> a `double3` direction where it took a `float3` position, and the modifier curves read through
> `EvaluateLutGrad`. Heights from erosion, dunes and detail may have moved, and the float staircase below
> may be smaller. Neither has been measured on 5901; `TerrainStaircaseTests` and a flown height are the check.

**Why it matters.** One metre of disagreement about where the surface is costs `cot γ` metres of
ground at an arrival angle `γ`: **9.3 m** at the six-to-seven degrees this file was written against,
11.1 m at five and 2.7 m at twenty (`SurfaceAgreementTests.AMetreOfHeightIsCotangentMetresOfGround`).
The mod now arrives far steeper — 32° at 6,181 km, `docs/ARRIVAL-ANGLE.md` — so the "ground at six
degrees" figures below overstate today's cost about sixfold; the surface facts under them stand.

Three things in this mod sample the surface and they have to agree:

| | call | surface |
| --- | --- | --- |
| `Ksa/GroundTest.cs` | `GetTerrainHeightFromDirCce(dir, accurate: true)` | where the round stops |
| `IcbmComputer.TerrainRadiusAt` | `GetTerrainHeightFromDirCcf(dir, accurate: true)` | what the prediction flies against |
| `IcbmComputer.SurfacePointEcl` | `GetTerrainHeightFromDirCcf(dir, accurate: true)` | where the aim point is placed |

Two use `Ccf` and one uses `Cce`. **That is correct** — see [Cce against Ccf](#cce-against-ccf).
All three clamp to the waterline; see [The sea](#the-sea-all-three-clamp-to-it) for why that matters
more than it sounds.

## The field itself

`Celestial.GetTerrainHeightFromDirCcf` (`Celestial.cs:781`) is the only height query in the engine.
Every other entry point funnels into it: `…FromDirCce` (`:769`) and `…FromDirCci` (`:775`) rotate the
direction into `Ccf` and call it; `GetSurfacePositionEclFromDirCce` (`:759`) calls it and multiplies
out to a position.

It is a **cubemap lookup plus a procedural stack**:

```csharp
if (!HasTerrainHeightmap) return 0.0;
double num2 = MathEx.Lerp(a: HeightReference.Minimum, b: HeightReference.Maximum,
                          t: accurate ? SampleHeightBicubic(...) : SampleHeightMapBilinear(...));
if (NormalReference is null || !NormalReference.TextureAsset?.Texture.IsCubemap) return num2;
...
if (BiomeMaterials?.NumBiomeMaterials is not > 0) return num2;
... for each terrain modifier ...
    if (accurate) modifierReference.Evaluate(..., ref heightKm, ref gradient);
return heightKm;
```

For Earth (`Astronomicals.xml:522`):

| | |
| --- | --- |
| height map | `Earth_Height.ktx2`, **4096 × 4096 per face**, 6 faces, `R16_UNORM`, 13 mips, uncompressed (268 MB) |
| range | `Minimum Km="-10.930"`, `Maximum Km="8.631"` — `DistanceReference` multiplies `Km` by 1000, so **metres** |
| modifiers | eleven: **Erosion** (amplitude **1000 m**, 7 octaves), four **TilingDetail** (**1900**, **1500**, **1400**, **225 m**), **Dunes** (**1500 m**) and five zero-amplitude **Decal**, one per launch site |
| biomes | seven, with a `<BiomeMaterials>` block — so the modifier loop **does** run on Earth |
| ocean | `<Level Km="0"/>` |

**A launch site is a levelled disc, not terrain.** A zero-amplitude `Decal` with `Additive="false"`
reduces to `heightKm = lerp(heightKm, AltitudeOffset, mask)`, so within its `Radius` — 275 m at
every shipped site — the field answers a fixed altitude smoothed to the rim rather than whatever
the cubemap and the noise say. Something aimed at a pad is therefore aimed at flat ground, and the
static object standing on it is a separate question; see `docs/BLOCKED-ON-KSA.md`.

### Resolution

A cube face is a gnomonic projection of a 90° quadrant, so texel spacing on the ground is not
uniform. On Earth (`MeanRadius` 6,371 km, 4096 texels across a face):

| | ground spacing |
| --- | --- |
| face centre | **3,111 m** |
| face edge midpoint | 1,556 m and 2,200 m on the two axes |
| face corner | **1,466 m** |

So the *base* field is a 1.5–3.1 km grid. Everything finer than that on Earth comes from the
procedural modifiers — which are analytic, but **not** unlimited in resolution: they are evaluated
on a direction packed to `float3`, which is a floor of about a third of a metre of ground. See
[The modifiers run in single precision](#the-modifiers-run-in-single-precision) for that and
[Where the detail actually comes from](#where-the-detail-actually-comes-from) for what fills the
scales in between.

### Quantisation

`R16_UNORM` over a 19,561 m declared range is **0.2985 m per level**. That is the floor under any
answer this field can give, and at a six-degree arrival it is **3.40 m of ground** —
`SurfaceAgreementTests.TheHeightFieldsOwnQuantumIsMetresOfGroundAndNoMore`. The procedural
modifiers are continuous and add on top, so the *returned* height is not quantised; the base term is.

### The modifiers run in single precision

**The base bicubic is `double` end to end; the procedural stack on top of it is not.** On a body with
a normal cubemap *and* biome materials — Earth has both — `GetTerrainHeightFromDirCcf` packs the
direction down before the modifier loop:

```csharp
float3 float6 = float3.Pack(in vector);        // Celestial.cs:824
float heightKm = (float)num2;                  // Celestial.cs:833
modData = new ... { Position = float6, TextureNormal = float6, ... };
```

`float3.Pack(in double3)` defaults to a plain cast, so the direction every modifier is evaluated at
is a single-precision unit vector. Its neighbours are `2^-24` to `2^-23` apart, which on Earth is
**0.38 m to 0.76 m of ground**; measured by walking a great circle and counting distinct packed
directions, the tread is **0.31 m** and the worst displacement over 20,000 random directions is
**0.307 m** (`KineticFloorTests.TheProceduralTerrainIsEvaluatedOnAFloatDirection`).

So below about a third of a metre the modifier stack answers with one value: **the surface is a
staircase.** It is deterministic and identical for every caller, so it biases nothing — the round,
the prediction and the aim point all read the same treads. What it does is put a floor under how
finely the surface can be asked about at all.

**It biases nothing and it still scatters**, because two callers do not ask at the same place. The
round brackets its ground crossing across one sub-step — 5.5 m of track at 1 ms and 5,500 m/s — and
`ImpactPredictor` refines its own to under a metre, so the two resolve onto *different treads* of the
same staircase. Measured headlessly (`TerrainStaircaseTests`), the packing multiplies the walk's
scatter by **1.1x to 1.6x** across the slopes actually under the target. `docs/ACCURACY-PLAN.md` 3eh. The base term is unaffected: `SampleHeightBicubic` is
`double` throughout and its texel samples are exact 16-bit integers.

A body with no normal map returns before any of this, in `double`.

### Where the detail actually comes from

Between the base grid and that staircase there are two mechanisms and one gap, all on Earth:

| scale | what shapes it |
| --- | --- |
| coarser than **3,111 m** | the base cubemap, Catmull-Rom |
| 3,111 m down to **166 m** | `EarthErosion` — 7 octaves, lacunarity 2, gain 0.5, sampled at `direction x 600 x 2^i`, so 10.6 km down to 166 m of wavelength at 500 m down to 7.8 m of amplitude |
| 166 m down to **7-19 m** | the four `TilingDetail` modifiers — each a 4096-square `R16` texture whose UV is `direction x Frequency`, giving 7.4 m/texel (Alpine, f=209) to 20.5 m/texel (Desert Mountains, f=76) |
| **10 m down to 0.38 m** | nothing: a bilinear ramp between two detail texels, which is locally a tilted plane |
| below **0.38 m** | the float staircase above |

Each erosion octave carries an undamped slope of up to **0.30** — amplitude halves as frequency
doubles, so every octave contributes the same. What survives is that times the biome weight, times a
gradient-falloff power of the angle between the texture and surface normals, times `1 - |dot|` of
those two again, all near zero over flat ground. **The product is unmeasured here**; only the
geometry is.

`docs/KINETIC-FLOOR.md` has what all of this is worth to a round trying to land on a point.

### Interpolation

- `accurate: false` → `SampleHeightMapBilinear(TextureReference, double3)` (`Celestial.cs:1017`).
  Four texels, `-0.5` texel offset, and a proper cross-face wrap through `GetAdjacentFaceUv` for taps
  that fall off the edge.
- `accurate: true` → `SampleHeightBicubic(TextureAsset, direction, lod: 0)` (`Celestial.cs:1469`).
  Catmull-Rom over a 4×4 texel neighbourhood, each tap a point fetch through `SampleCubeFacePointR`,
  seams handled by re-deriving the direction and re-projecting. `lod` is a parameter and is always
  passed 0 — there is no exposed way to ask for a coarser one, and `SampleCubemapFaceSingleChannel`
  reads mip 0 regardless, so a non-zero `lod` would be a latent bug rather than a feature.

  **The seam branch changed in 2026.8.22.5348**, and only that branch — a tap landing off its face
  is now unfolded through `UnfoldCubeFaceUv` and point-fetched, where it used to be a bilinear
  blend of four `FetchTexelSeamlessR` taps taken at a `-0.5` texel offset. So a height within a
  face is the same number it was, and one within two texels of a cube edge is not.

The two face-selection routines are written twice — `DirectionToCubemap` (`:1357`) for the bicubic
path and an inlined copy inside the bilinear one — and they **agree**, face for face and axis for
axis. Checked term by term.

**Measured disagreement between them** on the shipped Earth cubemap, 199,154 directions drawn
uniformly on the sphere, sampled well inside a face so the seam paths never differ:

| | height | ground at six degrees |
| --- | --- | --- |
| mean | 4.21 m | 39 m |
| median | 1.21 m | 11 m |
| 99th percentile | 44.0 m | 410 m |
| max | **186 m** | **1.73 km** |

Above sea level only, the numbers are much the same (mean 4.37 m, max 167 m). **And that is the
interpolation alone.** `accurate: false` *also* skips every `Evaluate` call in the modifier loop, so
on Earth it drops erosion, tiling detail, dunes and the launch-site decals entirely — the last of
which means a coarse sample at a pad answers with the *unlevelled* terrain. Their declared
amplitudes total several kilometres; what any one direction actually loses is that scaled by biome
weight, by the noise value and by the slope factors inside `Evaluate`, so the real figure is
unmeasured here and somewhere between hundreds of metres and kilometres of height where those
biomes apply. Either way it dwarfs the interpolation term, and on a shallow arrival it is tens of
kilometres of ground.

### `accurate: false` is not as cheap as it looks

The early returns are before `SampleNormalMap`, not before the loop. On a body that has a normal
cubemap **and** biome materials — Earth does — `accurate: false` still pays for the normal-map
bilinear fetch, the tangent frame, the biome ID and control samples, and one LUT evaluation per
modifier. All it saves is the bicubic (16 taps against 4) and the modifier `Evaluate` bodies, which
for Earth's erosion is seven octaves of gradient noise. That is the expensive part, so the saving is
real — but a body with no normal map returns after the interpolation and the two paths then differ
only by 12 texel fetches.

`Ksa/TerrainHeights.cs` is the mod's only `accurate: false` caller — the radar's horizon mask, asked
tens of times per contact per scan. KSA's own `TerrainImpactFinder` makes the same choice for the
same reason (`TerrainImpactFinder.cs:60`).

## Is `accurate: true` the surface the game itself uses?

**For physics, yes — the identical call.**

- `PhysicsEnvironment.RecomputePositionalValues` (`PhysicsEnvironment.cs:107`) sets
  `TerrainRadius` through `TerrainRadiusCache.ComputeRadiusCcf`, which is
  `MeanRadius + GetTerrainHeightFromDirCcf(dir)`, default `accurate: true`, re-sampled once the
  direction has moved 0.25 m of arc (`TerrainRadiusCache.cs`).
- `TerrainPatch.GetTerrainRadiusCcf` (`TerrainPatch.cs:515`) does the same through the same cache, at
  an arc set by the patch's resolution, and
  `GetTerrainVertexCcf` places every vertex of the collision patch on it. The patch grid step is
  **2 m** (`grid.EnsureBasis(…, 2.0)`, `TerrainPatch.cs:141`), so the surface a craft rests on is a
  2 m triangulation of exactly the field the mod samples continuously. Against the finest erosion
  octave above, the chord error of that triangulation is of order **a centimetre**.

So a landed craft and a round that stops on `GroundTest`'s answer are standing on the same surface.
There is no separate collision height field.

**For rendering, the same field through a second implementation.** The terrain mesh is displaced in
`Content/Core/Shaders/Planet/TerrainMesh/PrepareModifiers.comp`, which reads the same cubemap with
`SampleHeightmapBicubicTrilinear(planetHeightMap, …, mipLevel)` — bicubic like the CPU, but at a
**mip level derived from the vertex spacing**, and then runs the same modifier set in
`ProceduralModifiersLibrary/ProceduralModifiers.comp`. Two consequences:

- Where the mesh is coarse — far from the camera — the drawn surface is a filtered, smoother version
  of what the CPU reports. Close up the mip goes to zero and the two converge.
- The modifiers are implemented twice, in C# and in GLSL. They are the same functions with the same
  parameters, but they are not the same code and nothing enforces that they stay in step.

- **Near the camera each ground material is raised or lowered by its own texture, and the CPU never hears of
  it.** With `terrainTessellation` on, `Shaders/Planet/PlanetTessEvaluation.tese` moves each vertex along the
  normal by `(texture - 0.5) * DisplacementScale`, in full to 37.5 m from the camera and not at all past 49 m
  (`PlanetRenderer._tessellationRange`, 50 m). Earth's level materials go up to 0.25, so the drawn ground stands up to 12.5 cm
  either side of the one things rest on; its slopes go to 0.6, 30 cm. A thin thing lying on the ground shows it:
  a thrown muzzle cover 19 cm across stands off gravel and is lost under grass, and lies flush on a pad.

The practical rule: **the CPU `accurate: true` answer is authoritative for where things happen, and
the GPU is a separate rendering of it.** A warhead that bursts where `GroundTest` says will not be
visibly floating, because the physics agrees; how far above or below the drawn mesh it is at a given
camera distance is a rendering question, and only something thin and lying still shows the answer.

## Cce against Ccf

**Not a bug. The mixed use is correct, and the two entry points are not interchangeable.**

| frame | what it is |
| --- | --- |
| `Ccf` | body-**f**ixed. Rotates with the planet. `+Z` is the spin axis. |
| `Cci` | body-centred **i**nertial. Same origin, does not rotate. |
| `Cce` | body-centred, **e**cliptic axes. Same origin, ecliptic orientation, so a *direction* in `Cce` is the same direction in `Ecl`. |

`GetTerrainHeightFromDirCce` (`Celestial.cs:769`) is one line plus a delegation:

```csharp
double3 positionDirCcf = positionDirCce.Transform(GetCcf2Cce().Inverse());
return GetTerrainHeightFromDirCcf(positionDirCcf, accurate);
```

So the `Cce` entry point applies the body's rotation *for you*. That is exactly what `GroundTest`
needs, because it starts from `unit(positionEcl − centreEcl)` — an ecliptic direction with no
rotation taken out. `TerrainRadiusAt` and `SurfacePointEcl` already hold body-fixed directions (one
from `GetCci2Ccf()`, one from `GetDirCcfFromLatLon`), so they use the `Ccf` entry point and must.
Passing either direction to the other entry point would rotate it by the planet's current phase —
the full 465 m/s × (time since epoch) error the question was worried about — but nothing here does.

The rotations all come from one per-frame snapshot and cannot drift against each other:
`UpdatePerFrameData` (`:591`) sets `_ccf2Cci = GetCcf2Cci(Orbit.StateVectors.StateTime)` and
`_ccf2Cce = _ccf2Cci * _cci2Cce`, and `Universe` calls it once per frame after applying the step
(`Universe.cs:1948`). `GetCci2Ccf()` and `GetCcf2Cce()` are both derived from that same `_ccf2Cci`,
so the `Cce` path and the `Ccf` path are in phase by construction.

## The round trip is exact

`SurfacePointEcl` places the aim at

```
dirCcf(lat, lon) · (MeanRadius + h(dirCcf)) · Ccf2Cce + bodyEcl
```

and `GroundTest` recovers `unit(pos − bodyEcl)` = the same `Ccf` direction after
`Cce2Ccf`, so it reads the same `h`. `Celestial.GetDirCcfFromLatLon` (`:664`) and
`GetLatitudeFromCcf`/`GetLongitudeFromCcf` (`:699`, `:732`) are exact inverses —
`(cos φ cos λ, cos φ sin λ, sin φ)` against `asin(z)` and `atan2(y, x)` — and both sides use the same
cached `_ccf2Cce`, so the trip closes to floating-point.

Nothing rounds the stored value. `Sim/AimSite.cs` holds `double` latitude and longitude;
`Describe()` formats to three places for display only. Worth keeping in mind that it is *display*
only, because 0.001° of latitude is **111 m** of ground — a designation typed to three places rather
than picked would carry that.

## The sea: all three clamp to it

**All three route the height field through `GroundSurface.Height`**, so the surface the round stops
on, the surface the prediction flies to and the surface the aim point sits on are one surface over
water as well as over land.

```csharp
// Ksa/GroundTest.cs
if (nearest.GetOceanReference() is { } sea && sea.Density > 0.0) { hasSea = true; seaLevel = sea.Level; }
height = GroundSurface.Height(height, seaLevel, hasSea);

// Ksa/Icbm/IcbmComputer.cs -- SurfaceHeight, called by TerrainRadiusAt and by SurfacePointEcl
return body.GetOceanReference() is { } sea && sea.Density > 0.0
           ? GroundSurface.Height(terrainHeight, sea.Level, hasSea: true)
           : terrainHeight;
```

The height field answers with **terrain**, which under an ocean is the seabed, so without the clamp a
contact-fused round falls through the waterline and bursts on the bottom while the prediction of it
agrees and reports zero miss. `SurfaceAgreementTests` is what holds the three together, and the
numbers below are what the disagreement was worth when there was one.

**What it would be worth.** Measured over all 100,663,296 texels of `Earth_Height.ktx2`:

| | |
| --- | --- |
| below the waterline | **71.2%** of the surface |
| mean depth | 3,776 m |
| median depth | 4,180 m |
| deepest | 10,930 m |

At the flown arrival angle,
`SurfaceAgreementTests.ThePredictionFliesToTheSeabedAndTheRoundStopsOnTheSeaAboveIt` measures the
mean depth as **35.0 km of ground**. The median is worse. The deepest trench is about 100 km.

Two shapes it takes, and both are what the clamp exists to stop:

- **An aim point over water** placed on the seabed is a point no round can reach. A prediction that
  agrees with it makes `AimCorrection` converge and report zero while the warheads splash tens of
  kilometres short — the same failure mode `docs/ICBM-GUIDANCE.md` records for drag, *a correction
  loop can only remove what its observer can see*, with a different blind spot.
- **A coastal target approached from the sea.** The last few kilometres of a six-degree arrival are
  only hundreds of metres up, so where the arc crosses the waterline short of the shore the round
  bursts on the sea and an unclamped prediction carries on to the seabed tens of kilometres inland.

Over dry land the terrain is above the waterline and the clamp is a no-op either way, which is why a
purely inland shot never showed it.

**One residual, and it is small.** KSA's own physics uses `OceanRenderer.GetOceanHeightAtPositionCcf`,
the *displaced wave* surface, not the flat level (`PhysicsEnvironment.cs:136`). The mod uses
`OceanReference.Level` on all three paths, so they agree with each other and not with the engine.
Waves are metres, which is tens of metres of ground here — below the noise, and the reason the mod's
surface and KSA's will never agree exactly.

## Is there anything more exact?

**No.** `accurate: true` is the most exact surface query a mod can reach. Everything else in the
engine either calls it or is coarser:

| | |
| --- | --- |
| `GetTerrainHeightFromDir{Ccf,Cce,Cci}(dir, accurate: true)` | the field itself, bicubic at mip 0 plus every modifier. **This is the ceiling.** |
| `GetSurfacePositionEclFromDirCce(dir, accurate)` | the same call, returned as a position |
| `Celestial.SampleHeightMapBilinear(TextureReference, double3)` | `public static`, raw base texture, no modifiers — strictly coarser |
| `Celestial.SampleCubemapFaceSingleChannel(asset, texel, face)` | `public static`, one raw texel |
| `TerrainImpactFinder.TryFind(body, trajectory, …)` | `public static`, does the crossing bisection for you — but samples `accurate: false` internally, so it is coarser than `Sim/ImpactPredictor.cs` already is. 24 bisection iterations plus a coarse march. |
| `TerrainPatch` / the physics collision mesh | its public entry points want a `ReadOnlyPhysicsStates` ref struct a mod cannot construct, and its vertices come from `accurate: true` anyway |
| `KSA.Rendering.BoundingVolumeHierarchy` | a builder for the raytracing acceleration structure, not a query API; its terrain triangles come from the same call (`:646`) |

There is **no raycast**, no collider query, and no higher LOD. The cost of the exact call is roughly
16 texel fetches for the bicubic plus the normal, biome and LUT work plus the modifier evaluation —
for Earth, seven octaves of gradient noise and four texture-driven detail lookups. `ImpactPredictor`
already only asks near the surface (`SurfaceUnder` returns the mean sphere above
`SurfaceRadius + 12 km`), which is what makes it affordable.

## Two smaller things worth knowing

**`MaxTerrainHeightApprox` is a sample, not a bound.**
Since 2026.12.7.6067 it lives on `Celestial.Terrain` (`CelestialTerrain.UpdateApproxTerrainAltitudes`),
and on a body with terrain modifiers it is computed when `SetupModifierRenderData` builds them, so it
now includes erosion, dunes and detail and is zero before that. It takes the highest of **4,096**
Fibonacci-spiral directions, refines the sixteen highest and the height map's own brightest texels
by a beam search, and keeps the largest. That is still a maximum over places it looked, so it can
undershoot; how far on 6067 has not been measured. Before 6067 it was computed in the constructor,
without the modifiers, from 16,384 directions, and returned **~5,692 m** on Earth where the base
field alone reaches **8,011 m** (the template declares 8,631).
`Celestial.MaxTerrainRadius` (`Astronomical.MaxTerrainRadius` before 6067) is
`MeanRadius + HeightReference.Maximum` — a hard bound on the base texture that does not bound the
modifiers standing on top of it. The mod's terrain-mask ceiling (`KsaWorld.MaxTerrainHeightMetres`)
therefore takes `MaxTerrainRadius` plus 8,000 m of headroom over the modifiers' declared amplitudes,
7,525 m on Earth, and falls back to `MaxTerrainHeightApprox` only where that cannot be read.
`KsaWorld.ArrivalCeilingRadius` still takes `MaxTerrainHeightApprox`, as the larger of it and the
air's height.

**The round samples the ground once a frame and holds it across every sub-step**, unless it sets
`ResampleGroundNearImpact` (a reentry vehicle does, under `IcbmConfig.ResampleGroundAtImpact`; see
CLAUDE.md "Not done"). `Sim/Slug.cs` calls `Ground.TryGround` before the sub-step loop by design — the sample is the expensive call, and
`IGroundTest` answers as a centre and a radius precisely so the sub-steps cost a subtraction. The
consequence on a shallow arrival is that the round stops on the surface as it was up to one frame of
ground track behind: with slope `s` and arrival angle `γ`, the error is about `s·Δ / (tan γ + s)`
where `Δ` is the ground track covered in a frame. At an impact speed near 1.8 km/s and 60 fps that is
30 m of track — about 9 m of stopping error on a 5% slope — and it grows in proportion to the step,
so it is one more thing that gets worse under timewarp. `Sim/ImpactPredictor.cs` re-samples every
integration step, which is **not** the same as sampling finely: its terminal step is sized for drag
rather than for clearance, so at a 7 degree arrival it asks every **826 m** of ground track against
the round's ~55 m. The prediction is fifteen times coarser than the thing it predicts;
`docs/ACCURACY-PLAN.md` 3z priced that as the long-range miss and 3ab refuted it headlessly.
