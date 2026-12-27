"""Runs the solver and writes the keyframes the mod plays back."""

from __future__ import annotations

import math
import sys
import time

import numpy as np
import torch
import torch.nn.functional as F

from solver import Cloud, Settings


def shrink(t: torch.Tensor, size: tuple[int, int, int]) -> torch.Tensor:
    return F.interpolate(t[None, None], size=size, mode="area")[0, 0]


def blur(t: torch.Tensor, sigma: float) -> torch.Tensor:
    r = max(int(3 * sigma), 1)
    x = torch.arange(-r, r + 1, device=t.device, dtype=torch.float32)
    k = torch.exp(-0.5 * (x / sigma) ** 2)
    k = k / k.sum()
    v = t[None, None]
    v = F.conv3d(F.pad(v, (0, 0, 0, 0, r, r), mode="replicate"), k[None, None, :, None, None])
    v = F.conv3d(F.pad(v, (0, 0, r, r, 0, 0), mode="replicate"), k[None, None, None, :, None])
    v = F.conv3d(F.pad(v, (r, r, 0, 0, 0, 0), mode="replicate"), k[None, None, None, None, :])
    return v[0, 0]


def directions(count: int) -> list[tuple[float, float, float]]:
    out = []
    for i in range(count):
        z = 1.0 - (2.0 * i + 1.0) / count
        a = i * math.pi * (3.0 - math.sqrt(5.0))
        r = math.sqrt(max(1.0 - z * z, 0.0))
        out.append((r * math.cos(a), r * math.sin(a), z))
    return out


def march(field: torch.Tensor, d, steps: int, reach: float, emit: torch.Tensor | None):
    """Optical depth, and light gathered, along one direction from every cell; `reach` in cells."""
    nx, ny, nz = field.shape
    dev = field.device
    ax = torch.arange(nx, device=dev, dtype=torch.float32)
    ay = torch.arange(ny, device=dev, dtype=torch.float32)
    az = torch.arange(nz, device=dev, dtype=torch.float32)
    x, y, z = torch.meshgrid(ax, ay, az, indexing="ij")
    tau = torch.zeros_like(field)
    light = torch.zeros_like(field)
    vols = field[None, None] if emit is None else torch.stack((field, emit))[None]
    near = 0.0
    for s in range(steps):
        far = reach * ((s + 1) / steps) ** 1.7
        at = 0.5 * (near + far)
        g = torch.stack(((z + d[2] * at) / (nz - 1), (y + d[1] * at) / (ny - 1), (x + d[0] * at) / (nx - 1)), -1) * 2 - 1
        q = F.grid_sample(vols, g[None], mode="bilinear", padding_mode="zeros", align_corners=True)[0]
        here = q[0] * (far - near)
        if emit is not None:
            light += torch.exp(-tau) * (1.0 - torch.exp(-here)) * q[1]
        tau += here
        near = far
    return tau, light


class Key:
    pass


def spray(smoke: torch.Tensor, seen: torch.Tensor, k: Key):
    """How solid the thrown water looks. Spray a thousandth of the column's weight still hides what is behind it, so
    it goes by a root of the weight; and it is water all through, neither soil nor hot."""
    k.smoke_peak, k.dust_peak, k.heat_peak = float(smoke.max()), float(seen.max()), 1.0
    k.soil, k.heat = torch.zeros_like(seen), torch.zeros_like(seen)
    return 1.0 - torch.exp(-1.15 * (seen / SPRAY_SHOWS).clamp(min=0.0) ** 0.55 - 1.6 * smoke)


def smooth(f: torch.Tensor) -> torch.Tensor:
    a = torch.tensor([1.0, 4.0, 6.0, 4.0, 1.0], device=f.device) / 16.0
    f = f[None, None]
    for shape, pad in (((5, 1, 1), (0, 0, 0, 0, 2, 2)), ((1, 5, 1), (0, 0, 2, 2, 0, 0)), ((1, 1, 5), (2, 2, 0, 0, 0, 0))):
        f = F.conv3d(F.pad(f, pad, mode="replicate"), a.view(1, 1, *shape))
    return f[0, 0]


# The spray, against the weight of the air it is in, that already looks solid.
SPRAY_SHOWS = 0.06


def key(c: Cloud, size: tuple[int, int, int], thickness: float) -> Key:
    """One frame, cropped to the baked box and reduced to the channels the shader reads."""
    s = c.s
    n = s.n
    w = int(round(n * s.crop / 2)) * 2
    a = (n - w) // 2
    cut = lambda f: (c.f[f] if isinstance(f, str) else f)[a:a + w, a:a + w, :]
    k = Key()
    k.t = c.t
    k.half = c.half * w / n
    k.high = s.nz * c.dx

    if hasattr(c, "water"):
        # Parcels are few enough to a cell in the thin of it to show as grain.
        c.f["dust"] = smooth(c.f["dust"])
    smoke, dust = shrink(cut("smoke"), size), shrink(cut("dust"), size)
    whole = spray(smoke, dust, k) if hasattr(c, "water") else cloud(smoke, dust, shrink(cut("heat"), size), k, size)
    return finish(k, whole, size, thickness, cut, c)


def cloud(smoke: torch.Tensor, dust: torch.Tensor, heat: torch.Tensor, k: Key, size) -> torch.Tensor:
    """How solid the smoke and the soil in it look."""
    # Each diluted by the same air, so each is measured against its own thick part.
    ps = torch.quantile(smoke[smoke > 0.02 * smoke.max()][:4_000_000], 0.90).clamp(min=1e-6)
    lifted = dust[:, :, max(int(0.9 / k.high * size[2]), 1):]
    pd = torch.quantile(lifted[lifted > 0.02 * lifted.max().clamp(min=1e-5)][:4_000_000], 0.90).clamp(min=1e-4) \
        if (lifted > 1e-4).any() else torch.tensor(0.2, device=smoke.device)
    # Until some has been lifted there is nothing up there to measure against, and the thinnest film along the
    # ground would count as solid.
    if (dust > 0).any():
        pd = torch.maximum(pd, 0.5 * math.exp(-k.t / 4.0) * torch.quantile(dust[dust > 0.02 * dust.max()][:4_000_000], 0.90))
    k.smoke_peak, k.dust_peak = float(ps), float(pd)
    fire = 1.0 - torch.exp(-1.6 * smoke / ps)
    soil = 1.0 - torch.exp(-1.3 * dust / pd)
    k.soil = (soil / (fire + soil).clamp(min=1e-3)).clamp(0, 1)
    k.heat_peak = float(torch.quantile(heat[fire > 0.3][:4_000_000], 0.985).clamp(min=1e-4)) if (fire > 0.3).any() else 1.0
    k.heat = (heat / k.heat_peak).clamp(0, 1) * torch.clamp((fire - 0.02) * 4.0, 0, 1) * (1.0 - 0.9 * k.soil)
    return 1.0 - (1.0 - fire) * (1.0 - soil)


def finish(k: Key, whole: torch.Tensor, size, thickness: float, cut, c: Cloud) -> Key:
    """The light in it, the flow and its measurements, once how solid it is has been settled."""
    s = c.s

    # Nothing may touch a face of the box, which would show as a wall; and round, or the skirt is a square.
    x, y = ((torch.arange(q, device=whole.device) + 0.5) / q * 2 - 1 for q in size[:2])
    clear = torch.clamp((1.0 - torch.hypot(x[:, None], y[None, :])) * 14.0, 0, 1)[:, :, None]
    clear = clear * torch.clamp((1.0 - torch.linspace(0, 1, size[2], device=whole.device)) * 14.0, 0, 1)
    whole = whole * clear

    # Softened over a few cells, which is the band the shader's detail is carved out of; the edge it draws is
    # as sharp as that detail.
    whole = 0.35 * whole + 0.65 * blur(whole, 0.016 * size[0] * 1.25)
    # A surge's top slopes so little that one cell from solid to nothing is drawn as a flight of steps.
    # Smoothing spreads it back onto the box's faces.
    whole = smooth(whole) * clear if hasattr(c, "water") else whole
    k.density = whole

    # Sky and fire light, the two that do not depend on where the sun is.
    small = tuple(q // 2 for q in size)
    d2 = shrink(whole, small) * thickness * 2.0
    hot = shrink(k.heat ** 4, small)
    sky = torch.zeros(small, device=whole.device)
    glow = torch.zeros(small, device=whole.device)
    up = 0.0
    dirs = directions(26)
    for d in dirs:
        tau, light = march(d2, d, 9, 0.75 * small[0], hot)
        glow += light / len(dirs)
        if d[2] > 0.0:
            # A spread of attenuations stands in for light scattered more than once on its way in.
            seen = 0.45 * torch.exp(-tau) + 0.33 * torch.exp(-0.25 * tau) + 0.22 * torch.exp(-0.06 * tau)
            sky += seen * d[2]
            up += d[2]
    k.sky = (sky / up).clamp(0, 1)
    glow = 0.5 * glow + 0.3 * blur(glow, 1.5) + 0.2 * blur(glow, 4.0)
    k.glow_peak = float(glow.max().clamp(min=1e-5))
    k.glow = (glow / k.glow_peak).clamp(0, 1)

    lo = tuple(q // 4 for q in size)
    k.flow = torch.stack([shrink(cut(q), lo) for q in c.motion()], -1)
    k.growth = c.growth_at(c.t) if s.box else 0.0
    k.top = float((torch.nonzero((whole > 0.25).any(0).any(0)).max() + 1) / size[2] * k.high)
    r = (torch.arange(size[0], device=whole.device) + 0.5 - size[0] / 2) * 2 * k.half / size[0]
    rr = torch.sqrt(r[:, None] ** 2 + r[None, :] ** 2)
    above = (whole * (1.0 - k.soil))[:, :, int(0.45 * k.top / k.high * size[2]):]
    k.out = float((rr * (above > 0.25).any(2)).max())

    # Where the cap ends and the column begins: the height under which nothing is wider than half the cap.
    spread = torch.stack([(rr * (whole[:, :, z] > 0.25)).max() for z in range(size[2])])
    wide = torch.nonzero(spread[int(0.25 * k.top / k.high * size[2]):] > 0.5 * k.out)
    k.under = float((int(0.25 * k.top / k.high * size[2]) + (int(wide.min()) if len(wide) else 0)) / size[2] * k.high)
    return k


def run(s, times: list[float], size: tuple[int, int, int], thickness: float = 0.35, log=print) -> list[Key]:
    """Of a Settings the smoke of a burst in air, and of a Water the sea thrown up by one under it."""
    if isinstance(s, Settings):
        c = Cloud(s)
    else:
        from water import Spray

        c = Spray(s)
    keys, t0 = [], time.time()
    for at in times:
        while c.t < at - 1e-6:
            c.step(at)
        k = key(c, size, thickness)
        keys.append(k)
        log(f"t={k.t:6.1f} half={k.half:5.2f} high={k.high:5.2f} top={k.top:5.2f} out={k.out:5.2f} heat={k.heat_peak:.3f} "
            f"smoke={k.smoke_peak:.3f} dust={k.dust_peak:.3f} wall={time.time() - t0:.0f}")
    return keys


def save(keys: list[Key], path: str):
    out = {}
    for name in ("t", "half", "high", "top", "out", "smoke_peak", "dust_peak", "heat_peak", "glow_peak"):
        out[name] = np.array([getattr(k, name) for k in keys], np.float32)
    for name in ("density", "soil", "heat", "sky", "glow"):
        out[name] = np.stack([(getattr(k, name).clamp(0, 1) * 255 + 0.5).byte().cpu().numpy() for k in keys])
    out["flow"] = np.stack([k.flow.half().cpu().numpy() for k in keys])
    np.savez(path, **out)


def settings(args: list[str]) -> Settings:
    s = Settings()
    for a in args:
        k, v = a.split("=")
        setattr(s, k, type(getattr(s, k))(float(v)))
    return s


if __name__ == "__main__":
    path, keys = sys.argv[1], [float(x) for x in sys.argv[2].split(",")]
    s = settings(sys.argv[3:])
    w = int(round(s.n * s.crop / 2)) * 2
    save(run(s, keys, (w, w, s.nz)), path)
