// The baked burst as a volume: where a point of the world is in the film, and how much cloud is there.
//
// Shared by the two shaders that march it, KSArmoryBurstShade.comp and KSArmoryBurst.comp. The includer
// declares the film's samplers and the buffer; Ksa/BurstVolumes.cs fills the buffer and tools/burstsim
// bakes what is sampled.

// One burst, std430: Ksa/BurstVolumes.cs's BurstData, field for field.
struct Burst
{
    vec4 Centre;    // the ground under it, camera-relative metres; one over the planet's diameter
    vec4 Up;        // which way is up; which film, 0 on the ground and 1 in the air
    vec4 East;      // the film's x, level; the box's half width (m)
    vec4 North;     // the film's y, level; the box's height (m)
    vec4 Sun;       // towards the sun in the film's axes; the slot in the shade volume
    vec4 Keys;      // the two keyframes, how far between them, and the log time from one to the other
    vec4 Seat;      // where the film is stretched to reach the ground: share of the box, metres; the wind's lean (m)
    vec4 Fire;      // hottest gas (K), gain on its light, extinction (1/m), how far the cap has condensed
                    // -- under water the mist behind the front: how far out it is (m), how far through its life;
                    // and last the fireball's light in the water
    vec4 Look;      // the cloud's top (m), its radius (m), how much of it is drawn, how much dust it raised
    vec4 Drift;     // the film's log time, on land 0 or on the sea 1 or under it 2, the box's half width over its height, how worn away it is
    vec4 Dust;      // the blast front (m), the burst's age (s), how far out the wind can lift the ground (m), and
                    // how fast sound goes in the air it went off in (m/s); all zero where nothing can be lifted
};

// Whether this is a burst under water: a film of spray alone, with no soil and no fire in it.
bool IsSpray(Burst b) { return b.Drift.y > 1.5; }

const float FilmsAcross = 8.0;
const float FilmsDown = 4.0;
const float DriftRange = 2.0;
const float ClearCells = 16.0;

// Detail lumps across half the box, and how long a lump is carried by the drift before a fresh one takes over.
const float LumpsAcross = 2.3;
const float CarriedFor = 0.22;

// How fast a surge's billows go out, as a share of how far out they are for each unit of log time.
const float SurgeSpread = 0.6;

// A point in the film's own axes, metres from the ground under the burst.
vec3 ToLocal(Burst b, vec3 world)
{
    vec3 q = world - b.Centre.xyz;
    vec3 p = vec3(dot(q, b.East.xyz), dot(q, b.North.xyz), dot(q, b.Up.xyz));
    p.z += dot(p.xy, p.xy) * b.Centre.w;
    return p;
}

// Where in the box a local point is, from 0 to 1 each way.
vec3 ToBox(Burst b, vec3 p)
{
    float up = clamp(p.z / b.Look.x, 0.0, 1.5);
    p.xy -= b.Seat.zw * (up * sqrt(up));

    float z = p.z < b.Seat.y
                  ? p.z / max(b.Seat.y, 1.0) * b.Seat.x
                  : b.Seat.x + (p.z - b.Seat.y) / max(b.North.w - b.Seat.y, 1.0) * (1.0 - b.Seat.x);

    return vec3(p.xy / (2.0 * b.East.w) + 0.5, z);
}

// Where in the side-by-side keyframes a point of one is, held half a cell inside it.
vec3 InFilm(vec3 q, float key, vec3 cells)
{
    vec3 c = clamp(q, 0.5 / cells, 1.0 - 0.5 / cells);
    return vec3((c.xy + vec2(mod(key, FilmsAcross), floor(key / FilmsAcross))) / vec2(FilmsAcross, FilmsDown), c.z);
}

const vec3 FullCells = vec3(128.0, 128.0, 144.0);

// Where in its cell a march reads the density, moved about from pixel to pixel and frame to frame. Averaged by
// the history that is a smooth filter; read dead straight, the cells show as contour lines on every lump.
vec3 withinCell = vec3(0.0);

float FilmDensity(Burst b, vec3 q, float key)
{
    vec3 at = InFilm(q + withinCell / FullCells, key, FullCells);
    return b.Up.w < 0.5 ? textureLod(groundDensity, at, 0.0).r : textureLod(airDensity, at, 0.0).r;
}

vec4 FilmDrift(Burst b, vec3 q, float key)
{
    vec3 at = InFilm(q, key, FullCells * 0.25);
    return b.Up.w < 0.5 ? textureLod(groundDrift, at, 0.0) : textureLod(airDrift, at, 0.0);
}

// The drift here, as box shares a unit of log time, and in w how many metres round here are empty.
vec4 DriftAt(Burst b, vec3 q)
{
    vec4 one = FilmDrift(b, q, b.Keys.x);
    vec4 two = FilmDrift(b, q, b.Keys.y);
    vec3 rate = mix(one.xyz, two.xyz, b.Keys.z) * DriftRange * vec3(0.5, 0.5, b.Drift.z);

    float cell = min(2.0 * b.East.w / (FullCells.x * 0.25), b.North.w / (FullCells.z * 0.25));
    return vec4(rate, min(one.w, two.w) * ClearCells * cell);
}

// How much cloud the film has here, each keyframe looked up where the drift took it from or takes it to.
float Held(Burst b, vec3 q, vec3 rate)
{
    float one = FilmDensity(b, q - rate * (b.Keys.z * b.Keys.w), b.Keys.x);
    float two = FilmDensity(b, q + rate * ((1.0 - b.Keys.z) * b.Keys.w), b.Keys.y);
    return mix(one, two, b.Keys.z);
}

// The detail volume repeats over all but its last cell, which is the first again: the sampler clamps.
float Lumps(vec3 p)
{
    return textureLod(detail, (fract(p) * 127.0 + 0.5) / 128.0, 0.0).r;
}

// Lumps carried along by the drift. Two sets, each starting afresh while the other is at its strongest, so
// neither is ever pulled far out of shape and the swap is never seen.
float Carried(vec3 p, vec3 rate, float logTime, float finer, float fine)
{
    float turn = logTime / CarriedFor;
    float n = 0.0;
    float weights = 0.0;
    for (int i = 0; i < 2; i++)
    {
        float phase = turn + 0.5 * float(i);
        float into = fract(phase);
        float weight = 1.0 - abs(2.0 * into - 1.0);
        vec3 at = p - rate * ((into - 0.5) * CarriedFor) + fract(floor(phase) * vec3(0.37, 0.61, 0.83) + 0.29 * float(i));

        float here = Lumps(at);
        if (fine > 0.0) here = mix(here, Lumps(at * finer + vec3(0.7, 0.3, 0.9)), 0.34 * fine);
        n += weight * (here - 0.5);
        weights += weight * weight;
    }

    // Two unrelated sets averaged are flatter than either; put the contrast back.
    return clamp(0.5 + n / sqrt(max(weights, 1.0e-4)), 0.0, 1.0);
}

// How much cloud is at a point of the box, from 0 to 1: the film, carved by detail finer than its cells.
//
// Large lumps decide where small ones grow, so the skin breaks up unevenly rather than all over alike. Dust
// lying on the ground is left soft, and a surge of mist is not.
float Body(Burst b, vec3 q, vec3 rate, float fine)
{
    if (any(lessThan(q, vec3(0.0))) || any(greaterThan(q, vec3(1.0)))) return 0.0;

    float d = Held(b, q, rate);
    if (d < 0.02) return 0.0;

    // The neck of the stem is thinned by its own stretching, and would be carved right through.
    float column = 1.0 - smoothstep(0.10, 0.34, length(q.xy - 0.5) * 2.0);
    d = mix(d, 1.0 - (1.0 - d) * (1.0 - d), 0.8 * column);

    vec3 metric = vec3(2.0, 2.0, 1.0 / b.Drift.z);
    vec3 p = q * metric * LumpsAcross;
    // Held short, or where the drift changes over a few cells it squeezes the lumps into ribs.
    vec3 carry = rate * metric * LumpsAcross;
    carry /= 1.0 + length(carry) * CarriedFor * (IsSpray(b) ? 7.0 : 2.5);

    float big = Lumps(p * 0.45 + vec3(0.13, 0.57, 0.31));
    p += vec3(big, 0.7 - big, 0.5 * big) * 0.10;
    float n = Carried(p, carry, b.Drift.x, 3.7, fine);

    // A surge is a tenth as high as it is wide, and its billows are its height's. They spread evenly from the
    // middle rather than by the drift, whose change across the front squeezes them into rings.
    if (IsSpray(b) && q.z < 0.24)
    {
        vec3 along = vec3(q.xy - 0.5, 0.0) * metric * (LumpsAcross * SurgeSpread);
        float billow = Carried(p * 2.2 + 0.41, along * 2.2, b.Drift.x, 2.9, 0.6 * fine);
        n = mix(billow, n, smoothstep(0.12, 0.24, q.z));
    }

    float low = IsSpray(b) ? 0.0 : 1.0 - smoothstep(0.02, 0.10, q.z);
    d -= (0.62 + 0.5 * b.Drift.w) * (0.45 + 0.9 * big) * n * (1.0 - 0.75 * d) * (1.0 - 0.5 * low);
    return smoothstep(0.10, 0.24 + 0.5 * low, d - 0.25 * b.Drift.w);
}

// Where a ray enters and leaves the box, in local metres, widened for the lean.
vec2 BoxSpan(Burst b, vec3 from, vec3 dir)
{
    vec3 lo = vec3(vec2(-b.East.w) + min(b.Seat.zw * 1.6, vec2(0.0)), 0.0);
    vec3 hi = vec3(vec2(b.East.w) + max(b.Seat.zw * 1.6, vec2(0.0)), b.North.w);
    vec3 inv = 1.0 / mix(dir, vec3(1.0e-6), lessThan(abs(dir), vec3(1.0e-6)));
    vec3 one = (lo - from) * inv;
    vec3 two = (hi - from) * inv;
    vec3 near = min(one, two);
    vec3 far = max(one, two);
    return vec2(max(max(near.x, near.y), near.z), min(min(far.x, far.y), far.z));
}
