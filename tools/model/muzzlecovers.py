#!/usr/bin/env python3
"""
Cuts a launcher's muzzle covers out of the assembly its tubes are on, and builds the bores they were hiding.

An exported canister is closed: its covers are part of the pod mesh, and the inside nobody could see was trimmed
off. This makes the cover a body of its own, with a back and a rim, modelled about its middle and facing +X, and
gives every tube an inner wall and a floor. Run it once on a fresh export, from the launcher's <MuzzleCover>:

    ./tools/model/muzzlecovers.py            # split the covers out of a freshly exported atlas
    ./tools/model/muzzlecovers.py --check    # does each cover fit its tube, and is the mouth behind it open?
"""

import math
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from foldfins import ASSETS, MOD, Mesh, atlas_holding, mesh_of, rotation, turn  # noqa: E402

# The moulding's thickness, m, which no photograph gives.
THICKNESS = 0.0025

# Flat, matte, unlit black on the Pantsir's sheet, in pixels of 2048: what a fired canister is lined with.
SOOT = tuple((x / 2048, y / 2048) for x, y in ((468, 1364), (488, 1364), (488, 1384), (468, 1384)))

# The end cap's thickness behind the bore, m, from the canister's own profile.
FLOOR = 0.03


def minus(a, b):
    return tuple(x - y for x, y in zip(a, b))


def plus(a, b, k=1.0):
    return tuple(x + (y * k) for x, y in zip(a, b))


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def unit(a):
    size = math.sqrt(dot(a, a))
    return tuple(x / size for x in a)


class Covered:
    """A launcher with a <MuzzleCover>, and where its art is."""

    def __init__(self, launcher):
        cover = launcher.find("MuzzleCover")
        self.part = launcher.get("PartId")
        self.marker, self.radius = cover.get("Marker"), float(cover.get("Radius"))
        self.inset = float(cover.get("Inset", 0))
        self.elevation = float(launcher.get("PodReferenceElevationDeg", 0))
        self.tubes = [tuple(float(v) for v in t.get("Position").split(",")) for t in launcher.findall("Tube")]
        block = re.search(rf'<Part Id="{self.part}">.*?</Part>', ASSETS.read_text(), re.S).group(0)
        subparts = re.findall(r'<SubPart Key="([^"]+)" Ref="([^"]+)"', block)
        self.covers = [ref for key, ref in subparts if self.marker.lower() in key.lower()]
        self.block = block
        pods = self.pods_marker = launcher.get("PodsMarker")
        self.pods = next(ref for key, ref in subparts if pods.lower() in key.lower())

        # Forward is +Y and up is +X, so a tube at an elevation is the cover's +X turned back from vertical.
        self.pose = rotation("Z", 90.0 - self.elevation)
        self.axis = turn(self.pose, (1.0, 0.0, 0.0))

    def placed(self, marker):
        """(position, rotation about Z in deg) of every subpart whose Key holds the marker, as the part XML has it."""
        for key, body in re.findall(r'<SubPart Key="([^"]+)"[^>]*>(.*?)</SubPart>', self.block, re.S):
            if marker.lower() in key.lower():
                position, turned = (dict(re.findall(r'([XYZ])="([^"]+)"', tag.group(0)) if tag else ())
                                       for tag in (re.search(rf"<{name} [^>]*>", body) for name in ("Position", "Rotation")))
                yield tuple(float(position.get(axis, 0)) for axis in "XYZ"), math.degrees(float(turned.get("Z", 0)))

    def in_tube(self, point, tube):
        """(distance out of the mouth, distance off the bore's axis)"""
        off = minus(point, tube)
        along = dot(off, self.axis)
        return along, math.sqrt(max(0.0, dot(off, off) - along * along))

    def closing(self, shell, tube):
        return all(-0.05 < s < 0.02 and r < self.radius + 1e-3
                   for s, r in (self.in_tube(p, tube) for p in shell.points))


def launchers():
    for path in sorted((MOD / "KSArmory").glob("*.xml")):
        for launcher in ET.parse(path).getroot().iter("Launcher"):
            if launcher.find("MuzzleCover") is not None:
                yield Covered(launcher)


def backed(front):
    """A one-sided moulding given its other face and the rim between them."""
    out = Mesh(front.points, front.normals, front.uvs, front.faces)
    behind = (-THICKNESS, 0.0, 0.0)
    base = len(front.points)
    out.points += [plus(p, behind) for p in front.points]
    out.normals += [tuple(-c for c in n) for n in front.normals]
    out.uvs += front.uvs
    out.faces += [(a + base, c + base, b + base) for a, b, c in front.faces]

    # The rim's back edge is taken a little further in on the sheet: with no texture area it speckles.
    middle = tuple(sum(uv[k] for uv in front.uvs) / len(front.uvs) for k in range(2))
    place = lambda i: tuple(round(c, 6) for c in front.points[i])
    edges = {}
    for face in front.faces:
        for i, j in zip(face, face[1:] + face[:1]):
            edges[(place(i), place(j))] = (i, j)
    for (a, b), (i, j) in edges.items():
        if (b, a) in edges:
            continue
        at = len(out.points)
        for k, back in ((i, False), (j, False), (j, True), (i, True)):
            p = front.points[k]
            out.points.append(plus(p, behind) if back else p)
            out.normals.append(unit((0.0, p[1], p[2])))
            uv = front.uvs[k]
            out.uvs.append(plus(uv, minus(middle, uv), 0.1) if back else uv)
        out.faces += [(at, at + 3, at + 2), (at, at + 2, at + 1)]
    return out


def bore(lip, axis, middle, depth):
    """The inside of a tube from the ring its lip ends on, and the floor at the far end."""
    out = Mesh()
    ring = len(lip)
    for k in range(ring):
        a, b = lip[k], lip[(k + 1) % ring]
        at = len(out.points)
        for p, uv in ((a, SOOT[0]), (b, SOOT[1]), (plus(b, axis, -depth), SOOT[2]), (plus(a, axis, -depth), SOOT[3])):
            off = minus(middle, p)
            out.points.append(p)
            out.normals.append(unit(plus(off, axis, -dot(off, axis))))
            out.uvs.append(uv)
        out.faces += facing([(at, at + 1, at + 2), (at, at + 2, at + 3)], out)

    at = len(out.points)
    for k in range(ring):
        turned = 2.0 * math.pi * k / ring
        out.points.append(plus(lip[k], axis, -depth))
        out.normals.append(axis)
        out.uvs.append(((SOOT[0][0] + SOOT[1][0]) / 2 + 0.004 * math.cos(turned),
                        (SOOT[0][1] + SOOT[2][1]) / 2 + 0.004 * math.sin(turned)))
    out.faces += facing([(at, at + k, at + k + 1) for k in range(1, ring - 1)], out)
    return out


def facing(faces, mesh):
    """Wound the way their normals point."""
    for a, b, c in faces:
        pa = mesh.points[a]
        out = cross(minus(mesh.points[b], pa), minus(mesh.points[c], pa))
        yield (a, b, c) if dot(out, mesh.normals[a]) > 0.0 else (a, c, b)


def split(launcher):
    atlas = atlas_holding(mesh_of(launcher.pods))
    pods, kept, cover = atlas.mesh(mesh_of(launcher.pods)), Mesh(), None
    found = set()
    for shell in pods.shells():
        tube = next((k for k, t in enumerate(launcher.tubes) if launcher.closing(shell, t)), None)
        if tube is None:
            kept.add(shell)
            continue
        found.add(tube)
        if tube == 0:
            back = tuple(zip(*launcher.pose))
            cover = Mesh([plus(turn(back, minus(p, launcher.tubes[0])), (launcher.inset, 0.0, 0.0)) for p in shell.points],
                         [turn(back, n) for n in shell.normals], shell.uvs, shell.faces)
    if len(found) != len(launcher.tubes):
        raise LookupError(f"{launcher.part}: {len(found)} covers closing {len(launcher.tubes)} tubes -- split already?")

    side = unit(cross(launcher.axis, (0.0, 0.0, 1.0)))
    up = cross(launcher.axis, side)
    for tube in launcher.tubes:
        near = {tuple(round(c, 5) for c in p): p for p in pods.points
                if (lambda s, r: -0.0045 < s < -0.0035 and r < launcher.radius + 2e-3)(*launcher.in_tube(p, tube))}
        lip = sorted(near.values(), key=lambda p: math.atan2(dot(minus(p, tube), up), dot(minus(p, tube), side)))
        floor = min(s for s, r in (launcher.in_tube(p, tube) for p in pods.points) if r < 0.06 and s > -4.0)
        ends = [s for s, r in (launcher.in_tube(p, tube) for p in pods.points) if abs(r - 0.098) < 1e-3 and s < -3.0]
        depth = -min(ends or [floor]) - FLOOR + launcher.in_tube(lip[0], tube)[0]
        kept.add(bore(lip, launcher.axis, tube, depth))

    atlas.put(mesh_of(launcher.pods), kept)
    atlas.put(mesh_of(launcher.covers[0]), backed(cover))
    atlas.write()
    print(f"  {launcher.part}: {len(found)} covers split out of {atlas.path.name}, bores {depth:.2f} m deep")


def faults(launcher):
    if len(launcher.covers) != len(launcher.tubes):
        yield f"has {len(launcher.covers)} '{launcher.marker}' subparts for {len(launcher.tubes)} tubes"
    if not launcher.covers:
        return
    atlas = atlas_holding(mesh_of(launcher.covers[0]))
    cover = atlas.mesh(mesh_of(launcher.covers[0]))
    widest = max(math.hypot(p[1], p[2]) for p in cover.points)
    if abs(widest - launcher.radius) > 1e-3:
        yield f"its cover is {widest:.4f} m in radius, not Radius {launcher.radius}"
    middle = (max(p[0] for p in cover.points) + min(p[0] for p in cover.points)) / 2
    if abs(middle) > 2e-3:
        yield f"its cover is modelled {middle * 1000:.1f} mm off its own middle, which it tumbles about"
    pivot, _ = next(launcher.placed(launcher.pods_marker))
    for k, ((position, turned), tube) in enumerate(zip(launcher.placed(launcher.marker), launcher.tubes)):
        seat = plus(plus(pivot, tube), launcher.axis, -launcher.inset)
        off = math.dist(position, seat)
        if off > 1e-3 or abs(turned - (90.0 - launcher.elevation)) > 0.1:
            yield f"cover {k} is placed {off * 1000:.1f} mm and {turned - 90.0 + launcher.elevation:.1f} deg off its tube"

    pods = atlas_holding(mesh_of(launcher.pods)).mesh(mesh_of(launcher.pods))
    shut = sum(launcher.closing(shell, t) for shell in pods.shells() for t in launcher.tubes)
    if shut:
        yield f"{shut} tubes are still closed by the pod mesh -- run tools/model/muzzlecovers.py"


def check():
    """(problems, checked) over every launcher with covers."""
    problems = checked = 0
    for launcher in launchers():
        checked += 1
        for fault in faults(launcher):
            print(f"  UNRESOLVED {launcher.part}: {fault}", file=sys.stderr)
            problems += 1
    return problems, checked


def main():
    if "--check" in sys.argv:
        problems, checked = check()
        if not problems:
            print(f"  {checked} launcher's muzzle covers fit the tubes they close")
        return 1 if problems else 0
    for launcher in launchers():
        split(launcher)
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except LookupError as error:
        sys.exit(f"  {error}")
