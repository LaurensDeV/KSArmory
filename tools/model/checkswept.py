#!/usr/bin/env python3
"""
Checks the generated atlas for covers that stand proud of what they cover, and that every launcher
that trains names where its travel was swept.

A cap a few millimetres wider than its tube catches the light as a rim all the way round, and is far
too small to see in a preview. checkmesh.py sees a clean mesh.

Whether one assembly passes through another in its travel is asked where a body is authored, in
Blender: its bodies are whole meshes, and nothing the generator still builds trains.

    ./tools/model/checkswept.py
    ./tools/model/checkswept.py --atlas <path>

Exits non-zero if a cover stands proud, or a launcher trains with no sweep named.
"""

import argparse
import math
import sys
from collections import defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from checkmesh import read_accessor, read_glb  # noqa: E402

REPO = Path(__file__).resolve().parent.parent.parent
MOD = REPO / "src" / "KSArmory"

# Where each launcher that trains had its travel checked. An entry names the sweep, so it cannot stand
# in for one nobody did.
SWEPT = {
    "PantsirS1": "in Blender: racks and cannon 0 to 82 with the tracking drum, against the turret, the "
                 "director and the search radar, and against the hull at every bearing; the wheels through "
                 "25 degrees of steer, 6 cm up and 12 down, and the levelling legs through 0.48 m, against the hull",
    "Ciws": "in Blender: its head against the cheeks, -30 to +90",
    "Mk42": "by Mallikas, whose model it is; its travel is not checked here",
    "M197": "in Blender, against the ring, -10 to +50; authored by Mallikas",
}


def load_bodies(atlas):
    """Maps mesh name -> list of convex primitives, each (verts, tris)."""
    gltf, binary = read_glb(str(atlas))
    out = {}
    for mesh in gltf["meshes"]:
        name = mesh.get("name", "?")
        if name.endswith("_VM"):
            continue
        verts, tris = [], []
        for prim in mesh["primitives"]:
            if prim.get("mode", 4) != 4:
                continue
            base = len(verts)
            verts.extend(read_accessor(gltf, binary, prim["attributes"]["POSITION"]))
            idx = list(read_accessor(gltf, binary, prim["indices"]))
            tris.extend((base + idx[i], base + idx[i + 1], base + idx[i + 2])
                        for i in range(0, len(idx) - 2, 3))
        out[name] = [Prim(v, t) for v, t in components(*weld(verts, tris))]
    return out


def weld(verts, tris, eps=1e-5):
    """Merges coincident vertices so connected components come out one per primitive."""
    key, remap, out = {}, [], []
    for v in verts:
        k = (round(v[0] / eps), round(v[1] / eps), round(v[2] / eps))
        if k not in key:
            key[k] = len(out)
            out.append(v)
        remap.append(key[k])
    return out, [(remap[a], remap[b], remap[c]) for a, b, c in tris]


def components(verts, tris):
    parent = list(range(len(verts)))

    def find(x):
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x

    for a, b, c in tris:
        for u, v in ((a, b), (b, c)):
            ru, rv = find(u), find(v)
            if ru != rv:
                parent[ru] = rv

    groups = defaultdict(list)
    for t in tris:
        groups[find(t[0])].append(t)

    comps = []
    for ts in groups.values():
        vids = sorted({v for t in ts for v in t})
        index = {v: i for i, v in enumerate(vids)}
        comps.append(([verts[v] for v in vids],
                      [(index[a], index[b], index[c]) for a, b, c in ts]))
    return comps


def sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def norm(a):
    length = math.sqrt(dot(a, a))
    return (a[0] / length, a[1] / length, a[2] / length) if length > 1e-12 else None


def canon(d):
    """Sign-normalised direction, so an axis and its negation dedupe to one."""
    for c in d:
        if abs(c) > 1e-9:
            s = -1.0 if c < 0 else 1.0
            return (d[0] * s, d[1] * s, d[2] * s)
    return None


class Prim:
    """One convex primitive: its vertices and unique face normals."""

    def __init__(self, verts, tris):
        self.verts = verts
        normals = {}
        for a, b, c in tris:
            n = norm(cross(sub(verts[b], verts[a]), sub(verts[c], verts[a])))
            if n and (n := canon(n)):
                normals[tuple(round(x, 4) for x in n)] = n
        self.normals = list(normals.values())


DEFINITIONS = MOD / "KSArmory"

# The name SWEPT keys each launcher on.
_SHIPPED_NAME = {
    "KSArmory_Prefab_Launcher6": "PantsirS1",
    "KSArmory_Prefab_SidewinderRail": "SidewinderRail",
    "KSArmory_Prefab_AmraamRail": "AmraamRail",
    "KSArmory_Prefab_HarmRail": "HarmRail",
    "KSArmory_Prefab_NukeRack": "NukeRack",
    "KSArmory_Prefab_MirvBus": "MirvBus",
    "KSArmory_Prefab_Ciws": "Ciws",
    "KSArmory_Prefab_Mk42": "Mk42",
    "KSArmory_Prefab_M197": "M197",
    "KSArmory_Prefab_Yal1Turret": "Yal1Beam",
}


def shipped_launchers():
    """{profile name: its <Launcher> attributes}, for weapons defined as data."""
    import xml.etree.ElementTree as ET

    launchers = {}
    for path in sorted(DEFINITIONS.glob("*.xml"), key=lambda f: f.name):
        root = ET.parse(path).getroot()
        if root.tag != "WeaponPack":
            continue
        for el in root.findall("Launcher"):
            launchers[_SHIPPED_NAME.get(el.get("PartId", ""), el.get("PartId", ""))] = el.attrib
    return launchers


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--atlas", default=str(MOD / "Meshes" / "KSArmory_MeshAtlas.glb"))
    args = ap.parse_args()

    print("no cover stands proud of what it covers")
    problems = check_no_coaxial_lips(load_bodies(Path(args.atlas)))
    print("\nevery launcher that trains names where its travel was swept")
    problems += check_every_trainer_was_swept()

    print()
    if problems:
        print(f"FOUND {problems} problem(s)")
        return 1
    print("clear")
    return 0


def check_every_trainer_was_swept():
    """Fails if a launcher declares a TurretMarker and SWEPT does not name it."""
    shipped = shipped_launchers()
    if not shipped:
        print("  no launcher definitions found")
        return 1

    problems = 0
    for profile in sorted(p for p, attrs in shipped.items() if "TurretMarker" in attrs):
        if profile in SWEPT:
            print(f"  ok         {profile}: {SWEPT[profile]}")
        else:
            print(f"  UNSWEPT    {profile}: it trains, and SWEPT names no sweep of it")
            problems += 1
    return problems


# A coaxial cover wider than the thing it covers reads as a manufacturing lip. Above this ratio
# it reads as a deliberate flange instead — a muzzle brake is 1.9x its barrel and looks right.
LIP_RATIO = 1.25

# ...and only for a *cover*: something short sitting on the end of something long. Radius alone
# cannot tell a mistake from a design, because a booster stage is legitimately fatter than the
# sustainer it pushes and a hexagonal array than its turntable. Being stubby is what makes a
# primitive a cap rather than a section of the body.
LIP_MAX_EXTENT = 0.2


def revolution(prim):
    """(axis, centre, radius, extent) if this primitive is a cylinder or cone, else None."""
    for axis in prim.normals:
        heights = sorted({round(dot(v, axis), 5) for v in prim.verts})
        if len(heights) != 2:
            continue

        ends = []
        for h in heights:
            ring = [v for v in prim.verts if abs(dot(v, axis) - h) < 1e-4]
            if len(ring) < 5:
                break
            centre = tuple(sum(v[k] for v in ring) / len(ring) for k in range(3))
            radii = [math.sqrt(max(dot(sub(v, centre), sub(v, centre))
                                   - dot(sub(v, centre), axis) ** 2, 0.0)) for v in ring]
            mean = sum(radii) / len(radii)
            if mean < 1e-6 or max(abs(r - mean) for r in radii) > 0.02 * mean:
                break            # not a circle: a box cap, or a squashed profile
            ends.append((centre, mean, h))
        if len(ends) != 2:
            continue

        # The two rings must sit on one line, or this is not a surface of revolution.
        offset = sub(ends[1][0], ends[0][0])
        along = dot(offset, axis)
        if dot(offset, offset) - along * along > 1e-6:
            continue

        # The midpoint, not either ring: callers compare centre separation against half the
        # combined extent, and a ring centre makes a cap at the far end look far away.
        midpoint = tuple((ends[0][0][k] + ends[1][0][k]) / 2.0 for k in range(3))
        return axis, midpoint, max(ends[0][1], ends[1][1]), abs(heights[1] - heights[0])
    return None


def check_no_coaxial_lips(bodies):
    """A cover sitting on the end of a tube must not be wider than the tube.

    Nothing else can see this. The mesh is clean, the two are meant to overlap, and it is far too
    small to show in a preview render — but in game it catches the light as a rim standing proud
    all the way round, and a cover with fewer facets than its tube makes that rim visibly
    polygonal.
    """
    problems = 0
    for name in sorted(bodies):
        shapes = [(p, revolution(p)) for p in bodies[name]]
        shapes = [(p, r) for p, r in shapes if r is not None]

        seen = set()
        for i, (pa, (axis_a, centre_a, radius_a, extent_a)) in enumerate(shapes):
            for pb, (axis_b, centre_b, radius_b, extent_b) in shapes[i + 1:]:
                if abs(dot(axis_a, axis_b)) < 0.999:
                    continue
                offset = sub(centre_b, centre_a)
                along = dot(offset, axis_a)
                if dot(offset, offset) - along * along > 1e-4:
                    continue          # parallel but not coaxial
                if abs(along) > (extent_a + extent_b) / 2.0 + 1e-3:
                    continue          # coaxial but nowhere near each other

                if extent_a >= extent_b:
                    host, cap, host_len, cap_len = radius_a, radius_b, extent_a, extent_b
                else:
                    host, cap, host_len, cap_len = radius_b, radius_a, extent_b, extent_a
                if host <= 0.0 or host_len <= 0.0:
                    continue
                if cap_len > LIP_MAX_EXTENT * host_len:
                    continue
                if not 1.0 + 1e-4 < cap / host <= LIP_RATIO:
                    continue

                key = (name, round(cap, 4), round(host, 4))
                if key in seen:
                    continue
                seen.add(key)
                short = name.replace("KSArmory_Subpart_", "")
                print(f"  LIP        {short:<8} a coaxial cover of radius {cap * 1000:.1f} mm "
                      f"stands {(cap - host) * 1000:.1f} mm proud of the {host * 1000:.1f} mm "
                      f"body it caps")
                problems += 1
    if not problems:
        print("  ok         no coaxial cover stands proud of what it covers")
    return problems


if __name__ == "__main__":
    sys.exit(main())
