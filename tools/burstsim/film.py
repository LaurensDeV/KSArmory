"""Bakes a burst into the one file the mod loads: every keyframe, block-compressed, side by side in 3D atlases.

    film.py surface OUT.ksfilm      a burst on the ground
    film.py air OUT.ksfilm          one clear of it
    film.py shallow OUT.ksfilm      one under water that vents: Crossroads Baker
    film.py deep OUT.ksfilm         one deep enough to throw up a dome first: Hardtack Wahoo
    film.py noise OUT.ksfilm        the detail all are carved with

Sim/BurstFilm.cs reads exactly this layout, and Shaders/KSArmoryBurst.comp samples it.
"""

from __future__ import annotations

import struct
import sys

import brotli
import numpy as np
import torch
import torch.nn.functional as F
from scipy.ndimage import distance_transform_edt

from bake import Key, run, shrink
from noise import detail
from solver import Settings
from water import Water

SIZE = (128, 128, 144)
ACROSS = 8
FLOW_RANGE = 2.0
CLEAR_RANGE = 16.0

TIMES = [0, .4, .8, 1.2, 1.6, 2.1, 2.6, 3.1, 3.7, 4.4, 5.1, 5.9, 6.8, 7.8, 9, 10.4, 12, 13.8, 15.8, 18.1, 20.7, 23.7,
         27.1, 31, 35.5, 40.6, 46.5, 53, 61, 73, 89, 110]

SHALLOW = [.05, .15, .27, .42, .6, .85, 1.15, 1.5, 1.9, 2.4, 3, 3.7, 4.5, 5.5, 6.7, 8.1, 9.7, 11.6, 13.8, 16.4, 19.5, 23,
           27.3, 32.5, 38.6, 46, 55, 66, 80, 98, 122, 155]
DEEP = [.2, .4, .75, 1.2, 1.8, 2.5, 3.3, 4.2, 5, 5.6, 6.2, 6.8, 7.5, 8.2, 9, 9.8, 10.7, 11.7, 12.8, 14, 15.5, 17.5, 20, 23,
        27, 32, 39, 48, 60, 78, 105, 140]


def bc4(a: np.ndarray) -> np.ndarray:
    """BC4 of [z][y][x] bytes, in 4x4 blocks a slice, as blocks [z][by][bx][8]."""
    d, h, w = a.shape
    b = a.reshape(d, h // 4, 4, w // 4, 4).transpose(0, 1, 3, 2, 4).reshape(-1, 16).astype(np.int32)
    hi, lo = b.max(1), b.min(1)
    flat = hi == lo
    # Eight steps between the ends, in the order the format numbers them: ends first, then downward.
    span = np.where(flat, 1, hi - lo)[:, None]
    step = np.clip(((hi[:, None] - b) * 7 + span // 2) // span, 0, 7)
    code = np.where(step == 0, 0, np.where(step == 7, 1, step + 1)).astype(np.uint64)
    code[flat] = 0
    bits = np.zeros(len(b), np.uint64)
    for i in range(16):
        bits |= code[:, i] << np.uint64(3 * i)
    out = np.zeros((len(b), 8), np.uint8)
    out[:, 0], out[:, 1] = hi, lo
    for i in range(6):
        out[:, 2 + i] = (bits >> np.uint64(8 * i)) & np.uint64(255)
    return out.reshape(d, h // 4, w // 4, 8)


def bc5(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    return np.concatenate((bc4(a), bc4(b)), -1)


def atlas(tiles: list[np.ndarray]) -> np.ndarray:
    """Tiles [z][y][x] laid out eight across and as many rows as it takes."""
    d, h, w = tiles[0].shape[:3]
    rows = (len(tiles) + ACROSS - 1) // ACROSS
    out = np.zeros((d, rows * h, ACROSS * w) + tiles[0].shape[3:], tiles[0].dtype)
    for i, t in enumerate(tiles):
        r, c = divmod(i, ACROSS)
        out[:, r * h:(r + 1) * h, c * w:(c + 1) * w] = t
    return out


def byte(t: torch.Tensor) -> np.ndarray:
    return (t.clamp(0, 1) * 255 + 0.5).byte().cpu().numpy().transpose(2, 1, 0)


def drift(k: Key) -> np.ndarray:
    """The flow against the growing box, in half widths a unit of log time: what the cloud does once its growth is
    taken out, and near enough the same all its life, which is what lets a few keyframes stand for it."""
    v = k.flow / k.half
    n = v.shape
    dev = v.device
    x = (torch.arange(n[0], device=dev) + 0.5) / n[0] * 2 - 1
    y = (torch.arange(n[1], device=dev) + 0.5) / n[1] * 2 - 1
    z = (torch.arange(n[2], device=dev) + 0.5) / n[2] * k.high / k.half
    at = torch.stack(torch.meshgrid(x, y, z, indexing="ij"), -1)
    w = (v - at * k.growth) * (1.0 + k.t)
    k.fastest = float(w.norm(dim=-1).quantile(0.999))
    s = (w / FLOW_RANGE).clamp(-1, 1) * 127
    s = torch.cat((s, clear(k)[..., None] * 127), -1).round().to(torch.int8)
    return s.cpu().numpy().transpose(2, 1, 0, 3)


def clear(k: Key) -> torch.Tensor:
    """How far from here is certainly empty, in cells of the flow, so a ray can step over it."""
    held = F.max_pool3d((k.density > 1.5 / 255).float()[None, None], 4)[0, 0].cpu().numpy() > 0
    away = distance_transform_edt(~held)
    return torch.from_numpy(np.clip((away - 1.8) / CLEAR_RANGE, 0, 1)).to(k.density)


def write(path: str, sections: list[np.ndarray], keys: list[Key], size, across: int):
    head = struct.pack("<4sIIIIII", b"KSBF", 1, len(keys), *size, across)
    for k in keys:
        head += struct.pack("<6f", k.t, k.half, k.high, k.top, k.out, k.under)
    body = b"".join(s.tobytes() for s in sections)
    packed = brotli.compress(body, quality=9, lgwin=24)
    with open(path, "wb") as f:
        f.write(head + struct.pack("<II", len(body), len(packed)) + packed)
    print(f"{path}: {len(packed) / 1e6:.1f} MB packed, {len(body) / 1e6:.1f} MB on the card")


KINDS = {
    "surface": (Settings(n=288, nz=216, n2=1.6e-3, hollow=0.45, confine=0.28, gust=0.8, gust_at=1.5, gust_wide=0.4,
                         box=((0, 3.0), (2.5, 3.2), (5, 3.6), (9, 4.35), (16, 5.7), (30, 7.4), (50, 9.2), (80, 11.4), (110, 13.0))),
                TIMES),
    "air": (Settings(n=288, nz=216, n2=1.6e-3, burst_height=2.6, gust=0.0, gust_dust=0.0, hollow=0.55, confine=0.28, rough=0.07,
                     ground_heat=0.03, dust_reach=3.2, dust_lift=9.0,
                     box=((0, 2.7), (2.5, 2.9), (5, 3.5), (9, 4.5), (16, 6.0), (30, 7.8), (50, 9.8), (80, 12.6), (110, 15.0))),
            TIMES),
    "shallow": (Water(flare=0.21, steam_speed=2.5, fingers=0.3, skirt=0.45, skirt_speed=1.6, spread=0.14, resplash=0.5,
                      air=Settings(n=288, nz=216, confine=0.2, cfl=1.5,
                                   box=((0, 4.6), (0.8, 5.0), (1.6, 5.9), (3, 7.8), (6, 10.5), (12, 13), (25, 17), (60, 24),
                                        (120, 33), (155, 37)))),
                SHALLOW),
    "deep": (Water(deep=True, tonnes=3.0e5, jets=60, jet_wide=0.45, jet_speed=1.3, spread=0.15, resplash=0.5,
                   air=Settings(n=288, nz=144, confine=0.2, cfl=1.5,
                                box=((0, 6.2), (5, 6.8), (12, 8.3), (25, 10.5), (60, 14.5), (120, 20), (140, 22)))),
             DEEP),
}


def main():
    kind, path = sys.argv[1], sys.argv[2]
    if kind == "noise":
        a = detail(128)
        # The last texel repeats the first, so it tiles over 127 without a sampler that wraps.
        a[-1], a[:, -1], a[:, :, -1] = a[0], a[:, 0], a[:, :, 0]
        write(path, [bc4((a * 255 + 0.5).astype(np.uint8))], [], (128, 128, 128), 1)
        return

    s, times = KINDS[kind]
    for a in sys.argv[3:]:
        k, v = a.split("=")
        setattr(s, k, type(getattr(s, k))(float(v)))
    pack(path, run(s, times, SIZE), wet=isinstance(s, Water))


def pack(path: str, keys: list[Key], wet: bool):
    half = tuple(q // 2 for q in SIZE)
    # Water carries no soil and no heat, so a film of it has no section for them.
    matter = [] if wet else [atlas([bc5(byte(shrink(k.soil, half)), byte(shrink(k.heat, half))) for k in keys])]
    sections = [atlas([bc4(byte(k.density)) for k in keys]), *matter,
                atlas([bc5(byte(k.sky), byte(k.glow)) for k in keys]),
                atlas([drift(k) for k in keys])]
    print("fastest drift a key:", " ".join(f"{k.fastest:.1f}" for k in keys))
    write(path, sections, keys, SIZE, ACROSS)


if __name__ == "__main__":
    main()
