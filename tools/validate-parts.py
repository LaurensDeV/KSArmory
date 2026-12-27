#!/usr/bin/env python3
"""
Checks the mod's part XML before it ever reaches the game.

A bad asset Id or a mistyped texture path is a *silent* failure in-game: the part renders
untextured, or invisible, or not at all, with nothing in any log to say why. This walks the
XML and verifies four things:

  1. every placed SubPart Ref resolves, against our own file or against Core's library
  2. every Material Id resolves, likewise
  3. every Mesh Id exists in the mesh atlas the file declares
  4. every file path (<MeshAtlas>, <Diffuse>, <Normal>, <AoRoughMetal>) is actually there

Check 3 is the one that earns its keep -- the mesh names come out of Blender, and nothing
else in the toolchain would notice a rename.

    ./tools/validate-parts.py
    KSA_DIR=/path/to/KSA ./tools/validate-parts.py
    ./tools/validate-parts.py --offline       # without KSA's Core assets, as CI runs it
    ./tools/validate-parts.py --mod-root ../MyWeaponPack

--mod-root checks a weapon pack instead: its mod.toml, the same four checks on its asset XML, and its
KSArmory/*.xml against the parts it declares -- each PartId declared, each drive marker selecting one
subpart, each round's body on its own launcher. The attributes themselves are KSArmory's reader's to
judge, in game.

Exits non-zero if anything is unresolved or the XML is malformed.
"""

import argparse
import copy
import json
import math
import os
import subprocess
import re
import sys
import xml.etree.ElementTree as ET
from importlib import import_module
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parent / "model"))
meshinfo = import_module("meshinfo")

def _ksa_dir() -> Path:
    """The KSA install. tools/ksa-game-dir.sh is the one list of places it can be, so that the
    launcher moving the game -- as the Ahwoo/Neutrino one did -- is a one-file change."""
    if os.environ.get("KSA_DIR"):
        return Path(os.environ["KSA_DIR"])
    try:
        found = subprocess.run([str(Path(__file__).resolve().parent / "ksa-game-dir.sh")],
                               capture_output=True, text=True, timeout=60).stdout.strip()
    except (OSError, subprocess.SubprocessError):
        found = ""
    # Unresolvable is not fatal here: the callers each say what they cannot do without it.
    return Path(found) if found else Path("/nonexistent/Kitten Space Agency")


REPO = Path(__file__).resolve().parent.parent
MOD = REPO / "src" / "KSArmory"
KSA_DIR = _ksa_dir()
CORE = KSA_DIR / "Content" / "Core"

TEXTURE_TAGS = ("Texture",)



def asset_parts(root):
    """The parts a file declares, not the patches a game-data file lays over them by the same Id."""
    return [p for p in root.findall("Part") if p.get("Modify") is None]


def patches(root):
    """The hand-written halves of parts, laid over the generated ones by Id."""
    return [p for p in root.findall("Part") if p.get("Modify") == "Patch"]


def placed_subparts(part):
    """A part's placed subparts: Key is the name the part gives one, Ref the template it places."""
    return part.findall("SubParts/SubPart")

def exists_case_exact(path):
    """True only if the file exists with exactly this name.

    plain is_file() is not enough: Windows and macOS filesystems are case-insensitive, so a
    `Textures/airdefence_diffuse.png` typo loads there and fails on Linux, where KSA also runs.
    Comparing against the real directory listing catches it on any platform.
    """
    if not path.is_file():
        return False
    return path.name in {entry.name for entry in path.parent.iterdir()}


def collect_core_ids(core_dir):
    """Maps element tag -> set of declared Ids across every Core asset XML."""
    declared = {}
    for path in sorted(core_dir.glob("*.xml")):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError as exc:
            print(f"  skipping unparseable {path.name}: {exc}", file=sys.stderr)
            continue
        for el in root.iter():
            ident = el.get("Id")
            if ident:
                declared.setdefault(el.tag, set()).add(ident)
    return declared


def atlas_mesh_names(glb_path):
    """Mesh names inside a .glb, or None if it cannot be read."""
    try:
        gltf = meshinfo.read_glb_json(str(glb_path))
    except Exception as exc:
        print(f"  could not read {glb_path.name}: {exc}", file=sys.stderr)
        return None
    return {m.get("name") for m in gltf.get("meshes", [])}


COLLISION_PRIMITIVES = ("_ColPrim_Box", "_ColPrim_Sphere", "_ColPrim_Capsule", "_ColPrim_Cylinder")


def registered_mesh_ids(atlas_el, names):
    """The Ids an atlas registers its meshes under, by MeshAtlasFileReference.GetMeshId.

    Since 2026.12.7.6067 an atlas not marked HostOnly skips every mesh named "_Col...", so a collider
    hull's mesh has to come from a HostOnly atlas or its part fails to load.
    """
    host_only = atlas_el.get("HostOnly", "false").lower() == "true"
    only = {m.text for m in atlas_el.findall("Meshes/Mesh") if m.text}
    suffix = "_Inverted" if atlas_el.get("Inverted", "false").lower() == "true" else ""
    ids = set()
    for name in names:
        if not name or name.startswith(COLLISION_PRIMITIVES):
            continue
        if not host_only and name.startswith("_Col"):
            continue
        if only and name not in only:
            continue
        ids.add(name + suffix)
    return ids


def check_file(path, core_subparts, core_materials, core_substances, own_prefixes=("KSArmory_",)):
    """Returns (problems, references checked) for one asset XML."""
    problems = checked = 0

    try:
        root = ET.parse(path).getroot()
    except ET.ParseError as exc:
        print(f"  MALFORMED: {exc}", file=sys.stderr)
        return 1, 0

    local_subparts = {el.get("Id") for el in root.findall("SubPart") if el.get("Id")}
    local_materials = {el.get("Id") for el in root.iter("PbrMaterial") if el.get("Id")}

    # Paths are resolved against the XML's own directory, which for this mod is also the mod
    # root -- see the comment at the top of KSArmoryAssets.xml for why those are the same.
    meshes_in_atlas = set()
    for el in root.iter("MeshAtlas"):
        checked += 1
        atlas = path.parent / el.get("Path", "")
        if not exists_case_exact(atlas):
            print(f"  MISSING MeshAtlas Path=\"{el.get('Path')}\"", file=sys.stderr)
            problems += 1
            continue
        names = atlas_mesh_names(atlas)
        if names is None:
            problems += 1
        else:
            meshes_in_atlas |= registered_mesh_ids(el, names)
            print(f"  atlas: {el.get('Path')}  ({len(names)} meshes)")

    for tag in TEXTURE_TAGS:
        for el in root.iter(tag):
            rel = el.get("Path")
            if not rel:
                continue          # referenced by Id instead, which the Core check covers
            checked += 1
            if not exists_case_exact(path.parent / rel):
                print(f"  MISSING {tag} Path=\"{rel}\"", file=sys.stderr)
                problems += 1

    for el in root.iter("Mesh"):
        ident = el.get("Ref")
        if not ident:
            continue
        checked += 1
        # Only meaningful once this file declares an atlas of its own; a mesh Id could
        # otherwise legitimately live in Core's library.
        if meshes_in_atlas and ident not in meshes_in_atlas:
            print(f"  UNRESOLVED Mesh Ref=\"{ident}\" (not in the declared atlas)", file=sys.stderr)
            problems += 1

    for el in root.iter("SubPart"):
        source = el.get("Ref")
        if not source:
            continue
        checked += 1

        # The mod's own Ids must resolve in its own file, whether or not Core's library could be
        # read.
        #
        # The Core check below is skipped when that library is unavailable - offline, or a
        # different install layout - and this case must not be skipped with it. A SubPart
        # instancing a KSArmory_* template that does not exist kills the game on load with
        # "PartTemplate is null", and detecting that needs no Core: a name used here is declared
        # here.
        if source.startswith(own_prefixes) and source not in local_subparts:
            print(f"  UNDECLARED SubPart Ref=\"{source}\" - no such template in this file",
                  file=sys.stderr)
            problems += 1
            continue

        if core_subparts is None:
            continue
        if source not in core_subparts and source not in local_subparts:
            print(f"  UNRESOLVED SubPart Ref=\"{source}\"", file=sys.stderr)
            problems += 1

    # <Material> names two different things depending on where it sits: a PbrMaterial, which is
    # how something is drawn, and a Substance, which is what it is made of -- named with a Phase.
    for el in root.iter("Material"):
        ident = el.get("Ref")
        if not ident:
            continue
        checked += 1
        if core_materials is None:
            continue
        if (ident in core_materials or ident in local_materials
                or (el.get("Phase") and ident in core_substances)):
            continue
        print(f"  UNRESOLVED Material Ref=\"{ident}\"", file=sys.stderr)
        problems += 1

    for el in root.findall("Part"):
        if el.get("Modify") is None:
            print(f"  part: {el.get('Id')}")
        else:
            print(f"  part: {el.get('Id')}  \"{el.get('DisplayName', '')}\"")

    return problems, checked


def check_fixed_launcher_geometry(profile, munition, key, label):
    """Checks one fixed launcher's tube against what the model script emitted.

    Fixed launchers declare their own tube axis, because they have no pods for their rounds to
    follow. Parameterised rather than written per launcher: a check that reads whichever
    initialiser it finds first passes whatever every other one says. Scoping the regex to the
    named block is the same reason.
    """
    muzzles = REPO / "tools" / "model" / "muzzles.json"
    if not muzzles.is_file():
        return 0, 0

    expected = json.loads(muzzles.read_text()).get(key)
    if expected is None:
        return 0, 0

    text = arsenal_text()
    problems = 0
    checked = 0

    found = _as_match(profile_block(text, profile))
    if found is None:
        print(f"  MISSING {profile}", file=sys.stderr)
        return 1, 1
    block = found.group(1)

    # A directed tube: position and axis together, because a fixed launcher has no pods for its
    # rounds to follow and the axis is the only thing saying which way they leave.
    checked += 1
    tube = re.search(r"Tubes\s*=\s*\[\s*new\(new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\),"
                     r"\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)\s*\)\s*,?\s*\]", block)
    if tube is None:
        print(f"  MISSING {profile}.Tubes", file=sys.stderr)
        problems += 1
    else:
        got = [float(v) for v in tube.groups()]
        want = list(expected["tubes"][0]) + list(expected["tube_directions"][0])
        if any(abs(a - b) > 5e-4 for a, b in zip(got, want)):
            print(f"  STALE {profile}.Tubes = {tuple(got)}, "
                  f"mesh says {tuple(want)}", file=sys.stderr)
            problems += 1

    checked += 1
    offset = re.search(r"MuzzleForwardOffset\s*=\s*([\d.]+)\s*,", block)
    if offset is None:
        print(f"  MISSING {profile}.MuzzleForwardOffset", file=sys.stderr)
        problems += 1
    elif abs(float(offset.group(1)) - expected["muzzle_forward_offset"]) > 5e-4:
        print(f"  STALE {profile}.MuzzleForwardOffset = {offset.group(1)}, "
              f"mesh says {expected['muzzle_forward_offset']}", file=sys.stderr)
        problems += 1

    # The round seats half a body length back from the tube mouth, so a BodyLength that does not
    # match the mesh hangs it off the end of its own rail.
    checked += 1
    round_block = re.search(rf"{munition}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};", text, re.S)
    body = (None if round_block is None
            else re.search(r"BodyLength\s*=\s*([\d.]+)f\s*,", round_block.group(1)))
    if body is None:
        print(f"  MISSING {munition}.BodyLength", file=sys.stderr)
        problems += 1
    elif abs(float(body.group(1)) - expected["body_length"]) > 5e-4:
        print(f"  STALE {munition}.BodyLength = {body.group(1)}, "
              f"mesh says {expected['body_length']}", file=sys.stderr)
        problems += 1

    if problems == 0:
        print(f"  {label} geometry: 1 tube and its round match the mesh")

    return problems, checked


# Bodies cut out of one another: a closed door meets the walls of its own hole edge to edge, and
# neither edge can be seen.
CUT_FROM = {("KSArmory_Subpart_F16Body", "KSArmory_Subpart_F16MainGearLDoor"),
            ("KSArmory_Subpart_F16Body", "KSArmory_Subpart_F16MainGearRDoor")}


def check_cross_body_planes():
    """Looks for faces shared between two different subparts, placed as the XML places them.

    checkmesh.py analyses one mesh at a time, so a plane shared by two *bodies* — a turntable
    resting exactly on the cap of its mast — is invisible to it and z-fights in game like any
    other coincident pair. Worse when the two ride a common axis, because the fight then rotates.

    This lives here rather than in checkmesh.py because the atlas carries no node transforms: the
    meshes are pivot-local and only this file knows where the XML puts them.
    """
    checkmesh = import_module("checkmesh")

    problems = checked = 0
    for path in sorted(MOD.glob("KSArmory*.xml")):
        root = ET.parse(path).getroot()

        # Definition Id -> the mesh it draws with. The MeshView copy is the same geometry under
        # another name, so it would report every body as fighting itself.
        mesh_of = {}
        for sub in root.findall("SubPart"):
            model = sub.find("Components/PartModel/Mesh")
            if sub.get("Id") and model is not None and model.get("Ref"):
                mesh_of[sub.get("Id")] = model.get("Ref")

        atlases = []
        for atlas in root.findall(".//MeshAtlas"):
            glb = MOD / (atlas.get("Path") or "")
            if glb.is_file() and atlas.get("HostOnly") != "true":
                gltf, binary = checkmesh.read_glb(str(glb))
                atlases.append((gltf, binary, {m.get("name") for m in gltf.get("meshes", [])}))

        # One part at a time. Two bodies can only z-fight if they are drawn together, and bodies
        # belonging to different parts never are -- they are separate things a player attaches
        # separately. Pooling them reports every pair of parts whose mounting faces both sit at
        # X = 0, which is all of them by construction.
        for part in asset_parts(root):
            placements = {}
            for sub in placed_subparts(part):
                mesh = mesh_of.get(sub.get("Ref"))
                if mesh is None:
                    continue
                position = sub.find("Transform/Position")
                origin = ([float(position.get(axis, "0")) for axis in "XYZ"]
                          if position is not None else [0.0, 0.0, 0.0])
                rotation = sub.find("Transform/Rotation")
                euler = ([float(rotation.get(axis, "0")) for axis in "XYZ"]
                         if rotation is not None else [0.0, 0.0, 0.0])
                # A body instanced more than once - the twelve round bodies - would collide with
                # its own copies at rest, which is how they are stowed.
                placements.setdefault(mesh, (origin, euler))

            for gltf, binary, names in atlases:
                here = {mesh: at for mesh, at in placements.items() if mesh in names}
                if len(here) < 2:
                    continue
                checked += len(here)
                for area, (a, b) in checkmesh.cross_body_overlaps(gltf, binary, here):
                    if (a, b) in CUT_FROM or (b, a) in CUT_FROM:
                        continue
                    print(f"  COPLANAR {area * 1e4:.1f} cm² shared by {a} and {b} "
                          f"in {part.get('Id')}", file=sys.stderr)
                    problems += 1

    return problems, checked


def check_subpart_positions():
    """Verifies the asset XML places each articulated subpart where the definitions say its pivot is.

    Every pivot exists three times: in the model, which recentres that mesh on it; in its definition,
    which composes the runtime pose from it; and in the XML, which places the subpart at rest. The
    mod rewrites PositionParentAsmb every frame from the definition's value, so an XML that disagrees
    looks correct until the drives run and then snaps.

    Also checks each marker resolves to exactly one subpart. LauncherPart.FindSubPart matches on
    the Id *containing* the marker and takes the first hit, so two matches is a silent coin toss.
    """
    text = arsenal_text()

    def vector(field):
        match = re.search(
            rf"{field}\s*=\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", text)
        return [float(v) for v in match.groups()] if match else None

    def marker(field):
        match = re.search(rf'{field}\s*=\s*"([^"]+)"', text)
        return match.group(1) if match else None

    # Every launcher, not the first one the regex happens to find. Reading `text` whole checks
    # one profile and silently ignores the rest, which lets a launcher carry markers matching
    # none of its own subparts and drives that therefore never resolve.
    profiles = re.findall(
        r"public static readonly LauncherProfile (\w+) = new\(\)\s*\{(.*?)\n\s*\};",
        text, re.S)

    turret_pivot = vector("TurretPivot")
    if turret_pivot is None:
        print("  MISSING TurretPivot", file=sys.stderr)
        return 1, 1

    # Marker, and the offset from the traverse axis. The turret sits on the axis itself.
    assemblies = (("TurretMarker", None),
                  ("PodsMarker", "PodPivotFromTurret"),
                  ("GunsMarker", "GunPivotFromTurret"),
                  ("RadarMarker", "RadarPivotFromTurret"),
                  ("OpticBaseMarker", "OpticBaseFromTurret"),
                  ("GunCylinderMarker", "GunCylinderPinFromTurret"),
                  ("GunRodMarker", "GunRodPinFromTurret"),
                  ("GunFeedMarker", "GunFeedPivotFromTurret"),
                  ("GunRotorMarker", "GunRotorPivotFromTurret"))

    # Per part, not across the whole mod. LauncherPart.FindSubPart searches one launcher's own
    # subparts, so a marker only has to be unique within its part -- and with several launchers
    # registered, a global check calls "Turret" ambiguous for a configuration that runs correctly.
    by_part = {}
    for path in sorted(MOD.glob("KSArmory*.xml")):
        for part in asset_parts(ET.parse(path).getroot()):
            here = {}
            for sub in placed_subparts(part):
                position = sub.find("Transform/Position")
                if position is None or sub.get("Key") is None:
                    continue
                here[sub.get("Key")] = [float(position.get(axis, "0")) for axis in "XYZ"]
            if here:
                by_part[part.get("Id")] = here

    problems = checked = 0

    for profile_name, body in profiles:
        def field(f, scope=body):
            m = re.search(rf'{f}\s*=\s*"([^"]+)"', scope)
            return m.group(1) if m else None

        part_id = field("PartId")
        placed = by_part.get(part_id, {})
        if not placed:
            # A launcher whose part places no subparts has nothing to check.
            continue

        problems_here, checked_here = _check_markers(profile_name, body, placed, assemblies)
        problems += problems_here
        checked += checked_here

    return problems, checked


def _check_markers(profile_name, body, placed, assemblies):
    """Every declared assembly of one launcher resolves to exactly one of its own subparts.

    And sits where the profile says. Each launcher is measured against its OWN TurretPivot, which
    is the other half of what reading the whole file got wrong.
    """
    def vector(f):
        m = re.search(rf"{f}\s*=\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", body)
        return [float(v) for v in m.groups()] if m else None

    def marker(f):
        m = re.search(rf'{f}\s*=\s*"([^"]+)"', body)
        return m.group(1) if m else None

    problems = checked = 0
    for marker_field, offset_field in assemblies:
        name = marker(marker_field)
        if name is None:
            continue

        hits = [sub_id for sub_id in placed if name.lower() in sub_id.lower()]
        checked += 1
        if len(hits) != 1:
            found = ", ".join(sorted(hits)) or "nothing"
            print(f"  {profile_name}.{marker_field} '{name}' matches {found} -- "
                  f"LauncherPart.FindSubPart needs exactly one", file=sys.stderr)
            problems += 1
            continue

        offset = [0.0, 0.0, 0.0] if offset_field is None else vector(offset_field)
        if offset is None:
            print(f"  MISSING {offset_field}", file=sys.stderr)
            problems += 1
            continue

        turret_pivot = vector("TurretPivot") or [0.0, 0.0, 0.0]
        want = [pivot + delta for pivot, delta in zip(turret_pivot, offset)]
        got = placed[hits[0]]
        if any(abs(a - b) > 5e-4 for a, b in zip(got, want)):
            show = lambda v: "(" + ", ".join(f"{x:g}" for x in v) + ")"  # noqa: E731
            print(f"  STALE <SubPart Key=\"{hits[0]}\"> at {show(got)}, "
                  f"the definitions say {show(want)}", file=sys.stderr)
            problems += 1

    return problems, checked


def check_assets_declared():
    """Verifies every asset XML at the mod root is listed in mod.toml.

    mod.toml names its assets one by one. A file left out is simply never loaded and nothing
    reports it -- no warning at load, no missing-asset error. Whatever it declared then resolves
    to null at the point something first asks for it, which for a character is a crash inside
    KSA's own constructor rather than anything pointing back here.
    """
    toml = MOD / "mod.toml"
    declared = set(re.findall(r'"([^"]+\.xml)"', toml.read_text()))

    problems = checked = 0
    for path in sorted(MOD.glob("KSArmory*.xml")):
        checked += 1
        if path.name not in declared:
            print(f"  UNDECLARED {path.name} -- present but not in mod.toml's assets, so KSA "
                  f"never loads it", file=sys.stderr)
            problems += 1

    for name in sorted(declared):
        if not (MOD / name).is_file():
            print(f"  MISSING {name} -- listed in mod.toml, not on disk", file=sys.stderr)
            problems += 1

    return problems, checked


def check_collider_mesh_refs():
    """Every collider mesh a part names is registered by one of the mod's atlases.

    The hulls sit in the game-data file, which declares no atlas, so check_file never sees them. A
    hull naming a mesh no atlas registers hides the whole part from the editor.
    """
    problems = checked = 0
    registered = set()
    refs = []
    for path in sorted(MOD.glob("KSArmory*.xml")):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        for el in root.iter("MeshAtlas"):
            atlas = path.parent / el.get("Path", "")
            names = atlas_mesh_names(atlas) if atlas.is_file() else None
            if names is not None:
                registered |= registered_mesh_ids(el, names)
        refs += [(path.name, el.get("Ref")) for el in root.iter("Mesh")
                 if (el.get("Ref") or "").startswith("_Col")]
    for where, ident in refs:
        checked += 1
        if ident not in registered:
            print(f"  UNRESOLVED collider Mesh Ref=\"{ident}\" in {where} -- no atlas registers it; "
                  f"a \"_Col\" mesh needs an atlas marked HostOnly", file=sys.stderr)
            problems += 1
    if problems == 0:
        print(f"  {checked} collider mesh reference(s), all registered")
    return problems, checked


def check_asset_id_collisions():
    """No Id may name two different assets, counting the meshes the atlas registers.

    A <MeshAtlas> registers every mesh under its glTF node name, so declaring a SubPart -- or
    anything else -- under that same name puts two assets on one Id and the loader keeps whichever
    it saw first. Nothing fails: the mod loads, the part renders, the game runs. Only an importer
    that enforces uniqueness, such as SpaceDock's, rejects it.
    """
    problems = checked = 0

    # Across the whole mod, not per file: the loader registers one namespace for all of them, and
    # the importer's rule is "declared more than once within this mod". Two files each internally
    # consistent can still collide with each other.
    from_atlas = set()
    declared = {}

    for path in sorted(MOD.glob("KSArmory*.xml")):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue

        for el in root.iter("MeshAtlas"):
            atlas = path.parent / el.get("Path", "")
            if atlas.is_file():
                from_atlas |= set(atlas_mesh_names(atlas))

        # Top-level only: only the direct children of <Assets> register a name.
        for el in root:
            ident = el.get("Id")
            if ident is None:
                continue

            # A Modify entry is laid over another asset by its Id, which is how KSA pairs a part's
            # art with its physics, and Core does the same. It is not a redeclaration.
            if el.get("Modify") is not None:
                continue

            checked += 1

            if ident in declared:
                where, first = declared[ident]
                print(f"  DUPLICATE Id \"{ident}\" on <{first}> in {where} and <{el.tag}> "
                      f"in {path.name}", file=sys.stderr)
                problems += 1
            elif ident in from_atlas:
                print(f"  DUPLICATE Id \"{ident}\" on <{el.tag}> in {path.name} — the atlas "
                      f"already registers a mesh under that name", file=sys.stderr)
                problems += 1

            declared[ident] = (path.name, el.tag)

    if problems == 0:
        print(f"  {checked} asset id(s), none declared twice")

    return problems, checked


def check_body_markers():
    """Verifies every MunitionProfile body and fin marker matches a declared subpart instance.

    A round's drawn body is found by substring: LauncherPart takes every subpart whose instance Id
    *contains* the marker. A marker matching nothing is completely silent -- the round launches,
    flies, fuses and detonates exactly as the log says, and the body simply never leaves the rail.
    That shipped once, as BodyMarker "Bomb" against a subpart declared KSArmory_Rack_Mk8200.

    Checked against the subparts of *the launcher's own part*, not against every subpart in the mod.
    The global form passes a marker that resolves on somebody else's launcher, which is exactly how
    a nuclear rack instancing the Mk 82's bodies shipped with BodyMarker "Mk82": the name existed,
    on the other rack, and the bomb was released invisibly.
    """

    instances = set()
    for path in sorted(MOD.glob("KSArmory*.xml")):
        instances |= set(re.findall(r'<SubPart\s+Key="([^"]+)"\s+Ref=', path.read_text()))

    problems = checked = 0
    text = arsenal_text()

    for munition, body in re.findall(r'(\w+)\s*=\s*new\(\)\s*\{(.*?)\n\s*\};', text, re.S):
        for field in ("BodyMarker", "FinMarker"):
            found = re.search(rf'{field}\s*=\s*"([^"]+)"', body)
            if found is None:
                continue

            marker = found.group(1)
            checked += 1

            if not any(marker.lower() in name.lower() for name in instances):
                print(f"  MISSING subpart for {munition}.{field} = \"{marker}\" — no declared "
                      f"subpart instance contains it, so the round body never moves",
                      file=sys.stderr)
                problems += 1

    # A gun round's BodyModel names a template, not an instance: every shell is drawn as that
    # template's model, and a name matching nothing draws every shell as a streak with no word.
    templates = set()
    for path in sorted(MOD.glob("KSArmory*.xml")):
        templates |= set(re.findall(r'<SubPart\s+Id="([^"]+)"\s*>', path.read_text()))

    for munition, body in re.findall(r'(\w+)\s*=\s*new\(\)\s*\{(.*?)\n\s*\};', text, re.S):
        found = re.search(r'BodyModel\s*=\s*"([^"]+)"', body)
        if found is None:
            continue

        checked += 1
        if found.group(1) not in templates:
            print(f"  MISSING subpart template for {munition}.BodyModel = \"{found.group(1)}\" — "
                  f"its shells draw as streaks only", file=sys.stderr)
            problems += 1

    p, c = check_body_markers_resolve_on_their_own_launcher(text)
    problems += p
    checked += c

    if problems == 0 and checked:
        print(f"  body markers: {checked} match a declared subpart")

    return problems, checked


def part_subparts(part_id):
    """Subpart placement Keys declared inside one <Part>, or None if that Part is not declared."""
    for path in sorted(MOD.glob("KSArmory*.xml")):
        block = re.search(rf'<Part\s+Id="{re.escape(part_id)}"\s*>(.*?)</Part>',
                          path.read_text(), re.S)
        if block is not None:
            return set(re.findall(r'<SubPart\s+Key="([^"]+)"', block.group(1)))
    return None


def check_body_markers_resolve_on_their_own_launcher(text):
    """Every launcher's round has to have a body on *that* launcher's part.

    LauncherPart matches the marker against the subparts of the part it found, so a marker naming a
    subpart of a different launcher resolves nowhere at runtime and the round is invisible.
    """
    problems = checked = 0

    for launcher in registered(text, "Launchers"):
        block = re.search(rf'{launcher}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};', text, re.S)
        if block is None:
            continue

        part = re.search(r'PartId\s*=\s*"([^"]+)"', block.group(1))
        key = re.search(r'Munition\s*=\s*"([^"]+)"', block.group(1))
        if part is None or key is None:
            continue

        round_block = re.search(rf'=\s*new\(\)\s*\{{([^}}]*?Name\s*=\s*"{re.escape(key.group(1))}".*?)\n\s*\}};',
                                text, re.S)
        if round_block is None:
            continue

        marker = re.search(r'BodyMarker\s*=\s*"([^"]+)"', round_block.group(1))
        if marker is None:
            continue                      # a round with no drawn body, which is allowed

        subparts = part_subparts(part.group(1))
        if subparts is None:
            continue                      # check_registered_part_ids reports an undeclared part

        checked += 1
        if not any(marker.group(1).lower() in name.lower() for name in subparts):
            print(f"  UNRESOLVED {launcher}: its round's BodyMarker \"{marker.group(1)}\" matches no "
                  f"subpart of {part.group(1)}, so the round is released invisibly", file=sys.stderr)
            problems += 1

    return problems, checked


def check_markers_select_disjoint_subparts(text):
    """A round's body marker and its fin marker must not select the same subparts.

    Both are matched by *substring* against the launcher's subpart Ids, so a fin instance named
    for the round it belongs to is collected as a round body as well: a one-tube rack reports five
    of them, and the loops that hide and seat round bodies then reach the blades. That is silent —
    the geometry is valid, every other check passes, and the fins simply vanish or are seated as
    though they were bombs.

    Shipped as BodyMarker "B61" against blades declared KSArmory_NukeRack_B61Fin00.
    """
    problems = checked = 0

    for launcher in registered(text, "Launchers"):
        block = re.search(rf'{launcher}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};', text, re.S)
        if block is None:
            continue
        part = re.search(r'PartId\s*=\s*"([^"]+)"', block.group(1))
        key = re.search(r'Munition\s*=\s*"([^"]+)"', block.group(1))
        if part is None or key is None:
            continue

        round_block = re.search(rf'=\s*new\(\)\s*\{{([^}}]*?Name\s*=\s*"{re.escape(key.group(1))}".*?)\n\s*\}};',
                                text, re.S)
        if round_block is None:
            continue
        body = re.search(r'BodyMarker\s*=\s*"([^"]+)"', round_block.group(1))
        fin = re.search(r'FinMarker\s*=\s*"([^"]+)"', round_block.group(1))
        if body is None or fin is None:
            continue                      # nothing to collide

        subparts = part_subparts(part.group(1))
        if subparts is None:
            continue

        checked += 1
        both = [name for name in subparts
                if body.group(1).lower() in name.lower() and fin.group(1).lower() in name.lower()]
        if both:
            print(f"  MARKER COLLISION {launcher}: BodyMarker \"{body.group(1)}\" and FinMarker "
                  f"\"{fin.group(1)}\" both match {', '.join(sorted(both))} — those subparts are "
                  f"collected as round bodies as well as fins", file=sys.stderr)
            problems += 1

    return problems, checked


def check_keys_on_keyed_elements(core_dir):
    """Verifies every `Key` sits on an element whose type takes one.

    KSA refuses a part whose XML puts `Key` on an element whose type is not IKeyed, an inert mass for
    one, and a craft holding the part is then dropped from every save. Which tags take a Key is read
    off Core: a tag Core never keys is reported.
    """
    if core_dir is None:
        return 0, 0
    keyed = set()
    for path in sorted(core_dir.glob("*.xml")):
        try:
            keyed |= {el.tag for el in ET.parse(path).getroot().iter() if el.get("Key") is not None}
        except ET.ParseError:
            continue

    problems = checked = 0
    for path in sorted(MOD.glob("KSArmory*.xml")):
        for el in ET.parse(path).getroot().iter():
            if el.get("Key") is None:
                continue
            checked += 1
            if el.tag not in keyed:
                print(f"  UNKEYABLE <{el.tag} Key=\"{el.get('Key')}\"> in {path.name} -- Core never keys a "
                      f"<{el.tag}>, and KSA refuses the part if its type does not take one", file=sys.stderr)
                problems += 1
    return problems, checked


def check_editor_tags(core_dir):
    """Verifies every <EditorTag> a part names is defined, here or by Core.

    A tag with no <EditorTagDef> is a *warning* in KSA's own log and nothing else: the part still
    loads, still appears under All, and simply has no category of its own. So a typo -- or Core
    renaming a tag under us -- costs a part its place in the picker with nothing failing.

    The flags are the other half and matter more. A tag carries RootPartWhitelist,
    FaceSnapTargetWhitelist and DiameterFilterlist, so moving a part between tags silently changes
    whether it can be a craft's root part and what can attach to it.

    Skips the Core half offline: those definitions live in the game install.
    """
    problems = 0
    checked = 0

    declared = set()
    used = {}

    for path in sorted(MOD.glob("KSArmory*.xml")):
        text = path.read_text()
        declared.update(re.findall(r'<EditorTagDef\s+Id="([^"]+)"', text))
        for tag in re.findall(r'<EditorTag\s+Ref="([^"]+)"', text):
            used.setdefault(tag, path.name)

    if core_dir is not None:
        for path in Path(core_dir).rglob("*.xml"):
            try:
                declared.update(re.findall(r'<EditorTagDef\s+Id="([^"]+)"', path.read_text()))
            except (OSError, UnicodeDecodeError):
                continue

    for tag, where in sorted(used.items()):
        checked += 1
        if core_dir is None and tag not in declared:
            continue                       # offline: Core's own tags are not readable
        if tag in declared:
            continue

        print(f"  UNDECLARED EditorTag \"{tag}\" in {where} -- no <EditorTagDef> defines it",
              file=sys.stderr)
        problems += 1

    if problems == 0 and checked:
        scope = "ours" if core_dir is None else "ours and Core's"
        print(f"  editor tags: {checked} tag(s) used, all declared ({scope})")

    return problems, checked


# Which muzzles.json block each registered launcher's geometry was emitted into, or None where the art
# is authored, and what to call it in a message. main() fails on a registered launcher missing from
# here rather than skipping it.
LAUNCHER_GEOMETRY = {
    "PantsirS1": (None, "Pantsir"),           # authored turret -- AUTHORED_TURRETS below
    "Ciws": (None, "CIWS"),                  # authored gun -- AUTHORED_GUNS below
    "SidewinderRail": ("sidewinder", "rail"),
    "NukeRack": (None, "nuclear rack"),       # beam generated, round authored -- as above
    "AmraamRail": (None, "AMRAAM rail"),      # authored -- see AUTHORED_LAUNCHERS below
    "HarmRail": (None, "HARM rail"),          # authored, as above
    "MirvBus": (None, "Heavy MIRV Bus"),      # authored, clustered -- CLUSTER_LAUNCHERS
    "Lau10": (None, "LAU-10 Zuni pod"),       # authored, clustered, as above
    "ZuniPod6": (None, "Zuni six-round pod"), # authored, clustered, as above
    "Mk42": (None, "Mk 42 mount"),            # authored gun -- AUTHORED_GUNS below
    "M197": (None, "M197 chin turret"),       # authored gun -- AUTHORED_GUNS below
    "Yal1Beam": (None, "YAL-1 laser"),        # fires the director on its part; nothing of its own
    "F16Gun": (None, "F-16 M61A1"),           # internal: an empty subpart places the muzzle, no mesh
    "Aim9J": (None, "AIM-9J on the ejector"),   # authored carriage -- AUTHORED_LAUNCHERS
    "Aim120C": (None, "AIM-120C on the ejector"),
    "Agm88": (None, "AGM-88 on the ejector"),
    "B61": (None, "B61 on the ejector"),
    "Mk82": (None, "Mk 82 on the ejector"),
    "Aim9X": (None, "AIM-9X on its rail"),
    "Aim120CEjected": (None, "AIM-120C on an ejector"),
    "Gbu32": (None, "GBU-32 on the ejector"),
    "GunPod": (None, "GPU-9/A gun pod"),      # authored gun -- AUTHORED_GUNS below
}

# Launchers whose art was authored AND whose weapon is a gun, so there is no tube and no seat to
# check. What can drift instead is each written down twice: the trunnion, as the part XML's <Position>
# for the cannon and for the barrel riding it, against TurretPivot + GunPivotFromTurret; the muzzle,
# as the barrel mesh's forward end against GunMuzzles; and the shell, as its mesh against the
# munition's BodyLength, centred, because fire control takes a round's origin for its centre.
#
#   profile -> (part Id, cannon SubPart, barrel SubPart or None, mesh the muzzle is measured on,
#               munition profile, shell mesh or None, label[, the profile field that mesh is
#               recentred on, when that is not the trunnion])
AUTHORED_GUNS = {
    # Six barrels round a rotor, and every muzzle is on the one elevating mesh: no barrel subpart,
    # no shell body, because a 20 mm round is drawn as a tracer.
    "Ciws": ("KSArmory_Prefab_Ciws", "KSArmory_Ciws_Guns", None,
             "KSArmory_Subpart_Mk15Guns", "Cannon20Mm", None, "CIWS"),
    "Mk42": ("KSArmory_Prefab_Mk42", "KSArmory_Mk42_Cannon", "KSArmory_Mk42_Barrel",
             "KSArmory_Subpart_Mk42Barrel", "Shell5In54", "KSArmory_Subpart_Mk42Shell", "Mk 42 mount"),
    # The muzzles are on the barrel cluster, which is recentred on its spin axis rather than on the
    # trunnion -- the last field names where, so the tip is measured back to the trunnion.
    "M197": ("KSArmory_Prefab_M197", "KSArmory_M197_Gun", None,
             "KSArmory_Subpart_M197Barrels", "Cannon20Mm", None, "M197 chin turret",
             "GunRotorPivotFromTurret"),
    # The cannon is an empty subpart inside the pod, so the pod's mesh is measured from its own origin.
    "GunPod": ("KSArmory_Prefab_GunPod", "KSArmory_GunPod_Cannon", None,
               "KSArmory_Subpart_F35BGunPod", "Cannon25Mm", None, "GPU-9/A gun pod",
               "TurretPivot"),
}

# Launchers whose art was authored rather than generated, and whose geometry is therefore checked
# against the committed mesh and XML instead of against muzzles.json.
#
# The generated path can compare a definition to what the model script printed, because that script
# is in the repository and anyone can rerun it. An authored part's source is a .blend that is
# deliberately not, so there is nothing to rerun and nothing to print -- and the numbers still
# exist three times over: in the mesh, in the seat position the part XML declares, and here.
#
#   profile -> (part Id, seated round's SubPart Id, round's mesh Id, munition profile, label)
#
# The mesh may be a tuple of meshes in the round's own frame, whose bounds are the round's: the Mk 82's
# nose is its fuze vane, a body of its own.
AUTHORED_LAUNCHERS = {
    "AmraamRail": ("KSArmory_Prefab_AmraamRail", "KSArmory_Amraam_Round00",
                   "KSArmory_Subpart_Amraam", "Missile120C", "AMRAAM rail"),
    "HarmRail": ("KSArmory_Prefab_HarmRail", "KSArmory_Harm_Round00",
                 "KSArmory_Subpart_Harm", "MissileAgm88", "HARM rail"),
    "Aim120C": ("KSArmory_Prefab_Aim120C", "KSArmory_Amraam_Amraam_Round00",
                "KSArmory_Subpart_Amraam", "Missile120C", "AIM-120C on the ejector"),
    "Agm88": ("KSArmory_Prefab_Agm88", "KSArmory_Harm_Harm_Round00",
              "KSArmory_Subpart_Harm", "MissileAgm88", "AGM-88 on the ejector"),
    "B61": ("KSArmory_Prefab_B61", "KSArmory_Bomb_B6100",
            "KSArmory_Subpart_B61", "NukeB61", "B61 on the ejector"),
    "Mk82": ("KSArmory_Prefab_Mk82", "KSArmory_Snakeye_Body00",
             ("KSArmory_Subpart_Mk82", "KSArmory_Subpart_Mk82Vane"), "BombMk82", "Mk 82 on the ejector"),
    "Aim9X": ("KSArmory_Prefab_Aim9X", "KSArmory_Aim9X_Round00",
              "KSArmory_Subpart_F35BAIM9X", "Missile9X", "AIM-9X on its rail"),
    "Aim120CEjected": ("KSArmory_Prefab_Aim120CEjected", "KSArmory_AmraamEjected_Amraam_Round00",
                       "KSArmory_Subpart_Amraam", "Missile120C", "AIM-120C on an ejector"),
    "Gbu32": ("KSArmory_Prefab_Gbu32", "KSArmory_Gbu32_Jdam_Body00",
              "KSArmory_Subpart_F35BGBU32", "BombGbu32", "GBU-32 on the ejector"),
    # Its beam is generated and its round is not, so only the round is checked here. The beam
    # carries no geometry its definition names -- the seat and the tube both come off the round.
    "NukeRack": ("KSArmory_Prefab_NukeRack", "KSArmory_NukeRack_B6100",
                 "KSArmory_Subpart_B61", "NukeB61", "nuclear rack"),
}


# Authored launchers that traverse and carry both tubes and barrels. Their pivots are held to the part
# XML by check_subpart_positions; what is measured here is the mesh.
#
#   profile -> (elevating tube mesh, barrel mesh, round mesh, munition profile, label)
AUTHORED_TURRETS = {
    "PantsirS1": ("KSArmory_Subpart_PantsirPods", "KSArmory_Subpart_PantsirGuns",
                  "KSArmory_Subpart_PantsirMissile", "Missile57E6", "Pantsir"),
}

# How far around a bore's axis its own mouth is looked for (m): under half the 0.30 m between the
# Pantsir's tubes, and short of the 44 mm at which one barrel's velocity gauge reaches its neighbour.
TUBE_REACH, BARREL_REACH = 0.14, 0.04


def check_authored_turret_geometry(profile, tube_mesh, barrel_mesh, round_mesh, munition, label):
    """Measures one authored turret's tube mouths, muzzles and round on the committed mesh.

    A tube or muzzle in the wrong place fails nothing in a build: the launcher trains, and rounds
    appear in mid-air beside it.
    """
    checkmesh = import_module("checkmesh")
    text = arsenal_text()
    block, round_block = profile_block(text, profile), profile_block(text, munition)
    if block is None or round_block is None:
        print(f"  MISSING {profile} or {munition}", file=sys.stderr)
        return 1, 1

    wanted = (tube_mesh, barrel_mesh, round_mesh)
    points = {}
    for path in sorted(MOD.glob("KSArmory*.xml")):
        for atlas in ET.parse(path).getroot().findall(".//MeshAtlas"):
            glb = MOD / atlas.get("Path", "")
            if not glb.is_file():
                continue
            names = {m.get("name") for m in meshinfo.read_glb_json(str(glb)).get("meshes", [])}
            if not names.intersection(wanted):
                continue
            gltf, binary = checkmesh.read_glb(str(glb))
            for mesh in gltf["meshes"]:
                if mesh.get("name") in wanted:
                    points[mesh["name"]] = [p for prim in mesh["primitives"] for p in
                                            checkmesh.read_accessor(gltf, binary, prim["attributes"]["POSITION"])]

    problems = checked = 0

    def report(kind, message):
        nonlocal problems
        print(f"  {kind} {message}", file=sys.stderr)
        problems += 1

    for name in wanted:
        if name not in points:
            report("MISSING", f"mesh {name} in any declared atlas")
    if problems:
        return problems, len(wanted)

    def number(field, scope=block):
        m = re.search(rf"{field}\s*=\s*(-?[\d.]+)f?\s*,", scope)
        return float(m.group(1)) if m else None

    def vectors(field):
        m = re.search(rf"{field}\s*=\s*\[(.*?)\]", block, re.S)
        return [tuple(float(v) for v in t) for t in re.findall(
            r"new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", m.group(1))] if m else []

    def pivot(field):
        m = re.search(rf"{field}\s*=\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", block)
        return [float(v) for v in m.groups()] if m else None

    # Each bore is looked for where the definition puts it: the mesh's own mouth has to be there, at
    # that reach, with the axis through its middle.
    def bores(field, reference, mesh, reach):
        nonlocal checked
        found, elevation = vectors(field), number(reference)
        if not found or elevation is None:
            report("MISSING", f"{profile}.{field} or .{reference}")
            return []
        ahead = (math.sin(elevation), math.cos(elevation), 0.0)
        above = (math.cos(elevation), -math.sin(elevation), 0.0)
        for i, bore in enumerate(found):
            checked += 1
            tip = sum(a * b for a, b in zip(bore, ahead))
            height = sum(a * b for a, b in zip(bore, above))
            near = []
            for p in points[mesh]:
                along = p[0] * ahead[0] + p[1] * ahead[1]
                up, side = p[0] * above[0] + p[1] * above[1] - height, p[2] - bore[2]
                if along > tip - 0.06 and up * up + side * side < reach * reach:
                    near.append((along - tip, up, side))
            if not near:
                report("STALE", f"{profile}.{field}[{i}] = {bore}: {mesh} has no mouth there")
                continue
            off = [max(q[0] for q in near)] + [(max(q[k] for q in near) + min(q[k] for q in near)) / 2
                                               for k in (1, 2)]
            if max(abs(v) for v in off) > 0.01:
                report("STALE", f"{profile}.{field}[{i}] = {bore}: the mouth in {mesh} is "
                                f"{off[0]:+.3f} m ahead, {off[1]:+.3f} up and {off[2]:+.3f} across from it")
        return found

    tubes = bores("Tubes", "PodReferenceElevationRad", tube_mesh, TUBE_REACH)
    muzzles = bores("GunMuzzles", "GunReferenceElevationRad", barrel_mesh, BARREL_REACH)

    # Both describe the mouths in part space, at the pose they are modelled in.
    turret, pods = pivot("TurretPivot"), pivot("PodPivotFromTurret")
    if tubes and turret and pods:
        mouths = [[t[k] + turret[k] + pods[k] for k in range(3)] for t in tubes]
        for field, want in (("MuzzleForwardOffset", sum(m[0] for m in mouths) / len(mouths)),
                            ("TubeRingRadius", sum(math.hypot(m[1], m[2]) for m in mouths) / len(mouths))):
            checked += 1
            got = number(field)
            if got is None or abs(got - want) > 1e-3:
                report("STALE", f"{profile}.{field} = {got}, its tubes say {want:.3f}")

    checked += 2
    lo, hi = min(p[0] for p in points[round_mesh]), max(p[0] for p in points[round_mesh])
    length = number("BodyLength", round_block)
    if length is None or abs(hi - lo - length) > 5e-4:
        report("STALE", f"{munition}.BodyLength = {length}, but {round_mesh} is {hi - lo:.4f} long")
    if abs(lo + hi) > 5e-4:
        report("OFF-CENTRE", f"mesh {round_mesh}: spans {lo:.4f}..{hi:.4f} along its own axis, "
                             "so its origin is not its centre")

    if problems == 0:
        print(f"  {label} geometry: {len(tubes)} tubes, {len(muzzles)} muzzles and the round match the mesh")
    return problems, checked


def check_authored_gun_geometry(profile, part_id, cannon_id, barrel_id, muzzle_mesh, munition,
                                shell_mesh, label, muzzle_mesh_pivot=None):
    """Checks one authored gun against the mesh and the XML that place it.

    No disagreement here fails anything in a build: the mount loads, traverses and elevates, and the
    shells leave from somewhere that is not the end of the barrel, or the barrel swings on a trunnion
    of its own and parts company with the breech.
    """
    text = arsenal_text()

    found = _as_match(profile_block(text, profile))
    if found is None:
        print(f"  MISSING {profile}", file=sys.stderr)
        return 1, 1
    block = found.group(1)

    def vector(field):
        m = re.search(rf"{field}\s*=\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", block)
        return [float(v) for v in m.groups()] if m else None

    placed, bounds = {}, {}
    for path in sorted(MOD.glob("KSArmory*.xml")):
        root = ET.parse(path).getroot()
        for part in asset_parts(root):
            if part.get("Id") != part_id:
                continue
            for sub in placed_subparts(part):
                position = sub.find("Transform/Position")
                if position is not None:
                    placed[sub.get("Key")] = [float(position.get(axis, "0")) for axis in "XYZ"]
        for atlas in root.findall(".//MeshAtlas"):
            glb = MOD / atlas.get("Path", "")
            if not glb.is_file():
                continue
            gltf = meshinfo.read_glb_json(str(glb))
            for mesh in gltf.get("meshes", []):
                if mesh.get("name") in (muzzle_mesh, shell_mesh):
                    bounds[mesh["name"]] = meshinfo.mesh_bounds(gltf, mesh)

    problems = checked = 0

    def report(kind, message):
        nonlocal problems
        print(f"  {kind} {message}", file=sys.stderr)
        problems += 1

    def fmt(v):
        return "(" + ", ".join(f"{x:.5f}" for x in v) + ")"

    turret, gun = vector("TurretPivot"), vector("GunPivotFromTurret")
    if turret is None or gun is None:
        print(f"  MISSING {profile}.TurretPivot or .GunPivotFromTurret", file=sys.stderr)
        return 1, 1
    trunnion = [turret[i] + gun[i] for i in range(3)]

    for sub_id in (cannon_id, barrel_id):
        if sub_id is None:
            continue
        checked += 1
        if sub_id not in placed:
            report("MISSING", f'<SubPart Key="{sub_id}"> position in the part XML')
        elif any(abs(placed[sub_id][i] - trunnion[i]) > 5e-4 for i in range(3)):
            report("STALE", f'<SubPart Key="{sub_id}"> is at {fmt(placed[sub_id])}, but '
                            f"{profile}'s trunnion is {fmt(trunnion)}")

    checked += 1
    muzzles = re.search(r"GunMuzzles\s*=\s*\[(.*?)\]", block, re.S)
    barrels = (re.findall(r"new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", muzzles.group(1))
               if muzzles else [])
    tip = bounds.get(muzzle_mesh)
    if not barrels:
        report("MISSING", f"{profile}.GunMuzzles")
    elif tip is None or tip[0] is None:
        report("MISSING", f"mesh {muzzle_mesh} in any declared atlas")
    else:
        reach = tip[1][1]
        if muzzle_mesh_pivot is not None:
            pivot = vector(muzzle_mesh_pivot)
            if pivot is None:
                report("MISSING", f"{profile}.{muzzle_mesh_pivot}")
            else:
                reach += pivot[1] - gun[1]
        for barrel in barrels:
            if abs(float(barrel[1]) - reach) > 5e-4:
                report("STALE", f"{profile}.GunMuzzles: barrel ends at Y={barrel[1]} "
                                f"but {muzzle_mesh} reaches {reach:.5f} from the trunnion")
                break

    if shell_mesh is not None:
        checked += 1
        shell = bounds.get(shell_mesh)
        round_block = _as_match(profile_block(text, munition))
        length = re.search(r"BodyLength\s*=\s*([\d.]+)f", round_block.group(1)) if round_block else None
        if shell is None or shell[0] is None:
            report("MISSING", f"mesh {shell_mesh} in any declared atlas")
        elif length is None:
            report("MISSING", f"{munition}.BodyLength")
        else:
            lo, hi = shell
            if abs((hi[0] - lo[0]) - float(length.group(1))) > 5e-4:
                report("STALE", f"{munition}.BodyLength = {length.group(1)}, "
                                f"but {shell_mesh} is {hi[0] - lo[0]:.5f} long")
            if abs(hi[0] + lo[0]) / 2 > 5e-4:
                report("STALE", f"{shell_mesh} is centred at X={(hi[0] + lo[0]) / 2:.5f}; fire control "
                                "takes a round's origin for the centre of its body")

    if problems == 0:
        print(f"  {label} gun geometry: trunnion, barrel, {len(barrels)} muzzle(s)"
              + (" and shell" if shell_mesh else "") + " match the mesh and the XML")
    return problems, checked


def check_authored_launcher_geometry(profile, part_id, seat_id, mesh_id, munition, label):
    """Checks one authored fixed launcher's tube against the mesh and the XML that place it.

    Three numbers have to agree or the round is drawn somewhere other than where it is fired
    from: the seat offset out of the mounting face, the body length, and the tube mouth, which is
    the first plus half the second. Nothing in the build would notice -- the part loads, the round
    renders, and it leaves from a point that is not its nose.
    """
    text = arsenal_text()
    problems = checked = 0

    found = _as_match(profile_block(text, profile))
    if found is None:
        print(f"  MISSING {profile}", file=sys.stderr)
        return 1, 1
    block = found.group(1)
    mesh_ids = (mesh_id,) if isinstance(mesh_id, str) else tuple(mesh_id)
    mesh_id = " + ".join(mesh_ids)

    seat = bounds = None
    for path in sorted(MOD.glob("KSArmory*.xml")):
        root = ET.parse(path).getroot()
        for part in asset_parts(root):
            if part.get("Id") != part_id:
                continue
            for sub in placed_subparts(part):
                if sub.get("Key") != seat_id:
                    continue
                position = sub.find("Transform/Position")
                if position is not None:
                    seat = [float(position.get(axis, "0")) for axis in "XYZ"]
        for atlas in root.findall(".//MeshAtlas"):
            glb = MOD / atlas.get("Path", "")
            if not glb.is_file():
                continue
            gltf = meshinfo.read_glb_json(str(glb))
            for mesh in gltf.get("meshes", []):
                if mesh.get("name") in mesh_ids:
                    lo, hi = meshinfo.mesh_bounds(gltf, mesh)
                    if lo is None:
                        continue
                    bounds = (lo, hi) if bounds is None else ([min(a, b) for a, b in zip(bounds[0], lo)],
                                                              [max(a, b) for a, b in zip(bounds[1], hi)])

    if seat is None:
        print(f"  MISSING <SubPart Key=\"{seat_id}\"> position in the part XML", file=sys.stderr)
        return 1, 1
    if bounds is None or bounds[0] is None:
        print(f"  MISSING mesh {mesh_id} in any declared atlas", file=sys.stderr)
        return 1, 1
    lo, hi = bounds
    length = hi[0] - lo[0]

    # The mod seats a round half a body length back from the tube mouth, which takes the mesh
    # origin for the body's centre. A mesh centred anywhere else is drawn off its own rail by
    # exactly that error, and nothing else in the toolchain looks.
    checked += 1
    if abs(lo[0] + hi[0]) > 5e-4:
        print(f"  OFF-CENTRE mesh {mesh_id}: spans {lo[0]:.4f}..{hi[0]:.4f} along its own axis, "
              f"so its origin is not its centre", file=sys.stderr)
        problems += 1

    checked += 1
    body = re.search(rf"{munition}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};", text, re.S)
    body = None if body is None else re.search(r"BodyLength\s*=\s*([\d.]+)f\s*,", body.group(1))
    if body is None:
        print(f"  MISSING {munition}.BodyLength", file=sys.stderr)
        problems += 1
    elif abs(float(body.group(1)) - length) > 5e-4:
        print(f"  STALE {munition}.BodyLength = {body.group(1)}, "
              f"mesh is {length:.4f}", file=sys.stderr)
        problems += 1

    checked += 1
    offset = re.search(r"MuzzleForwardOffset\s*=\s*([\d.]+)\s*,", block)
    if offset is None:
        print(f"  MISSING {profile}.MuzzleForwardOffset", file=sys.stderr)
        problems += 1
    elif abs(float(offset.group(1)) - seat[0]) > 5e-4:
        print(f"  STALE {profile}.MuzzleForwardOffset = {offset.group(1)}, "
              f"the XML seats the round at {seat[0]}", file=sys.stderr)
        problems += 1

    # The tube mouth is the round's nose: the seat, plus half a body length along the axis it
    # leaves on. Getting this wrong by the whole length is what firing from the tail looks like.
    checked += 1
    tube = re.search(r"Tubes\s*=\s*\[\s*new\(new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\),"
                     r"\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)\s*\)\s*,?\s*\]", block)
    if tube is None:
        print(f"  MISSING {profile}.Tubes", file=sys.stderr)
        problems += 1
    else:
        got = [float(v) for v in tube.groups()]
        axis = got[3:]
        want = [seat[i] + axis[i] * length / 2 for i in range(3)] + axis
        if any(abs(a - b) > 5e-4 for a, b in zip(got, want)):
            print(f"  STALE {profile}.Tubes = {tuple(got)}, the seat and the mesh "
                  f"say {tuple(round(v, 5) for v in want)}", file=sys.stderr)
            problems += 1

    if problems == 0:
        print(f"  {label} geometry: 1 tube and its round match the mesh and the XML")

    return problems, checked

# Launchers whose round's mesh is generated and not centred on its origin, so the tube is the seat plus
# half the munition's BodyLength -- what tools/model/sidewinder.py prints -- rather than half the mesh.
#
#   profile -> (part Id, seated round's SubPart Id, munition profile, label)
SEATED_GENERATED_ROUNDS = {
    "Aim9J": ("KSArmory_Prefab_Aim9J", "KSArmory_Sidewinder_Aim900", "Missile9J", "AIM-9J on the ejector"),
}


def check_seated_generated_round(profile, part_id, seat_id, munition, label):
    """The tube mouth is the seated round's nose: its seat plus half its declared length."""
    text = arsenal_text()
    block = profile_block(text, profile)
    seat = None
    for path in sorted(MOD.glob("KSArmory*.xml")):
        for part in asset_parts(ET.parse(path).getroot()):
            for sub in placed_subparts(part):
                position = sub.find("Transform/Position")
                if part.get("Id") == part_id and sub.get("Key") == seat_id and position is not None:
                    seat = [float(position.get(axis, "0")) for axis in "XYZ"]
    body = re.search(rf"{munition}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};", text, re.S)
    length = re.search(r"BodyLength\s*=\s*([\d.]+)f\s*,", body.group(1)) if body else None
    tube = re.search(r"Tubes\s*=\s*\[\s*new\(new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\),", block or "")
    offset = re.search(r"MuzzleForwardOffset\s*=\s*([\d.]+)\s*,", block or "")
    if None in (seat, length, tube, offset):
        print(f"  MISSING the seat, BodyLength, Tubes or MuzzleForwardOffset of {profile}", file=sys.stderr)
        return 1, 1

    want = [seat[0], seat[1] + float(length.group(1)) / 2, seat[2]]
    got = [float(v) for v in tube.groups()]
    problems = 0
    if any(abs(a - b) > 5e-4 for a, b in zip(got, want)):
        print(f"  STALE {profile}.Tubes = {tuple(got)}, the seat and BodyLength say {tuple(round(v, 5) for v in want)}",
              file=sys.stderr)
        problems += 1
    if abs(float(offset.group(1)) - seat[0]) > 5e-4:
        print(f"  STALE {profile}.MuzzleForwardOffset = {offset.group(1)}, the XML seats the round at {seat[0]}",
              file=sys.stderr)
        problems += 1
    if problems == 0:
        print(f"  {label} geometry: 1 tube at its round's seat and declared length")
    return problems, 2


# Authored launchers carrying a *cluster* of seated rounds rather than one. The single-tube check
# above cannot cover them: it reads one tube out of Tubes and compares it to one seat, where these
# have to agree seat by seat, and each seat points somewhere different.
#
#   profile -> (part Id, seat Id prefix, round's mesh Id, munition profile, count, label)
CLUSTER_LAUNCHERS = {
    "MirvBus": ("KSArmory_Prefab_MirvBus", "KSArmory_PostBoost_Mirv_Rv",
                "KSArmory_Subpart_PostBoostRv", "ReentryVehicleMk21", 7, "Heavy MIRV Bus"),
    "Lau10": ("KSArmory_Prefab_Lau10", "KSArmory_Lau10_Zuni_Round",
              "KSArmory_Subpart_ZuniRound", "RocketZuni", 4, "LAU-10 Zuni pod"),
    "ZuniPod6": ("KSArmory_Prefab_ZuniPod6", "KSArmory_ZuniPod6_Zuni_Round",
                 "KSArmory_Subpart_ZuniRound", "RocketZuni", 6, "Zuni six-round pod"),
}


def euler_forward(euler):
    """Where a subpart's own +X points after <Rotation>, through checkmesh's reading of it.

    Derived from euler_quaternion rather than reimplemented, because the whole value of this check
    is that it uses the same convention the cross-body pass does. Two spellings of XYZ Euler that
    disagree would let a seat and its tube both be wrong in the same direction.
    """
    qx, qy, qz, qw = import_module("checkmesh").euler_quaternion(euler)
    v, q = (1.0, 0.0, 0.0), (qx, qy, qz)

    def cross(a, b):
        return (a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0])

    inner = cross(q, tuple(cross(q, v)[i] + qw * v[i] for i in range(3)))
    return tuple(v[i] + 2.0 * inner[i] for i in range(3))


def _qmul(a, b):
    ax, ay, az, aw = a
    bx, by, bz, bw = b
    return (aw*bx + ax*bw + ay*bz - az*by, aw*by - ax*bz + ay*bw + az*bx,
            aw*bz + ax*by - ay*bx + az*bw, aw*bw - ax*bx - ay*by - az*bz)


def _qrot(q, v):
    x, y, z, w = _qmul(_qmul(q, (v[0], v[1], v[2], 0.0)), (-q[0], -q[1], -q[2], q[3]))
    return (x, y, z)


def _qaxis(axis, angle):
    s = math.sin(angle / 2.0)
    return (axis[0] * s, axis[1] * s, axis[2] * s, math.cos(angle / 2.0))


def retarder_closed_poses(t):
    """Sim/Retarder.cs at open = 0, in the round's frame: marker -> [(position, quaternion)] per index."""
    hx, hr, anchor, length, foot_r = (t["HingeStation"], t["HingeRadius"], t.get("StrutAnchor", 0.0),
                                      t.get("StrutLength", 0.0), t.get("FootRadius", 0.0))
    blades = int(t.get("Blades", 4))
    pin = (hx + anchor, foot_r, 0.0)
    foot = (pin[0] + length, foot_r, 0.0)
    flip = _qaxis((0, 0, 1), math.pi)
    poses = {t["BladeMarker"]: [], t.get("StrutMarker"): []}
    for k in range(blades):
        roll = _qaxis((1, 0, 0), 2.0 * math.pi * k / blades)
        poses[t["BladeMarker"]].append((_qrot(roll, (hx, 0.0, 0.0)), roll))
        poses[t.get("StrutMarker")].append((_qrot(roll, foot), _qmul(roll, flip)))
    poses[t.get("CollarMarker")] = [((foot[0], 0.0, 0.0), (0.0, 0.0, 0.0, 1.0))]
    poses[t.get("SpringMarker")] = [((foot[0] - t.get("CollarHalfLength", 0.0), 0.0, 0.0), (0.0, 0.0, 0.0, 1.0))]
    poses.pop(None, None)
    return poses


def check_folding_fins():
    """Every round's folded fins, as the atlas has them, against the blades that open turned by its <FoldingFin>."""
    problems, checked = import_module("foldfins").check()
    if not problems and checked:
        print(f"  folding fins: {checked} rounds' folded sets match their blades")
    return problems, checked


def check_muzzle_covers():
    """Every launcher's muzzle covers: one a tube, placed on it, its size, and nothing else shutting the mouth."""
    problems, checked = import_module("muzzlecovers").check()
    if not problems and checked:
        print(f"  muzzle covers: {checked} launcher's fit the tubes they shut")
    return problems, checked


def check_retarder_seats():
    """Every retarding tail's subparts, as the part XML seats them, against the closed pose the mod writes.

    The runtime places each fitting every frame, so the XML only decides how the store looks in the
    editor and on the rack before its first update -- which is exactly why it drifts unnoticed. A strut
    seated a few centimetres off reads as a tail that is broken on the ground and mended in the air.
    """
    checkmesh = import_module("checkmesh")
    xml = (MOD / "KSArmoryAssets.xml").read_text()
    problems = checked = 0

    def transform(sub):
        pos = re.search(r'<Position X="(-?[\d.]+)" Y="(-?[\d.]+)" Z="(-?[\d.]+)"', sub)
        rot = re.search(r"<Rotation([^/]*)/>", sub)
        angles = {a: float(v) for a, v in re.findall(r'([XYZ])="(-?[\d.]+)"', rot.group(1))} if rot else {}
        p = tuple(float(g) for g in pos.groups()) if pos else (0.0, 0.0, 0.0)
        return p, checkmesh.euler_quaternion((angles.get("X", 0.0), angles.get("Y", 0.0), angles.get("Z", 0.0)))

    for path in sorted(DEFINITIONS.glob("*.xml")):
        root = ET.parse(path).getroot()
        for munition in root.iter("Munition"):
            tail = munition.find("Retarder")
            if tail is None:
                continue
            t = {k: (v if k.endswith("Marker") else float(v)) for k, v in tail.attrib.items()}
            poses = retarder_closed_poses(t)
            name, body_marker = munition.get("Name"), munition.get("BodyMarker") or ""
            for launcher in root.iter("Launcher"):
                if launcher.get("Munition") != name:
                    continue
                part_id = launcher.get("PartId")
                part = re.search(rf'<Part Id="{part_id}">.*?</Part>', xml, re.S)
                if not part:
                    print(f"  UNRESOLVED {name}: no part {part_id} in the assets", file=sys.stderr)
                    problems += 1
                    continue
                blocks = {m.group(1): m.group(0) for m in
                          re.finditer(r'<SubPart Key="([^"]*)"[^>]*?(?:/>|>.*?</SubPart>)', part.group(0), re.S)}
                subs = list(blocks)
                bodies = [k for k in subs if body_marker.lower() in k.lower()]
                if not body_marker or not bodies:
                    print(f"  UNRESOLVED {name}: no body subpart carrying '{body_marker}' on {part_id}", file=sys.stderr)
                    problems += 1
                    continue
                body_pos, body_rot = transform(blocks[bodies[0]])
                for marker, wanted in poses.items():
                    found = [k for k in subs if marker.lower() in k.lower()]
                    checked += 1
                    if len(found) != len(wanted):
                        print(f"  UNRESOLVED {name}: {part_id} seats {len(found)} '{marker}' subparts, "
                              f"the tail has {len(wanted)}", file=sys.stderr)
                        problems += 1
                        continue
                    for key, (p, q) in zip(found, wanted):
                        want_p = tuple(b + r for b, r in zip(body_pos, _qrot(body_rot, p)))
                        want_q = _qmul(body_rot, q)
                        got_p, got_q = transform(blocks[key])
                        off = max(abs(a - b) for a, b in zip(want_p, got_p))
                        turn = min(sum((a - b) ** 2 for a, b in zip(want_q, got_q)),
                                   sum((a + b) ** 2 for a, b in zip(want_q, got_q)))
                        if off > 1e-3 or turn > 1e-6:
                            print(f"  UNRESOLVED {name}: {key} is seated at "
                                  f"({got_p[0]:.5f},{got_p[1]:.5f},{got_p[2]:.5f}), but the closed tail puts it at "
                                  f"({want_p[0]:.5f},{want_p[1]:.5f},{want_p[2]:.5f})"
                                  + (" and turns it differently" if turn > 1e-6 else ""), file=sys.stderr)
                            problems += 1
    return problems, checked


def check_hinged_blade_seats(munition, part_id, body_id, blade_prefix, label):
    """Every blade's resting <Transform> against what LauncherPart.TryPlaceFin would write.

    The blades are placed each frame in game, so the XML only decides where they sit in the
    vehicle editor -- which is exactly why it drifts silently: nothing in flight can be wrong
    because of it, and nothing in the editor fails loudly. At rest the runtime composes
    position = bodyPos + bodyRot*(FinHingeStation,0,0) and rotation = bodyRot * Rx(roll), with
    roll = pi/4 + i*2pi/n from FinMixer.FinRollRad. KSA reads <Rotation> as qz*qy*qx, so that
    composition is spelled X=roll, Z=<the body's own Z> and needs no Euler solve.
    """
    import math

    def fail(message):
        print(f"  UNRESOLVED {message}", file=sys.stderr)
        return 1

    problems = checked = 0
    text = arsenal_text()
    block = re.search(rf"{munition}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};", text, re.S)
    if not block:
        print(f"  UNRESOLVED " + f"{label}: no munition profile {munition}", file=sys.stderr)
        return 1, 1

    def num(field):
        m = re.search(rf"{field}\s*=\s*(-?[0-9.]+)f?\s*,", block.group(1))
        return float(m.group(1)) if m else None

    station, count = num("FinHingeStation"), num("FinsPerRound")
    if station is None or not count:
        print(f"  UNRESOLVED " + f"{label}: {munition} declares no fin hinge station or blade count", file=sys.stderr)
        return 1, 1
    count = int(count)

    xml = (MOD / "KSArmoryAssets.xml").read_text()
    body = re.search(rf'<SubPart Key="{body_id}".*?</SubPart>', xml, re.S)
    if not body:
        print(f"  UNRESOLVED " + f"{label}: no round body subpart {body_id}", file=sys.stderr)
        return 1, 1

    bp = re.search(r'<Position X="(-?[\d.]+)" Y="(-?[\d.]+)" Z="(-?[\d.]+)"', body.group(0))
    bz = re.search(r'<Rotation[^/]*Z="(-?[\d.]+)"', body.group(0))
    if not bp or not bz:
        print(f"  UNRESOLVED " + f"{label}: {body_id} has no position or no Z rotation to carry the hinge", file=sys.stderr)
        return 1, 1
    bx, by, bzz = (float(g) for g in bp.groups())
    theta = float(bz.group(1))

    # The hinge sits on the body axis, carried through the body's own turn.
    hx = bx + station * math.cos(theta)
    hy = by + station * math.sin(theta)

    for i in range(count):
        checked += 1
        sub = re.search(rf'<SubPart Key="{blade_prefix}{i:02d}".*?</SubPart>', xml, re.S)
        if not sub:
            problems += fail(f"{label}: no blade subpart {blade_prefix}{i:02d}")
            continue

        pos = re.search(r'<Position X="(-?[\d.]+)" Y="(-?[\d.]+)" Z="(-?[\d.]+)"', sub.group(0))
        rot = re.search(r'<Rotation X="(-?[\d.]+)"[^/]*Z="(-?[\d.]+)"', sub.group(0))
        if not pos or not rot:
            problems += fail(f"{label}: {blade_prefix}{i:02d} needs both an X roll and a Z, "
                               f"or it is not on the hinge")
            continue

        px, py, pz = (float(g) for g in pos.groups())
        if max(abs(px - hx), abs(py - hy), abs(pz - bzz)) > 1e-3:
            problems += fail(f"{label}: {blade_prefix}{i:02d} sits at ({px:.5f},{py:.5f},{pz:.5f}), "
                               f"but the hinge is at ({hx:.5f},{hy:.5f},{bzz:.5f})")

        want = (math.pi / 4.0 + i * (2.0 * math.pi / count)) % (2.0 * math.pi)
        got = float(rot.group(1)) % (2.0 * math.pi)
        if min(abs(got - want), 2.0 * math.pi - abs(got - want)) > 1e-3:
            problems += fail(f"{label}: {blade_prefix}{i:02d} rolls {got:.5f}, "
                               f"but FinMixer puts blade {i} at {want:.5f}")
        if abs(float(rot.group(2)) - theta) > 1e-3:
            problems += fail(f"{label}: {blade_prefix}{i:02d} does not carry the body's own "
                               f"Z turn of {theta:.5f}")

    return problems, checked


def check_cluster_launcher_geometry(profile, part_id, seat_prefix, mesh_id, munition, count, label):
    """Checks every seat of a clustered launcher against its tube, the mesh and the XML.

    Same three numbers as the single-tube case and one more: each seat has its own direction, so a
    tube paired with the wrong seat puts a warhead on a neighbour's vector. That is invisible until
    two of them are in the air.
    """
    text = arsenal_text()
    problems = checked = 0

    found = _as_match(profile_block(text, profile))
    if found is None:
        print(f"  MISSING {profile}", file=sys.stderr)
        return 1, 1
    block = found.group(1)

    seats, bounds = {}, None
    for path in sorted(MOD.glob("KSArmory*.xml")):
        root = ET.parse(path).getroot()
        for part in asset_parts(root):
            if part.get("Id") != part_id:
                continue
            for sub in placed_subparts(part):
                sid = sub.get("Key") or ""
                if not sid.startswith(seat_prefix):
                    continue
                position = sub.find("Transform/Position")
                rotation = sub.find("Transform/Rotation")
                if position is None:
                    continue
                seats[sid] = ([float(position.get(a, "0")) for a in "XYZ"],
                              [float(rotation.get(a, "0")) for a in "XYZ"]
                              if rotation is not None else [0.0, 0.0, 0.0])
        for atlas in root.findall(".//MeshAtlas"):
            glb = MOD / atlas.get("Path", "")
            if not glb.is_file():
                continue
            gltf = meshinfo.read_glb_json(str(glb))
            for mesh in gltf.get("meshes", []):
                if mesh.get("name") == mesh_id:
                    bounds = meshinfo.mesh_bounds(gltf, mesh)

    checked += 1
    if len(seats) != count:
        print(f"  MISCOUNT {part_id}: {len(seats)} <SubPart Key=\"{seat_prefix}..\">, "
              f"{profile} declares {count} tubes", file=sys.stderr)
        return problems + 1, checked
    if bounds is None or bounds[0] is None:
        print(f"  MISSING mesh {mesh_id} in any declared atlas", file=sys.stderr)
        return problems + 1, checked

    lo, hi = bounds
    length = hi[0] - lo[0]

    checked += 1
    if abs(lo[0] + hi[0]) > 5e-4:
        print(f"  OFF-CENTRE mesh {mesh_id}: spans {lo[0]:.4f}..{hi[0]:.4f} along its own axis, "
              f"so its origin is not its centre", file=sys.stderr)
        problems += 1

    checked += 1
    body = re.search(rf"{munition}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};", text, re.S)
    body = None if body is None else re.search(r"BodyLength\s*=\s*([\d.]+)f\s*,", body.group(1))
    if body is None:
        print(f"  MISSING {munition}.BodyLength", file=sys.stderr)
        problems += 1
    elif abs(float(body.group(1)) - length) > 5e-4:
        print(f"  STALE {munition}.BodyLength = {body.group(1)}, "
              f"mesh is {length:.4f}", file=sys.stderr)
        problems += 1

    tubes = re.findall(r"new\(new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\),"
                       r"\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)\s*\)", block)
    checked += 1
    if len(tubes) != count:
        print(f"  MISCOUNT {profile}.Tubes: {len(tubes)}, expected {count}", file=sys.stderr)
        return problems + 1, checked

    for i, sid in enumerate(sorted(seats)):
        seat, euler = seats[sid]
        axis = euler_forward(euler)
        want = [seat[j] + axis[j] * length / 2 for j in range(3)] + list(axis)
        got = [float(v) for v in tubes[i]]
        checked += 1
        if any(abs(a - b) > 5e-4 for a, b in zip(got, want)):
            print(f"  STALE {profile}.Tubes[{i}] = {tuple(got)}, {sid} and the mesh "
                  f"say {tuple(round(v, 5) for v in want)}", file=sys.stderr)
            problems += 1

    if problems == 0:
        print(f"  {label} geometry: {count} tubes and their rounds match the mesh and the XML")

    return problems, checked


# Munition named by each fixed launcher, whose body length the tube standoff is checked against.
# A turreted launcher's standoff comes off its pods instead, so it needs no entry.
FIXED_LAUNCHER_MUNITION = {
    "SidewinderRail": "Missile9J",
}


def registered(text, registry):
    """The profile names of one kind of definition, as the gate tables key them.

    The registry is what the mod actually loads, so it is what the geometry checks below must be
    driven from. Naming the launchers here by hand instead is how a fifth one gets no check at
    all while this script still exits 0 -- the shape tools/model/CLAUDE.md warns about, reached at four.

    Definitions that have moved into the shipped XML files are appended, because a weapon
    left out of this list leaves every gate below with it and this script goes on
    reporting all clear. That is the same failure by another route.
    """
    found = re.search(rf"{registry}\s*=\s*\[(.*?)\];", text, re.S)
    names = [] if found is None else [n.strip() for n in found.group(1).split(",") if n.strip()]

    kind = {v: k for k, v in _REGISTRY.items()}.get(registry)
    if kind is not None:
        names += [n for n in sorted(shipped(kind)) if n not in names]

    return names


# The gates below pull fields out of C# object-initialiser blocks by regex. Every definition in the
# core's KSArmory/*.xml is rendered into that block shape, keyed on the C# field name the gate tables
# use, so the gates read the XML without each learning a second syntax.

DEFINITIONS = MOD / "KSArmory"

# Attributes whose C# field is spelled differently, or is held in different units.
_XML_FIELD = {"GunReferenceElevationDeg": ("GunReferenceElevationRad", "rad"),
              "PodReferenceElevationDeg": ("PodReferenceElevationRad", "rad"),
              "SeekerBand": ("Band", None)}

# The name the gate tables key each built-in on. A definition missing here is rendered under its
# own key, and no gate names it.
_CSHARP_NAME = {
    ("Munition", "AIM9J"): "Missile9J", ("Munition", "AIM120C"): "Missile120C",
    ("Munition", "AGM88"): "MissileAgm88", ("Munition", "20MM"): "Cannon20Mm",
    ("Munition", "AIM9X"): "Missile9X", ("Munition", "25MM"): "Cannon25Mm", ("Munition", "GBU32"): "BombGbu32",
    ("Munition", "MK244"): "CannonMk244",
    ("Munition", "5IN54"): "Shell5In54", ("Munition", "B61"): "NukeB61", ("Munition", "MK82"): "BombMk82",
    ("Munition", "MK21"): "ReentryVehicleMk21", ("Munition", "ZUNI"): "RocketZuni",
    ("Munition", "57E6"): "Missile57E6", ("Munition", "30MM"): "Cannon30Mm",
    ("Sensor", "AIM9SEEK"): "SeekerHeadAim9", ("Sensor", "AIM120SEEK"): "SeekerHeadAim120",
    ("Sensor", "AGM88SEEK"): "SeekerHeadAgm88", ("Sensor", "VPS2"): "SearchRadarVps2",
    ("Sensor", "MK68"): "FireControlMk68", ("Sensor", "MIRVBUS"): "BusDesignation",
    ("Sensor", "TSU"): "TurretSight", ("Sensor", "BOMBSIGHT"): "BombSight",
    ("Sensor", "EO"): "EoSensor", ("Sensor", "Litening"): "PodSensor",
    ("Sensor", "Yal1BeamDirector"): "BeamDirectorSensor", ("Sensor", "Irst"): "InfraredSearchSet",
    ("Sensor", "AIM9XSEEK"): "SeekerHeadAim9X", ("Sensor", "GUNPODSIGHT"): "GunPodSight",
    ("Sensor", "Eots"): "EotsSensor", ("Sensor", "APG81"): "SearchRadarApg81",
    ("Sensor", "1RS1"): "SearchRadar1Rs1", ("Sensor", "ZUNISIGHT"): "RocketSight", ("Sensor", "MK82SIGHT"): "Mk82Sight",
    ("Launcher", "KSArmory_Prefab_Launcher6"): "PantsirS1",
    ("Launcher", "KSArmory_Prefab_MirvBus"): "MirvBus",
    ("Launcher", "KSArmory_Prefab_SidewinderRail"): "SidewinderRail",
    ("Launcher", "KSArmory_Prefab_AmraamRail"): "AmraamRail",
    ("Launcher", "KSArmory_Prefab_HarmRail"): "HarmRail",
    ("Launcher", "KSArmory_Prefab_Aim9J"): "Aim9J",
    ("Launcher", "KSArmory_Prefab_Aim120C"): "Aim120C",
    ("Launcher", "KSArmory_Prefab_Agm88"): "Agm88",
    ("Launcher", "KSArmory_Prefab_B61"): "B61",
    ("Launcher", "KSArmory_Prefab_Mk82"): "Mk82",
    ("Launcher", "KSArmory_Prefab_NukeRack"): "NukeRack",
    ("Launcher", "KSArmory_Prefab_Lau10"): "Lau10",
    ("Launcher", "KSArmory_Prefab_ZuniPod6"): "ZuniPod6",
    ("Launcher", "KSArmory_Prefab_Ciws"): "Ciws",
    ("Launcher", "KSArmory_Prefab_Mk42"): "Mk42",
    ("Launcher", "KSArmory_Prefab_M197"): "M197",
    ("Launcher", "KSArmory_Prefab_Yal1Turret"): "Yal1Beam",
    ("Launcher", "KSArmory_Prefab_F16"): "F16Gun",
    ("Launcher", "KSArmory_Prefab_Aim9X"): "Aim9X",
    ("Launcher", "KSArmory_Prefab_Aim120CEjected"): "Aim120CEjected",
    ("Launcher", "KSArmory_Prefab_Gbu32"): "Gbu32",
    ("Launcher", "KSArmory_Prefab_GunPod"): "GunPod",
    ("Optic", "KSArmory_Prefab_Optic"): "EoDirector",
    ("Optic", "KSArmory_Prefab_Launcher6"): "PantsirDirector",
    ("Optic", "KSArmory_Prefab_Litening"): "Litening",
    ("Optic", "KSArmory_Prefab_Yal1Turret"): "Yal1Turret",
    ("Optic", "KSArmory_Prefab_F35B"): "Eots",
    ("SearchSet", "KSArmory_Prefab_Irst"): "Irst",
    ("SearchSet", "KSArmory_Prefab_F35B"): "Apg81",
}

# The registry name each kind is listed under.
_REGISTRY = {"Launcher": "Launchers", "Optic": "Optics", "Munition": "Munitions", "Sensor": "Sensors",
             "SearchSet": "SearchSets"}


def _definition_files():
    """Every weapon-definition file in the core's folder, in the order the mod registers them."""
    if not DEFINITIONS.is_dir():
        return []
    files = []
    for path in sorted(DEFINITIONS.glob("*.xml"), key=lambda f: f.name):
        root = ET.parse(path).getroot()
        if root.tag == "WeaponPack":
            files.append(root)
    return files


def _shipped(kind):
    return [el for root in _definition_files() for el in root.findall(kind)]


def _key(kind, el):
    return el.get("PartId") if kind in ("Launcher", "Optic", "SearchSet") else el.get("Name", "")


def _render(el):
    # A launcher's distances are double in C# and its gates match a bare number; everything else is
    # float and written with the suffix, which some gates require.
    suffix = "" if el.tag == "Launcher" else "f"
    lines = []
    for name, value in el.attrib.items():
        field, unit = _XML_FIELD.get(name, (name, None))
        if unit == "rad":
            lines.append(f"        {field} = {math.radians(float(value)):.5f},")
        elif re.fullmatch(r"-?[\d.]+(e-?\d+)?", value):
            lines.append(f"        {field} = {value}{suffix},")
        elif value in ("true", "false"):
            lines.append(f"        {field} = {value},")
        elif re.fullmatch(r"\s*-?[\d.]+\s*,\s*-?[\d.]+\s*,\s*-?[\d.]+\s*", value):
            lines.append(f"        {field} = new({value.strip()}),")
        else:
            lines.append(f'        {field} = "{value}",')

    tubes = [f"            new(new({t.get('Position')}), new({t.get('Direction')}))," if t.get("Direction")
             else f"            new({t.get('Position')})," for t in el.findall("Tube")]
    if tubes:
        lines.append("        Tubes =\n        [\n" + "\n".join(tubes) + "\n        ],")

    muzzles = [f"            new({m.get('At')})," for m in el.findall("Muzzle")]
    if muzzles:
        lines.append("        GunMuzzles =\n        [\n" + "\n".join(muzzles) + "\n        ],")

    return "\n" + "\n".join(lines)


def shipped(kind):
    """{profile name: rendered block} for one kind, keyed on the C# field name the gate tables use."""
    return {profile_name(kind, _key(kind, el)): _render(el) for el in _shipped(kind)}


def shipped_launchers():
    return shipped("Launcher")


def profile_name(kind, key):
    """The C# field a definition would have had, which is what the gate tables are keyed on."""
    return _CSHARP_NAME.get((kind, key), key)


def arsenal_text():
    """Every XML definition rendered as the C# initialiser block the gates below parse."""
    rendered = []
    for kind in _REGISTRY:
        for name, body in shipped(kind).items():
            rendered.append(f"    public static readonly {kind}Profile {name} = new()\n    {{{body}\n    }};")
    return "\n" + "\n\n".join(rendered) + "\n"


class _Found:
    """Stands in for a regex match so the callers below need no change."""

    def __init__(self, body):
        self._body = body

    def group(self, _):
        return self._body


def _as_match(body):
    return None if body is None else _Found(body)


def profile_block(text, profile):
    """One profile's object initialiser, rendered from the definition files."""
    found = re.search(rf"{profile}\s*=\s*new\(\)\s*\{{(.*?)\n\s*\}};", text, re.S)
    if found is not None:
        return found.group(1)

    return None


def trains(text, profile):
    """Whether a launcher declares training gear, which is what picks its geometry check."""
    block = profile_block(text, profile)
    return block is not None and "TurretMarker" in block


def check_launcher_geometry():
    """Runs the right geometry check over every launcher in the registry, and misses none.

    Turreted or fixed is read off the profile rather than listed, so a launcher that grows a
    turret is checked as one without this script being told.
    """
    text = arsenal_text()
    problems = 0
    checked = 0

    for profile in registered(text, "Launchers"):
        if profile not in LAUNCHER_GEOMETRY:
            print(f"  UNCHECKED {profile}: no geometry check. Add it to "
                  f"LAUNCHER_GEOMETRY in tools/validate-parts.py", file=sys.stderr)
            problems += 1
            checked += 1
            continue

        key, label = LAUNCHER_GEOMETRY[profile]
        if profile in CLUSTER_LAUNCHERS:
            p, c = check_cluster_launcher_geometry(profile, *CLUSTER_LAUNCHERS[profile])
            problems += p; checked += c
            continue
        if profile in SEATED_GENERATED_ROUNDS:
            p, c = check_seated_generated_round(profile, *SEATED_GENERATED_ROUNDS[profile])
        elif profile in AUTHORED_GUNS:
            p, c = check_authored_gun_geometry(profile, *AUTHORED_GUNS[profile])
        elif profile in AUTHORED_LAUNCHERS:
            p, c = check_authored_launcher_geometry(profile, *AUTHORED_LAUNCHERS[profile])
        elif profile in AUTHORED_TURRETS:
            p, c = check_authored_turret_geometry(profile, *AUTHORED_TURRETS[profile])
        elif trains(text, profile):
            print(f"  UNCHECKED {profile}: it trains and is in neither AUTHORED_GUNS nor "
                  f"AUTHORED_TURRETS", file=sys.stderr)
            p, c = 1, 1
        else:
            p, c = check_fixed_launcher_geometry(
                profile, FIXED_LAUNCHER_MUNITION.get(profile, ""), key, label)
        problems += p
        checked += c

    return problems, checked


# Which block holds each optical head's geometry: the mast director's in the generated muzzles.json,
# every authored head's in AUTHORED_GEOMETRY. A profile absent from here is checked against nothing,
# so a new head has to be named.
OPTIC_GEOMETRY = {
    "EoDirector": "optic",
    "PantsirDirector": "pantsir",
    "Litening": "litening",
    "Yal1Turret": "yal1",
    "Eots": "eots",
}

# Geometry for heads whose art is authored rather than generated. Its own file because build.sh
# rewrites muzzles.json wholesale, which would drop anything written into it by hand.
AUTHORED_GEOMETRY = REPO / "tools" / "model" / "authored-optics.json"


def rotate_inverse(euler, v):
    """*v* carried back through a <Rotation>, by checkmesh's reading of KSA's convention."""
    qx, qy, qz, qw = import_module("checkmesh").euler_quaternion(euler)
    q = (-qx, -qy, -qz)

    def cross(a, b):
        return (a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0])

    inner = cross(q, tuple(cross(q, v)[i] + qw * v[i] for i in range(3)))
    return [v[i] + 2.0 * inner[i] for i in range(3)]


def check_optic_geometry(profile="EoDirector"):
    """Verifies the optical head's pivot agrees in all three places it is written down.

    The model script recentres the moving meshes on it, the definition aims from it, and the asset
    XML puts the bodies back at it. A disagreement between the first two swings the head around its
    mount instead of turning it in place; between the first and third it draws the head somewhere
    the mod is not aiming from, and the picture points somewhere the model does not.

    Nothing at build or run time connects the three, which is the whole reason for this.
    """
    block_name = OPTIC_GEOMETRY.get(profile)
    if block_name is None:
        print(f"  UNCHECKED {profile}: no entry in OPTIC_GEOMETRY, so its pivot is "
              f"compared against nothing", file=sys.stderr)
        return 1, 1

    expected = None
    for source in (REPO / "tools" / "model" / "muzzles.json", AUTHORED_GEOMETRY):
        if source.is_file():
            expected = expected or json.loads(source.read_text()).get(block_name)
    if expected is None:
        return 0, 0

    problems = 0
    checked = 0

    text = arsenal_text()
    found = _as_match(profile_block(text, profile))
    if found is None:
        print(f"  MISSING {profile}", file=sys.stderr)
        return 1, 1
    block = found.group(1)

    checked += 1
    pivot = re.search(r"HeadPivot\s*=\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", block)
    want = expected["head_pivot"]
    if pivot is None:
        print(f"  MISSING {profile}.HeadPivot", file=sys.stderr)
        problems += 1
    else:
        got = [float(v) for v in pivot.groups()]
        if any(abs(a - b) > 5e-4 for a, b in zip(got, want)):
            print(f"  STALE {profile}.HeadPivot = {tuple(got)}, "
                  f"mesh says {tuple(want)}", file=sys.stderr)
            problems += 1

    checked += 1
    eye = re.search(r"EyeForward\s*=\s*([\d.]+)f\s*,", block)
    if eye is None:
        print(f"  MISSING {profile}.EyeForward", file=sys.stderr)
        problems += 1
    elif abs(float(eye.group(1)) - expected["eye_forward"]) > 5e-4:
        print(f"  STALE {profile}.EyeForward = {eye.group(1)}, "
              f"mesh says {expected['eye_forward']}", file=sys.stderr)
        problems += 1

    # And the third copy: where the asset XML actually puts the bodies. The subparts are named by
    # this profile's own markers, so a director carried on a launcher is checked against its own
    # pair rather than against the standalone part's.
    #
    # What is compared is head *minus base*, because HeadPivot is an offset from the base rather
    # than a point in the part -- so this is the one form that holds for a director bolted to a
    # hull and one riding a turret several metres out.
    # A roll-nod head's travel is a mechanical stop, and the importer measures the nose's aperture
    # beside it -- so this holds the C# to the number the tool decided was binding. Widening it
    # here alone drives the sight out through the shell.
    if "max_off_boresight_deg" in expected:
        checked += 1
        reach = re.search(r"MaxOffBoresightDeg\s*=\s*([\d.]+)f\s*,", block)
        if reach is None:
            print(f"  MISSING {profile}.MaxOffBoresightDeg", file=sys.stderr)
            problems += 1
        elif abs(float(reach.group(1)) - expected["max_off_boresight_deg"]) > 0.5:
            print(f"  STALE {profile}.MaxOffBoresightDeg = {reach.group(1)}, "
                  f"the model says {expected['max_off_boresight_deg']}", file=sys.stderr)
            problems += 1

    checked += 1
    wanted = ["BaseMarker", "HeadMarker"]
    if re.search(r'RollMarker\s*=\s*"([^"]+)"', block):
        wanted.append("RollMarker")

    ids = {marker: f"KSArmory_{re.search(rf'{marker}\s*=\s*"([^"]+)"', block).group(1)}"
           for marker in wanted
           if re.search(rf'{marker}\s*=\s*"([^"]+)"', block)}

    if len(ids) != len(wanted):
        print(f"  MISSING {profile}.BaseMarker or .HeadMarker", file=sys.stderr)
        return problems + 1, checked

    placed = {}
    base_turn = [0.0, 0.0, 0.0]
    for path in sorted(MOD.glob("KSArmory*.xml")):
        for part in asset_parts(ET.parse(path).getroot()):
            for sub in placed_subparts(part):
                for marker, ident in ids.items():
                    if sub.get("Key") != ident:
                        continue
                    position = sub.find("Transform/Position")
                    rotation = sub.find("Transform/Rotation")
                    placed[marker] = ([float(position.get(axis, "0")) for axis in "XYZ"]
                                      if position is not None else [0.0, 0.0, 0.0])
                    if marker == "BaseMarker" and rotation is not None:
                        base_turn = [float(rotation.get(axis, "0")) for axis in "XYZ"]

    missing = [ids[m] for m in wanted if m not in placed]
    if missing:
        print(f"  MISSING <SubPart Key=\"{missing[0]}\"> in the asset XML", file=sys.stderr)
        problems += 1
    else:
        # Every moving body, against the same pivot. The roll gimbal shares it with the head --
        # that is what lets the ball sweep its travel without fouling the shroud -- so placing the
        # two apart in the XML would swing one of them around the other.
        # HeadPivot is in the base's own axes, so a base turned in the XML is turned back first.
        for marker in [m for m in wanted if m != "BaseMarker"]:
            offset = rotate_inverse(base_turn, [h - b for h, b in zip(placed[marker], placed["BaseMarker"])])
            if any(abs(a - b) > 5e-4 for a, b in zip(offset, want)):
                print(f"  STALE <SubPart Key=\"{ids[marker]}\"> sits {tuple(offset)} from its "
                      f"base, mesh says {tuple(want)}", file=sys.stderr)
                problems += 1

    if problems == 0:
        print("  optic geometry: the head's pivot matches in all three places")

    return problems, checked


def check_search_set_heads():
    """Verifies a search set's head pivot agrees between its definition and the asset XML.

    The head's mesh is exported centred on the pivot, the XML puts it back there, and the C# writes
    the same point back each frame. Disagreeing, the head jumps from where the editor drew it to
    where the mod puts it on the first frame, and the window shows it off centre.
    """
    text = arsenal_text()
    problems = checked = 0
    for name in registered(text, "SearchSets"):
        found = _as_match(profile_block(text, name))
        if found is None:
            print(f"  MISSING {name}", file=sys.stderr)
            problems += 1
            continue
        block = found.group(1)
        marker = re.search(r'HeadMarker\s*=\s*"([^"]+)"', block)
        if marker is None:
            continue
        checked += 1
        pivot = re.search(r"HeadPivot\s*=\s*new\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", block)
        part_id = re.search(r'PartId\s*=\s*"([^"]+)"', block).group(1)
        placed = None
        for path in sorted(MOD.glob("KSArmory*.xml")):
            for part in asset_parts(ET.parse(path).getroot()):
                if part.get("Id") != part_id:
                    continue
                for sub in placed_subparts(part):
                    if marker.group(1).lower() in (sub.get("Key") or "").lower():
                        position = sub.find("Transform/Position")
                        placed = [float(position.get(axis, "0")) for axis in "XYZ"] if position is not None else [0.0] * 3
        if pivot is None or placed is None:
            print(f"  MISSING {name}.HeadPivot or the <SubPart> its marker names", file=sys.stderr)
            problems += 1
            continue
        want = [float(v) for v in pivot.groups()]
        if any(abs(a - b) > 5e-4 for a, b in zip(want, placed)):
            print(f"  STALE {name}.HeadPivot = {tuple(want)}, the XML puts the head at {tuple(placed)}",
                  file=sys.stderr)
            problems += 1
    if problems == 0 and checked:
        print(f"  search-set heads: {checked} pivot(s) match the XML")
    return problems, checked


def check_registered_part_ids():
    """Verifies every registered LauncherProfile.PartId is declared in the asset XML.

    This is the documented extension path -- add a profile, add art -- and nothing else compares
    the two sides. A profile naming a part that exists nowhere passes the build, the tests, the
    boundary and comment checks and this validator, and then finds no launcher at run time.
    """
    declared = set()
    for path in sorted(MOD.glob("KSArmory*.xml")):
        declared |= set(re.findall(r'<Part\s+Id="([^"]+)"', path.read_text()))

    problems = checked = 0
    for part_id in re.findall(r'PartId\s*=\s*"([^"]+)"', arsenal_text()):
        checked += 1
        if part_id not in declared:
            print(f'  MISSING <Part Id="{part_id}"> -- registered, declared in no XML',
                  file=sys.stderr)
            problems += 1

    if not checked:
        print("  no PartId registered anywhere -- nothing registered?", file=sys.stderr)
        problems += 1

    return problems, checked


def check_armour_plates(definition_roots=None, gamedata_paths=None, material_roots=()):
    """Verifies each armour plate's part data agrees with its definition.

    A plate's thickness and material are in the definition, its mass in the part data and its
    thickness again in its name, and nothing at run time compares them: a plate declared light
    stops rounds for nothing. A plate's area is its mesh's, so the mass is held between half its
    mass box's face -- a triangle -- and all of it, times the thickness and the density.
    """
    roots = definition_roots if definition_roots is not None else _definition_files()
    gamedata = [ET.parse(path).getroot() for path in gamedata_paths or [MOD / "KSArmoryGameData.xml"]]
    density = {m.get("Name"): float(m.get("DensityKgPerM3")) for root in [*material_roots, *roots]
               for m in root.iter("ArmourMaterial")}
    data = {d.get("Id"): d for root in gamedata for d in patches(root)}

    problems = checked = 0
    for plate in (a for root in roots for a in root.iter("Armour")):
        part, thickness = plate.get("PartId"), float(plate.get("ThicknessMm")) / 1000.0
        checked += 1
        found = data.get(part)
        box = None if found is None else found.find("InertMasses/SolidCuboidMass")
        if found is None:
            print(f"  ARMOUR {part} -- declared by nothing checked here: armour on somebody else's part "
                  f"carries none of its mass", file=sys.stderr)
            problems += 1
            continue
        if box is None or plate.get("Material") not in density:
            print(f"  ARMOUR {part} -- no SolidCuboidMass, or a material no file defines", file=sys.stderr)
            problems += 1
            continue

        sides = sorted(float(box.find(f"Length{axis}").get("M")) for axis in "XYZ")
        mass = float(box.find("Mass").get("Kg"))
        full = sides[1] * sides[2] * thickness * density[plate.get("Material")]
        mm = f"{float(plate.get('ThicknessMm')):g} mm"

        if abs(sides[0] - thickness) > 1e-6:
            print(f"  ARMOUR {part} -- its mass box is {sides[0] * 1000:g} mm thin, its definition {mm}",
                  file=sys.stderr)
            problems += 1
        if not 0.5 * full <= mass <= full * 1.001:
            print(f"  ARMOUR {part} -- {mass:g} kg, where {mm} of its material over its face weighs "
                  f"{0.5 * full:.0f} to {full:.0f} kg", file=sys.stderr)
            problems += 1
        if mm not in (found.get("DisplayName") or ""):
            print(f"  ARMOUR {part} -- its name does not say {mm}", file=sys.stderr)
            problems += 1

    return problems, checked


# Stacking parts left unsized, each with why. Anything added here nests into the tank it sits on.
UNSIZED_STACK_CONNECTORS = {
}


def check_stacking_connectors_sized(asset_paths=None, gamedata_paths=None):
    """Verifies every stacking connector declares a Scale equal to its part's diameter.

    Scale is a node's size, and KSA lets a part mate a tank's Internal node -- the nested one just
    inside each end, there for smaller parts -- only when its own node is no larger
    (Part.Connector.CanConnectIgnoringAligned). An unsized node is size one, so it passes, and a
    3 m part sinks onto that nested node: 8 cm into a 2 m tank and 24.5 cm into a 3 m one, with
    nothing reporting it.
    """
    assets = [ET.parse(path).getroot() for path in asset_paths or [MOD / "KSArmoryAssets.xml"]]
    gamedata = [ET.parse(path).getroot() for path in gamedata_paths or [MOD / "KSArmoryGameData.xml"]]

    diameters, surface = {}, set()
    for data in (d for root in gamedata for d in patches(root)):
        part = data.get("Id")
        diameter = data.find("Diameters/Diameter")
        if diameter is not None:
            diameters[part] = float(diameter.get("M"))
        for connector in data.findall("Connectors/Connector"):
            flags = connector.findtext("Flags") or ""
            if any(flag in flags for flag in ("ToSurface", "FromSurface", "Internal")):
                surface.add((part, connector.get("Key")))

    problems = checked = 0
    for part in (p for root in assets for p in asset_parts(root)):
        part_id = part.get("Id")
        for connector in part.findall("Connectors/Connector"):
            if (part_id, connector.get("Key")) in surface:
                continue
            checked += 1
            if part_id in UNSIZED_STACK_CONNECTORS:
                continue

            scale = connector.find("Transform/Scale")
            want = diameters.get(part_id)
            sizes = None if scale is None else {float(scale.get(axis, "1")) for axis in "XYZ"}
            if want is None or sizes != {want}:
                print(f"  UNSIZED {part_id} {connector.get('Key')} -- a stacking node needs "
                      f"<Scale> of its diameter ({want} m) on every axis, or it nests into a "
                      f"tank's Internal node; found {sorted(sizes) if sizes else 'none'}",
                      file=sys.stderr)
                problems += 1

    return problems, checked


# The markers fire control drives an assembly through. Each has to select one subpart: LauncherPart
# takes the first substring hit, so two hits drive whichever the XML lists first.
PACK_DRIVE_MARKERS = {
    "Launcher": ("TurretMarker", "PodsMarker", "GunsMarker", "RadarMarker", "OpticBaseMarker"),
    "Optic": ("BaseMarker", "HeadMarker", "RollMarker"),
}


def pack_asset_paths(root):
    """The asset XMLs a pack's mod.toml lists, and the problems with that list."""
    toml = root / "mod.toml"
    if not toml.is_file():
        print(f"  MISSING mod.toml in {root}", file=sys.stderr)
        return [], 1, 1

    listed = re.findall(r'"([^"]+\.xml)"', toml.read_text())
    problems, checked, paths = 0, 0, []
    for name in listed:
        checked += 1
        path = root / name
        if Path(name).parts[0] == "KSArmory":
            print(f"  LISTED {name} -- a weapon file in mod.toml's assets is handed to KSA's own "
                  f"loader and parsed by the wrong reader", file=sys.stderr)
            problems += 1
        elif not exists_case_exact(path):
            print(f"  MISSING {name} -- listed in mod.toml, not on disk", file=sys.stderr)
            problems += 1
        else:
            paths.append(path)

    for path in sorted(root.glob("*.xml")):
        checked += 1
        if path.name not in listed:
            print(f"  UNDECLARED {path.name} -- present but not in mod.toml's assets, so KSA "
                  f"never loads it", file=sys.stderr)
            problems += 1

    return paths, problems, checked


def pack_parts(asset_roots):
    """Part Id -> its subpart placement Keys, and every subpart template Id, across a pack's assets."""
    parts, templates = {}, set()
    for root in asset_roots:
        for part in asset_parts(root):
            parts[part.get("Id")] = [sub.get("Key") for sub in placed_subparts(part) if sub.get("Key")]
        for sub in root.findall("SubPart"):
            if sub.get("Id") and sub.get("Modify") is None:
                templates.add(sub.get("Id"))
    return parts, templates


# As Sim/PackDefinitions.cs merges them.
_KEYED_BY_PART = ("Launcher", "Optic", "SearchSet", "Dispenser", "Armour", "Carriage")
_REFERENCES = ("Munition", "Sensor", "GunMunition", "Decoy", "Material")


def with_bases(packs):
    """Merges each definition's Base into it, in place, so a variant is checked as what it is in game.

    A base is one of the pack's own or a KSArmory: one; another mod's cannot be seen from here, and a
    definition starting from one is checked on what it says itself. Returns the bases that name nothing.
    """
    def key(el):
        return el.get("PartId") if el.tag in _KEYED_BY_PART else el.get("Name")

    own = {(el.tag, key(el)): el for pack in packs for el in pack}
    built_in = {(el.tag, key(el)): el for root in _definition_files() for el in root}

    def find(el, name):
        if el.tag in _KEYED_BY_PART:
            mine = own.get((el.tag, name))
            return (mine, False) if mine is not None and mine is not el else (built_in.get((el.tag, name)), True)
        owner, _, bare = name.rpartition(":")
        return (own.get((el.tag, bare)), False) if not owner else (built_in.get((el.tag, bare)), True)

    problems = 0

    def merge(el, seen):
        nonlocal problems
        name = el.attrib.pop("Base", None)
        if name is None:
            return
        if ":" in name and not name.startswith("KSArmory:"):
            return
        base, from_core = find(el, name)
        if base is None or id(base) in seen:
            print(f'  {key(el)} Base="{name}" names no <{el.tag}> it can start from', file=sys.stderr)
            problems += 1
            return
        if not from_core:
            merge(base, seen | {id(base)})

        def owned(attribute, value):
            bare = attribute in _REFERENCES and value and ":" not in value
            return f"KSArmory:{value}" if bare and from_core else value

        for attribute, value in base.attrib.items():
            if attribute not in ("Name", "PartId", "DisplayName") and attribute not in el.attrib:
                el.set(attribute, owned(attribute, value))
        stated = {child.tag for child in el}
        for child in base:
            if child.tag not in stated:
                copied = copy.deepcopy(child)
                for part in copied.iter():
                    part.attrib.update({a: owned(a, v) for a, v in part.attrib.items()})
                el.append(copied)

    variants = [el for pack in packs for el in pack if el.get("Base") is not None]
    for el in variants:
        merge(el, {id(el)})
    for el in variants:
        for attribute in [a for a, v in el.attrib.items() if v == ""]:
            del el.attrib[attribute]
        for child in [c for c in el if not c.attrib and not len(c) and c.tag != "Beam"]:
            el.remove(child)
    return problems


def check_carriages(definition_roots, asset_roots):
    """Verifies each <Carriage> names a part that has the connector and the subparts it names."""
    parts = {part.get("Id"): part for root in asset_roots for part in asset_parts(root)}
    problems = checked = 0
    for carriage in (c for root in definition_roots for c in root.iter("Carriage")):
        part_id, connector, marker = (carriage.get(a) for a in ("PartId", "StoreConnector", "CarriageMarker"))
        checked += 1
        part = parts.get(part_id)
        if part is None:
            print(f'  CARRIAGE PartId="{part_id}" -- no <Part> with that Id', file=sys.stderr)
            problems += 1
            continue
        if connector not in {c.get("Key") for c in part.findall("Connectors/Connector")}:
            print(f'  CARRIAGE {part_id} StoreConnector="{connector}" -- the part has no such connector',
                  file=sys.stderr)
            problems += 1
        if not any(marker and marker in (sub.get("Key") or "") for sub in placed_subparts(part)):
            print(f'  CARRIAGE {part_id} CarriageMarker="{marker}" -- matches no subpart', file=sys.stderr)
            problems += 1
    return problems, checked


def check_pack_weapons(root, asset_roots, core_subparts, own_prefixes):
    """A pack's weapon files against the parts it declares.

    The reader inside KSArmory checks every attribute, but only in game and only against names: it
    cannot see a part, so a PartId nothing declares or a marker matching no subpart loads cleanly and
    fails silently in flight.
    """
    # KSArmory's own parts too: a pack may declare one again, for a player who has switched its family off.
    asset_roots = [*(ET.parse(path).getroot() for path in sorted(MOD.glob("KSArmory*.xml"))), *asset_roots]
    parts, templates = pack_parts(asset_roots)
    problems = checked = 0

    files = sorted((root / "KSArmory").glob("*.xml"))
    if not files:
        print(f"  no weapon files in {root / 'KSArmory'} -- KSArmory will find nothing here",
              file=sys.stderr)
        return 1, 1

    packs = {}
    for path in files:
        try:
            packs[path] = ET.parse(path).getroot()
        except ET.ParseError as exc:
            print(f"  MALFORMED {path.relative_to(root)}: {exc}", file=sys.stderr)
            problems += 1
    packs = {path: pack for path, pack in packs.items() if pack.tag != "Bodies"}

    problems += with_bases(list(packs.values()))
    problems_here, checked_here = check_carriages(packs.values(), asset_roots)
    problems += problems_here
    checked += checked_here

    rounds = {m.get("Name"): m for pack in packs.values() for m in pack.iter("Munition")}
    for path, pack in packs.items():
        print(f"  weapons: {path.relative_to(root)}")

        for el in (el for el in pack if el.tag in _KEYED_BY_PART and el.tag != "Carriage"):
            part_id = el.get("PartId")
            checked += 1
            if part_id not in parts:
                print(f"  UNDECLARED {el.tag} PartId=\"{part_id}\" -- no <Part> with that Id in the "
                      f"pack's assets or KSArmory's, so nothing in game ever matches it", file=sys.stderr)
                problems += 1
                continue
            subparts = parts[part_id]

            for field in PACK_DRIVE_MARKERS.get(el.tag, ()):
                marker = el.get(field)
                if marker is None:
                    continue
                checked += 1
                hits = [sub for sub in subparts if marker.lower() in sub.lower()]
                if len(hits) != 1:
                    found = ", ".join(sorted(hits)) or "nothing"
                    print(f"  {part_id} {field}=\"{marker}\" matches {found} -- it needs exactly "
                          f"one subpart, or the drive moves nothing or the first one listed",
                          file=sys.stderr)
                    problems += 1

            for cover in el.findall("MuzzleCover"):
                checked += 1
                marker = cover.get("Marker") or ""
                hits = sum(marker.lower() in sub.lower() for sub in subparts)
                if hits != len(el.findall("Tube")):
                    print(f"  {part_id} MuzzleCover Marker=\"{marker}\" matches {hits} subparts for "
                          f"{len(el.findall('Tube'))} tubes -- it needs one a tube", file=sys.stderr)
                    problems += 1

            # Only this pack's own rounds; a qualified name is somebody else's and has its own art.
            named = [(attribute, el.get(attribute)) for attribute in ("Munition", "GunMunition")]
            named += [("GunMunition", gun.get("Munition")) for tag in ("Gun", "Belt") for gun in el.iter(tag)]
            for attribute, key in named:
                if key is None or ":" in key or key not in rounds:
                    continue
                problems_here, checked_here = _check_pack_round(
                    el.get("DisplayName") or part_id, subparts, rounds[key], attribute, templates,
                    core_subparts, own_prefixes)
                problems += problems_here
                checked += checked_here

    return problems, checked


def _check_pack_round(launcher, subparts, round_el, attribute, templates, core_subparts, own_prefixes):
    problems = checked = 0
    name = round_el.get("Name")

    def matching(marker):
        return {sub for sub in subparts if marker.lower() in sub.lower()}

    # A tube round's body is a subpart of the launcher; a gun round's is a template drawn per shell.
    if attribute == "Munition":
        body, fin = round_el.get("BodyMarker"), round_el.get("FinMarker")
        for field, marker in (("BodyMarker", body), ("FinMarker", fin)):
            if marker is None:
                continue
            checked += 1
            if not matching(marker):
                print(f"  {name}.{field}=\"{marker}\" matches no subpart of '{launcher}' -- the "
                      f"round is released invisibly", file=sys.stderr)
                problems += 1
        if body and fin:
            checked += 1
            both = matching(body) & matching(fin)
            if both:
                print(f"  {name}: BodyMarker \"{body}\" and FinMarker \"{fin}\" both match "
                      f"{', '.join(sorted(both))} -- those are collected as round bodies too",
                      file=sys.stderr)
                problems += 1

    drawn_from = [("BodyModel", round_el.get("BodyModel"), "its shells draw as streaks only")]
    for fold in round_el.findall("FoldingFin"):
        drawn_from += [(f"FoldingFin.{field}", fold.get(field), "those fins are never drawn open")
                       for field in ("Model", "OuterModel")]
    for field, model, cost in drawn_from:
        if model is None:
            continue
        checked += 1
        # Offline, a name outside the pack's own prefix may be Core's, which cannot be seen.
        unseen = core_subparts is None and not model.startswith(own_prefixes)
        if not unseen and model not in templates | (core_subparts or set()):
            print(f"  {name}.{field}=\"{model}\" is no subpart template -- {cost}", file=sys.stderr)
            problems += 1

    return problems, checked


def validate_pack(root, core_subparts, core_materials, core_substances):
    """Everything about a weapon pack that can be checked without the game running."""
    problems = checked = 0
    print(f"checking {root / 'mod.toml'}")
    paths, p, c = pack_asset_paths(root)
    problems += p
    checked += c

    asset_roots, gamedata_paths, part_paths = [], [], []
    for path in paths:
        try:
            parsed = ET.parse(path).getroot()
        except ET.ParseError as exc:
            print(f"  MALFORMED {path.name}: {exc}", file=sys.stderr)
            problems += 1
            continue
        asset_roots.append(parsed)
        if patches(parsed):
            gamedata_paths.append(path)
        if asset_parts(parsed):
            part_paths.append(path)

    # The pack's own Ids, by the prefixes its parts carry; a template under one has to be declared here.
    own = tuple(sorted({el.get("Id").split("_")[0] + "_"
                        for r in asset_roots for el in r.iter("Part") if "_" in (el.get("Id") or "")}))
    own = own or ("\0",)

    for path in paths:
        print(f"checking {path.name}")
        p, c = check_file(path, core_subparts, core_materials, core_substances, own)
        problems += p
        checked += c

    if part_paths and gamedata_paths:
        print("checking every stacking connector is sized to its part")
        p, c = check_stacking_connectors_sized(part_paths, gamedata_paths)
        problems += p
        checked += c

    print("checking the weapon definitions against the parts")
    p, c = check_pack_weapons(root, asset_roots, core_subparts, own)
    problems += p
    checked += c

    definitions = []
    for path in sorted((root / "KSArmory").glob("*.xml")):
        try:
            definitions.append(ET.parse(path).getroot())
        except ET.ParseError:
            pass
    if any(True for d in definitions for _ in d.iter("Armour")):
        print("checking every armour plate's mass and thickness against its definition")
        p, c = check_armour_plates(definitions, gamedata_paths, _definition_files())
        problems += p
        checked += c

    return problems, checked


def main():
    # Without the game installed, everything that depends only on the mod's own files can still
    # be checked -- and on Linux that includes case, which is the difference between a mod that
    # loads on both platforms and one that only loads on Windows.
    parser = argparse.ArgumentParser(
        description="Check the part XML, the launch geometry and the registry against each other.")
    parser.add_argument("--offline", action="store_true",
                        help="skip the checks that need KSA's Core assets")
    parser.add_argument("--mod-root", type=Path, metavar="DIR",
                        help="check a weapon pack's folder instead of KSArmory's own")
    args = parser.parse_args()
    offline = args.offline

    if offline:
        print("offline: skipping the checks that need KSA's Core assets\n")
        core_subparts = core_materials = core_substances = None
    elif not CORE.is_dir():
        print(f"error: Core content not found at {CORE}", file=sys.stderr)
        print("       set KSA_DIR to your install, or pass --offline", file=sys.stderr)
        return 1
    else:
        print(f"reading Core assets from {CORE}")
        declared = collect_core_ids(CORE)
        core_subparts = declared.get("SubPart", set())
        core_materials = declared.get("PbrMaterial", set())
        core_substances = declared.get("Substance", set())
        print(f"  {len(core_subparts)} subparts, {len(core_materials)} materials, "
              f"{len(core_substances)} substances declared\n")

    if args.mod_root is not None:
        problems, checked = validate_pack(args.mod_root.resolve(), core_subparts, core_materials,
                                          core_substances)
        print()
        if problems:
            print(f"FAILED: {problems} problem(s) across {checked} reference(s)", file=sys.stderr)
            return 1
        print(f"OK: {checked} reference(s) resolve")
        return 0

    files = sorted(MOD.glob("KSArmory*.xml"))
    if not files:
        print(f"error: no asset XML found in {MOD}", file=sys.stderr)
        return 1

    problems = checked = 0
    for path in files:
        print(f"checking {path.relative_to(REPO)}")
        p, c = check_file(path, core_subparts, core_materials, core_substances)
        problems += p
        checked += c

    print("checking every asset XML is declared in mod.toml")
    p, c = check_assets_declared()
    problems += p
    checked += c

    print("checking every stacking connector is sized to its part")
    p, c = check_stacking_connectors_sized()
    problems += p
    checked += c

    print("checking every registered PartId is declared in the XML")
    p, c = check_registered_part_ids()
    problems += p
    checked += c

    print("checking every armour plate's mass and thickness against its definition")
    p, c = check_armour_plates()
    problems += p
    checked += c

    print("checking every carriage names a connector and subparts its part has")
    p, c = check_carriages(_definition_files(), [ET.parse(path).getroot() for path in files])
    problems += p
    checked += c

    print("checking every Key sits on an element that takes one")
    p, c = check_keys_on_keyed_elements(None if offline else CORE)
    problems += p
    checked += c

    print("checking every editor tag a part names is defined")
    p, c = check_editor_tags(None if offline else CORE)
    problems += p
    checked += c

    print("checking every collider mesh a part names is registered")
    p, c = check_collider_mesh_refs()
    problems += p
    checked += c

    print("checking no asset id is declared twice")
    p, c = check_asset_id_collisions()
    problems += p
    checked += c

    print("checking every body marker names a subpart that exists")
    p, c = check_body_markers()
    problems += p
    checked += c

    print("checking a round's body and fin markers do not select the same subparts")
    p, c = check_markers_select_disjoint_subparts(arsenal_text())
    problems += p
    checked += c

    print("checking the weapon definitions against the mesh")
    p, c = check_launcher_geometry()
    problems += p
    checked += c

    print("checking every optical head's pivot against the mesh and the XML")
    for optic in registered(arsenal_text(), "Optics"):
        p, c = check_optic_geometry(optic)
        problems += p
        checked += c

    print("checking every search set's head pivot against the XML")
    p, c = check_search_set_heads()
    problems += p
    checked += c

    print("checking every hinged blade's resting seat against FinMixer and the hinge station")
    p, c = check_hinged_blade_seats("NukeB61", "KSArmory_Prefab_NukeRack",
                                    "KSArmory_NukeRack_B6100", "KSArmory_NukeRack_Blade",
                                    "B61 tail kit")
    problems += p
    checked += c

    print("checking every folded fin set against its blades and hinges")
    p, c = check_folding_fins()
    problems += p
    checked += c

    print("checking every muzzle cover against the tube it shuts")
    p, c = check_muzzle_covers()
    problems += p
    checked += c

    print("checking every retarding tail's closed seat against Sim/Retarder.cs")
    p, c = check_retarder_seats()
    problems += p
    checked += c

    print("checking subpart placement against the weapon definitions")
    p, c = check_subpart_positions()
    problems += p
    checked += c

    print("checking for planes shared between subparts")
    p, c = check_cross_body_planes()
    problems += p
    checked += c

    print()
    if problems:
        print(f"FAILED: {problems} problem(s) across {checked} reference(s)", file=sys.stderr)
        return 1

    print(f"OK: {checked} asset reference(s) resolve")
    return 0


if __name__ == "__main__":
    sys.exit(main())
