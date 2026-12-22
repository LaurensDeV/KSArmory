"""
Builds the generated mesh atlas, headless: the LAU-7 rail and its AIM-9J in sidewinder.py, and the EO
director in optic.py. This is the entry point and the primitives they share.

Run through tools/model/build.sh rather than by hand - Blender is a Windows binary and needs
Windows paths for both the script and its output.

    blender --background --python atlas.py -- <outdir> <palette.json> <diffuse.png>

Produces in <outdir>:
    KSArmory_MeshAtlas.glb      every subpart mesh plus its editor-preview variant
    muzzles.json                what tools/validate-parts.py holds the definitions to
    preview_*.png               renders, so the shapes can be judged without the game

## Coordinate system

Part space, which is glTF file space - the exporter runs with export_yup off, so Blender
coordinates *are* the coordinates KSA reads out of the atlas and the ones <Transform> and
<LocationAsmb> in the part XML are expressed in. +X is out of the face a part attaches to and +Y
along its host's long axis.

## Texturing

One material, one palette atlas, and every face UV-mapped to a small patch of a flat swatch -
see palette.py. Each primitive is created with a swatch name and gets its UVs written
immediately, so there is no unwrapping step and nothing to get out of sync.
"""

import json
import random
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

# Blender runs this by path, so its directory is not on sys.path.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import optic
import sidewinder


argv = sys.argv[sys.argv.index("--") + 1:]
OUT_DIR = argv[0]
PALETTE_PATH = argv[1]
DIFFUSE_PATH = argv[2]

# Exporting is the slowest phase after rendering and produces a file nothing reads when the
# caller only wants pictures.
EXPORT = "--no-export" not in argv

PALETTE = json.loads(open(PALETTE_PATH).read())["swatches"]

# Every box is grown by this much on each side so abutting parts interpenetrate instead of
# sharing a face plane, plus a per-box, per-axis jitter of up to JITTER on top. See box().
SKIN = 0.006
JITTER = 0.010

_jitter = random.Random(0x9A5D)

# How far into that sequence the rail's boxes start. It is what puts their faces on the planes the
# shipped atlas has.
RAIL_JITTER_START = 180

# UV scale for the per-face projection, and how far from a swatch's centre it may reach: the longest
# face stays well inside its cell, with margin against mip-level bleed. Real UV area on every face is
# what keeps the tangent frame finite; tools/model/README.md has why.
UV_PER_METRE = 0.012
SWATCH_REACH = 0.08

_objects = {}
_group = ""


def project_to_swatch(mesh, uv, centre):
    """Box-projects each face into a small patch centred on one palette swatch.

    The patch is what matters. Collapsing a face's loops onto a single UV would give the same
    flat colour and no seams, but it also gives the face zero UV area - and a renderer deriving
    a tangent frame from that gets a zero-length tangent, whose normalize() is NaN. See
    UV_PER_METRE.

    Everything inside the patch is one flat colour, so the projection's orientation and scale
    are cosmetically irrelevant; they only need to be non-degenerate and consistent.
    """
    cu, cv = centre

    for poly in mesh.polygons:
        normal = poly.normal
        # Any reference not parallel to the face normal gives a usable in-plane basis.
        reference = Vector((0.0, 0.0, 1.0)) if abs(normal.z) < 0.9 else Vector((1.0, 0.0, 0.0))
        tangent = normal.cross(reference)
        if tangent.length < 1e-9:
            tangent = Vector((1.0, 0.0, 0.0))
        tangent.normalize()
        bitangent = normal.cross(tangent)

        origin = poly.center
        for loop_index in poly.loop_indices:
            offset = mesh.vertices[mesh.loops[loop_index].vertex_index].co - origin
            du = max(-SWATCH_REACH, min(SWATCH_REACH, offset.dot(tangent) * UV_PER_METRE))
            dv = max(-SWATCH_REACH, min(SWATCH_REACH, offset.dot(bitangent) * UV_PER_METRE))
            uv.data[loop_index].uv = (cu + du, cv + dv)


def _finish(ob, swatch):
    """Applies the object's transform and paints every loop at one palette swatch."""
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Reuse the layer the add-primitive operators already made. Calling uv_layers.new() here
    # instead silently produces a *second* layer ("UVMap.001") and leaves the generated one
    # first - which is the one the glTF exporter writes as TEXCOORD_0. The model then renders
    # with the whole atlas smeared over every face: candy-striped tubes and magenta wheels.
    mesh = ob.data
    uv = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    project_to_swatch(mesh, uv, PALETTE[swatch]["uv"])

    mesh.materials.append(bpy.data.materials["KSArmoryPalette"])
    _objects[_group].append(ob)
    return ob


def box(size, loc, rot=(0.0, 0.0, 0.0), swatch="hull"):
    """A box, grown on every side by SKIN plus a per-axis jitter unique to this box.

    A uniform skin separates faces that point at each other. Two boxes whose outer faces both sit on
    one constant move together and stay coplanar, which z-fights; only a different growth per box
    parts those. tools/model/checkmesh.py is what proves it worked.

    Cylinders do not go through here, so anything built with cyl() needs its clearance by hand.
    """
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    ob = bpy.context.object
    ob.scale = Vector(tuple(
        size[axis] + 2 * (SKIN + _jitter.random() * JITTER) for axis in range(3)))
    return _finish(ob, swatch)


def fin(chord, span_len, thick, loc, roll, swatch="missile", taper=0.42, sweep=0.55):
    """A clipped delta fin: long root chord, shorter tip, swept leading edge.

    Real control surfaces are not slabs. A rectangular fin reads as a placeholder from any angle
    that shows its planform, and on a round this small the planform is most of what you see.

    Built vertex by vertex rather than from a scaled cube, because the taper and the sweep are
    the whole point and neither survives a uniform scale. Local axes match how the fins are
    placed: X is the chord along the body, Y the thickness, Z the span outward. `taper` is the
    tip chord as a fraction of the root, and `sweep` how far the tip's leading edge sits aft as a
    fraction of the root chord.

    Goes through _finish like everything else, so it gets the same swatch projection - a face
    with no UV area produces a zero-length tangent and NaN shading, which is invisible in
    Blender and sparkles in game.
    """
    half_c, half_s, half_t = chord / 2.0, span_len / 2.0, thick / 2.0
    tip_c = chord * taper
    tip_le = half_c - chord * sweep

    # Root inboard at -Z, tip outboard at +Z; leading edge is +X.
    profile = ((half_c, -half_s), (-half_c, -half_s),          # root: leading, trailing
               (tip_le - tip_c, half_s), (tip_le, half_s))     # tip:  trailing, leading

    verts = [(x, y, z) for y in (-half_t, half_t) for (x, z) in profile]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4),                       # the two flat sides
             (0, 3, 7, 4), (1, 0, 4, 5), (2, 1, 5, 6), (3, 2, 6, 7)]

    mesh = bpy.data.meshes.new("fin")
    mesh.from_pydata(verts, [], faces)
    mesh.validate()

    # Make every face point outwards.
    #
    # from_pydata takes the winding it is given and asks no questions, so a face listed the wrong
    # way round keeps an inward normal. Backface culling then shows straight through it and the
    # fin reads as hollow from whichever side got it wrong - while looking perfectly solid from
    # the other, which is what makes it easy to miss. The add-primitive operators never have this
    # problem, so nothing else in this file needs it.
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    ob = bpy.data.objects.new("fin", mesh)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = Vector(loc)
    ob.rotation_euler = Euler((roll, 0.0, 0.0))

    # Select it, and only it, before handing over.
    #
    # _finish calls transform_apply, which acts on the *selection* rather than on the active
    # object alone. The add-primitive operators leave their new object as the sole selection, so
    # everything built through box() and cyl() satisfies that by accident. An object created
    # with bpy.data.objects.new is not selected at all, so the apply lands on whatever was
    # selected beforehand and leaves this fin's rotation and offset unbaked, which puts the fin
    # off the body axis.
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    return _finish(ob, swatch)


def span(x, y, z, swatch="hull", rot=(0.0, 0.0, 0.0)):
    """A box given as three (lo, hi) pairs - how most of the rail is easiest to think about."""
    size = (x[1] - x[0], y[1] - y[0], z[1] - z[0])
    loc = ((x[0] + x[1]) / 2, (y[0] + y[1]) / 2, (z[0] + z[1]) / 2)
    return box(size, loc, rot, swatch)


def cyl(radius, depth, loc, rot=(0.0, 0.0, 0.0), swatch="metal", verts=24):
    bpy.ops.mesh.primitive_cylinder_add(radius=radius, depth=depth, location=loc,
                                        rotation=rot, vertices=verts)
    return _finish(bpy.context.object, swatch)


def cone(radius_base, radius_tip, depth, loc, rot=(0.0, 0.0, 0.0), swatch="metal", verts=12):
    bpy.ops.mesh.primitive_cone_add(radius1=radius_base, radius2=radius_tip, depth=depth,
                                    location=loc, rotation=rot, vertices=verts)
    return _finish(bpy.context.object, swatch)


def sphere(radius, loc, swatch="glass", segments=20, rings=10):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, location=loc,
                                         segments=segments, ring_count=rings)
    return _finish(bpy.context.object, swatch)


def axis_x(): return (0.0, math.pi / 2, 0.0)
def axis_y(): return (math.pi / 2, 0.0, 0.0)


def new_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

    mat = bpy.data.materials.new("KSArmoryPalette")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(DIFFUSE_PATH)
    tex.interpolation = "Closest"
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8


def join_group(name, recentre=None):
    """Merges one group's primitives into a single named mesh, transforms already applied.

    `recentre` puts a chosen point on the mesh origin, which is what KSA turns a subpart about; the
    part XML puts the offset back with <Position>.
    """
    objs = _objects[name]
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()

    joined = bpy.context.object
    if recentre is not None:
        shift = Vector(recentre)
        for vertex in joined.data.vertices:
            vertex.co -= shift

    joined.name = name
    joined.data.name = name
    return joined


def export(path):
    bodies = ((join_group("sidewinder"), "KSArmory_Subpart_SidewinderRail"),
              (join_group("aim9"), "KSArmory_Subpart_Aim9"),
              (join_group("opticbase"), "KSArmory_Subpart_OpticBase"),
              (join_group("optichead", recentre=optic.HEAD_PIVOT), "KSArmory_Subpart_OpticHead"))

    # KSA looks these up by Id out of the atlas; *_VM is the editor's preview variant, the same
    # geometry here.
    for ob, ident in bodies:
        preview = ob.copy()
        preview.data = ob.data.copy()
        preview.name = preview.data.name = ident + "_VM"
        bpy.context.scene.collection.objects.link(preview)
        ob.name = ob.data.name = ident

    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format="GLB",
        use_selection=False,
        export_apply=True,
        # Off, so the file's axes are the game's. On, Blender swaps Y and Z on the way out.
        export_yup=False,
        export_cameras=False,
        export_lights=False,
    )


def look_at(cam, loc, look):
    """Aims the camera without a TRACK_TO constraint.

    The constraint's up_axis aligns to world Z, and this part's up is world X, so every
    preview came out rolled ninety degrees. Building the matrix directly lets the up
    reference be the part's own up.
    """
    loc, look = Vector(loc), Vector(look)
    forward = (loc - look).normalized()          # cameras look down their local -Z
    up_ref = Vector((1.0, 0.0, 0.0))
    if abs(forward.dot(up_ref)) > 0.98:          # looking straight down: pick another reference
        up_ref = Vector((0.0, 1.0, 0.0))
    right = up_ref.cross(forward).normalized()
    up = forward.cross(right)
    cam.matrix_world = Matrix.Translation(loc) @ Matrix((right, up, forward)).transposed().to_4x4()


def render_previews(out_dir):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 900
    scene.render.resolution_y = 640
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.18, 0.22, 1.0)

    for name, energy, rot in (("key", 4.0, (0.9, 0.35, 0.8)),
                              ("fill", 1.6, (2.2, -0.5, -1.1))):
        data = bpy.data.lights.new(name, type="SUN")
        data.energy = energy
        light = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(light)
        light.rotation_euler = rot

    cam_data = bpy.data.cameras.new("cam")
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def show_only(*groups):
        for name, objs in _objects.items():
            for ob in objs:
                ob.hide_render = name not in groups

    render_sidewinder(out_dir, cam, show_only)

    show_only("opticbase", "optichead")
    look_at(cam, (1.4, 1.9, 1.5), (0.42, 0.0, 0.0))
    scene.render.filepath = os.path.join(out_dir, "preview_optic.png")
    bpy.ops.render.render(write_still=True)
    print("RENDER", scene.render.filepath)


def render_sidewinder(out_dir, cam, show_only):
    """The rail with its round seated, which is the only view that shows whether it fits.

    The two are modelled in different frames - the rail in part space, the round nose-along-+X
    like every body mesh - so the runtime seating is reproduced here: the quarter turn about +Z
    that carries +X onto the tube axis, then the offset to the body line. Restored afterwards,
    because the export is about to read these objects.
    """
    scene = bpy.context.scene
    seat = (Matrix.Translation(Vector((sidewinder.AXIS_X, 0.0, 0.0)))
            @ Matrix.Rotation(math.pi / 2, 4, "Z"))

    rest = [(ob, ob.matrix_world.copy()) for ob in _objects["aim9"]]
    for ob, matrix in rest:
        ob.matrix_world = seat @ matrix

    show_only("sidewinder", "aim9")

    # Three-quarter, pure side, and straight down the body axis. The last is the only one that
    # shows the fins' roll against the rail, which is what decides whether one fouls it.
    for name, loc in (("sidewinder", (3.0, -3.6, 2.2)),
                      ("sidewinder_side", (0.41, 0.0, -4.6)),
                      ("sidewinder_end", (0.41, 2.4, 0.0))):
        look_at(cam, loc, (0.41, 0.0, 0.0))
        scene.render.filepath = os.path.join(out_dir, f"preview_{name}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)

    for ob, matrix in rest:
        ob.matrix_world = matrix


def report_geometry(out_dir):
    """Prints what to paste into the definitions, and writes what validate-parts.py holds them to."""
    emitted = {}
    sidewinder.report(emitted)
    optic.report(emitted)

    with open(os.path.join(out_dir, "muzzles.json"), "w") as fh:
        json.dump(emitted, fh, indent=2)


def main():
    new_scene()

    for _ in range(RAIL_JITTER_START):
        _jitter.random()
    sidewinder.build(sys.modules[__name__])
    optic.build(sys.modules[__name__])

    # Before the export, which recentres the director's head on its pivot.
    render_previews(OUT_DIR)

    if EXPORT:
        glb = os.path.join(OUT_DIR, "KSArmory_MeshAtlas.glb")
        export(glb)
        print("EXPORT_OK", glb)

    report_geometry(OUT_DIR)
    print("DONE")


main()
