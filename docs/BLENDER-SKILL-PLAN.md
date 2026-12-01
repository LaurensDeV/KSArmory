# Improving the ksa-blender skill

**A plan, not a record.** It comes from reading `.claude/skills/ksa-blender/SKILL.md` against the 17
past sessions that drove Blender over MCP, from 2026-09-26 to 2026-11-26:

- **KSArmory, 12 sessions:** IRST, RV seepage, Zuni, M197, AMRAAM normals, slide-off rail, AMRAAM
  and HARM T-hangers, post-boost bus, LITENING, Meteor pylon, Storm Shadow.
- **Other mods, 5 sessions:** the KSACars bus, the treasure chest, the abyss sub, the mouse on a leash
  and the hand-held guns.

## What the sessions show

**Counts.**
- **Calls.** There were 1,256 Blender MCP calls. 62% of them were `execute_blender_code`.
- **Docs searches: none.** No session ever called `search_api_docs`, `search_manual_docs` or
  `get_python_api_docs`. That holds even though the skill's §1 is built around "look things up".
- **Errors.** 38 calls came back with an error. Most cost little.
- **Where the time actually went.** Design rounds, with Claude misreading or overreaching a
  directional instruction, and with Claude building camera rigs because the screenshot tool kept
  returning black.

**What works and should stay as it is.**
- **The sign-off gate.** It was honoured every time it was loaded, and the user answers it crisply.
  The sessions that skipped it are the ones the skill was not loaded in, and they collected their
  corrections after export. The abyss sub took five in one turn.
- **The bake recipe:**
  - one pass per call, saved at once;
  - the key-colour fill, `use_clear=False`, then `dilate-atlas.py`;
  - metalness through EMIT;
  - min, mean and max checked after every pass.

  The RV re-bake matched the shipped texture bit for bit outside the band it fixed. The stats check
  caught the IRST's all-zero metal map.
- **The checks.** `checkmesh.py --near-max 0` after every export, and `libraries.load` to inspect a
  file without opening it.

**What the skill says that practice contradicts.**

| Skill says | What happened | Change |
| --- | --- | --- |
| "Ask them to look, do not send them pictures" | **Every session sent renders.** The user asked for them ("Then show me renders" ×3 in IRST) and sent back annotated screenshots of their own. | Frame the viewport **and** send renders from fixed views, the underside included. |
| Look with the viewport screenshot | It came back **black** in 8 of 12 KSArmory sessions, each costing 3–8 calls. `render_viewport_to_path` then failed on "No camera found". | Name the fallback and ship it as a script (see §P4). |
| "Not written as a headless Python script" | **Every model** was a parametric build script, exec'd inside the live session. The user, after asking: "so the .blend is still the single source of truth? then its fine". | Bless that pattern explicitly. What is ruled out is batch Blender with no session. |
| Keep the script in the scratchpad | Every session kept its scripts in `Documents\KSArmory-art\<Name>_scripts`, beside `_bake`, `_export` and `_review`. A crash once wiped the scratchpad. | Make the art-folder layout the stated convention. |
| Connection trouble is WSL loopback or the wrong addon | **Every failure was Blender not open, or its server not started.** | Lead with "is it running, is Start MCP Server pressed". |
| Removing a `<SubPart>` throws and terminates the game | Stale since 5801 (CLAUDE.md, *Adding a weapon system*). | Point to CLAUDE.md, do not restate it. |
| `<Mesh Id="…">` must match the atlas | The XML is `<Mesh Ref=` since 5801. | Fix. |

**The biggest waste is interpretation, not tooling.**

The LITENING took about 35 corrections over 2 hours before sign-off. Several were one instruction read
backwards:
- "I meant the opposite"
- "you did it the wrong way around"
- "the lugs rotate the wrong way"

Other sessions show the same pattern:
- **Meteor:** "you have put the shape upside down".
- **Storm Shadow:** the user's 3.74 m model was rescaled to 5.1 m, unasked: "all those changes were
  unnecessary".
- **Rail:** "a copy of the current ejector" was rebuilt from LAU-127 numbers instead: "why is the shape
  so different".
- **IRST:** the first blockout used no reference at all.
- **Not shown:** a concave underside the renders never showed, and a reviewer's "low-medium
  confidence" width built in without checking it against the photos.

**Knowledge rediscovered in session after session**, none of it in the skill:

- **MCP and environment**
  - The MCP `result` must be a dict (12+ errors in 8 sessions).
  - A bake fails on objects hidden in the view layer.
  - Reference and preview collections must be hidden from render before a bake.
  - The glTF exporter's bpy keyword names differ from its UI labels and moved in 5.2. Introspect
    `export_scene.gltf.get_rna_type().properties`.
  - `uv.select_overlap` needs a UV-editor context in Blender 5.
  - `dilate-atlas.py` needs numpy and PIL, so do not run it with `python3 -I`.
- **Meshes and materials**
  - Thin UV triangles collapse to zero area once stored as float32.
  - `material_index` set through bmesh can silently come back all zero.
  - A coordinate-rule mask needs a bound on every side.
  - KSA glass (`<PartModelGlass>`, about 75% opacity).
  - Inside-out bodies: `checkmesh.py` does not catch them (AMRAAM, KSACars wheels).
- **Frames**
  - The mesh frame against the part frame: briefs say "nose +X", while §4 says the nose is +Y.
- **Two recurring jobs with no recipe**
  - **Importing an artist's `.blend`** (Zuni, M197, Storm Shadow): work on a copy, never rescale
    it, expect slivers and coplanar faces from the artist's mesh.
  - **Adding a piece to a shipped, baked asset** (lugs and hangers, three times): unwrap into empty
    atlas space, bake, composite only the new islands, diff against the shipped maps.

**The same helpers were rewritten in nearly every session:**
- review renders from fixed cameras;
- a per-pass bake;
- the ORM compose;
- a one-atlas unwrap with overlap and coverage counts;
- export: purge, name sync, `_VM` twins;
- a `.glb` inspector;
- an outward-normal check.

The best versions sit outside the repository, in `KSArmory-art\YAL1_scripts`, `IRST_scripts` and
`Amraam_scripts`. Later sessions found them by accident.

**Three copies of the skill disagree.**
- **Where the copies are.** KSArmory's runs to 472 lines and KSACars' to 389; KSAGolf has a third.
- **Contradictions:** whether +Z is the host's right or its left, and whether renaming a subpart is
  safe.
- **What KSACars lost.** It dropped the Blender 5 `uv_select_vert` note. Its bus session then hit
  exactly that error.
- **What KSArmory lacks.** It has nothing about the other three loaders:
  - a mod's `<GltfFile>`, in metres, Z up;
  - a character prop, in centimetres;
  - a skinned mesh, Y up, one clip per file.

  It also has nothing about the kitten as a size reference. The 5 non-KSArmory sessions never loaded
  the skill on their own.

## The plan, in order

**P1 and P2 are done.** P3–P6 are open.

### P1 — Correct what is wrong (one `docs(skill)` commit)

1. **Replace "do not send pictures" with "frame and send".**
   - Frame the viewport with `jump_to_view3d_object_by_name`.
   - Send renders from a fixed set of views: front, side, top, **underside**, and three-quarter.
   - Say the user may answer with annotated screenshots.
2. **Restate the authoring rule.**
   - A build script in the art folder, exec'd in the live session, is the normal way to model.
   - The `.blend` is still the source.
   - What is ruled out is headless Blender with no session.
3. **Rewrite *When the connection is down*.**
   - First check that Blender is open and **Start MCP Server** has been pressed.
   - WSL networking and the wrong addon come after.
4. **Delete or fix the stale lines:**
   - the subpart `IndexOutOfRange` claim, which should point to CLAUDE.md;
   - `<Mesh Id` should read `<Mesh Ref`;
   - the scratchpad script location.

### P2 — How to take an instruction (new §, near the top, beside the gate)

The rules that would have saved most of the LITENING's two hours:

- **Reference before blockout.**
  - Say which real part this is, and gather photos or an orthographic sheet first.
  - Measure off the sheet, and check whether a view is mirrored.
  - Check a reviewer's low-confidence claim against the photos before building it.
- **Restate any directional instruction before rebuilding.**
  - Ask: indent or on top? Which way does it rotate? Which end?
  - One line costs less than a round.
- **Do only what was asked.**
  - Never rescale or "improve" a model somebody else authored.
  - "Start from X" means copy X.
- **Offer A/B/C when the shape is a design choice.** That worked first time on the bus.
- **Settle articulation before sign-off**: hinges, stow poses, folding fins. A hinge added after
  the bake cost the Storm Shadow an AO re-bake.
- **For anything held, sat in or walked through, bring in the reference kitten first.** The AWP went
  through the body three times.

### P3 — Missing recipes (new short sections)

1. **Importing somebody else's `.blend`.**
   - Work on a copy in the art folder.
   - Make the export copies in part space, recentred on their pivots, and hide the originals.
   - Expect zero-UV slivers, coplanar faces, and an "Auto Smooth" geometry-nodes modifier, which is
     shading only.
   - Use the per-artist texture scripts (`m197-textures.py` and its siblings).
   - State whether the gate applies.
2. **Adding a piece to a shipped, baked asset.**
   - Unwrap only the new faces into empty atlas space.
   - Bake those islands, composite them in, and report the changed texels.
3. **Mesh frame against part frame.** How a store's mesh with its nose along +X becomes +Y through
   the `<Rotation>` in the XML.
4. **A troubleshooting table** for every item in the "knowledge rediscovered" list above. One line
   each: symptom → cause → fix.

### P4 — A committed toolkit (`tools/model/blender/`, `chore(model)`)

Harvest the best of `KSArmory-art\*_scripts` into modules any session can `exec`. Each should be
parameterised by the object names and the art folder, and each should restore the scene state it
touches.

| Script | Replaces |
| --- | --- |
| `look.py` | the hand-built review cameras. Workbench renders of named views into `<Name>_review`, the underside always included. It is also the black-screenshot fallback |
| `unwrap.py` | a one-atlas `smart_project`, `average_islands_scale` and pack, reporting overlap per object, coverage and zero-area UVs |
| `bake_pass.py` | `PASS=COLOR\|ROUGH\|METAL\|NORMAL\|AO`. It fills with a key colour, unhides what it bakes and hides the rest, does metal via EMIT, saves at once, and reports min, mean and max and the key texels left |
| `compose.py` | ORM from the passes, then `dilate-atlas.py`. In `--patch` mode it composites only new islands into shipped maps |
| `export_part.py` | purge with fake users kept, name the mesh after its object, `_VM` twins, the contract settings read from the exporter's own RNA, then `checkmesh.py` |
| `audit.py` | inside-out pieces by signed volume, non-manifold edges, material-index counts, sliver edges after a boolean |

Two further changes:
- **Add the inside-out check to `checkmesh.py` as well,** so it gates authored exports.
- **Add `glbinfo.py`**: nodes, transforms, materials and bounds, and `--diff` against the shipped
  file.

The skill then says "use these" rather than restating their logic. That shrinks §5 and stops the
rewrites.

### P5 — The hand-off (a template in the skill)

Nearly every art session ended with "give me a handoff for the other Claude", and the bus needed two
tries. A fixed template would carry:
- the files and where each goes;
- the part and subpart Ids, pivots and collider;
- any seat or hanger heights that changed (the HARM's posts moved from Y 0.185 to 0.158);
- the checks run and their residuals;
- what is still unverified in game.

### P6 — Structure and reach

1. **Split `SKILL.md`.** Keep the workflow, the gate, P2 and the checklist in it, under about
   200 lines. Move the export contract, baking, articulation and troubleshooting into reference files
   beside it. At 472 lines, sections like the generator's §8 load into every session that never
   touches it.
2. **One mod-neutral skill at user level (`~/.claude/skills/ksa-blender`)**, holding:
   - the loop and the gate;
   - the MCP contract and the toolkit's usage;
   - the four loaders' conventions: part atlas, `<GltfFile>`, character prop, skinned clip;
   - the kitten reference and its measured sizes;
   - glass, interiors and the 1,024-instance cap;
   - the 5801 XML shape.

   KSArmory keeps a short project skill for what is its own: weapons, rounds, rails, the generator
   and the art-folder names. KSACars' and KSAGolf's copies become pointers.
   - **Settle the two contradictions first:** +Z as the host's left on a standing part has been flown
     here, and a rename is unsafe.
3. **Sharpen the description** so it triggers on "Blender", "model", "mesh", ".glb" or "texture" in
   any KSA mod. Today it loads only when named.
4. **One line on auto mode.** Weapons art trips the classifier, so start an art session outside it.
   The memory `classifier-stops-long-weapons-prose` already says so for prose.

## How to tell it worked

- **Fewer calls lost to tooling.** The next two art sessions should spend no calls on black
  screenshots, camera rigs, `result` type errors or hidden-object bakes.
- **Fewer correction rounds.** Count the rounds before sign-off against the LITENING's ~35 and the
  IRST's ~23 versions.
- **No helper rewritten.** A session that writes a bake, unwrap, export or look script from scratch
  is one the toolkit missed.
