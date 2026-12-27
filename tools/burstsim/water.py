"""A burst under water: parcels of water thrown out of the sea, breaking up into spray and dragging the air with them.

Lengths are in hundreds of metres and times in seconds, at the size of the test each film is fitted to; the mod
scales them. The air is solver.py's; what is added is the water, which outweighs it: a parcel starts as a solid
slug that hardly feels the air, breaks up over a few seconds, and from then on falls with the air it is in. That
is what makes the base surge, unasked: a column of spray three times the weight of air comes down and runs out.
"""

from __future__ import annotations

import math
from dataclasses import dataclass, field

import torch
import warp as wp

from solver import Cloud, Settings, correct, curl, push, trace, velocity, wrap

G = 0.0981  # hundreds of metres a second squared


@wp.kernel
def carry(pos: wp.array(dtype=wp.vec3), vel: wp.array(dtype=wp.vec3), tau: wp.array(dtype=wp.vec3),
          birth: wp.array(dtype=wp.float32), alive: wp.array(dtype=wp.float32),
          u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
          now: float, dt: float, dx: float, break_up: float, resplash: float, spread: float, seed: int):
    """One step of every parcel. `tau` is how long it takes to be carried along: as thrown, once broken up, and now."""
    i = wp.tid()
    if alive[i] <= 0.0 or birth[i] > now:
        return
    n = float(u.shape[0])
    p = pos[i]
    c = wp.vec3(p[0] / dx + 0.5 * n, p[1] / dx + 0.5 * n, p[2] / dx)
    air = velocity(u, v, w, c)

    age = now - birth[i]
    slow = tau[i][1] + (tau[i][0] - tau[i][1]) * wp.exp(-age / break_up)
    tau[i] = wp.vec3(tau[i][0], tau[i][1], slow)

    # Drag taken at the end of the step, which holds for the finest mist however long the step is.
    a = dt / slow
    s = (vel[i] + wp.vec3(0.0, 0.0, -G * dt) + air * a) / (1.0 + a)

    rng = wp.rand_init(seed, i)
    jolt = wp.length(s - air) * 0.35 + wp.length(air) * spread
    kick = wp.vec3(wp.randn(rng), wp.randn(rng), wp.randn(rng)) * wp.sqrt(jolt * dx * dt) * 0.35
    p = p + s * dt + kick
    if p[2] < 0.0:
        # What comes down hard throws fine spray up again; the rest is sea.
        if wp.randf(rng) < resplash and wp.abs(s[2]) > 0.08:
            fine = 0.05 + 0.25 * wp.randf(rng)
            tau[i] = wp.vec3(fine, fine, fine)
            p = wp.vec3(p[0], p[1], wp.randf(rng) * 0.6 * dx)
            s = wp.vec3(air[0], air[1], 0.15 * wp.abs(s[2]))
        else:
            alive[i] = 0.0
            return
    pos[i] = p
    vel[i] = s


@wp.kernel
def deposit(pos: wp.array(dtype=wp.vec3), vel: wp.array(dtype=wp.vec3), tau: wp.array(dtype=wp.vec3),
            birth: wp.array(dtype=wp.float32), alive: wp.array(dtype=wp.float32), mass: float, now: float, dx: float,
            grip: wp.array3d(dtype=wp.float32), mx: wp.array3d(dtype=wp.float32), my: wp.array3d(dtype=wp.float32),
            mz: wp.array3d(dtype=wp.float32), seen: wp.array3d(dtype=wp.float32)):
    """What the parcels weigh and how hard they pull on the air, onto the grid; `seen` is how much light they stop."""
    i = wp.tid()
    if alive[i] <= 0.0 or birth[i] > now:
        return
    nx, ny, nz = grip.shape[0], grip.shape[1], grip.shape[2]
    p = pos[i]
    x, y, z = p[0] / dx + 0.5 * float(nx) - 0.5, p[1] / dx + 0.5 * float(ny) - 0.5, wp.max(p[2] / dx - 0.5, 0.0)
    fx, fy, fz = wp.floor(x), wp.floor(y), wp.floor(z)
    tx, ty, tz = x - fx, y - fy, z - fz
    if int(fz) >= nz - 1 or wp.abs(p[0]) > 0.5 * float(nx) * dx or wp.abs(p[1]) > 0.5 * float(ny) * dx:
        return
    m = mass / (dx * dx * dx)
    pull = m / tau[i][2]
    # Finer drops stop more light for their weight.
    light = m / wp.sqrt(0.05 + tau[i][1])
    for a in range(2):
        for b in range(2):
            for c in range(2):
                share = (wp.where(a == 1, tx, 1.0 - tx) * wp.where(b == 1, ty, 1.0 - ty) * wp.where(c == 1, tz, 1.0 - tz))
                g = wrap(int(fx) + a, nx)
                h = wrap(int(fy) + b, ny)
                k = int(fz) + c
                wp.atomic_add(grip, g, h, k, pull * share)
                wp.atomic_add(mx, g, h, k, pull * share * vel[i][0])
                wp.atomic_add(my, g, h, k, pull * share * vel[i][1])
                wp.atomic_add(mz, g, h, k, pull * share * vel[i][2])
                wp.atomic_add(seen, g, h, k, light * share)


@wp.kernel
def drag(u: wp.array3d(dtype=wp.float32), v: wp.array3d(dtype=wp.float32), w: wp.array3d(dtype=wp.float32),
         grip: wp.array3d(dtype=wp.float32), mx: wp.array3d(dtype=wp.float32), my: wp.array3d(dtype=wp.float32),
         mz: wp.array3d(dtype=wp.float32), dt: float):
    """The air, pulled towards the water in it."""
    i, j, k = wp.tid()
    nx, ny = u.shape[0], u.shape[1]
    a, b = wrap(i - 1, nx), wrap(j - 1, ny)
    u[i, j, k] = (u[i, j, k] + dt * 0.5 * (mx[i, j, k] + mx[a, j, k])) / (1.0 + dt * 0.5 * (grip[i, j, k] + grip[a, j, k]))
    v[i, j, k] = (v[i, j, k] + dt * 0.5 * (my[i, j, k] + my[i, b, k])) / (1.0 + dt * 0.5 * (grip[i, j, k] + grip[i, b, k]))
    if k > 0:
        w[i, j, k] = (w[i, j, k] + dt * 0.5 * (mz[i, j, k] + mz[i, j, k - 1])) \
            / (1.0 + dt * 0.5 * (grip[i, j, k] + grip[i, j, k - 1]))
    else:
        w[i, j, k] = 0.0


@wp.kernel
def vent(w: wp.array3d(dtype=wp.float32), smoke: wp.array3d(dtype=wp.float32), dx: float, dt: float, radius: float,
         high: float, speed: float, steam: float, seed: int):
    """The bubble's steam blowing out up the middle of the column."""
    i, j, k = wp.tid()
    n = float(w.shape[0])
    z = float(k) * dx
    if z > high:
        return
    x, y = (float(i) + 0.5 - 0.5 * n) * dx, (float(j) + 0.5 - 0.5 * n) * dx
    r = wp.sqrt(x * x + y * y) / radius
    rng = wp.rand_init(seed)
    inside = 1.0 - wp.smoothstep(0.6, 1.0, r * (1.0 + 0.3 * wp.noise(rng, wp.vec3(x * 1.3, y * 1.3, 0.0))))
    a = 1.0 - wp.exp(-dt * 4.0 * inside * (1.0 - z / high))
    w[i, j, k] += (speed - w[i, j, k]) * a * wp.where(k > 0, 1.0, 0.0)
    smoke[i, j, k] += (steam - smoke[i, j, k]) * a


@wp.kernel
def thin(smoke: wp.array3d(dtype=wp.float32), dt: float, life: float, edge: float):
    """Steam that has cooled is gone; and nothing is left to come round the far side of the box."""
    i, j, k = wp.tid()
    n = float(smoke.shape[0])
    x, y = wp.abs(float(i) + 0.5 - 0.5 * n) / (0.5 * n), wp.abs(float(j) + 0.5 - 0.5 * n) / (0.5 * n)
    out = wp.max(wp.smoothstep(0.85, 1.0, x), wp.smoothstep(0.85, 1.0, y))
    smoke[i, j, k] *= wp.exp(-dt * (1.0 / life + out * edge))


@dataclass
class Water:
    """How the sea is thrown: shallow is Crossroads Baker, `deep` Hardtack Wahoo."""
    deep: bool = False
    parcels: int = 6_000_000
    tonnes: float = 1.0e6           # G&D 2.68
    radius: float = 3.05            # the column's
    wall: float = 0.30              # its wall's thickness against its radius
    blow: float = 4.0               # how many seconds the water goes on being thrown
    fastest: float = 4.2            # and how fast the first of it goes
    flare: float = 0.13             # how far out it leans as it goes up
    fingers: float = 0.45           # how unevenly it is thrown round the ring
    skirt: float = 0.34             # the share thrown low round the rim, which is what comes down as the surge
    skirt_speed: float = 1.15
    steam_speed: float = 3.2
    break_up: float = 3.2
    resplash: float = 0.30
    spread: float = 0.05
    steam: float = 0.55
    steam_life: float = 150.0
    dome_high: float = 0.73         # the deep dome's fastest water
    dome_radius: float = 5.2
    jets: int = 30
    jet_wide: float = 1.0
    jet_speed: float = 1.12
    jets_at: float = 5.0
    air: Settings = field(default_factory=Settings)


class Spray(Cloud):
    def __init__(self, water: Water):
        self.water = water
        super().__init__(water.air)

    def _begin(self):
        s, q = self.s, self.water
        gen = torch.Generator(device=self.dev).manual_seed(s.seed)
        n = q.parcels
        rand = lambda *shape: torch.rand(*shape, device=self.dev, generator=gen)
        randn = lambda *shape: torch.randn(*shape, device=self.dev, generator=gen)
        pos, vel, birth, tau0, tau1 = self._deep(n, rand, randn) if q.deep else self._shallow(n, rand, randn)
        self.pos, self.vel, self.birth = pos, vel, birth
        self.tau = torch.stack((tau0, tau1, tau0), -1)
        self.alive = torch.ones(n, device=self.dev)
        # In hundreds of metres cubed of air of the same weight, so what lands in a cell is a ratio to the air's.
        self.mass = q.tonnes * 1.0e3 / 1.2 / 1.0e6 / n
        for name in ("u", "v", "w"):
            self.f[name][:] = 0.02 * self._spectral_noise(1.5, 3.0, s.seed + 5)
        self.f["w"][:, :, 0] = 0.0
        self.pressure()

    @staticmethod
    def _drops(rand, n):
        """How long broken-up water takes to be carried along: rain, drizzle and mist."""
        kind = rand(n)
        coarse = 0.7 * 3.5 ** rand(n)
        middle = 0.2 * 3.5 ** rand(n)
        mist = 0.02 * 8.0 ** rand(n)
        return torch.where(kind < 0.42, coarse, torch.where(kind < 0.75, middle, mist))

    def _round(self, angle, scales, seed):
        """Unevenness round the ring: the same for every parcel thrown from the same bearing."""
        g = torch.Generator(device=self.dev).manual_seed(seed)
        out = torch.zeros_like(angle)
        for k, size in scales:
            a = torch.rand((), device=self.dev, generator=g) * 2 * math.pi
            out += size * torch.sin(k * angle + a)
        return out

    def _shallow(self, n, rand, randn):
        q = self.water
        angle = 2 * math.pi * rand(n)
        # Most of it in the first moments, the rest trailing off.
        birth = q.blow * rand(n) ** 2.2
        late = birth / q.blow
        lobes = self._round(angle, ((3, .25), (5, .3), (8, .35), (13, .4), (21, .35), (34, .3), (55, .2)), 3)
        streak = self._round(angle + 0.35 * late, ((17, .4), (29, .4), (47, .4), (71, .3), (113, .25)), 4)

        # A thin first rush over the whole mouth, then the wall, whose mouth opens as the cavity does.
        first = rand(n) < 0.10
        mouth = q.radius * (0.42 + 0.46 * torch.sqrt(late.clamp(0, 1)))
        r = mouth * (1.0 + q.wall * (rand(n) - 0.5) * 1.4 + 0.05 * lobes)
        r = torch.where(first, q.radius * 0.55 * torch.sqrt(rand(n)), r)
        birth = torch.where(first, 0.25 * rand(n), birth)

        up = q.fastest * (1.0 - 0.80 * late ** 0.75) * (0.35 + 0.65 * rand(n) ** 0.55)
        up = up * (1.0 + q.fingers * (0.55 * lobes + 0.45 * streak)).clamp(0.25, 1.9)
        up = torch.where(first, q.fastest * 1.35 * (1.0 - 0.5 * (r / q.radius) ** 2) * (0.5 + 0.5 * rand(n)), up)
        out = up * q.flare * (r / q.radius) * (1.0 + 0.5 * lobes) + 0.06 * randn(n)
        side = 0.05 * randn(n)

        # The lip of the crater, thrown slower and further out for as long as the cavity is open.
        lip = ~first & (rand(n) < q.skirt)
        r = torch.where(lip, q.radius * (0.80 + 0.35 * rand(n) + 0.06 * lobes), r)
        birth = torch.where(lip, q.blow * 1.6 * rand(n) ** 1.2, birth)
        slow = q.skirt_speed * (0.25 + 0.75 * rand(n)) * (1.0 + 0.35 * lobes + 0.25 * streak).clamp(0.3, 1.8)
        up = torch.where(lip, slow, up)
        out = torch.where(lip, slow * 0.34, out)

        c, s = torch.cos(angle), torch.sin(angle)
        pos = torch.stack((r * c, r * s, 0.02 * rand(n)), -1)
        vel = torch.stack((out * c - side * s, out * s + side * c, up), -1)
        tau0 = torch.where(first | lip, 0.8 + 1.5 * rand(n), 5.0 + 10.0 * rand(n))
        tau1 = self._drops(rand, n)
        return pos, vel, birth, tau0, torch.where(lip, 0.03 + 0.30 * rand(n) ** 2, tau1)

    def _deep(self, n, rand, randn):
        q = self.water
        angle = 2 * math.pi * rand(n)
        dome = rand(n) < 0.45
        r = q.dome_radius * torch.sqrt(rand(n))
        lobes = self._round(angle, ((4, .3), (7, .3), (12, .3), (19, .25), (31, .2)), 3)
        shape = (1.0 - (r / (q.dome_radius * (1.0 + 0.06 * lobes))) ** 2).clamp(min=0.0)
        grain = self._round(angle + r * 1.9, ((23, .4), (41, .4), (67, .4), (97, .4)), 6)
        up = q.dome_high * shape ** 0.8 * (0.55 + 0.45 * rand(n) ** 0.5) * (1.0 + 0.10 * grain)
        birth = 0.5 * rand(n) + 0.35 * (r / q.dome_radius) ** 2
        out = 0.12 * up * r / q.dome_radius

        # The bubble breaks through as jets in every direction, each a stream: the fastest of it leads.
        g = torch.Generator(device=self.dev).manual_seed(21)
        jr = lambda: torch.rand(q.jets, device=self.dev, generator=g)
        ja = (torch.arange(q.jets, device=self.dev) + 0.75 * jr()) / q.jets * 2 * math.pi * 3.0
        je = torch.deg2rad(32.0 + 56.0 * jr())
        js = q.jet_speed * (0.60 + 0.46 * jr())
        jw = q.jet_wide * (0.018 + 0.035 * jr())
        jb = q.jets_at + 2.4 * jr() ** 1.5
        which = (rand(n) * q.jets).long().clamp(max=q.jets - 1)
        # Narrowing to its tip, where the fastest of it is, and that tip split into fingers.
        lead = rand(n) ** 1.25
        speed = js[which] * (0.15 + 0.85 * lead)
        wide = jw[which] * js[which] * (1.35 - 1.1 * lead)
        finger = torch.randn(q.jets * 6, 3, device=self.dev, generator=g)[which * 6 + (rand(n) * 6).long().clamp(max=5)]
        ca, sa, ce, se = torch.cos(ja[which]), torch.sin(ja[which]), torch.cos(je[which]), torch.sin(je[which])
        jet = torch.stack((ce * ca, ce * sa, se), -1) * speed[:, None] + randn(n, 3) * wide[:, None]
        jet = jet + finger * (0.075 * js[which] * lead ** 2)[:, None]
        foot = torch.stack((ca, sa), -1) * (1.6 * rand(n) * ce)[:, None] + 0.10 * randn(n, 2)

        c, s = torch.cos(angle), torch.sin(angle)
        pos = torch.stack((r * c, r * s, 0.02 * rand(n)), -1)
        vel = torch.stack((out * c, out * s, up), -1) + 0.02 * randn(n, 3)
        pos = torch.where(dome[:, None], pos, torch.cat((foot, 0.02 * rand(n)[:, None]), -1))
        vel = torch.where(dome[:, None], vel, jet)
        birth = torch.where(dome, birth, jb[which] + 1.8 * rand(n) ** 1.5)
        tau0 = torch.where(dome, 6.0 + 8.0 * rand(n), 9.0 + 14.0 * rand(n))
        return pos, vel, birth, tau0, torch.where(dome, 0.03 + 0.4 * rand(n) ** 2, self._drops(rand, n))

    def advect_air(self, dt: float, grow: float):
        step = dt / self.dx
        u, v, w = (self.wp3(self.f[k].clone()) for k in ("u", "v", "w"))
        for name in ("u", "v", "w", "smoke"):
            old = self.wp3(self.f[name].clone())
            offset = self.OFFSETS.get(name, self.CENTRE)
            face = 1 if name == "w" else 0
            a, b = self.wp3(self.tmp[1]), self.wp3(self.tmp[2])
            wp.launch(trace, self.shape, inputs=[old, u, v, w, a, offset, face, step, grow, 0])
            wp.launch(trace, self.shape, inputs=[a, u, v, w, b, offset, face, step, grow, 1])
            wp.launch(correct, self.shape, inputs=[old, a, b, u, v, w, self.wp3(self.f[name]), offset, step, grow,
                                                   self.s.sharp, face])

    def motion(self) -> list[torch.Tensor]:
        """The water where there is any, which for its first seconds outruns the air by a long way."""
        even = torch.ones_like(self.tau)
        grids = [torch.zeros(self.shape, device=self.dev) for _ in range(5)]
        wp.launch(deposit, len(self.birth), inputs=[
            *(wp.from_torch(a, dtype=wp.vec3) for a in (self.pos, self.vel, even)), wp.from_torch(self.birth),
            wp.from_torch(self.alive), self.mass, self.t, self.dx, *(self.wp3(a) for a in grids)])
        weight, few = grids[0], 0.003
        return [(m + few * self.f[k]) / (weight + few) for k, m in zip(("u", "v", "w"), grids[1:4])]

    def step(self, until: float = 1.0e9) -> float:
        s, q = self.s, self.water
        fastest = max(float(self.f[k].abs().max()) for k in ("u", "v", "w"))
        dt = min(s.cfl * self.dx / max(fastest, 0.05), 0.35, max(until - self.t, 1.0e-4))
        grow = self.box_at(self.t + dt) / s.crop / self.half

        self.advect_air(dt, grow)
        self.half *= grow
        u, v, w, smoke, heat = (self.wp3(self.f[k]) for k in ("u", "v", "w", "smoke", "heat"))

        if not q.deep and self.t < q.blow:
            left = 1.0 - self.t / q.blow
            wp.launch(vent, self.shape, inputs=[w, smoke, self.dx, dt, q.radius * (0.45 + 0.3 * (1.0 - left)),
                                                max(3 * self.dx, 0.8), q.steam_speed * left ** 0.6, q.steam, s.seed])

        p, pv, tau, birth, alive = (wp.from_torch(a, dtype=d) for a, d in (
            (self.pos, wp.vec3), (self.vel, wp.vec3), (self.tau, wp.vec3), (self.birth, wp.float32), (self.alive, wp.float32)))
        self.t += dt
        wp.launch(carry, len(self.birth), inputs=[p, pv, tau, birth, alive, u, v, w, self.t, dt, self.dx, q.break_up,
                                                  q.resplash, q.spread, int(self.t * 1.0e4) + s.seed])

        grids = [torch.zeros(self.shape, device=self.dev) for _ in range(4)]
        self.f["dust"].zero_()
        wp.launch(deposit, len(self.birth), inputs=[p, pv, tau, birth, alive, self.mass, self.t, self.dx,
                                                    *(self.wp3(a) for a in grids), self.wp3(self.f["dust"])])
        wp.launch(drag, self.shape, inputs=[u, v, w, *(self.wp3(a) for a in grids), dt])
        del grids

        # Confinement alone: the weight is in the parcels, and nothing here is hot.
        total = self.wp3(self.tmp[1])
        torch.add(self.f["smoke"], self.f["dust"], out=self.tmp[1])
        wp.launch(curl, self.shape, inputs=[u, v, w, self.c])
        wp.launch(push, self.shape, inputs=[u, v, w, heat, total, self.c, dt, s.confine, 0.0])
        wp.launch(thin, self.shape, inputs=[smoke, dt, q.steam_life, 1.0])
        self.pressure()
        return dt
