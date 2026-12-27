"""Renders baked keyframes the way the shader will, for judging them without the game."""

from __future__ import annotations

import sys

import numpy as np
import torch
import warp as wp
from PIL import Image

from noise import detail

wp.config.quiet = True
wp.init()
V3 = wp.vec3


@wp.struct
class Scene:
    density: wp.Texture3D
    soil: wp.Texture3D
    heat: wp.Texture3D
    sky: wp.Texture3D
    glow: wp.Texture3D
    noise: wp.Texture3D
    shade: wp.Texture3D
    half: float
    high: float
    t: float
    sun: wp.vec3
    sun_colour: wp.vec3
    sky_colour: wp.vec3
    ground_colour: wp.vec3
    fire: float         # the hottest gas, kelvin
    glow_gain: float
    thick: float        # extinction a ball radius
    erode: float
    lump: float         # detail lumps a ball radius
    white: float        # how far the cap has condensed
    exposure: float


@wp.func
def at(tex: wp.Texture3D, p: wp.vec3, s: Scene) -> float:
    # Baked as [x][y][z] with z fastest, so the texture's axes run z, y, x.
    return wp.texture_sample(tex, V3(p[2] / s.high, p[1] / (2.0 * s.half) + 0.5, p[0] / (2.0 * s.half) + 0.5), dtype=float)


@wp.func
def lumps(p: wp.vec3, s: Scene) -> float:
    q = p * s.lump
    return wp.texture_sample(s.noise, V3(q[0] - wp.floor(q[0]), q[1] - wp.floor(q[1]), q[2] - wp.floor(q[2])), dtype=float)


@wp.func
def body(p: wp.vec3, s: Scene, fine: int) -> float:
    if p[2] < 0.0 or p[2] > s.high or wp.abs(p[0]) > s.half or wp.abs(p[1]) > s.half:
        return 0.0
    d = at(s.density, p, s)
    if d < 0.02:
        return 0.0
    soft = float(0.0)
    if fine > 0:
        # Large lumps decide where small ones grow, so the skin is broken up unevenly rather than all over alike.
        big = lumps(p * 0.45 + V3(0.13, 0.57, 0.31), s)
        q = p + V3(big, 0.7 - big, 0.5 * big) * (0.10 / s.lump)
        n = lumps(q, s)
        if fine > 1:
            n = 0.66 * n + 0.34 * lumps(q * 3.3 + V3(1.7, 0.3, 2.9), s)
        low = 1.0 - wp.smoothstep(0.02, 0.10, p[2] / s.high)
        soft = low
        d = d - s.erode * (0.45 + 0.9 * big) * n * (1.0 - 0.75 * d) * (1.0 - 0.5 * low)
    return wp.smoothstep(0.10, 0.24 + 0.5 * soft, d)


@wp.func
def hit(o: wp.vec3, d: wp.vec3, s: Scene) -> wp.vec2:
    a = V3((-s.half - o[0]) / d[0], (-s.half - o[1]) / d[1], (0.0 - o[2]) / d[2])
    b = V3((s.half - o[0]) / d[0], (s.half - o[1]) / d[1], (s.high - o[2]) / d[2])
    near = wp.max(wp.max(wp.min(a[0], b[0]), wp.min(a[1], b[1])), wp.min(a[2], b[2]))
    far = wp.min(wp.min(wp.max(a[0], b[0]), wp.max(a[1], b[1])), wp.max(a[2], b[2]))
    return wp.vec2(wp.max(near, 0.0), far)


@wp.kernel
def shade(s: Scene, out: wp.array3d(dtype=wp.float32), dims: wp.vec3i):
    i, j, k = wp.tid()
    p = V3((float(k) + 0.5) / float(dims[0]) * 2.0 * s.half - s.half,
           (float(j) + 0.5) / float(dims[1]) * 2.0 * s.half - s.half, (float(i) + 0.5) / float(dims[2]) * s.high)
    far = hit(p, s.sun, s)[1]
    steps = 40
    tau = float(0.0)
    for n in range(steps):
        a = far * (float(n) / float(steps)) ** 1.5
        b = far * (float(n + 1) / float(steps)) ** 1.5
        tau += body(p + s.sun * (0.5 * (a + b)), s, 1) * (b - a)
    out[i, j, k] = tau * s.thick


@wp.func
def hg(c: float, g: float) -> float:
    return (1.0 - g * g) / (12.566 * wp.pow(1.0 + g * g - 2.0 * g * c, 1.5))


@wp.func
def black(t: float) -> wp.vec3:
    """A blackbody's colour and how bright it looks, one at 2,600 K in the green."""
    if t < 500.0:
        return V3(0.0, 0.0, 0.0)
    x = 1.0 / t
    r = wp.exp(23.6e3 * (1.0 / 2600.0 - x)) * 2.2
    g = wp.exp(26.6e3 * (1.0 / 2600.0 - x))
    b = wp.exp(32.0e3 * (1.0 / 2600.0 - x)) * 0.32
    return V3(r, g, b)


@wp.func
def sky(d: wp.vec3, s: Scene) -> wp.vec3:
    if d[2] < 0.0:
        return s.ground_colour * 1.0
    h = wp.pow(1.0 - d[2], 4.0)
    c = s.sky_colour * (1.0 - h) + V3(0.75, 0.82, 0.92) * (h * 0.85)
    m = wp.max(wp.dot(d, s.sun), 0.0)
    return c + s.sun_colour * (0.02 * wp.pow(m, 24.0))


@wp.kernel
def view(s: Scene, eye: wp.vec3, right: wp.vec3, up: wp.vec3, ahead: wp.vec3, tan: float,
         out: wp.array2d(dtype=wp.vec3), steps: int, seed: int):
    y, x = wp.tid()
    h, w = out.shape[0], out.shape[1]
    rng = wp.rand_init(seed, y * w + x)
    u = ((float(x) + 0.5) / float(w) * 2.0 - 1.0) * tan * float(w) / float(h)
    v = (1.0 - (float(y) + 0.5) / float(h) * 2.0) * tan
    d = wp.normalize(ahead + right * u + up * v)
    d = V3(d[0] + 1.0e-6, d[1] + 1.0e-6, d[2] + 1.0e-6)
    back = sky(d, s)
    ground_t = 1.0e9
    if d[2] < 0.0:
        ground_t = -eye[2] / d[2]
        g = eye + d * ground_t
        tau = float(0.0)
        if wp.abs(g[0]) < s.half and wp.abs(g[1]) < s.half:
            tau = at(s.shade, V3(g[0], g[1], 0.02), s)
        r = wp.length(V3(g[0], g[1], 0.0))
        lit = s.sun_colour * (0.25 * wp.max(s.sun[2], 0.0) * wp.exp(-wp.min(tau, 20.0))) + s.sky_colour * 0.20
        fire = black(s.fire * 0.8) * (s.glow_gain * 1.2 / (1.0 + r * r))
        back = wp.cw_mul(V3(0.62, 0.52, 0.40), lit + fire)
        fog = 1.0 - wp.exp(-ground_t * 0.004)
        back = back * (1.0 - fog) + V3(0.72, 0.80, 0.90) * (0.8 * fog)

    span = hit(eye, d, s)
    lets = float(1.0)
    light = V3(0.0, 0.0, 0.0)
    c = wp.dot(d, s.sun)
    if span[1] > span[0]:
        step = (wp.min(span[1], ground_t) - span[0]) / float(steps)
        t = span[0] + step * wp.randf(rng)
        for n in range(steps):
            if lets < 0.01 or t > ground_t:
                break
            p = eye + d * t
            e = body(p, s, 2)
            if e > 0.003:
                tau = at(s.shade, p, s)
                # The fold right in front of this point, which the shade volume is too coarse to hold.
                l1, l2 = 0.012 * s.high, 0.035 * s.high
                close = body(p + s.sun * l1, s, 2) * l1 * 1.4 + body(p + s.sun * l2, s, 2) * (l2 - l1)
                tau = 0.75 * tau + close * s.thick * 0.6
                soil = at(s.soil, p, s)
                hot = at(s.heat, p, s)
                open_sky = at(s.sky, p, s)
                glow = at(s.glow, p, s)

                # The first scattering keeps its direction; later ones forget it and soak further in.
                sun = float(0.0)
                soak, share, lean = float(1.0), float(1.0), float(0.55)
                for o in range(4):
                    sun += share * wp.exp(-tau * soak) * (0.75 * hg(c, lean) + 0.25 * hg(c, -0.3 * lean))
                    soak *= 0.32
                    share *= 0.55
                    lean *= 0.5
                crease = 1.0 - 0.55 * wp.exp(-e * 3.0)

                # Vaporised bomb and nitrogen oxides run red-brown; the water it lifts condenses white over them.
                damp = wp.clamp(s.white * (0.35 + 0.9 * p[2] / s.high) - 0.6 * hot, 0.0, 1.0)
                stain = lumps(p * 0.30 + V3(0.4, 0.8, 0.1), s)
                damp = wp.clamp(damp * 1.5 - 0.7 * stain, 0.0, 1.0)
                smoke = (V3(0.36, 0.20, 0.13) * (1.0 - stain) + V3(0.26, 0.20, 0.17) * stain) * (1.0 - damp) + V3(0.88, 0.87, 0.86) * damp
                earth = V3(0.34, 0.26, 0.19) * (0.75 + 0.5 * stain)
                tint = smoke * (1.0 - soil) + earth * soil

                amb = s.sky_colour * (0.62 * open_sky) + s.ground_colour * (0.10 + 0.16 * open_sky) * (1.0 - 0.6 * p[2] / s.high)
                lit = s.sun_colour * (sun * 4.4 * crease) + amb * (0.55 + 0.45 * crease)
                lit = wp.cw_mul(lit, tint)
                temp = 300.0 + (s.fire - 300.0) * wp.pow(hot, 0.8)
                own = black(temp) * s.glow_gain
                through = black(s.fire * 0.80) * (s.glow_gain * glow * 0.5)
                lit = lit + own + wp.cw_mul(through, tint)

                # Dust hugging the ground is thin stuff, never the solid thing the column is.
                low = wp.smoothstep(0.02, 0.12, p[2] / s.high)
                a = 1.0 - wp.exp(-e * s.thick * step * (1.0 - soil * (1.0 - low) * 0.965))
                light = light + lit * (a * lets)
                lets *= 1.0 - a
            t += step
    colour = (light + back * lets) * s.exposure
    # ACES, near enough.
    f = V3(0.0, 0.0, 0.0)
    for q in range(3):
        k = colour[q]
        k = (k * (2.51 * k + 0.03)) / (k * (2.43 * k + 0.59) + 0.14)
        f[q] = wp.pow(wp.clamp(k, 0.0, 1.0), 1.0 / 2.2)
    out[y, x] = out[y, x] + f


def texture(a: np.ndarray, repeat: bool = False) -> wp.Texture3D:
    mode = wp.TextureAddressMode.WRAP if repeat else wp.TextureAddressMode.CLAMP
    return wp.Texture3D(a.astype(np.float32), filter_mode=wp.TextureFilterMode.LINEAR, address_mode=mode, device="cuda")


_noise = None


def fire_at(t: float) -> tuple[float, float]:
    """The hottest gas (K) and the gain on its light, which the mod takes from its own flash law instead."""
    return 700.0 + 5200.0 / (1.0 + (t / 1.9) ** 1.05), 26.0


def frame(b: dict, i: int, w: int, h: int, sun_deg: float = 32.0, around: float = 60.0, look_deg: float = 0.0,
          steps: int = 110, samples: int = 2, zoom: float = 1.0, **over) -> np.ndarray:
    global _noise
    if _noise is None:
        _noise = texture(detail(128), repeat=True)
    s = Scene()
    u = lambda n: texture(b[n][i] / 255.0)
    s.density, s.soil, s.heat, s.sky, s.glow = (u(n) for n in ("density", "soil", "heat", "sky", "glow"))
    s.noise = _noise
    s.half, s.high, s.t = float(b["half"][i]), float(b["high"][i]), float(b["t"][i])
    el, az = np.radians(sun_deg), np.radians(around)
    s.sun = V3(*(float(q) for q in (np.cos(el) * np.sin(az), -np.cos(el) * np.cos(az), np.sin(el))))
    warm = np.clip((sun_deg - 2.0) / 25.0, 0, 1)
    s.sun_colour = V3(*(np.array([1.0, 0.55 + 0.40 * warm, 0.28 + 0.60 * warm]) * 5.5))
    s.sky_colour = V3(*(np.array([0.24, 0.42, 0.78]) * (0.35 + 0.65 * warm)))
    s.ground_colour = V3(*(np.array([0.42, 0.34, 0.26]) * (0.25 + 0.75 * warm)))
    s.fire, s.glow_gain = fire_at(s.t)
    s.white = float(np.clip((s.t - 5.0) / 26.0, 0, 1))
    top = float(b["top"][i])
    s.thick = 34.0 / max(float(b["out"][i]), 1.0)
    s.erode = 0.62
    s.lump = 1.7 / max(float(b["out"][i]), 1.0)
    s.exposure = 0.62
    for k, v in over.items():
        setattr(s, k, v)

    dims = (96, 96, 128)
    tau = wp.zeros((dims[2], dims[1], dims[0]), dtype=wp.float32, device="cuda")
    wp.launch(shade, tau.shape, inputs=[s, tau, wp.vec3i(*dims)])
    # Same axis order as the baked volumes.
    s.shade = texture(np.ascontiguousarray(tau.numpy().transpose(2, 1, 0)))

    tan = np.tan(np.radians(18.0)) / zoom
    dist = 0.62 * max(top, 1.6 * float(b["out"][i])) / tan
    le = np.radians(look_deg)
    aim = np.array([0.0, 0.0, 0.50 * top])
    eye = aim + dist * np.array([0.0, -np.cos(le), np.sin(le)])
    eye[2] = max(eye[2], 0.05 * top)
    ahead = (aim - eye) / np.linalg.norm(aim - eye)
    right = np.cross(ahead, [0, 0, 1.0]); right /= np.linalg.norm(right)
    up = np.cross(right, ahead)
    out = wp.zeros((h, w), dtype=wp.vec3, device="cuda")
    for q in range(samples):
        wp.launch(view, (h, w), inputs=[s, V3(*eye), V3(*right), V3(*up), V3(*ahead), float(tan), out, steps, q])
    return (out.numpy() / samples * 255).clip(0, 255).astype(np.uint8)


def sheet(frames: list[np.ndarray], across: int) -> Image.Image:
    blank = np.zeros_like(frames[0])
    rows = [np.concatenate(frames[r:r + across] + [blank] * (across - len(frames[r:r + across])), 1)
            for r in range(0, len(frames), across)]
    return Image.fromarray(np.concatenate(rows, 0))


if __name__ == "__main__":
    b = dict(np.load(sys.argv[1]))
    fs = [frame(b, i, 420, 420) for i in range(len(b["t"]))]
    sheet(fs, 4).save(sys.argv[2])
