"""A buoyant fireball rising through stratified air, in three dimensions on the GPU.

Lengths are in fireball radii and times in sqrt(radius / g), so one run serves every yield: the mod scales it
to the size its own laws give. The grid is a box that grows with the cloud, so the cloud is always about as
many cells across, and velocity is on cell faces with an exact spectral pressure solve.
"""

from __future__ import annotations

import math
from dataclasses import dataclass

import torch
import warp as wp

wp.config.quiet = True
wp.init()


@wp.func
def wrap(i: int, n: int) -> int:
    i = i % n
    return wp.where(i < 0, i + n, i)


@wp.func
def tri(f: wp.array3d(dtype=wp.float32), x: float, y: float, z: float, floor_value: int) -> float:
    """Trilinear at cell coordinates; periodic across, clamped in height."""
    nx, ny, nz = f.shape[0], f.shape[1], f.shape[2]
    fx, fy = wp.floor(x), wp.floor(y)
    z = wp.clamp(z, 0.0, float(nz - 1))
    fz = wp.floor(z)
    tx, ty, tz = x - fx, y - fy, z - fz
    i0, j0, k0 = wrap(int(fx), nx), wrap(int(fy), ny), int(fz)
    i1, j1, k1 = wrap(i0 + 1, nx), wrap(j0 + 1, ny), wp.min(k0 + 1, nz - 1)
    a = wp.lerp(wp.lerp(f[i0, j0, k0], f[i1, j0, k0], tx), wp.lerp(f[i0, j1, k0], f[i1, j1, k0], tx), ty)
    b = wp.lerp(wp.lerp(f[i0, j0, k1], f[i1, j0, k1], tx), wp.lerp(f[i0, j1, k1], f[i1, j1, k1], tx), ty)
    return wp.lerp(a, b, tz)


@wp.func
def tri_w(f: wp.array3d(dtype=wp.float32), x: float, y: float, z: float) -> float:
    # The vertical faces run 0..nz with the last one shut and not stored.
    nz = f.shape[2]
    if z >= float(nz - 1):
        return tri(f, x, y, float(nz - 1), 0) * wp.max(0.0, float(nz) - z)
    return tri(f, x, y, wp.max(z, 0.0), 0)


@wp.func
def velocity(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
             p: wp.vec3) -> wp.vec3:
    """At p in cell units, cell centres at half-integers."""
    return wp.vec3(tri(u, p[0], p[1] - 0.5, p[2] - 0.5, 0),
                   tri(v, p[0] - 0.5, p[1], p[2] - 0.5, 0),
                   tri_w(w, p[0] - 0.5, p[1] - 0.5, p[2]))


@wp.func
def rescale(p: wp.vec3, half: wp.vec3, ratio: float) -> wp.vec3:
    """Cell coordinates in one box to those in a box `ratio` times as large, about the ground point."""
    return wp.vec3((p[0] - half[0]) / ratio + half[0], (p[1] - half[1]) / ratio + half[1], p[2] / ratio)


@wp.kernel
def trace(f: wp.array3d(dtype=wp.float32), u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32),
          w: wp.array3d(dtype=wp.float32), out: wp.array3d(dtype=wp.float32), offset: wp.vec3, face_z: int,
          step: float, grow: float, forward: int):
    """One semi-Lagrangian step. `step` is dt / dx in the old box; `grow` the new box over the old."""
    i, j, k = wp.tid()
    half = wp.vec3(0.5 * float(f.shape[0]), 0.5 * float(f.shape[1]), 0.0)
    p = wp.vec3(float(i), float(j), float(k)) + offset

    # The velocity is always the old box's, so a point in the new one is carried back to it first.
    q = p
    if forward == 0:
        q = rescale(p, half, 1.0 / grow)
        mid = q - velocity(u, v, w, q) * (0.5 * step)
        q = q - velocity(u, v, w, mid) * step
    else:
        mid = q + velocity(u, v, w, q) * (0.5 * step)
        q = q + velocity(u, v, w, mid) * step
        q = rescale(q, half, grow)

    q = q - offset
    if face_z == 1:
        out[i, j, k] = tri_w(f, q[0], q[1], q[2])
    else:
        out[i, j, k] = tri(f, q[0], q[1], q[2], 0)


@wp.kernel
def correct(old: wp.array3d(dtype=wp.float32), first: wp.array3d(dtype=wp.float32),
            back: wp.array3d(dtype=wp.float32), u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32),
            w: wp.array3d(dtype=wp.float32), out: wp.array3d(dtype=wp.float32), offset: wp.vec3, step: float,
            grow: float, amount: float, face_z: int):
    """MacCormack's correction, dropped where it leaves the range of the values it was interpolated from: held at
    the edge of that range instead, it builds stairs along the grid."""
    i, j, k = wp.tid()
    half = wp.vec3(0.5 * float(old.shape[0]), 0.5 * float(old.shape[1]), 0.0)
    p = wp.vec3(float(i), float(j), float(k)) + offset
    q = rescale(p, half, 1.0 / grow)
    mid = q - velocity(u, v, w, q) * (0.5 * step)
    q = q - velocity(u, v, w, mid) * step - offset

    # The error was measured in the old box, so it is read where this value came from.
    e = 0.5 * (tri(old, q[0], q[1], q[2], 0) - tri(back, q[0], q[1], q[2], 0))
    value = first[i, j, k] + amount * e

    nx, ny, nz = old.shape[0], old.shape[1], old.shape[2]
    i0, j0 = wrap(int(wp.floor(q[0])), nx), wrap(int(wp.floor(q[1])), ny)
    k0 = wp.clamp(int(wp.floor(q[2])), 0, nz - 1)
    lo, hi = float(1.0e9), float(-1.0e9)
    for a in range(2):
        for b in range(2):
            for c in range(2):
                s = old[wrap(i0 + a, nx), wrap(j0 + b, ny), wp.min(k0 + c, nz - 1)]
                lo = wp.min(lo, s)
                hi = wp.max(hi, s)
    out[i, j, k] = wp.where(value < lo or value > hi, first[i, j, k], value)
    if face_z == 1 and k == 0:
        out[i, j, k] = 0.0


@wp.kernel
def curl(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
         out: wp.array3d(dtype=wp.vec4)):
    i, j, k = wp.tid()
    p = wp.vec3(float(i) + 0.5, float(j) + 0.5, float(k) + 0.5)
    dx = 0.5 * (velocity(u, v, w, p + wp.vec3(1.0, 0.0, 0.0)) - velocity(u, v, w, p - wp.vec3(1.0, 0.0, 0.0)))
    dy = 0.5 * (velocity(u, v, w, p + wp.vec3(0.0, 1.0, 0.0)) - velocity(u, v, w, p - wp.vec3(0.0, 1.0, 0.0)))
    dz = 0.5 * (velocity(u, v, w, p + wp.vec3(0.0, 0.0, 1.0)) - velocity(u, v, w, p - wp.vec3(0.0, 0.0, 1.0)))
    c = wp.vec3(dy[2] - dz[1], dz[0] - dx[2], dx[1] - dy[0])
    out[i, j, k] = wp.vec4(c[0], c[1], c[2], wp.length(c))


@wp.func
def swirl(c: wp.array3d(dtype=wp.vec4), i: int, j: int, k: int) -> wp.vec3:
    nx, ny, nz = c.shape[0], c.shape[1], c.shape[2]
    g = wp.vec3(c[wrap(i + 1, nx), j, k][3] - c[wrap(i - 1, nx), j, k][3],
                c[i, wrap(j + 1, ny), k][3] - c[i, wrap(j - 1, ny), k][3],
                c[i, j, wp.min(k + 1, nz - 1)][3] - c[i, j, wp.max(k - 1, 0)][3])
    n = g / (wp.length(g) + 1.0e-6)
    here = c[i, j, k]
    return wp.cross(n, wp.vec3(here[0], here[1], here[2]))


@wp.kernel
def push(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
         heat: wp.array3d(dtype=wp.float32), smoke: wp.array3d(dtype=wp.float32),
         c: wp.array3d(dtype=wp.vec4), dt: float, confine: float, load: float):
    """Buoyancy, and the small eddies the grid would otherwise smear away, only inside the cloud."""
    i, j, k = wp.tid()
    nx, ny = u.shape[0], u.shape[1]
    here = swirl(c, i, j, k) * confine * wp.min(smoke[i, j, k] * 4.0, 1.0)
    left = swirl(c, wrap(i - 1, nx), j, k) * confine * wp.min(smoke[wrap(i - 1, nx), j, k] * 4.0, 1.0)
    front = swirl(c, i, wrap(j - 1, ny), k) * confine * wp.min(smoke[i, wrap(j - 1, ny), k] * 4.0, 1.0)
    u[i, j, k] += dt * 0.5 * (here[0] + left[0])
    v[i, j, k] += dt * 0.5 * (here[1] + front[1])
    if k > 0:
        below = swirl(c, i, j, k - 1) * confine * wp.min(smoke[i, j, k - 1] * 4.0, 1.0)
        w[i, j, k] += dt * (0.5 * (here[2] + below[2]) + 0.5 * (heat[i, j, k] + heat[i, j, k - 1])
                            - load * 0.5 * (smoke[i, j, k] + smoke[i, j, k - 1]))
    else:
        w[i, j, k] = 0.0


@wp.kernel
def divergence(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
               out: wp.array3d(dtype=wp.float32)):
    i, j, k = wp.tid()
    nx, ny, nz = u.shape[0], u.shape[1], u.shape[2]
    top = 0.0
    if k + 1 < nz:
        top = w[i, j, k + 1]
    out[i, j, k] = u[wrap(i + 1, nx), j, k] - u[i, j, k] + v[i, wrap(j + 1, ny), k] - v[i, j, k] + top - w[i, j, k]


@wp.kernel
def project(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
            p: wp.array3d(dtype=wp.float32)):
    i, j, k = wp.tid()
    nx, ny = u.shape[0], u.shape[1]
    u[i, j, k] -= p[i, j, k] - p[wrap(i - 1, nx), j, k]
    v[i, j, k] -= p[i, j, k] - p[i, wrap(j - 1, ny), k]
    if k > 0:
        w[i, j, k] -= p[i, j, k] - p[i, j, k - 1]
    else:
        w[i, j, k] = 0.0


@wp.kernel
def ground(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), heat: wp.array3d(dtype=wp.float32),
           dust: wp.array3d(dtype=wp.float32), dx: float, dt: float, reach: float, lift: float, warm: float,
           warm_reach: float, deep: float, seed: int):
    """Wind over scoured ground lifts dust off it, and ground the flash baked goes on heating the air."""
    i, j, k = wp.tid()
    nx, ny = u.shape[0], u.shape[1]
    z = (float(k) + 0.5) * dx
    if z > deep:
        return
    x = (float(i) + 0.5 - 0.5 * float(nx)) * dx
    y = (float(j) + 0.5 - 0.5 * float(ny)) * dx
    r = wp.sqrt(x * x + y * y)
    near = 1.0 - z / deep

    rng = wp.rand_init(seed)
    patch = 0.6 + 0.9 * wp.noise(rng, wp.vec3(x * 2.1, y * 2.1, 0.0)) + 0.6 * wp.noise(rng, wp.vec3(x * 5.3, y * 5.3, 3.0))
    patch = wp.clamp(patch, 0.0, 1.6)

    wind = wp.sqrt(u[i, j, k] * u[i, j, k] + v[i, j, k] * v[i, j, k])
    over = wp.max(wind - 0.03, 0.0)
    edge = 1.0 - wp.smoothstep(0.55 * reach, reach, r * (1.0 + 0.25 * wp.noise(rng, wp.vec3(x * 0.9, y * 0.9, 9.0))))
    dust[i, j, k] = wp.min(dust[i, j, k] + dt * lift * over * edge * near * patch, 1.0)
    heat[i, j, k] += dt * warm * (1.0 - wp.smoothstep(0.4 * warm_reach, warm_reach, r)) * near * patch


@wp.kernel
def settle(heat: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32), smoke: wp.array3d(dtype=wp.float32),
           dt: float, n2: float, dx: float, edge: float, margin: float):
    """Climbing through stable air costs buoyancy; and nothing is left to circulate round the box."""
    i, j, k = wp.tid()
    nx, ny, nz = heat.shape[0], heat.shape[1], heat.shape[2]
    up = w[i, j, k]
    if k + 1 < nz:
        up = 0.5 * (up + w[i, j, k + 1])
    heat[i, j, k] -= dt * n2 * up
    x = wp.abs(float(i) + 0.5 - 0.5 * float(nx)) / (0.5 * float(nx))
    y = wp.abs(float(j) + 0.5 - 0.5 * float(ny)) / (0.5 * float(ny))
    z = (float(k) + 0.5) / float(nz)
    out = wp.max(wp.max(wp.smoothstep(margin, 1.0, x), wp.smoothstep(margin, 1.0, y)), wp.smoothstep(margin, 1.0, z))
    heat[i, j, k] *= 1.0 - wp.min(out * dt * edge, 1.0)


@dataclass
class Settings:
    n: int = 192                 # cells across, the margin included
    nz: int = 192
    crop: float = 2.0 / 3.0      # the share of the width that is baked
    burst_height: float = 0.55   # of the ball's centre, in ball radii
    rough: float = 0.10          # how uneven the ball starts
    stir: float = 0.18           # the turbulence it starts with
    grain: float = 0.32          # and how large its lumps are, in ball radii
    gust: float = 1.1            # the wind the blast leaves running out along the ground
    gust_at: float = 1.75        # how far out it starts, and how wide a ring of it, in ball radii
    gust_wide: float = 0.55
    gust_dust: float = 0.8       # and the soil already in it
    n2: float = 3.2e-4           # the stratification, squared buoyancy frequency
    confine: float = 0.35
    dust_reach: float = 5.0
    dust_lift: float = 6.0
    hollow: float = 0.6          # how much cooler the ball's axis is, which is what opens the ring out wide
    ground_heat: float = 0.05
    ground_heat_seconds: float = 30.0
    ground_heat_reach: float = 1.5
    load: float = 0.02
    cfl: float = 1.6
    sharp: float = 1.0           # the share of the second-order correction that is kept
    first_half: float = 3.0      # half the baked width at the start
    seed: int = 7
    box: tuple = ()              # (time, half width) pairs the baked box follows; empty grows it to fit


class Cloud:
    """The state and one step of it."""

    def __init__(self, s: Settings):
        self.s = s
        self.t = 0.0
        self.half = (self.box_at(0.0) if s.box else s.first_half) / s.crop   # half the whole width, in ball radii
        self.dev = torch.device("cuda")
        shape = (s.n, s.n, s.nz)
        self.shape = shape
        self.f = {k: torch.zeros(shape, device=self.dev) for k in ("u", "v", "w", "heat", "smoke", "dust")}
        self.tmp = [torch.zeros(shape, device=self.dev) for _ in range(3)]
        self.c = wp.zeros(shape, dtype=wp.vec4, device="cuda")
        self._eigen()
        self._begin()

    def box_at(self, t: float) -> float:
        from scipy.interpolate import PchipInterpolator

        if not hasattr(self, "_box"):
            self._box = PchipInterpolator([math.log(1.0 + a) for a, _ in self.s.box], [math.log(b) for _, b in self.s.box])
        return math.exp(float(self._box(math.log(1.0 + t))))

    def growth_at(self, t: float) -> float:
        """How fast the box grows, as a share of itself a unit time."""
        e = 1.0e-3
        return (math.log(self.box_at(t + e)) - math.log(self.box_at(max(t - e, 0.0)))) / (t + e - max(t - e, 0.0))

    @property
    def dx(self) -> float:
        return 2.0 * self.half / self.s.n

    def _eigen(self):
        n, nz = self.s.n, self.s.nz
        kx = 2.0 - 2.0 * torch.cos(2.0 * math.pi * torch.fft.fftfreq(n, device=self.dev))
        kz = 2.0 - 2.0 * torch.cos(math.pi * torch.arange(nz + 1, device=self.dev) / nz)
        e = kx[:, None, None] + kx[None, :, None] + kz[None, None, :]
        e[0, 0, 0] = 1.0
        self.inverse = -1.0 / e
        self.inverse[0, 0, 0] = 0.0

    def _spectral_noise(self, scale: float, slope: float, seed: int, cut: float = 0.0) -> torch.Tensor:
        """Smooth noise of unit deviation whose largest lumps are `scale` ball radii across."""
        g = torch.Generator(device=self.dev).manual_seed(seed)
        w = torch.randn(self.shape, device=self.dev, generator=g)
        f = torch.fft.rfftn(w)
        n, nz = self.s.n, self.s.nz
        kx = torch.fft.fftfreq(n, d=self.dx, device=self.dev)
        kz = torch.fft.rfftfreq(nz, d=self.dx, device=self.dev)
        k = torch.sqrt(kx[:, None, None] ** 2 + kx[None, :, None] ** 2 + kz[None, None, :] ** 2)
        k0 = 1.0 / scale
        f *= (k / k0) ** 2 / (1.0 + (k / k0) ** 2) ** (1.0 + slope / 2.0)
        r = torch.fft.irfftn(f, s=self.shape)
        return r / r.std()

    def _begin(self):
        s = self.s
        a = (torch.arange(s.n, device=self.dev) + 0.5 - s.n / 2) * self.dx
        z = (torch.arange(s.nz, device=self.dev) + 0.5) * self.dx
        x, y, z = torch.meshgrid(a, a, z, indexing="ij")
        r = torch.sqrt(x * x + y * y + (z - s.burst_height) ** 2)
        lumps = self._spectral_noise(s.grain, 3.0, s.seed)
        ball = 1.0 + s.rough * lumps * 0.5
        edge = 2.0 * self.dx
        inside = torch.clamp((ball - r) / edge + 0.5, 0.0, 1.0)
        self.f["smoke"][:] = inside
        self.f["heat"][:] = inside * torch.clamp(1.0 + 0.25 * self._spectral_noise(s.grain * 0.8, 3.0, s.seed + 1), 0.4, 1.6)

        axis = torch.sqrt(x * x + y * y)
        self.f["heat"] *= 1.0 - s.hollow * (1.0 - torch.clamp((axis - 0.10) / 0.65, 0.0, 1.0) ** 2)

        for n, name in enumerate(("u", "v", "w")):
            self.f[name][:] = s.stir * self._spectral_noise(s.grain * 1.4, 3.2, s.seed + 11 + n) * torch.exp(-((r / 1.15) ** 6))

        # A ring of dusty wind running outward along the ground, which rolls itself up into the skirt.
        flat = torch.sqrt(x * x + y * y)
        ragged = 1.0 + 0.10 * self._spectral_noise(0.5, 3.0, s.seed + 31)
        ring = torch.exp(-(((flat * ragged - s.gust_at) / s.gust_wide) ** 2)) * torch.exp(-((z / 0.30) ** 2))
        self.f["u"] += s.gust * ring * x / flat.clamp(min=0.2)
        self.f["v"] += s.gust * ring * y / flat.clamp(min=0.2)
        self.f["dust"][:] = (s.gust_dust * ring * (1.0 + 0.3 * lumps)).clamp(0.0, 1.0) * (1.0 - inside)

        # The lumps must not send the whole cloud off to one side.
        for name in ("u", "v"):
            push = (self.f[name] * inside).sum() / inside.sum()
            self.f[name] -= push * inside
        self.f["w"][:, :, 0] = 0.0
        self.pressure()

    def wp3(self, t: torch.Tensor) -> wp.array:
        return wp.from_torch(t)

    def pressure(self):
        u, v, w = (self.wp3(self.f[k]) for k in ("u", "v", "w"))
        d = self.tmp[0]
        wp.launch(divergence, self.shape, inputs=[u, v, w, self.wp3(d)])
        f = self._forward(d)
        f *= self.inverse
        p = self._backward(f)
        wp.launch(project, self.shape, inputs=[u, v, w, self.wp3(p)])

    # An even extension in height makes the transform a cosine one, which is what a shut floor is.
    def _forward(self, d):
        return torch.fft.rfftn(torch.cat((d, torch.flip(d, (2,))), dim=2))

    def _backward(self, f):
        nz = self.s.nz
        return torch.fft.irfftn(f, s=(self.s.n, self.s.n, 2 * nz))[:, :, :nz].contiguous()

    CENTRE = wp.vec3(0.5, 0.5, 0.5)
    OFFSETS = {"u": wp.vec3(0.0, 0.5, 0.5), "v": wp.vec3(0.5, 0.0, 0.5), "w": wp.vec3(0.5, 0.5, 0.0)}

    def advect(self, dt: float, grow: float):
        step = dt / self.dx
        u, v, w = (self.wp3(self.f[k].clone()) for k in ("u", "v", "w"))
        for name in ("u", "v", "w", "heat", "smoke", "dust"):
            old = self.wp3(self.f[name].clone())
            offset = self.OFFSETS.get(name, self.CENTRE)
            face = 1 if name == "w" else 0
            a, b = self.wp3(self.tmp[1]), self.wp3(self.tmp[2])
            wp.launch(trace, self.shape, inputs=[old, u, v, w, a, offset, face, step, grow, 0])
            wp.launch(trace, self.shape, inputs=[a, u, v, w, b, offset, face, step, grow, 1])
            wp.launch(correct, self.shape, inputs=[old, a, b, u, v, w, self.wp3(self.f[name]), offset, step, grow,
                                                   self.s.sharp, face])

    def motion(self) -> list[torch.Tensor]:
        """How what is seen is moving, which here is the air."""
        return [self.f[k] for k in ("u", "v", "w")]

    def extent(self) -> tuple[float, float]:
        """How far out and how high the cloud itself is, in ball radii."""
        # Diluted as it grows, so what counts as cloud is measured against its own thickest part; the sheet of
        # dust along the ground is not the cloud and does not size the box.
        smoke = self.f["smoke"] > 0.04 * self.f["smoke"].max()
        low = max(int(0.8 / self.dx), 1)
        seen = smoke.clone()
        seen[:, :, low:] |= self.f["dust"][:, :, low:] > 0.04 * self.f["dust"].max().clamp(min=1e-3)
        a = (torch.arange(self.s.n, device=self.dev) + 0.5 - self.s.n / 2) * self.dx
        r = torch.sqrt(a[:, None] ** 2 + a[None, :] ** 2)
        wide = float((r * seen.any(dim=2)).max())
        high = float((torch.nonzero(seen.any(dim=0).any(dim=0)).max() + 1) * self.dx)
        return wide, high

    def step(self, until: float = 1.0e9) -> float:
        s = self.s
        fastest = max(float(self.f[k].abs().max()) for k in ("u", "v", "w"))
        dt = min(s.cfl * self.dx / max(fastest, 0.05), 0.6, max(until - self.t, 1.0e-4))

        if s.box:
            grow = self.box_at(self.t + dt) / s.crop / self.half
        else:
            # Just ahead of the cloud, and never so fast a step smears.
            wide, high = self.extent()
            need = max(wide * 1.12, high * 1.10 * (0.5 * s.n * s.crop) / s.nz) / s.crop
            grow = min(max(need / self.half, 1.0), 1.02)

        self.advect(dt, grow)
        self.half *= grow

        u, v, w, heat, smoke, dust = (self.wp3(self.f[k]) for k in ("u", "v", "w", "heat", "smoke", "dust"))
        # Velocities are kept in radii a unit time, so forces need no rescaling when the box grows.
        warm = s.ground_heat * math.exp(-self.t / s.ground_heat_seconds)
        wp.launch(ground, self.shape, inputs=[u, v, heat, dust, self.dx, dt, s.dust_reach, s.dust_lift, warm,
                                              s.ground_heat_reach, max(3.0 * self.dx, 0.12), s.seed])
        wp.launch(settle, self.shape, inputs=[heat, w, smoke, dt, s.n2, self.dx, 0.5, 0.80])
        total = self.wp3(self.tmp[1])
        torch.add(self.f["smoke"], self.f["dust"], out=self.tmp[1])
        wp.launch(curl, self.shape, inputs=[u, v, w, self.c])
        wp.launch(push, self.shape, inputs=[u, v, w, heat, total, self.c, dt, s.confine, s.load])
        self.pressure()
        self.t += dt
        return dt
