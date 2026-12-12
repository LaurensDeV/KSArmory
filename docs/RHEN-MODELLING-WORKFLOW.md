# Rhen's modelling workflow, as a reference

**Not this repository's procedure.** `.claude/skills/ksa-blender/SKILL.md` is, and wins wherever the
two disagree. Below the line is Rhen's write-up of how his agent models, unwraps and bakes for
Rhen's Procedural Aeronautics, kept verbatim as it was shared in December 2026. What carried over is
in the skill; this file holds the reasoning and the parts kept for later.

**Do not follow these parts here:**

- **Background Blender for heavy work (§1, last bullet).** Art here is built in the owner's live
  session, one bake pass per MCP call (`CLAUDE.md`, *3D model pipeline*).
- **Sign-off on the detailed model, then straight to unwrap (§11).** Here the owner signs off the
  geometry that is unwrapped and shipped, since nothing past that point can change it cheaply.
- **Measure the share used, then repack with UVPackmaster (§6).** UVPackmaster is not installed, and
  Mallikas's unwraps (the Mk 42, the M197) are never repacked whatever a share reads.
- **Fill unbaked texels from their nearest neighbour, coverage drawn from the UVs (§5, §10).** That
  left a stain here; bake over a key colour and run `tools/model/dilate-atlas.py` instead.
- **Its exporter advice (§10) without the export contract.** Node names equal to mesh names, no node
  transforms, `_VM` twins and `_ColPrim_` colliders are in the skill; a `.glb` built from this file
  alone loads invisible.

**Kept for later, not adopted:** the high-to-low bake (§4, §5 cages and ray reach, §12 coverage pass).
No part here bakes a normal map from a detailed source yet. Before one does, find out whether KSA's
tangents match the MikkTSpace frame Blender bakes in: our notes say KSA builds them from UV
derivatives, and this file assumes otherwise.

**Does not apply:** run-time generated meshes (§2, the generator half of §6), STEP and CAD (§13),
clothing patterns, organic rock materials, KTX2 decoding.

---

# Modelling, UV and baking workflow for an AI agent

How Rhen has his agent build game-ready models: the working habits, the high-to-low bake, the UV rules,
the hybrid of generated and hand-made meshes, and the traps already paid for. Worked out on the Kitten
Space Agency mod Rhen's Procedural Aeronautics (landing gear, fairings, cockpits, cabin modules, jet
engines), November 2026. The rules are general. The numbers are that project's and are given as
examples.

**How to use this file.** Put it where your agent reads its standing instructions (a `CLAUDE.md`, or a
docs file the `CLAUDE.md` points to with "read this when modelling work is underway"). It is written
to the agent. "The owner" means the person the agent works for, whose scene and models they are.
Lines in quotes marked "Rhen" are his own words from that project.

**Worked examples** are public in https://github.com/Rhen150/RhensProceduralAeronautics:
`docs/parts/13_bake_detail.md` (baking generated gear), `docs/parts/21_shell_structure.md` (hand-made
fairings, doors, frames, the bake, a stock survey), `docs/parts/22_cockpits.md`, `blender/bake_coverage.py`
(the bake coverage pass, section 12), `blender/cockpit_cage.py` (section 13), `blender/uv_cockpits.py`,
`blender/bake_cockpits.py`, `tools/fill_bake_holes.py`.

---

## 1. Working with the owner in Blender

- **Work in the owner's open Blender over the Blender MCP.** Do not launch new windows for review:
  Rhen, "can you use MCP so i can see live updates instead of having to open the file over and over?"
- **Check which Blender the MCP is talking to before changing anything.** Several instances may be
  open, and the MCP talks to whichever holds its port, not necessarily the window the owner means.
  The MCP's own "file path" summary has reported the wrong file. Trust, in this order: the OS's list
  of Blender windows and their titles, then over the MCP `bpy.data.filepath`, `os.getpid()` and
  `bpy.app.background`, and check that the process id matches. A window screenshot that comes back
  all black is a tell that the MCP's instance has no visible window.
- **When the owner says something is in the file and the saved file lacks it, ask the live session
  over the MCP** before calling it missing. Unsaved work lives only in the open editor.
- **Check `bpy.context.mode == 'OBJECT'` before every MCP call that changes anything.** If the owner
  is in Edit Mode on a mesh, Blender keeps its own edit copy and writes it back over the script's
  change when they leave Edit Mode: the change silently reverts. If the owner is in Edit Mode in that
  window, run nothing there.
- **Finish every changing script with `bpy.ops.ed.undo_push(message="...")`**, and check the result
  in a separate MCP call. Data made through `bpy.data.*.new` makes no undo step, so the owner's next
  Ctrl+Z throws away everything the script made while keeping what operators did. If the owner does
  not see something just made, check whether it still exists before suspecting visibility.
- **Back up before a batch of changes.** Copy the .blend beside itself with a dated name. The file is
  often dirty with the owner's own edits: never revert it.
- **Never reshape or rebuild the owner's hand-made meshes.** Moving one a few centimetres is acceptable
  when the owner suggests it. Reshaping is the owner's call: ask, with options.
- **Do not move the owner's lights, parts or aims on your own.** They are placed with intent (a shroud
  that keeps light off a crew window, an angle chosen for a reason). If geometry looks as if it will
  interfere, say so and ask.
- **When the owner names one of his models by an object in his file, he means that model as it
  stands**: its shell, its doors, its materials, its size relations. Use it whole first, and show it.
  A changed copy of part of it (the mechanism without its shell, re-proportioned, in plain grey) is a
  different thing however well it is reasoned, and he will ask where his model went. If the whole
  thing does not suit the place, show it whole anyway, say what its shape decides, and put the changed
  version beside it as an alternative.
- **Keep the scene current.** Everything made, including things baked or built in a background
  Blender, is appended into the open scene in the same turn, in a named collection, then saved. A
  preview that lives only in a temp folder does not count.
- **Visible means visible.** A collection with its eye off reads as "not in the scene". When new
  versions replace old ones, show the new and hide the old so they do not sit on top of each other.
- **Open every new image as soon as it exists**, under a new file name each time (`_v2`, `_v3`): a
  viewer keeps showing the old picture for a reused name. Hold back while a game is running. Several
  results go in one labelled overview.
- **Look through the owner's eyes.** When the owner makes a camera pointing at a problem, render from
  that camera (a throwaway scene, the objects linked in, removed afterwards) before theorising.
- **Visual choices are the owner's.** Colours, how flat a baked frame may look, whether a seam shows,
  which of two renders is better: render the candidates, measure what can be measured, put them side
  by side, give the path and a recommendation, and ask. An agent's eye for a picture is not reliable
  enough to settle a look on its own; say what the numbers show and what they cannot.
- **Heavy work runs in a background Blender** on a copy of the file (`blender -b <copy> --python
  script.py -- args`), never in the owner's window: unwrapping switches modes and a bake or a search
  holds the window for minutes. The live build only places what the background run found.

Running a script in the live session:

```python
p = r"<full path>\tool.py"
g = {"__name__": "__main__", "ARGS": ["asm_nose"]}
exec(compile(open(p, encoding="utf-8").read(), p, "exec"), g)
result = {"report": str(g["RESULT"])}      # result must be a dict
```

A script run this way has no `__file__`: take its own path from `sys._getframe().f_code.co_filename`.
Never hardcode a user path in a script that will be committed.

**A question of looks is settled on the cheapest thing that shows it**, not by re-running the
pipeline. Rhen, on cockpit windows: work on "just the highpoly and the window pattern without redoing
the whole thing every time". Draw the options flat first, a dozen at a time, beside any example the
owner has made, and only then put the chosen ones on the model. When the owner gives an example, say
what it does differently and work from that; do not copy it.

---

## 2. The hybrid workflow

Three sources of geometry, each with its own rules:

| Source | Example | Who owns the shape | UVs and packing |
| --- | --- | --- | --- |
| Generator code | the landing gear (C#) | the code | the code's own, deterministic |
| Hand-made mesh | the owner's fairing shells | the owner | free: unwrap and pack in Blender |
| Scripted on top of hand-made | doors, hinges, frames, seals | the script | free |

- **Generated parts are built twice by one generator**: a *bake source* (every bolt, groove, line and
  clamp as geometry) and a *game mesh* (fewer sides, small hardware simplified or left out). A single
  switch (`Lod.Bake` / `Lod.Game`) decides, read by every helper.
- **Anything the game builds at run time must get its UVs from the same code.** The game regenerates
  the mesh at whatever size the player picks, so the layout cannot come from a Blender add-on. Fix the
  generator's unwrap and packer instead.
- **Counts must not depend on size.** Segment counts, chart cuts and vertex order are functions of the
  detail level only, so one bake serves every size of a preset. A test compares two sizes.
- **Hand-made meshes are static**, exported from Blender, so UVPackmaster and hand-style unwrap rules
  are free to use.
- **Scripted structure is rebuilt, never hand-patched**: change the script, rerun it at the frame where
  doors are shut, then rebake.
- **Reuse a baked asset by naming its material, not by baking it again**: the game meshes keep their
  texture coordinates, the part names the existing material, and only what is new is baked.

---

## 3. Triangle and texture budgets

- **Measure the stock game before choosing a target.** Stock KSA: a typical part about 300 triangles,
  the heaviest ordinary part about 7,500, the whole stock landing leg 2,800. Read the game's mesh files
  directly (glTF: JSON chunk plus binary, numpy is enough).
- **Compare like with like.** The scene may hold bake sources. The game mesh is what counts. An early
  comparison quoted the detailed model's triangles as if they were the game's.
- **Where the weight hides**: not in bolts. It was in round things (lug ends, bearing balls, turned
  bosses at 450 to 640 triangles each) and in faces nobody can see.
- **Do not go too low.** Rhen: "most of our savings will come from baking our highpoly details into a
  lowpoly version", and "modern games can handle geometry so again don't make it too lowpoly". Aim for
  the top of the stock range, not minimal.
- **Textures stay small.** 2048 is the largest sheet; 350 px per metre is stock KSA's density
  (measured over the stock atlases: most about 350, large round parts 160 to 250, close-up parts such
  as hatches 450 to 760). Rhen: "texture size should be quite limited, 2k at max but these are not
  high end photorealistic shots". Do not raise texture size to rescue fine baked detail; raise it with
  the owner instead.

Results reached: nose gear 71,000 triangles (bake source) to 17,000 (game). Fairings 53,000 to 27,000,
and 210,000 to 40,000 with the frames baked into the skin.

---

## 4. Making the low-poly

What to cut, in order of payoff:

1. **Fewer sides on round shapes**, by a fixed table from the bake level's count. Keep the largest
   circles (tyres, rims) rounder: their outline is what the eye reads. The normal map carries
   roundness, the silhouette does not.
2. **Faces nobody can see**: the underside of a flange lying on a skin, the inside of a wheel half, a
   bore, a mating face. Open meshes are fine in a game. Find them by casting rays from each face at
   several points: a mating face that is only partly covered must stay.
3. **Detail that can live in the normal map**: tyre grooves, washers, nut slots, rivets, panel seams,
   shallow frames on a skin.
4. **Merging coplanar faces**, only with a deviation check (below).

What stays geometry: anything that crosses open space (beams), stands well off its surface, moves
(hinges), or forms the silhouette (bolt heads on an edge).

**A wall under a bake ray takes no pixels.** Detail that will be baked needs sloped sides in the bake
source. Tyre grooves: 1.4 of the width at the top, 0.6 at the bottom. Frames: the web leans over its
foot, the top flange half as wide as the foot. Upright, both baked as flat stripes. Rhen: "the
highpoly will need some taper so the groove walls don't get hidden".

**Reduction by angle has no bound.** Limited dissolve at a small angle runs on round a curve face after
face and flattened a curved stiffener into a blade through the skin. After reducing, measure each piece
against the dense mesh (triangle centres and edge midpoints against a BVH of the dense mesh) and fall
back to a smaller angle, or to the dense piece, where it leaves by more than the bake rays reach.

**Do not simplify the owner's skin** unless asked. It also has to stay the same surface as the bake
source: triangulate it the way Blender itself would (`quad_method='FIXED'`, `ngon_method='EAR_CLIP'`),
or a warped quad cut on the other diagonal bakes black. (Many-sided faces with holes are the exception:
see "needle triangles" in section 10.)

**Triangulate before baking.** The tangent frame the normal map is baked in must be the one the game
builds.

**A low-poly must keep the source's step along an outline.** Baked by place in a shared UV map, a
low-poly whose outline is coarser than the source's loses whatever lies along the outline on every
curve: the coarse chord cuts inside the fine one. Be coarse inside, not along the outline.

**A narrow raised shape on a wide body needs its own mesh density.** A canopy hump on a 2 m cylinder had
8 of the section's 48 evenly spaced points; the game mesh stood centimetres off the bake source there
and nothing baked in the right place. Put more of the section's points where the shape is.

**Openings in the game mesh are made from the bake source's outline, never drawn a second time.** A
window drawn again with fewer points stood 7 to 15 mm off the hole the frame relief was modelled round,
and the bake put glass on the posts and frame on the glass. Take the dense outline and thin it to a
tolerance (about 1 mm, Douglas-Peucker) on the same cutting board.

---

## 5. Baking

Selected-to-active in Cycles, one group at a time with every other group hidden (a door's shadow on the
shell is wrong once the door opens).

- **Maps**: tangent normal, AO, and colour, roughness and metal baked as *emission* (a metal's diffuse
  colour pass is black). Data maps are Non-Color.
- **Ray reach must fit the detail.** Surface detail as floaters standing at most 1.4 mm off: reach
  1.6 mm, under the thinnest sheet gauge, so rays do not jump through thin parts. Deep detail (frames
  25 to 90 mm) needs its depth plus a little, on that target only.
- **Deep bakes need a cage**: a copy of the target with every vertex moved its reach along its normal,
  `use_cage` on. Without one Blender starts the ray along the smoothed normal and sends it along the
  face's, and over centimetres they part. Fitting the cage is section 12.
- **Cut the cage apart along sharp edges.** If the two sides of a crease share vertices, a cage vertex
  on the crease goes out between the two normals and every ray near it leans: a barcode along every
  window frame. Split the low mesh and its cage alike along the edges the game mesh is shaded sharp
  by. This one change is what made thin frames bake crisp.
- **Split a target by what it needs.** Outside skin (shallow), inside skin (deep), hardware (shallow,
  or a beam takes the print of a frame passing near it). Separate objects, one atlas.
- **Floaters**: discs, domes and seam strips a hair off the surface, in the bake source only. They have
  no inside, so face them along the surface normal when made and keep them out of "recalculate
  normals". A strip laid on a surface that faces inward (a cabin wall) must be wound to face the room,
  or rays meet it from behind and it bakes black: wind detail by testing its first face against the
  surface normal.
- **Supersample.** Bake at twice the size and scale down (`image.scale`). A seam one or two pixels
  wide, baked at final size on a slant to the pixel grid, comes out as dashes. Bake margin scales with
  it.
- **Bake padding must stay inside the packer's gap, at the sheet's final size.** If a sheet is halved
  after packing, the gap halves too. Groups baked one after another into one image write their padding
  over each other's islands. Padding = gap at that size, less 2 texels.
- **Thin detail needs width.** A line under about 2.5 texels wide will not survive. Size seams and
  fastener heads from the texel size, not from real life.
- **Per-piece reach** for generated parts: the farthest bake-source vertex from its game surface. A
  piece with no bake-only detail bakes tight.
- **Join the pieces for the bake.** Blender bakes selected-to-active once per selected object, about
  ten seconds of set-up each at 4096: 247 source objects (240 rivets) took over an hour for one sheet.
  Join the game pieces, each where it stands, into one throwaway mesh that carries their UVs, and join
  the bake source too: one call a pass, a minute a sheet.
- **Ambient occlusion reach.** Left at Blender's 10 m, AO bakes everything inside a casing black, and in
  the game those parts are pitch black wherever the sun does not reach. Set
  `world.light_settings.distance` to about 0.25 m: contact shade, not enclosure.
- **Back-to-back faces** (a sheet drawn with both sides) bake a toss-up: half the texels get the other
  side's normal. After the bake, turn round any normal that points into the surface.
- **Bake glass apart from the body it sits in.** With the pane among the body's sources, a ray sent at
  the wall of a window opening starts inside the opening and meets the back of the pane first. Give the
  body's group no glass source, and the pane's group the pane alone.
- **After a split-cage bake, fill the texels no ray reached.** A ray from the very edge of a face can
  miss; the texel keeps the fill colour and shows as a dark speck. Count texels inside the UV triangles
  that still hold the fill colour (under 0.02 % is normal) and give each its nearest baked neighbour's
  value in every map. A big hole is a fault, not something to fill.
- **Stamp what must agree.** A step that dies leaves the last run's output where the next step reads it,
  and nothing says so: a bake crashed, the export read an older file with an older unwrap, and every
  piece in the game drew the wrong patch of its texture. Write a hash of the UVs beside the bake's maps
  and into the export's manifest, and have the last step refuse when they differ. Never run a second
  copy of a step "just to test" while the first is writing the same files, and never read a pipeline's
  output folder while it is writing (a picture rendered from a half-written export came out as chrome).
- **Look at the texture, not only the render.** Several faults were invisible in geometry checks and
  ambiguous in a render, and obvious in a 5x crop of the albedo and normal maps with the UV triangles
  drawn over it.

Symptoms and what they meant:

| Symptom | Cause |
| --- | --- |
| Black patches on a skin | low-poly left the high-poly surface by more than the ray reach |
| Black slivers by a seam | a reduced part poking through the skin |
| Smeared, doubled fasteners | UV faces overlapping (see the new-UV-map trap), not ray depth |
| Dashed seam lines | one-pixel detail, no supersampling |
| Dark triangles in a ring | normals against their faces (a profile folded back on itself) |
| Coloured bands outside | flat members poking through a tapering skin |
| A flat dark stripe where a groove should be | upright walls in the bake source |
| Everything one colour | `materials.clear()` put every face in slot 0 |
| Barcode along window frames | cage shared across a sharp crease |
| Olive patches in a normal map | the cage started inside a nearby part |
| Inside of a casing pitch black in game | AO reach left at 10 m |
| Ragged bake near holes in a face | needle triangles from ear clipping |

---

## 6. UVs

**Check before believing.** Draw every sheet with its island outlines and print the share used. Two
layouts looked fine in renders and were 33 to 59 % used.

- **Texel density**: 350 px per metre, 2048 the largest sheet. Large parts get two sheets (outside,
  inside) before they get a 4096.
- **Hidden surfaces get fewer pixels.** The inside of a bay at 0.6 of the outside's density. Before that
  the inside took as much of the sheet as the paint.
- **The longest island sets the scale of the whole sheet.** One strip 1.7 m long (a tyre's tread) kept a
  gear sheet a third full. Cut long strips: door edge walls every 0.5 m, round bands into arcs of about
  eight segments.
- **Straighten.** A ring unrolled truly is an annular sector in a mostly empty box. Lay bands out as
  rectangles at their mean radius, and cut a run where its radii would pass 1.5 to 1 so nothing
  stretches by more than a fifth. Keep a true sector only for a disc running in to the middle. Curved
  strips (frames, edge walls) are unwrapped along their own length: length across, section or
  thickness up.
- **Members write their own UVs** when built (a "Strip" map, in metres). Only what has no UVs yet is
  unwrapped by angle (Smart UV Project, 66 degrees).
- **Seams cost.** Every cut is a seam in the normal map. Cut where it is hidden or already an edge.
- **Measure every island after an unwrap.** Blender's angle-based unwrap gave one plain strip of a
  cylinder back sheared to twice its length while its mirror image came out true. Per island, take the
  ratio of greatest to least scale from 3D to UV (1.0 is right); over about 1.25, unwrap that island
  again (conformal), and fail the build if that is no better.
- **Small shut pieces with no seams (knuckles, rods) flatten to a line in an angle-based unwrap** and
  show up as a density spread like (0.03, 1.4). Unwrap such pieces by projection.
- **When a UV map is a true-size flat pattern** (clothing, sheet metal, anything unfolded), detail that
  is a shape on that pattern (a seam, a stitch row, a hem, a crease) is drawn into the map as height
  and turned into normals there. Laid on the surface as thin geometry and baked with rays, it cuts
  through the surface's own facets and comes out torn.

### UVPackmaster 3 (hand-made and scripted meshes)

```python
mp = bpy.context.scene.uvpm3_props.default_main_props
mp.pixel_margin_enable = True; mp.pixel_margin = 8; mp.pixel_margin_tex_size = 2048
mp.rotation_enable = True; mp.rotation_step = 5
mp.normalize_scale = False            # keep the densities set per island
mp.heuristic_enable = True; mp.heuristic_search_time = 30; mp.advanced_heuristic = True
mp.precision = 1000
bpy.ops.uvpackmaster3.pack(mode_id='pack.single_tile')     # blocks until done in background mode
```

- Run Blender **without `--factory-startup`**, or the add-on is not there. Other add-ons print errors on
  the way in; harmless.
- On a new Blender version the add-on may need its `import bpy_types` patched to fall back to
  `_bpy_types`, and an update overwrites the patch.
- Unwrap and pack are operators and see only what the view layer shows. Run on a file whose collection
  was hidden, they gave sheets with no islands and no error. Show the collection in the script, and
  refuse to save a sheet that came out empty.
- Adding one part must not cost every finished part a new bake. The packer does not find the same
  layout twice, so lay out only the new sheets and copy the old layouts across unchanged.
- Result: fairing sheets from 50 to 65 % used to 65 to 81 %.

### Generated parts (run-time meshes)

Fix the generator: rectangles for every band, arcs cut by segment count, a skyline packer with quarter
turns and the scale found by halving. Maximal-rectangles packed tighter but took over ten minutes on a
few thousand charts. Result: gear sheets from 33 to 41 % used to 53 to 70 %, and one gear dropped from
a 2048 sheet to 1024.

---

## 7. Textures and materials

- **A mod may point at the game's textures, never ship copies.** Decoded stock textures used for
  previews live in a git-ignored folder labelled "not for shipping".
- **Stock atlases are one-off bakes, not tiling materials.** Their look can be matched by measuring
  colour, roughness and metal values (numbers, not art). Their plain patches can dress plain parts, but
  pieces landing on different shades show as seams: use the plainest window of the patch.
- **KSA has no alpha cutout on vessel parts** (read from its shaders). An opening is real geometry.
- Reading KTX2: BC7 or BC5 blocks, zstd-compressed (`zstandard`, `texture2ddecoder`). BC5 normals need
  their third channel rebuilt.
- **Colour spaces: Base Color is sRGB; normal, ORM, roughness, metallic, masks and height are
  Non-Color.** Set them by tracing which shader socket each image feeds, not by file name: Blender
  guesses from the name and guesses wrong on Substance's default export names, and an sRGB normal map
  skews every normal (a neutral 128 reads as 0.216 instead of 0.5). When comparing nodes from Python,
  compare `.name`, not `is`: RNA hands back a fresh wrapper each time.
- **8-bit PNGs.** `bpy.data.images.new(..., float_buffer=True)` saved as PNG writes 32-bit float per
  channel, which many engines refuse. Make the image with `float_buffer=False, alpha=False`, set its
  colour space *before* writing pixels (changing it on an image with no file wipes the pixels), and
  check `img.depth` after saving (24 = 8-bit RGB).
- **Real textures are welcome, with their source kept.** CC0 or CC BY 4.0 maps (ambientCG, Poly Haven)
  are fine; record the creator, link and licence beside them, and give CC BY an in-game credit before
  shipping. Refuse non-commercial, share-alike and GPL assets.
- **Organic patterns are irregular.** Rhen on rock and ice materials: "use irregular shapes where
  possible, for the most part avoid circles and spheres. hexagonal columns are good but they need to be
  slightly more natural and wobbly and a bit less regular". Use domain-warped, jittered Voronoi with
  elongated or angular cells and varied sizes, and give columns jittered centres and some five- and
  seven-sided ones.
- **Paint is judged region by region.** A mean difference over all painted texels called a scheme with
  a thin orange stripe the same as one with none. Take the worst region (paint, belly, stripe). And
  measure the share of texels wearing each palette entry after any change to a painted region: a paint
  line thinner than the bake mesh's section spacing vanished with every geometry check passing.
- **Two halves that close a ring are painted as a pair.** A stripe on one half and not the other reads as
  a mistake the moment they are slotted together.

### Procedural materials from Python

- **Node enum and boolean properties are not inputs.** A helper that only sets
  `node.inputs[k].default_value` silently ignores `operation`, `blend_type`, `use_clamp`, `data_type`:
  a Math node stays on ADD. Set attributes with `setattr` when the name is not an input.
- **Edge wear from the Bevel node, not Pointiness.** Pointiness is degenerate on hard-surface meshes.
  `Bevel(samples >= 16, radius about 0.05).Normal` dotted with `Geometry.Normal`, then `(1 - dot) * gain`,
  clamped. Six samples is too noisy. Bevel, AO and Pointiness evaluate only in Cycles.
- **Look at masks with the view transform on Standard**: AgX compresses values and hides contrast.
- **Thresholds driven from a slider need Map Range**, not a ColorRamp (ramp positions are not sockets).
- **Scratches**: the contour of a stretched noise gives parallel "topographic" lines. Take the *peaks* of
  a stretched noise instead (warp, rotate by an odd angle, then stretch, with two Mapping nodes since one
  scales before it rotates), and layer two to four at different angles. Better still, render a tiling
  scratch texture from tapered mesh slivers and use an Image Texture node with `projection='BOX'`
  (built-in triplanar), Non-Color.

---

## 8. Shapes and construction

- **A faceted, "stealthy" shape reads as one piece only if it is carved, not assembled.** Rhen: "try a
  single stealthy looking mesh with interesting facets from booleans at different angles", after a
  nozzle put together from flat polygons with ribs and blisters stuck on "looks very bad". Start from
  one solid, cut it with planes at different angles, hollow it with one cutter, cut teeth with wedge
  cutters. Cut the moving pieces with the same planes as the fixed one, so that at rest they lie in
  its facets. No stuck-on detail.
- A cutter fatter than the body it hollows leaves nothing, with no error. Fit the cutter's sections
  inside the body's planes first, and check the result is closed.
- A cutter face in the same plane as a face of the solid leaves slivers and open seams. Stand every
  cutter face a millimetre or two off.
- A boolean's flat faces are many-sided and often hollow-cornered. Dissolve the splinters and
  triangulate them in the builder.
- A plane that only grazes a round bar meets it at two degrees; shading by angle smooths that edge and
  the facet melts into the bar. Mark the edges of flat cuts hard by what they are.
- **Check every boolean**: closed, inside its own bounding box, a volume the operation can give, and
  where the answer is known (the whole less the piece taken), that answer. The exact solver can return
  almost nothing, or a solid inside out, and say nothing. Fall back to the manifold solver. Cut one
  cutter at a time: several joined cutters that overlap leave a mesh the next boolean cannot read.
- A boolean modifier keeps a face's material slot only if the slots hold different materials. To carry a
  per-face tag through booleans as a material index, give each slot a material of its own.
- **A plane cut is not local.** A flat windscreen cut by a plane also slices whatever stands ahead of it
  on a stepped nose. Cut windows through a curved wall with a prism, and let the glass follow the body.
- **Windows side by side are drawn from shared edges.** Rectangles each placed on its own board on a
  curved body overlapped where the boards met, and three panes became one ragged hole. List the posts
  as pairs of points on the body, make each pane the four-sided piece between two posts moved in by
  half a post's width, and measure the gap between every pair of openings.
- **A window layout is a drawing with an outline of its own**, not a row of equal panes fanned round the
  body: one edge shared and straight, the other a shaped contour; panes differ in width, height and
  kind; posts of one width; one corner radius. Real flight decks also carry eyebrow, chin and roof
  panes.
- **A flat pattern goes onto a nose like a visor, not a collar.** Rhen: wrap "mostly horizontal with the
  ground plane rather than wrapped around the bridge of the nose's normal", and keep distortion down.
  Turn the sheet about an upright axis through a point inside the nose (across = bearing, up =
  elevation), take lengths true along one reference row and column, and print how much each pane
  stretched. A canopy on top of a body is drawn from planes instead: a level sill, frames edge-on from
  the side, posts edge-on from above.
- **A closed line laid on a surface** (a hatch seam, a window frame, a ring) is swept as one shut loop,
  or its two ends cross and leave a tick on every outline.
- **A line that makes way for something ends on that thing's edge**, not near it (30 mm of bare skin
  reads as a mistake). Have the build count loose ends.
- **Detail laid by rule over a whole body** (panel lines, rings, ribs) runs across doors and hatches
  unless told not to. Stop every laid line a little short of a hatch's outline, and lay only its own seam.
- **A body lofted from a top line, a belly line and a widest line folds inside out wherever they cross.**
  Check top > widest > belly at every station and make the three meet at the tip. A power under 1 on a
  sine (`sin(pi x)^0.55`) rises vertically at its ends: ease both ends with a smoothstep.
- **A door's outline comes from what goes through it.** Find where the moving thing crosses the skin at
  every step, stamp that onto the unrolled skin, and cut round it with edges along, across and at 45
  degrees. That is what makes doors look made for their gear.
- **A door is as thick as the wall, and its hinge decides where that thickness goes.** Test the way out
  with the door standing open at its angle, not from the outline.
- **Size a crew space from the creature, measured in the game's own model.** The KSA kitten's helmet is
  0.81 x 0.76 x 0.72 m, wider than its body. Half of a 2 m cylinder has 0.88 m of room; a kitten in the
  stock chair needs 1.09 m sitting up. Put the seat's envelope in the cross section before drawing.
- **Before placing a window, map the sightlines**: rays from the crew's eyes over the field against the
  built cabin, marking glass, wall, floor and interior. A shallower windscreen once put the glass below
  the pilots' eyes with every check passing and every outside picture looking right.
- **Scaling a whole mechanism cannot fix its proportions.** Before a search, list what the result depends
  on and check each wish has something free to move it. When one thing caps the result, say so and move
  that thing.

### A subdivision cage for a shape made another way

When the owner wants to reshape by hand a surface that came from a formula or a dense mesh, make a coarse
all-quad cage with a Subdivision Surface modifier, not a decimated copy (`blender/cockpit_cage.py`).

- Put the cage's points on the real surface, then push them out: each round, move every point by what its
  subdivided position is short of its target (a subdivided mesh lists the cage's points first). Twenty
  rounds settle it.
- Measure the result against the real surface and print mean, 95 % and worst. Where the real surface has a
  crease, put two or three rings a few centimetres apart on it.
- Close a nose with a square grid of quads (points round the body a multiple of 8), not a fan.
- Switch mirror editing on, make references unselectable, give the cage a see-through viewport colour.

---

## 9. Checking work

- **Intersections are tested, not eyeballed**: BVH triangle overlap between the moving part and the fixed
  one at every frame of the motion, a couple of degrees a step. A test that asks "is this sample point
  behind the nearest face" answers wrongly near edges.
- **Give every test a control that must fail** (the same thing a little too big, the door shut). A test
  that passes first time with no control has proved nothing.
- **A door, hatch or canopy is not done until it has been turned open about its hinge** and tested against
  the fixed pieces. Write down which way each mover turns and draw it open in the overview.
- **A check only covers what it names.** A poke-through check that looked for one part name missed the
  others. Sweep all parts, then filter.
- **A step that can match nothing must count what it matched and fail on zero.** A report line that reads
  0 is a finding.
- **Sampled checks miss thin contacts**; say so, or test triangles. Sample a face by its triangles, never
  by its middle (a ring-shaped face's middle is in the hole).
- **A fit problem is first measured as a rigid move.** Search small shifts for the best clearance. If no
  move fixes it, the shape is too small: say by how much and where, and ask.
- **Face winding.** Blender and Cycles draw both sides of a face, so every render looks right; a game draws
  one. Recalculating normals can turn a whole solid inside out, or turn an inside skin (a duct's bore) to
  face out. Wind helpers' faces by construction, recalculate only closed solids, check the signed volume
  of each solid while it is still shut, and check which way the exported triangles face.
- **Needle triangles.** Ear clipping fans a face round a hole from one corner and leaves triangles with a
  corner near 180 degrees, whose weight wrecks vertex normals (90 to 147 degrees off). Triangulate
  many-sided faces with BEAUTY, flip the long edge of any needle, and count vertices whose normal is far
  off the true surface after every build.
- **Walk a list of places that comes from the model, close up, in plain grey.** The places anyone thinks to
  look at are where a fault was expected. On a clothing kit the list was every seam, every open edge and
  every laid-on piece, about seventy close pictures. A dark material hides its own shading. After a
  change, read the whole sheet again, not only the place the change was for.
- **When two builds differ and the reason is not plain, compare the scenes, not the pictures**: which
  objects, how many vertices, which vertices near the place exist in one and not the other.
- **Report honestly what a fix cost.** Removing seams removed the wear streaks. Baked frames are flat from
  the side. A third off the triangle count is not "low-poly".
- **Round toward the safe side** and check the rounded value again. Angles in a spec are degrees or
  radians, never both.
- **Renders through a reused output path go stale.** Give an absolute path and a new name. A relative
  render path in a background Blender with no file open lands on the drive root and exits 0.
- **Run the generator's tests after every change.**

---

## 10. Traps already paid for

- A new UV map starts with every face laid over the whole square, not empty. Zero it before "unwrap what
  is not unwrapped yet". A new mesh has every point selected, so "unwrap the selected faces" takes all.
- `mesh.materials.clear()` puts every face in slot 0. Swap materials slot by slot.
- A mesh made from a bmesh before it has material slots loses its face slots.
- `bmesh.ops.bevel` on a box in a shared bmesh hands back only the new faces; the big faces are remade and
  lose what was set on them. Build the piece in its own bmesh and copy it in.
- A helper that returns bmesh vertices is dead once that bmesh is freed. Return copies of the coordinates.
- Appended bake targets keep `hide_render = True` from the bake script.
- A copied object can lose its `sharp_face` and `sharp_edge` attributes; custom normals carry the shading.
  `normals_split_custom_set` comes back wrong on sliver triangles.
- An object name filter can sweep in the wrong things. Filter on the full prefix and the kind. A name the
  next script keys on must not be reused for something else.
- Setting `mesh.name` gives `name.001` without a word when the name is taken. An object appended into a
  scene that has one of that name arrives as `name.001`, and so does its parent. Check names took, and key
  fingerprints on object names, not mesh names.
- Objects just appended: write `matrix_basis`, not `matrix_world` (until the scene is evaluated
  `matrix_world` is the identity).
- `bpy.data.libraries.load` into a file holding things of the same names hands back unreadable references.
  To take data from another file by name, run a second Blender on that file and write what is wanted to
  disk.
- Keying a full world rotation as Euler angles makes parts tumble between keys. Give the part a fixed
  parent whose axis is the hinge and key one angle.
- Copying skin weights copies every vertex group, bones or not. Copy only the groups that are bones.
- Blender's glTF exporter writes no tangents with `export_materials="NONE"`, splits every corner of
  flat-shaded faces (a 75-point hull became 420), and drops a few triangles too thin for it. Triangulate
  before export the way the bake does, and read the triangle count back from the file.
- Blender's bake leaves alpha at 1 over the whole sheet. Draw the islands' coverage from the UVs.
- A script that bakes a file a person saved must un-hide what it needs first (layer collection `exclude`
  and `hide_viewport`, and the objects): a hidden object cannot be selected.
- A pipeline step should read the mesh in the file, not its own earlier report, wherever a person can edit
  between steps.
- The MCP's window screenshot comes back black when the Blender window is minimised or covered. Render the
  viewport to a file instead: set the view on `region_3d`, then
  `bpy.ops.render.opengl(write_still=True, view_context=True)` inside `bpy.context.temp_override` with the
  window, its 3D view area and that area's WINDOW region.
- A Blender bake on the graphics card and a game launch at the same moment crashed the bake. Run one or the
  other.
- **Stopping a background build does not stop its children.** Killing a script's Blender only made the
  script start its next step. List processes by command line, kill the scripts first and their Blender
  second, and never kill a Blender without reading its command line: the owner's window is one too. Do not
  start a second copy of a long run; stop the first and check that what it was writing is still whole.
- `git checkout <file>` to undo an experiment also throws away earlier uncommitted work in that file. Check
  `git status` first.
- A Windows path with `\U` in a heredoc fails as a Python string. Use raw strings or forward slashes. Long
  heredocs with quotes fail in the shell: write the script to a file and run it.

---

## 11. Order of work for a new part

1. Model the detailed version. Review it with the owner in their Blender.
2. Fix fit and motion: intersections over the whole movement, pokes through skins.
3. Agree what stays geometry and what is baked. Give bake-only detail sloped sides.
4. Build the game mesh. Count triangles against the stock game.
5. Unwrap: straight strips, long ones cut, hidden surfaces at lower density. Measure every island. Pack.
   Draw the sheets and read the share used.
6. Bake supersampled, by group, with the reach and cage each target needs.
7. Run the coverage pass (section 12). Fill specks. Look at 5x crops of the maps.
8. Put the baked targets in the owner's scene, visible, the old ones hidden. Open the overview.
9. Write it up in the project's docs: what was decided, in the owner's words, and what it cost.

---

## 12. Bake coverage: ask every ray what it met

Rhen asked for a view "to show high contrast on areas that aren't included in the cage ... like how
substance painter does it". It found three faults that every earlier check had passed, so it is a
standing step: **after any high-to-low bake, run a coverage pass before calling the bake done.** The tool
is `blender/bake_coverage.py` in the public repo; the method carries to any Blender bake.

- **Blender hides a missed ray.** A texel whose ray met nothing is dropped from the island and the padding
  paints it from its neighbours. Only holes wider than the padding stay at the fill colour, so counting
  fill-colour texels finds almost none of the misses. A strip the bake never saw comes out as a smear.
- **How to see them.** Bake again with the same low mesh, cage, ray length and image size, padding 0, into
  images filled with black: an emission pass with every source material replaced by one that emits the
  surface's normal (`Geometry > True Normal` x 0.5 + 0.5), a second emitting its position (scaled into
  0..1), and the same two from the low mesh onto itself for the island mask and the low mesh's own normal
  and position. Black inside an island is a missed ray. Normals more than about 105 degrees apart are a
  face met from behind. Positions give how far under or over the low mesh the hit was. Cycles'
  `Backfacing` is always false in a bake, so it cannot be used.
- **Read misses by shape.** A one-texel hairline along an island edge is the outlines differing by a
  millimetre, rightly painted from its neighbour. A lens in the middle of a facet is the source standing
  above the cage. A band along the deep edge of a cut wall is the game wall running past the end of the
  source wall.
- **Fit the cage to the source, face by face.** A flat facet sags under its curved source by chord squared
  over 8 radii: a 0.2 m facet on a 0.5 m nose is 10 mm under. Measure on every face how high the
  same-facing source stands above it and lift the cage there (4 mm room, capped at 30 mm), but half way at
  most to any other part the game mesh also has, or the cage starts inside it and bakes its print. Probe a
  large face across its middle, not only at its corners.
- **Carry cut walls on past their ends in the bake source**: give every open edge of a bake source a skirt
  15 mm wide in its face's own plane, as one more source object for the bake only.

---

## 13. CAD models (STEP) to game assets

Worked out on a sounding rocket for KSA and then a general STEP pipeline tested on 28 free CAD files.

- **Read STEP, not a mesh export.** A STEP file names every face (plane, cylinder, cone, free-form) and the
  assembly tree gives names, places and colours. Every CAD face is a UV chart and every CAD edge a seam.
  Planes, cylinders and cones unroll from their own coordinates, straight and at true scale; only what
  cannot unroll goes to Blender's unwrap. OpenCascade from Python (`cadquery-ocp`) reads it.
- **Never reduce a CAD mesh export; rebuild each body from what it is.** A turned body from its profile, a
  swept body from its section; only what no recogniser fits is collapsed, to a measured tolerance.
  Measure every rebuilt body against the dense mesh both ways: low to high catches a surface that left,
  high to low a face that is missing.
- **Take normals from the exact surface at every corner.** Round shades round at 12 sides, flat stays flat.
- **Count everything in texels**: chord 0.5, cage 2, holes left to the bake under 5 across, rounded edges
  left to the bake under 1.5 radius, bake-only bodies under 6. One set of numbers then serves a 12 m
  rocket and a 25 mm pin.
- **Remove small holes and rounds on the CAD shape, not the mesh** (`BRepAlgoAPI_Defeaturing`), for the
  game shape only. Check the result is a valid solid of about the same volume.
- **The CAD mesh is the bake source as it stands.** Small CAD hardware does not survive a bake as modelled:
  swap rivets and screws, in the bake source only, for sloped studs at least 3.5 texels across.
- **CAD has no paint.** Zones are a spec written after reading the profile. End a zone on a real ring of the
  model and cut the source there first: painting CAD triangles by their middle gives a saw-toothed edge.
- A point of a CAD face can carry surface coordinates that are not its own; check each against the surface.
  A fit figure over a baked hole reads the hole's radius: report the 99th percentile beside the maximum.
- A fix by hand to a pipeline's output must go through the step that keeps it (edit the game mesh, re-bake,
  re-export); re-running from the CAD file builds a new game mesh and loses the edit.
