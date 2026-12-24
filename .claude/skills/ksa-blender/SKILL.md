---
name: ksa-blender
description: Build a 3D asset for Kitten Space Agency by authoring it in Blender over MCP. Use when modelling a new part, editing an existing one, importing a .glb somebody authored by hand, baking textures for one, or debugging art that renders wrong in game (sparkle, flicker, a subpart in the wrong place, a part that loads invisible). Covers the authoring loop, the export contract KSA actually enforces, and the defects that are invisible outside the game.
---

# Making art for KSA

**New assets are authored in Blender, over MCP, in a live session.** A build script exec'd inside
that session is the normal way to model — every shipped authored part was made that way — and the
`.blend` it builds is still the source. What is ruled out is Blender with no session: a headless or
CLI run nobody is watching. If the MCP connection is down, the answer is to fix the connection, not
to fall back to batch Blender.

The headless generator under `tools/model/` still builds three existing parts and still has to keep
working — §8 says what to know if you touch it. It is **not** the path for anything new.

> ## Stop before you bake
>
> **Ask the human to look at the geometry, and wait for a yes, before unwrapping, baking or
> exporting.** Frame it in their viewport with `jump_to_view3d_object_by_name`, send renders of it,
> say what you have built and what is next, then stop.
>
> Send the renders from fixed views — front, side, top, **underside** and a three-quarter — so one
> version compares with the next, and so the face nobody orbits to is seen: an IRST came back with a
> concave keel nobody could mount, because no view showed the bottom. Expect annotated screenshots
> back; they are the clearest instruction you will get.
>
> The gate is not politeness. Everything downstream of the unwrap is welded to the geometry:
> bodies sharing an atlas pack together, so changing one body afterwards forces a re-unwrap and a
> re-bake of *all* of them. A joint two primitives share and a 2.5 mm recentre both cost what a
> redesign costs, and both are free right up until the unwrap.
>
> It is also the last cheap moment to judge the shape. Whether a silhouette reads as the right
> weapon is a matter of taste, and taste is not yours to sign off.

## Taking an instruction

Most of the time an asset costs goes into rounds of correction before the gate, not into tooling,
and most rounds are an instruction misread or exceeded. These rules are cheaper than the rounds.

- **Reference before blockout.** Say which real part this is and gather photos — an orthographic
  sheet if one exists — before the first primitive. Scale off the sheet, not by eye, and check
  whether a side view is mirrored. A shape invented first and justified later gets rebuilt.
- **Check a reviewer's claim against the photos before building it.** A subagent's "low-medium
  confidence" width is a lead, not a measurement.
- **Restate any instruction about direction before rebuilding.** Indent or stand proud? Which way
  does it rotate? Which end is the front? One line back to the person costs less than a round built
  the wrong way round, which is the commonest correction there is.
- **Do what was asked and nothing else.** Never rescale, re-proportion or "fix" a model somebody
  else authored to match research numbers. "Start from X" means copy X and change what was named.
  Anything else worth changing is a question, not an edit.
- **Offer variants when the shape is a choice.** Two or three side by side, labelled, beat one
  guess defended.
- **Settle what moves before the gate.** Hinged fins, a stow pose, a folding wing: if it articulates,
  pose it at sign-off. A hinge added after the bake re-bakes the AO.
- **For anything a kitten holds, sits in or walks through, bring the kitten in first.** Size the
  model to the reference kitten — `Documents\KSACars\KSACars_F2004_modelling.blend` has one rigged
  and seated, to `libraries.load` without opening — not to the real-world object.

---

## 1. The authoring loop

The Blender Lab MCP addon (`blender.org/lab/mcp-server`) is an interactive channel into a session
somebody has open, with a viewport they are watching. That is the whole advantage over the old way,
and it changes how to work: build a piece, look at it, adjust, repeat.

### Prefer the dedicated tools

The server ships about twenty, with its own instructions on when to reach for which. **Read those,
and do not keep a copy of them here.** A summary is lossy in the one direction that hurts: the tools
it omits become invisible, and their jobs fall through to `execute_blender_code`, which is the
fallback for what nothing else fits rather than the interface. There is a screenshot tool, a
viewport-framing tool and a docs search in that list, and a paraphrase that leaves any of them out
costs a great deal of pointless work.

**Look things up rather than discovering them by debugging.** The Blender docs are bundled and
searchable. Every trap in §5 below was found the hard way, and at least one of them is stated
outright in the signature the API search returns for it: `bpy.ops.object.bake` defaults `use_clear`
to `False` on the operator whatever the scene setting says, which quietly wipes the body baked a
minute ago.

### What still holds

- **Read the scene back rather than assuming.** `execute_blender_code` returns stdout, and can set
  a `result` dict, so measuring is one call: bounds, vertex counts, whether a modifier is still on
  the stack, what a UV island actually covers. Never assume a number you could ask for.
- **`result` must be a dict.** A list, bool or string fails the call after the code has run, so
  whatever it changed is changed. Wrap it: `result = {"faces": faces}`.
- **The viewport screenshot often comes back black.** Do not retry it or re-time it. Render
  instead: `render_viewport_to_path` needs a scene camera, so add a temporary one and a sun, render
  Workbench, and put the scene's camera, engine and shading back afterwards — an error halfway leaves
  them swapped.
- **It is somebody's open document.** Say what you are about to change before changing it, and do
  not silently delete objects they made. `bpy.data.libraries.load(path, link=True)` reads another
  `.blend` without opening it, which is how to check a file without disturbing their session.
- **Prefer `bpy.ops` for standard actions** inside the code you do run: it handles defaults and
  context. Reach into `bpy.data` for precise control or to avoid side effects.
- **Check `bpy.context.mode == 'OBJECT'` before any call that changes something.** If the owner is
  in Edit Mode on a mesh, Blender writes its own edit copy back over the script's change when they
  leave it, and the change silently reverts. Run nothing in that window until they are out.
- **End a changing call with `bpy.ops.ed.undo_push(message="...")`.** What `bpy.data.*.new` makes
  takes no undo step, so the owner's next Ctrl+Z throws it away while keeping what operators did.
- **Know which Blender the MCP holds.** With several open, it talks to whichever has its port. Ask
  `bpy.data.filepath`, `os.getpid()` and `bpy.app.background` before the first change.

`tools/model/preview-glb.py` renders an *exported* `.glb` from four angles without touching the
live session — the check on what actually left Blender, which is not always what you think you
built. That is a different question from looking at the model in the session.

**Importing one of the mod's own `.glb`s turns it over.** Blender's glTF importer converts Y-up to
Z-up in the vertex data, and the mod's atlases are not Y-up, so an imported body lies on its side
until its object is given a -90° turn about X. Place a reference mount by its part XML's offsets and
check a barrel points +Y before trusting any fit against it.

**A boolean leaves two things behind.** The cutters' empty material slots, which a bake then trips
over (`'NoneType' object has no attribute 'node_tree'`), and n-gons with collinear vertices along
every cut edge, which triangulate into slivers of zero UV area. Reset the slots after applying, and
triangulate the n-gons with `ngon_method="BEAUTY"` before unwrapping. **Not `beautify_fill`** on the
result: it flips edges as if the faces were flat, and across a sharp cut rim it builds faces that
bridge the wall — on the YAL-1 shell, four square notches in the slot edge that every checker passed.

**And check what a boolean returns.** The EXACT solver can hand back a solid inside out or nearly
empty without a word, and an operand wound inward hollows a union: the F-16's intake did, and showed
the nose gear through its own skin in game while every Blender render looked right. Recalculate each
operand's normals and check its signed volume is positive before it goes in; after each operation
check the result is closed, its volume positive and within what the operation can give. Fall back to
the MANIFOLD solver, and cut one cutter at a time: overlapping cutters joined into one leave a mesh
the next boolean cannot read.

**Check clearance against edges, never vertices.** A cylinder has vertices only at its ends, so a
mast passing through a radar's sweep has none in the sweep's height band and a vertex test calls it
clear. Sample points along every edge.

A long build script is easier to iterate on as a file than as one `execute_blender_code` payload:
`exec(open(path).read(), ns)` it and edit between runs. **Keep it in the art folder, never the
scratchpad**, which a crash or a reboot clears:

```
Documents\KSArmory-art\<Name>.blend      the source
                       <Name>_scripts\    build, unwrap, bake, compose, export, look
                       <Name>_review\     renders sent for sign-off
                       <Name>_bake\       each pass as it finishes
                       <Name>_export\     the .glb and maps, then copied into src/KSArmory/
```

The last part's `_scripts` folder is the best template for the next one. Blender reads a WSL path as
`\\wsl.localhost\<distro>\...` and WSL reads that folder as `/mnt/c/Users/<user>/Documents/...`.

### When the connection is down

The addon listens on **127.0.0.1:9876** inside Blender's own process, and only once **Start MCP
Server** has been pressed in its sidebar. **Nearly always, that is the whole problem**: Blender is
not open, or the server was not started after it opened. Ask the person to do both before looking
further. Only if it is running and still unreachable, two things go wrong:

- **WSL cannot reach Windows loopback.** Across the default NAT boundary `127.0.0.1` is not shared.
  Either run the MCP server on the Windows side so the socket is local to it, or give WSL
  `networkingMode=mirrored` in `.wslconfig` and restart it.
- **Server and addon must be the same implementation.** Blender Lab's addon and the `blender-mcp`
  PyPI package are different projects that happen to share port 9876. Point the wrong one at it and
  the handshake half-succeeds, then blocks ~40 s on a command the addon has never heard of before
  failing the client's health check.

---

## 2. Where the source of truth lives

The generated parts have no `.blend` — the script *is* the model, and anyone can rebuild them from
a clean checkout.

An authored part inverts that. **The `.blend` is the source and it is not in the repository**; what
is committed is the export — the `.glb` and its textures. Two consequences, which are the price of
authoring rather than an argument against it:

- **Keep the `.blend` somewhere safe.** Losing it means the shipped asset can only ever be edited
  as raw geometry again.
- **A committed asset cannot be regenerated from a clean checkout**, so it has to be checked *at*
  the boundary. `checkmesh.py` and `validate-parts.py` are the only gate on art nobody can rebuild.

---

## 3. The export contract

What KSA reads out of a `.glb`, verified against all 44 Core atlases (1054 nodes).

| Rule | Evidence |
| --- | --- |
| **No node transform on a rendered subpart.** Translation, rotation and scale baked into the vertices. | Of 1054 Core nodes the only ones carrying a transform are `_ColPrim_*` helpers and floating-point dust (1e-16, 3e-07). |
| **Node name == mesh name.** | Holds for every rendered subpart in Core. |
| **A `_VM` twin of every subpart.** | 419 of Core's 1054 nodes. The editor's preview variant; duplicating the geometry is fine at these poly counts. |
| **`_ColPrim_*` carries the collider.** A unit box or cylinder with the volume in its node transform, never rendered, no UVs. | Core ships 58. Read `<Collider>` out of it rather than eyeballing one. |

**Author to this and there is no import step.** The suspension rail satisfies all of it and is
copied in as exported, and so is the targeting pod since it was rebuilt to it. Its first version
satisfied none of it and needed an import tool to bake, reframe, recentre and clock it. The difference
is entirely this table, and it is far cheaper to get right in Blender than to correct afterwards.

A part that loads but renders nothing is nearly always a name mismatch — `<Mesh Ref="…">` must be the
atlas name exactly. Silent in game; caught by `./tools/validate-parts.py`.

### Node name == mesh name is not something you can just set

Blender will not tell you when it refuses a name. `ob.data.name = "X"` silently becomes `"X.001"`
if an orphaned mesh already owns `"X"`, and orphans are ordinary: deleting an object leaves its
mesh datablock behind, so rebuilding a body during iteration is enough to produce one. The export
then writes a node called `X` whose mesh is `X.001`, which breaks the contract above.

Two habits close it:

- **Purge before naming, name before exporting.** `bpy.ops.outliner.orphans_purge(do_local_ids=
  True, do_linked_ids=True, do_recursive=True)`, then set `ob.data.name = ob.name`, then export.
- **Read the file back and assert it**, because the only other symptom is a part that renders
  nothing in game. `checkmesh.py` does this now and fails on a mismatch, so running it after every
  export is the check — see §6.

> **A purge is not free.** It deletes every datablock nothing currently points at, which includes
> bake target images between passes and a material you have unassigned for a moment. Give images
> `use_fake_user = True` before you purge, or expect to rebake.

### Exporter settings

```
Format            glTF Binary (.glb)
+Y Up             OFF          <-- the one that matters, see §4
Apply Modifiers   ON
Include           Selected Objects (or the collection)
Data              Mesh: UVs, Normals.  No cameras, no lights
Compression       off
```

"+Y Up off" fixes the axes but does **not** clear object transforms.
`bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)` over the selection, or
`Object > Apply > All Transforms`.

---

## 4. Coordinate system

Exporting with **+Y Up off** means Blender coordinates *are* what KSA reads, and what `<Transform>`
and `<LocationAsmb>` mean. Leave it on and Blender swaps Y and Z: a vehicle ten metres long exports
ten metres tall, and nothing warns you.

**Part space:**

- **+X out of the surface the part attaches to.** Up for something that stacks; for a store under a
  wing it points *away from the pylon*, downward.
- **+Y along the host's long axis.** A missile's or a pod's nose points +Y.
- **+Z is X × Y**, so which side it is depends on which way +X points: the host's right under a
  pylon, where +X points down, and **its left on anything standing up**, where +X points up. Flown
  on a hull with +X up and +Y forward: turning the bow toward +Z showed on screen as a turn to the
  left, and `TeleportToLocation` stands a craft with +X up, +Y east and +Z north.

The origin sits on the mounting face, so every coordinate reads as an offset from where it bolts
on. **Model in this frame from the start.** A model authored to another convention needs a rotation
baked into the vertices — it cannot be parked in the XML, because the mod rewrites the
`<Transform>` of every moving subpart each frame and overwrites it on the first update.

---

## 5. Materials and textures

```xml
<PbrMaterial Id="…">
  <Diffuse      Path="Textures/….png" Category="Vessel" />
  <Normal       Path="Textures/….png" Category="Vessel" />
  <AoRoughMetal Path="Textures/….png" Category="Vessel" />
</PbrMaterial>
```

- **PNG is fine.** KSA loads PNG and `.ktx2` and mixes them in one material. No encoder needed.
- **`AoRoughMetal` is R = occlusion, G = roughness, B = metalness** — the glTF ORM convention. Not a
  guess: Core's `default_pbr.png` is `(255, 180, 0)`.
- **Several atlases and several materials per mod are fine.** Core does it.
- **Keep the asset XML at the mod root.** `<MeshAtlas Path="…">` is relative and it is undocumented
  whether it resolves against the mod root or the XML's own directory; at the root both readings
  agree. Asset *folders* below it can be reorganised freely — only moving the XML reopens that.

**One material per part, not one per body.** The pod ships three 2048² sets for three bodies —
nine files, 8.7 MB — where one unwrap across all three is three files and one material. Unwrap the
whole part into a single atlas before baking.

### Unwrapping several bodies into one atlas

Select them all, edit them together, and let Blender pack them as one set: `smart_project`, then
`average_islands_scale` so texel density is uniform across bodies, then `pack_islands`. Ask
`uv.select_overlap` afterwards and count the selected faces per object — zero, or two islands are
sharing texels and one will bake over the other.

The AMRAAM's rail and round pack to 95% coverage of a 1024² this way, which is the argument
against a set per body.

**Then measure every island's stretch.** The angle-based unwrap has returned one strip of a cylinder
sheared to twice its length while its mirror came out true. Per island, take the ratio of greatest to
least scale from 3D to UV; over about 1.25, unwrap that island again, conformal. Cut long strips
before packing — the longest island sets the scale of the whole sheet, and a missile body is one.

**Density is a choice to make, not to inherit.** Stock KSA runs about 350 px per metre on a 2048 sheet
at most (Rhen's measure over the stock atlases). Ours span 140 (the CIWS) to 1,267 (the IRST), and the
F-16 is a 4096 sheet at 539. State the density beside a new sheet and agree anything past 2048 with the
owner. A face nobody sees, the inside of a bay, can take less.

### Baking, and the four traps in it

This is a self-bake: each body's own procedural material onto its own surface. Baking a detailed
source onto a simpler game mesh (cages, ray reach, a coverage pass) is not done here yet;
`docs/RHEN-MODELLING-WORKFLOW.md` §4, §5 and §12 is the method.

**KSA's normal-map frame is not Blender's.** Its shader builds the frame per pixel from the UV
derivatives and reads no tangents, where Blender bakes in MikkTSpace. Bake the normal as an
object-space direction and convert each texel into its own triangle's UV frame, green up; the Pantsir's
read back within 5° on 99.99% of texels that way.

Build the material out of **object-space coordinates** rather than painting in UV space. A
`ColorRamp` on constant interpolation, driven by the object's own X, gives every band on a missile
at once and does not care where the islands landed — so a repack cannot smear the markings. Its
one trap is the mirror of that strength: translating the mesh afterwards moves the pattern
relative to the geometry, so a recentre means a rebake.

Then, in order:

1. **`DIFFUSE` with `pass_filter={'COLOR'}`** — no lighting baked in.
2. **`ROUGHNESS`** and **`AO`** into scratch images. AO at ~64 samples; the rest need one. **Set
   `world.light_settings.distance` to about 0.25 m first.** Left at Blender's 10 m, AO reads the
   inside of every casing as enclosed: the F-16's intake, wells and cockpit came out under a quarter
   brightness, and in game a part is that dark wherever the sun does not reach.
3. **Metalness has no bake pass.** Route whatever feeds Principled's Metallic into an `Emission`
   shader, point the material output at it, bake `EMIT`, then put the BSDF back.
4. **Compose ORM yourself**: R = AO, G = roughness, B = metalness. Fill the background with
   `(1.0, 0.5, 0.0)` and copy in only where roughness is non-zero, so unbaked texels are not
   fully occluded black.

The traps, all of which fail quietly:

- **`bpy.ops.object.bake(use_clear=…)` overrides `scene.render.bake.use_clear`.** Baking a second
  object into the shared image wipes the first one's islands unless you pass `use_clear=(i == 0)`
  on the operator itself. The scene setting is ignored when the operator is called from Python.
- **Bake each body with the others hidden** (`hide_render`). Ray-traced passes see the whole
  scene, and bodies sitting in their own export frames intersect each other — the AMRAAM's round
  passes straight through its rail's pylon at the origin. A round is not occluded by a rail it
  has left, either.
- **`is` does not work on Blender RNA wrappers.** `bpy.data.materials[…].node_tree.nodes["…"]`
  returns a fresh Python object each access, so `link.to_node is bsdf` is `False` while the link
  plainly exists. Compare with `==`, or by name. The symptom is an all-zero map, baked without
  complaint.
- **A baked image lives only in memory until it is written out.** An image made with
  `bpy.data.images.new` is not saved with the `.blend`, so a crash — or simply reopening the
  file — loses every bake done so far. `image.save()` each pass the moment it finishes.
- **Keep each MCP call short.** One call baking every pass for every body outlasts the
  connection's timeout, and Blender cannot answer while it bakes. The CIWS's bake was lost to a
  crash inside exactly such a call; a pass per call, with the image written after each, costs
  nothing.
- **Check the result, do not assume it.** `min`, `mean` and `max` over the pixels costs one line
  and is the difference between a bad map and a bad map you shipped.
- **A fully metallic surface bakes black in the `DIFFUSE` colour pass.** Set Metallic to 0 on every
  material for that pass and put it back afterwards; the metalness comes from its own pass anyway.
- **Blender 5 moved UV selection off the loop's UV data.** `BMLoopUV.select` is gone; it is
  `BMLoop.uv_select_vert` now, and a script written against the old attribute fails outright.
- **A copy made for export clashes with the original's name.** `bpy.data.objects.new(name, …)`
  becomes `name.001` while the original exists, and the export writes that. Export the originals
  (zeroing any display offset for the export), and make only the `_VM` twins as copies.
- **A scaled copy shares the atlas.** Scaling a body's mesh keeps its UVs, so a part at another
  size needs a new `.glb` and no new bake or textures.
- **A line under about 2.5 texels does not survive.** Bake at twice the size and scale down
  (`image.scale`), and size painted lines and seams from the texel, not from the real thing: the
  YAL-1's seam baked at final size came out stair-stepped.
- **Maps are 8-bit, and only the diffuse is sRGB.** Make images with `float_buffer=False` (a float
  image saved as PNG is 32-bit per channel), set the colour space before writing pixels — changing it
  on an image with no file wipes them — and set Non-Color on normal and ORM by the shader socket they
  feed, not by file name.
- **A bake belongs to one unwrap.** Any geometry change re-unwraps, and maps baked on the old one
  then land on the wrong islands with nothing to say so. Rebake every map after a re-unwrap, and
  never export or compose from an output folder another run is still writing.
- **Traps paid for elsewhere:** a new UV map starts with every face laid over the whole square, so
  zero it before unwrapping what is not unwrapped; `mesh.materials.clear()` puts every face in slot
  0, so swap slot by slot; just-appended objects take `matrix_basis`, since `matrix_world` is identity
  until the scene is evaluated; a hidden object cannot be selected to bake; and a GPU bake while the
  game launches crashes the bake.

### The background of the atlas is not empty, it is a colour you are choosing

Nothing samples outside a UV island at full resolution, so an unfilled background is invisible in
a texture viewer and in a close-up. **Mipmapping is what finds it**: every lower mip averages 2×2
blocks, so whatever sits beside an island bleeds further into its edge the further away the part
is drawn. Left black, that is dark speckle crawling over the paint — reported from play on the
HARM, and *not* reproducible anywhere except in game at range.

Three things follow, and the third is the one that is not obvious:

- **`bake(use_clear=True)` clears to black**, whatever `generated_color` said. Fill the target's
  pixels yourself and bake with `use_clear=False` throughout.
- **`bake.margin_type` defaults to `ADJACENT_FACES`**, which fills a seam from the face adjoining
  across it and leaves an island's *outer* boundary unfilled where nothing adjoins. `EXTEND`
  dilates unconditionally.
- **A margin wide enough to beat mipmapping is wide enough to ruin the atlas.** Islands sit a few
  texels apart, so dilation past that gap writes one body's colour over another body's island
  *interior*. Measured on the HARM at 2048²: a 48 px margin put the rail's dark grey over
  **12.95%** of the round's own island area — grey blotches on a white missile — where 8 px puts
  it over 0.01%.

So: **a small bake margin, and `tools/model/dilate-atlas.py` for everything beyond it.** Each
empty texel takes the colour of its nearest baked one, so a mip only ever averages an island with
more of itself, at any radius, with no cross-contamination.

> **Bake over a key colour.** Generate every target filled with something the bake cannot produce
> (pure green on a grey-and-red missile) and bake with `use_clear=False`, so whatever is still
> keyed is exactly what was never written. That is the mask, and it is *exact*.
>
> A mask rasterised from the atlas's UVs is only an approximation and the error is not harmless:
> it over-covers, which leaves unbaked texels *inside* the mask, and a nearest-neighbour fill then
> propagates them outward as a spreading stain. That happened here and was caught only by counting
> key-coloured texels afterwards — which is why the tool verifies its own output and exits
> non-zero if any key survives.

**glTF's V runs from the top and Blender's from the bottom.** Any script comparing a mesh's
exported UVs against a baked PNG must use `v` directly, not `1 - v`. Getting it backwards reads
the atlas upside down, which looks exactly like a texture full of holes — it produced a confident,
entirely false "491 of 916 triangles sample black" here before the orientation was fixed.

---

## 6. The defects that are invisible outside the game

**Blender's preview reproduces none of the three.** Zero UV area and coplanar faces both read as
flickering white speckle crawling over the part, because the preview material has no normal map
wired in; an inside-out shell reads as a hole, because Blender draws both sides of a face and KSA
culls the back. Diagnose with the checker, not by eye.

```bash
./tools/model/checkmesh.py <atlas.glb>                    # exits non-zero
./tools/model/checkmesh.py <a.glb> <b.glb> --near-max 0   # several at once; each is reported
./tools/model/checkmesh.py <new.glb> --compare <old.glb>  # geometry diff, not a byte diff
```

It also checks the **node/mesh name pairing** from §3, which is the one contract violation with no
visible symptom outside the game.

**Zero UV area.** A face whose loops share one UV has a zero UV derivative, so the tangent is
zero-length, `normalize()` gives NaN, and NaN survives being multiplied by zero — a flat normal map
cannot rescue it. Watch for collapsed faces from a UV sphere's poles, from booleans and from
decimation. A face with no area in 3D has none in UV either, so the fix is to delete it: no
amount of re-unwrapping gives a degenerate triangle a derivative.

**Inside-out shells.** A shell wound inward draws as nothing from outside, and the whole of its bake
is wrong with it: AO baked inside out read 30/255 on the AIM-120C, which shipped inside out once, and
the F-16's intake made its nose see-through. `checkmesh.py` welds each mesh into shells and fails any
nearly closed one whose signed volume is negative. A shell more than a tenth open is not judged, since
a sheet has no inside, so for an open body render the export with back-face culling on, as the F-16's
`render_glb_culled.py` does.

**Coplanar faces.** Two surfaces on one plane make the depth buffer pick a winner per pixel per
frame. In authored work this is a modelling habit rather than a script bug: sink one surface into
the other rather than butting them, and give a cap a different facet count from the tube it caps.

> **`--near-max` is for authored meshes.** The default near-coplanar band is calibrated to the
> generator's 8 mm modelling skin, so on a hand-built model it reports every deliberate panel step
> and shell wall — 451 on the pod, none of them mistakes. `--near-max 0` silences that advisory
> while leaving zero-UV-area and *exact* coplanar overlaps checked in full, because neither of those
> is ever deliberate. Record the residual somewhere a flight will settle it.

---

## 7. Articulation, and the part around it

Writing a subpart's transform each frame moves it. Confirmed in game.

- **`ResetCachedPosMatrixValues()` after the write**, or `Part` serves its cached matrix and the new
  value is silently ignored.
- **A subpart rotates about its own mesh origin.** So export a moving body *recentred on its pivot*
  and put the offset back with `<Position>`. Three copies of that pivot then exist — the model, the
  XML and its definition in `src/KSArmory/KSArmory/` — and `validate-parts.py` is what stops them drifting.
- **Bodies turning on one bearing share one pivot.** The pod's shell and ball do, which is what lets
  the ball sweep its travel without leaving the shroud.
- **SubParts do not nest.** Every `<SubPart>` is placed against the `<Part>`; the mod composes the
  rotations itself.
- **Model a body at its working pose**, and apply motion as a rotation away from that reference. A
  refused write then leaves the part looking right rather than inside-out.

**A shipped part's subpart list is append-only, and a subpart is not renameable.** KSA pairs a
saved part with its definition positionally, so removing a middle `<SubPart>` puts every later one
on the wrong subpart. Adding at the end is free. CLAUDE.md, *Adding a weapon system*, has the engine
behaviour and the repair.

### Three editor gates that fail silently

- **`IsAllowedAsRootPart` rejects a part if *any* connector is `ToSurface`/`FromSurface`.** A vehicle
  roots; a store rides. Pick one.
- **A `<Connector>` with no `<Flags>` is a node connector.** `ToSurface` is the opt-in for radial.
- **Core's `Radial` tag is a `FaceSnapTargetBlacklist`, and the blacklist beats the whitelist** — so
  nothing can be mounted *on* a part carrying it. Right for a store, wrong for anything meant to
  carry one.

`docs/KSA-MODDING-NOTES.md` has all three with the decompiled evidence.

**A round's mesh must be *centred* on its origin, not merely modelled about it.** Fire control
seats a round half a `MunitionProfile.BodyLength` back from the tube mouth, so it takes the mesh
origin for the body's centre: an ogive reaching further forward than the base reaches aft puts the
seated round that far off where it fires from. Invisible in Blender, and checked by
`validate-parts.py`.

### Clearance

```bash
./tools/model/checkswept.py     # every launcher that trains names where its travel was swept
```

**The sweep itself is done in Blender, before the export**: a `BVHTree` per body, each moving body posed
through its whole travel and `overlap`ped with every other. A freely-pointing head has no axis to step, so
its travel is solved separately. Then name it in that tool's `SWEPT`, which fails a launcher that trains
and is not there.

**Bodies share planes whether or not they move**, and `checkmesh.py` reads one mesh at a time — so the check that matters there is
the cross-body plane pass inside `validate-parts.py`, which places each body as the part XML does
and looks for faces two *different* subparts share. It reads `<Rotation>` as well as `<Position>`,
which it has to: a round seated on a rail is placed with a quarter turn onto the tube axis, and a
pass using position alone lays the body across the launcher and finds nothing.

**And `_ColPrim_` is a source of numbers, not something KSA reads out of your `.glb`.** The engine
takes the collider from `<Collider>` in the GameData XML. Authoring the node is Core's convention
and a convenient place to measure from; declaring the box from the mesh bounds is equally valid,
and is what the AMRAAM rail does.

**A `_ColMesh_` hull is read out of the `.glb`, but only from a `HostOnly` atlas.** A `<ConvexHull>`
names its mesh, and since KSA 2026.12.7.6067 an ordinary `<MeshAtlas>` registers no mesh named
`_Col...`. Declare the file a second time with `HostOnly="true"` and a `<Meshes>` list of those names, as
the F-16 does, or export them into a collision atlas of their own as Core does.

---

## 8. The generated parts that already exist

Two parts — the LAU-7 rail and the EO director — are built by
`tools/model/atlas.py` and its modules into one atlas sharing one palette material.
**Keep it working; do not extend it.**

Before reusing a generated body for a new store: the hook spacing is an interface — the generated
beam's hooks are 14 inches apart, a B61-12's lugs 30 — and nothing in the toolchain checks that a
round's lugs line up with the rack it hangs from.

If you do have to touch it:

- `./tools/model/build.sh` rebuilds the atlas and textures. Blender is a **Windows** binary, so
  `--python` needs `wslpath -w` and outputs want `C:\…` paths. Blender 5.2 has no
  `BLENDER_EEVEE_NEXT` — use `BLENDER_EEVEE`.
- **`box()` inflates every primitive by a skin plus a per-box jitter**, which is what keeps faces off
  each other's planes. The jitter runs off one seed, **so inserting or moving a `box()` call
  reshuffles every box after it** and the damage lands somewhere unrelated. Append new groups last,
  and set `_group` around an existing call rather than moving the call.
- `cyl()` gets no jitter, so coaxial primitives need a different facet count or a `cone()`.
- The palette trick — every face UV'd to one flat swatch — is why there is no unwrap step. Right for
  parametric geometry, wrong for anything wanting observed detail, which is the whole reason new
  work is authored.
- **The atlas is not byte-reproducible.** The exporter does not order triangles stably, so `git
  status` showing it modified means nothing. Ask `checkmesh.py --compare` and revert if the geometry
  is unchanged.

---

## 9. Checklist for a new asset

1. **Model it in Blender over MCP**, in part space (§4), to the export contract (§3).
2. **Frame it in their viewport, send the fixed views, and wait.** The geometry is signed off or
   it is not finished. Nothing below this line is cheap to redo — see *Stop before you bake* above.
3. **Unwrap the whole part into one atlas** and bake Diffuse / Normal / ORM (§5).
4. **Export** with +Y Up off, all transforms applied, orphans purged, moving bodies recentred on
   their pivots and rounds centred on their own.
5. **`checkmesh.py --near-max 0`** — node/mesh names, zero-UV-area triangles, inside-out shells,
   coplanar overlaps.
6. **`preview-glb.py`** — look at what actually left Blender. It renders the file *naively*, node
   transforms and all, so a multi-body atlas shows each body in its own frame: a rail along +Y and
   its round along +X will cross each other, and that is correct rather than a fault.
7. **Declare it**: a `<SubPart>` per moving body, a `<Part>`, and a `<PartGameData>` with the collider
   read off `_ColPrim_` or off the mesh bounds, mass and editor tags.
8. **Define it** in a file in `src/KSArmory/KSArmory/`: a `<Launcher>`, `<Optic>`, `<SearchSet>` or
   `<Dispenser>` on its part Id, which also gives the part its panel row (`docs/WEAPON-PACKS.md`).
9. **`validate-parts.py`**, then **`./tools/check-all.sh`**.
10. **Deploy it, and look at what you are replacing first.** `./tools/deploy.sh` overwrites the
    installed mod wholesale, so a build from a worktree quietly removes whatever the last build
    had that yours does not. Check the branch and the mods folder before installing over them.
11. **Fly it.** The suite cannot see what KSA does with the transforms. Record it in `CHECKLIST.md`,
    and do not call a behaviour fix fixed until it has been seen in game.
