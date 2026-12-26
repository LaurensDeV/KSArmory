#!/usr/bin/env python3
"""
Splits a round's open fins into the hinged blades the mod swings, and poses the folded set drawn on a seated round.

Both come off the round's <FoldingFin> elements, the numbers Sim/FoldingFin.cs turns the blades by in flight, so
the fins drawn in the tube are the ones that open. Run it after changing a hinge, or with --split after an atlas
has been exported again, whose fin set is then the open one:

    ./tools/model/foldfins.py            # pose the folded sets again from the blades already in the atlas
    ./tools/model/foldfins.py --split    # cut the blades out of a freshly exported, open fin set first
    ./tools/model/foldfins.py --check    # does each folded set match its blades and the definition?

Every other mesh in the atlas keeps its bytes.
"""

import json
import math
import re
import struct
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from checkmesh import read_accessor, read_glb  # noqa: E402

MOD = Path(__file__).resolve().parents[2] / "src/KSArmory"
ASSETS = MOD / "KSArmoryAssets.xml"

# How far a vertex may sit from where the definition poses it, in metres: the export's own float rounding.
TOLERANCE = 2.0e-5


def rotation(axis, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    if axis == "X":
        return ((1, 0, 0), (0, c, -s), (0, s, c))
    return ((c, -s, 0), (s, c, 0), (0, 0, 1))


def turn(m, v):
    return tuple(sum(m[i][k] * v[k] for k in range(3)) for i in range(3))


def about(axis, deg, pin):
    """A turn about a pin, as (matrix, offset)."""
    m = rotation(axis, deg)
    moved = turn(m, pin)
    return m, tuple(pin[i] - moved[i] for i in range(3))


def compose(a, b):
    """The pose that applies b, then a."""
    m = tuple(tuple(sum(a[0][i][k] * b[0][k][j] for k in range(3)) for j in range(3)) for i in range(3))
    moved = turn(a[0], b[1])
    return m, tuple(moved[i] + a[1][i] for i in range(3))


class Folding:
    """One <FoldingFin>, posed as Sim/FoldingFin.cs poses it."""

    def __init__(self, el):
        number = lambda name, fallback=0.0: float(el.get(name, fallback))
        self.model, self.outer_model = el.get("Model"), el.get("OuterModel")
        self.count, self.roll = int(el.get("Count", 4)), number("RollDeg")
        self.axis = "X" if el.get("Hinge", "Across") == "Along" else "Z"
        self.pin = (number("HingeStation"), number("HingeRadius"), 0.0)
        self.stowed, self.aft = number("StowedDeg"), number("AftStation")
        self.crease, self.outer_stowed = number("CreaseRadius"), number("OuterStowedDeg")

    def rolled(self, index, pose):
        return compose((rotation("X", self.roll + (360.0 * index / self.count)), (0.0, 0.0, 0.0)), pose)

    def blade(self, index, open_=0.0):
        return self.rolled(index, about(self.axis, self.stowed * (1.0 - open_), self.pin))

    def outer(self, index, open_=0.0):
        crease = about("X", self.outer_stowed * (1.0 - open_), (0.0, self.crease, 0.0))
        return self.rolled(index, compose(about(self.axis, self.stowed * (1.0 - open_), self.pin), crease))


class Mesh:
    """Positions, normals, UVs and triangles, apart from any file."""

    def __init__(self, points=(), normals=(), uvs=(), faces=()):
        self.points, self.normals, self.uvs, self.faces = list(points), list(normals), list(uvs), list(faces)

    def posed(self, pose):
        m, t = pose
        return Mesh([tuple(a + b for a, b in zip(turn(m, p), t)) for p in self.points],
                    [turn(m, n) for n in self.normals], self.uvs, self.faces)

    def add(self, other):
        base = len(self.points)
        self.points += other.points
        self.normals += other.normals
        self.uvs += other.uvs
        self.faces += [tuple(i + base for i in f) for f in other.faces]

    def shells(self):
        """Each closed body on its own, welded by position."""
        ids, parent = {}, []
        weld = []
        for p in self.points:
            key = tuple(round(c, 5) for c in p)
            if key not in ids:
                ids[key] = len(parent)
                parent.append(len(parent))
            weld.append(ids[key])

        def find(a):
            while parent[a] != a:
                parent[a] = parent[parent[a]]
                a = parent[a]
            return a

        for a, b, c in self.faces:
            parent[find(weld[b])] = find(weld[a])
            parent[find(weld[c])] = find(weld[a])

        out = {}
        for face in self.faces:
            out.setdefault(find(weld[face[0]]), []).append(face)
        for faces in out.values():
            used = sorted({i for f in faces for i in f})
            at = {old: new for new, old in enumerate(used)}
            yield Mesh([self.points[i] for i in used], [self.normals[i] for i in used],
                       [self.uvs[i] for i in used], [tuple(at[i] for i in f) for f in faces])

    def cut(self, y, keep_outer):
        """The half on one side of a plane at y, its cut closed. The cap borrows the rim's own patch of the sheet."""
        sign = 1.0 if keep_outer else -1.0
        out, rim = Mesh(), []

        def corner(p, n, uv):
            out.points.append(p)
            out.normals.append(n)
            out.uvs.append(uv)
            return len(out.points) - 1

        def lerp(a, b, t):
            return tuple(x + ((z - x) * t) for x, z in zip(a, b))

        for face in self.faces:
            ring, crossed = [], []
            for i, j in zip(face, face[1:] + face[:1]):
                a, b = self.points[i], self.points[j]
                da, db = sign * (a[1] - y), sign * (b[1] - y)
                if da >= 0.0:
                    ring.append((a, self.normals[i], self.uvs[i]))
                if (da >= 0.0) != (db >= 0.0):
                    t = da / (da - db)
                    at = (lerp(a, b, t), lerp(self.normals[i], self.normals[j], t), lerp(self.uvs[i], self.uvs[j], t))
                    ring.append(at)
                    crossed.append(at[0])
            if len(ring) >= 3:
                index = [corner(*v) for v in ring]
                out.faces += [(index[0], index[k], index[k + 1]) for k in range(1, len(index) - 1)]
            rim += crossed

        # A plate's cut is a rectangle along the body: four corners, in order round it.
        xs, zs = [p[0] for p in rim], [p[2] for p in rim]
        corners = [(min(xs), y, min(zs)), (max(xs), y, min(zs)), (max(xs), y, max(zs)), (min(xs), y, max(zs))]
        corners = corners if keep_outer else corners[::-1]
        patch = self.edge_patch(keep_outer)
        index = [corner(p, (0.0, -sign, 0.0), uv) for p, uv in zip(corners, patch)]
        out.faces += [(index[0], index[1], index[2]), (index[0], index[2], index[3])]
        return out

    def edge_patch(self, outer):
        """The UVs of the plate's own outer or inner edge face, a rectangle the size of the cut."""
        limit = max(p[1] for p in self.points) if outer else min(p[1] for p in self.points)
        quad = [i for f in self.faces if all(abs(self.points[i][1] - limit) < 1e-3 for i in f) for i in f]
        if not quad:
            raise ValueError("the plate has no edge face to take a cap's UVs from")
        us, vs = [self.uvs[i][0] for i in quad], [self.uvs[i][1] for i in quad]
        return [(min(us), min(vs)), (max(us), min(vs)), (max(us), max(vs)), (min(us), max(vs))]


class Atlas:
    def __init__(self, path):
        self.path = path
        self.gltf, self.binary = read_glb(path)
        self.replaced = {}

    def names(self):
        return {m["name"] for m in self.gltf["meshes"]}

    def mesh(self, name):
        found = next(m for m in self.gltf["meshes"] if m["name"] == name)["primitives"][0]
        read = lambda key: read_accessor(self.gltf, self.binary, found["attributes"][key])
        index = [i[0] if isinstance(i, tuple) else i for i in read_accessor(self.gltf, self.binary, found["indices"])]
        return Mesh(read("POSITION"), read("NORMAL"), read("TEXCOORD_0"),
                    [tuple(index[i:i + 3]) for i in range(0, len(index), 3)])

    def put(self, name, mesh):
        self.replaced[name] = self.replaced[name + "_VM"] = mesh

    def write(self):
        old, chunk = self.gltf, self.binary
        out = {k: v for k, v in old.items() if k not in ("meshes", "nodes", "accessors", "bufferViews", "buffers", "scenes")}
        out.update(meshes=[], nodes=[], accessors=[], bufferViews=[])
        data = bytearray()

        def add(raw, accessor, target):
            data.extend(b"\0" * (-len(data) % 4))
            view = {"buffer": 0, "byteLength": len(raw), "byteOffset": len(data)}
            if target:
                view["target"] = target
            out["bufferViews"].append(view)
            data.extend(raw)
            out["accessors"].append({**accessor, "bufferView": len(out["bufferViews"]) - 1})
            return len(out["accessors"]) - 1

        carried = {}

        def carry(index):
            if index not in carried:
                accessor = old["accessors"][index]
                view = old["bufferViews"][accessor["bufferView"]]
                start = view.get("byteOffset", 0)
                carried[index] = add(chunk[start:start + view["byteLength"]], accessor, view.get("target"))
            return carried[index]

        def fresh(mesh):
            floats = lambda rows: struct.pack(f"<{sum(len(r) for r in rows)}f", *(c for r in rows for c in r))
            points = [struct.unpack("<3f", struct.pack("<3f", *p)) for p in mesh.points]
            lo, hi = ([f(p[k] for p in points) for k in range(3)] for f in (min, max))
            return {"attributes": {
                "POSITION": add(floats(points), {"componentType": 5126, "count": len(points), "type": "VEC3",
                                                 "min": lo, "max": hi}, 34962),
                "NORMAL": add(floats(mesh.normals), {"componentType": 5126, "count": len(points), "type": "VEC3"}, 34962),
                "TEXCOORD_0": add(floats(mesh.uvs), {"componentType": 5126, "count": len(points), "type": "VEC2"}, 34962)},
                "indices": add(struct.pack(f"<{3 * len(mesh.faces)}H", *(i for f in mesh.faces for i in f)),
                               {"componentType": 5123, "count": 3 * len(mesh.faces), "type": "SCALAR"}, 34963)}

        names = [m["name"] for m in old["meshes"]]
        for name in names + [n for n in self.replaced if n not in names]:
            if name in self.replaced:
                primitive = fresh(self.replaced[name])
            else:
                was = old["meshes"][names.index(name)]["primitives"][0]
                primitive = {**was, "attributes": {k: carry(v) for k, v in was["attributes"].items()},
                             "indices": carry(was["indices"])}
            out["meshes"].append({"name": name, "primitives": [primitive]})
            out["nodes"].append({"mesh": len(out["meshes"]) - 1, "name": name})
        out["scenes"] = [{**old["scenes"][0], "nodes": list(range(len(out["nodes"])))}]

        data.extend(b"\0" * (-len(data) % 4))
        out["buffers"] = [{"byteLength": len(data)}]
        text = json.dumps(out, separators=(",", ":")).encode()
        text += b" " * (-len(text) % 4)
        body = struct.pack("<II", len(text), 0x4E4F534A) + text + struct.pack("<II", len(data), 0x004E4942) + bytes(data)
        self.path.write_bytes(struct.pack("<III", 0x46546C67, 2, 12 + len(body)) + body)


def rounds():
    """(round name, its folding sets, the folded set's template) for every munition that folds."""
    text = ASSETS.read_text()
    for path in sorted((MOD / "KSArmory").glob("*.xml")):
        root = ET.parse(path).getroot()
        for munition in root.iter("Munition"):
            sets = [Folding(el) for el in munition.findall("FoldingFin")]
            if not sets:
                continue
            marker = (munition.get("FinMarker") or "").lower()
            template = None
            for launcher in root.iter("Launcher"):
                if launcher.get("Munition") != munition.get("Name") or not marker:
                    continue
                part = re.search(rf'<Part Id="{launcher.get("PartId")}">.*?</Part>', text, re.S)
                for key, ref in re.findall(r'<SubPart Key="([^"]+)" Ref="([^"]+)"', part.group(0) if part else ""):
                    if marker in key.lower():
                        template = ref
            yield munition.get("Name"), sets, template


def mesh_of(template):
    block = re.search(rf'<SubPart Id="{template}">.*?</SubPart>', ASSETS.read_text(), re.S)
    found = re.search(r'<Mesh Ref="([^"]+)"', block.group(0)) if block else None
    if not found:
        raise LookupError(f"no template '{template}' with a mesh in {ASSETS.name}")
    return found.group(1)


def atlas_holding(mesh):
    for path in sorted((MOD / "Meshes").glob("*.glb")):
        atlas = Atlas(path)
        if mesh in atlas.names():
            return atlas
    raise LookupError(f"no atlas holds '{mesh}'")


def split(atlas, sets, opened):
    """The first blade of each set, out of the open one: the shell at its roll whose stowed aft end is the set's."""
    for fold in sets:
        for shell in opened.shells():
            blade = shell.posed((rotation("X", -fold.roll), (0.0, 0.0, 0.0)))
            middle = [sum(p[k] for p in blade.points) / len(blade.points) for k in range(3)]
            if middle[1] <= 0.0 or abs(middle[2]) > 0.05 * middle[1]:
                continue
            if abs(min(p[0] for p in blade.posed(about(fold.axis, fold.stowed, fold.pin)).points) - fold.aft) > 2e-3:
                continue
            if fold.outer_model:
                atlas.put(mesh_of(fold.outer_model), blade.cut(fold.crease, True))
                blade = blade.cut(fold.crease, False)
            atlas.put(mesh_of(fold.model), blade)
            break
        else:
            raise LookupError(f"no blade of the open set folds to an aft end at {fold.aft} m")


def folded(atlas, sets):
    whole = Mesh()
    get = lambda template: atlas.replaced.get(mesh_of(template)) or atlas.mesh(mesh_of(template))
    for fold in sets:
        blade = get(fold.model)
        outer = get(fold.outer_model) if fold.outer_model else None
        for k in range(fold.count):
            whole.add(blade.posed(fold.blade(k)))
            if outer:
                whole.add(outer.posed(fold.outer(k)))
    return whole


def faults(sets, template):
    """What is wrong with one round's fins, as lines to print."""
    if template is None:
        yield "folds, and no launcher seats a FinMarker set for it"
        return
    atlas = atlas_holding(mesh_of(template))
    drawn, wanted = atlas.mesh(mesh_of(template)), folded(atlas, sets)
    apart = (max(max(abs(a - b) for a, b in zip(p, q)) for p, q in zip(drawn.points, wanted.points))
             if len(drawn.points) == len(wanted.points) else math.inf)
    if apart > TOLERANCE:
        yield (f"the folded set in {atlas.path.name} is {apart * 1000:.2f} mm from its blades folded by the "
               f"definition -- run tools/model/foldfins.py")
    for fold in sets:
        aft = min(p[0] for p in atlas.mesh(mesh_of(fold.model)).posed(fold.blade(0)).points)
        if abs(aft - fold.aft) > 1e-3:
            yield f"{fold.model} ends at {aft:.4f} m folded, not AftStation {fold.aft}"


def check():
    """(problems, checked) over every round that folds."""
    problems = checked = 0
    for name, sets, template in rounds():
        checked += 1
        try:
            found = list(faults(sets, template))
        except LookupError as error:
            found = [str(error)]
        for fault in found:
            print(f"  UNRESOLVED {name}: {fault}", file=sys.stderr)
        problems += len(found)
    return problems, checked


def main():
    if "--check" in sys.argv:
        problems, checked = check()
        if not problems:
            print(f"  {checked} rounds' folded fins match the blades that open")
        return 1 if problems else 0

    for name, sets, template in rounds():
        if template is None:
            raise LookupError(f"{name} folds, and no launcher seats a FinMarker set for it")
        atlas = atlas_holding(mesh_of(template))
        if "--split" in sys.argv:
            split(atlas, sets, atlas.mesh(mesh_of(template)))
        atlas.put(mesh_of(template), folded(atlas, sets))
        atlas.write()
        print(f"  {name}: {', '.join(n for n in atlas.replaced if not n.endswith('_VM'))} in {atlas.path.name}")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except LookupError as error:
        sys.exit(f"  {error}")
