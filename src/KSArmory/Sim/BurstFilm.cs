using System.Buffers.Binary;
using System.IO.Compression;

namespace KSArmory;

/// <summary>
/// A burst simulated ahead of time by <c>tools/burstsim</c>: keyframes of a volume, and the laws that say
/// which one a real burst is at and how many metres across it is drawn.
/// </summary>
public sealed class BurstFilm
{
    /// <summary>
    /// One keyframe. Lengths are in fireball radii and <paramref name="T"/> in the time a fireball takes to
    /// fall its own radius, both the solver's: <paramref name="Half"/> and <paramref name="High"/> are the
    /// baked box, <paramref name="Top"/> and <paramref name="Out"/> the cloud in it, and
    /// <paramref name="Under"/> the cap's underside.
    /// </summary>
    public readonly record struct Key(double T, double Half, double High, double Top, double Out, double Under);

    /// <summary>
    /// What a burst looks like now: the two keyframes it is between, how far into them, and the box in metres.
    /// </summary>
    /// <param name="LogStep">The log time between the two keyframes, which the baked drift is a rate over.</param>
    /// <param name="LogTime">The film's log time, which the detail is carried along the drift by.</param>
    /// <param name="MiddleMetres">The middle of the cap, where the fire is.</param>
    /// <param name="Seat">The height in the film (a share of the box) under which it is stretched to reach the ground.</param>
    /// <param name="SeatMetres">How high that is drawn.</param>
    public readonly record struct Frame(int From, int To, double Share, double LogStep, double LogTime, double FilmTime,
                                        double HalfMetres, double HighMetres, double TopMetres, double OutMetres,
                                        double MiddleMetres, double Seat, double SeatMetres);

    /// <summary>Keyframes side by side in one volume, <see cref="Across"/> to a row.</summary>
    public const int Across = 8;

    /// <summary>The baked drift's range either way, in box half-widths a unit of log time.</summary>
    public const double DriftRange = 2.0;

    /// <summary>How far empty space is baked out to, in cells of the drift, which are four of the density's.</summary>
    public const double ClearCells = 16.0;

    /// <summary>The film time at which the cloud has stopped climbing. Past it the film slows, and only ages.</summary>
    public const double StandsAt = 53.0;

    private const uint Magic = 0x4642534B; // "KSBF"
    private const int Version = 1;

    private readonly Key[] _keys;

    private BurstFilm(Key[] keys, int width, int height, int depth)
    {
        _keys = keys;
        Width = width;
        Height = height;
        Depth = depth;
    }

    public ReadOnlySpan<Key> Keys => _keys;

    /// <summary>One keyframe's density in cells.</summary>
    public int Width { get; }
    public int Height { get; }
    public int Depth { get; }

    /// <summary>
    /// Reads one, with its volumes unpacked into <paramref name="body"/>: density, then soil and heat, sky and
    /// glow at half the size, then the drift at a quarter. A film of water has no soil and heat. Throws <see cref="InvalidDataException"/> on
    /// anything else.
    /// </summary>
    public static BurstFilm Read(ReadOnlySpan<byte> file, out byte[] body)
    {
        if (file.Length < 28 || BinaryPrimitives.ReadUInt32LittleEndian(file) != Magic)
            throw new InvalidDataException("not a burst film");
        if (BinaryPrimitives.ReadInt32LittleEndian(file[4..]) != Version)
            throw new InvalidDataException("a burst film of another version");

        int count = BinaryPrimitives.ReadInt32LittleEndian(file[8..]);
        int width = BinaryPrimitives.ReadInt32LittleEndian(file[12..]);
        int height = BinaryPrimitives.ReadInt32LittleEndian(file[16..]);
        int depth = BinaryPrimitives.ReadInt32LittleEndian(file[20..]);
        if (count is < 0 or > 256 || width is < 8 or > 1024 || height is < 8 or > 1024 || depth is < 8 or > 1024)
            throw new InvalidDataException("a burst film of no sane size");

        int at = 28;
        if (file.Length < at + (count * 24) + 8) throw new InvalidDataException("a burst film cut short");

        Key[] keys = new Key[count];
        for (int i = 0; i < count; i++, at += 24)
        {
            ReadOnlySpan<byte> k = file[at..];
            keys[i] = new Key(F(k, 0), F(k, 1), F(k, 2), F(k, 3), F(k, 4), F(k, 5));
        }

        int length = BinaryPrimitives.ReadInt32LittleEndian(file[at..]);
        int packed = BinaryPrimitives.ReadInt32LittleEndian(file[(at + 4)..]);
        at += 8;
        if (length <= 0 || packed <= 0 || file.Length < at + packed) throw new InvalidDataException("a burst film cut short");

        body = new byte[length];
        if (!BrotliDecoder.TryDecompress(file.Slice(at, packed), body, out int written) || written != length)
            throw new InvalidDataException("a burst film that does not unpack");

        return new BurstFilm(keys, width, height, depth);

        static double F(ReadOnlySpan<byte> k, int i) => BinaryPrimitives.ReadSingleLittleEndian(k[(i * 4)..]);
    }

    /// <summary>The seconds a unit of film time lasts, for a yield under a pull.</summary>
    /// <remarks>
    /// A fireball's own time is the root of its radius over gravity: 3 s at a kiloton and 12 at a megaton. Run
    /// at that a megaton takes ten minutes to stand, so it is shortened, less for a small burst than a big one.
    /// Everything in it rises or falls, so a weaker pull slows the lot by the root of the ratio, as
    /// <see cref="SeaBurst.Slowness"/> does. What is still Earth's is how high the cloud is drawn to stand.
    /// </remarks>
    public static double UnitSeconds(double yieldKt, double gravity)
        => 1.3 * Math.Pow(Math.Max(yieldKt, 1.0e-6), 0.13)
           * Math.Sqrt(Medium.StandardGravity / Math.Max(gravity, 1.0e-3));

    /// <summary>The seconds in which a burst's cloud climbs to its standing height.</summary>
    public static double StandsSeconds(double yieldKt, double gravity) => StandsAt * UnitSeconds(yieldKt, gravity);

    /// <summary>
    /// How long a burst on land is drawn for (s): its climb and a stand of its own, both on the film's clock.
    /// A flat count of seconds instead left a third of a kiloton standing for eight minutes having risen in
    /// one, and is what <see cref="MushroomCloud.LifeSeconds"/> still is for the march that stands in.
    /// </summary>
    public static double Lasts(double yieldKt, double gravity) => LifeInClimbs * StandsSeconds(yieldKt, gravity);

    /// <summary>How much of one is left, from 1 to 0: it thins as it stands, then disperses over its last part.</summary>
    public static double Fade(double yieldKt, double gravity, double age)
    {
        double stands = StandsSeconds(yieldKt, gravity);
        double life = LifeInClimbs * stands;
        double t = Math.Clamp((Math.Max(age, 0.0) - stands) / Math.Max(life - stands, 1.0e-6), 0.0, 1.0);

        // Squared at the end so it thins slowly and then goes, which is how a cloud disperses rather than
        // how a light switches off. The same shape MushroomCloud.Fade has on its own clock.
        double leaves = Math.Clamp((life - Math.Max(age, 0.0)) / (DispersesOverClimbs * stands), 0.0, 1.0);
        return (1.0 - (Thinning * t * (2.0 - t))) * leaves * leaves;
    }

    // How many climbs the whole life is and how much of one it disperses over, and how far it thins before
    // that. Five and a half puts 20 kt at the 559 s the march draws its own cloud for.
    private const double LifeInClimbs = 5.5;
    private const double DispersesOverClimbs = 0.6;
    private const double Thinning = 0.15;

    /// <summary>How far through the film a burst is, <paramref name="age"/> seconds after it went off.</summary>
    public double TimeAt(double yieldKt, double age, double gravity)
    {
        double t = Math.Max(age, 0.0) / UnitSeconds(yieldKt, gravity);
        double left = _keys[^1].T - StandsAt;
        if (t <= StandsAt || left <= 0.0) return Math.Min(t, _keys[^1].T);

        return StandsAt + (left * (1.0 - Math.Exp(-(t - StandsAt) / left)));
    }

    /// <summary>Which keyframes a burst is between and how many metres across they are drawn.</summary>
    public Frame At(double yieldKt, double age, double burstHeight, double airRatio, double gravity)
    {
        double t = TimeAt(yieldKt, age, gravity);

        int from = 0;
        while (from < _keys.Length - 2 && _keys[from + 1].T <= t) from++;
        Key a = _keys[from];
        Key b = _keys[from + 1];

        // In log time, which is what the keyframes are spaced in and the drift is a rate over.
        double share = Smoothed(from, Math.Clamp((Log(t) - Log(a.T)) / (Log(b.T) - Log(a.T)), 0.0, 1.0));
        double half = Between(a.Half, b.Half, share);
        double high = Between(a.High, b.High, share);
        double top = Between(a.Top, b.Top, share);
        double across = Between(a.Out, b.Out, share);
        double under = Between(a.Under, b.Under, share);

        double ball = BallMetres(yieldKt, age, burstHeight, airRatio);
        double hob = Math.Max(double.IsFinite(burstHeight) ? burstHeight : 0.0, 0.0);
        double law = MushroomCloud.DrawnStandingTop(yieldKt);
        double stands = hob + (law * Math.Max(1.0 - (hob / law), MushroomCloud.MinClimbShare));

        // From a fireball's own size to the size the measured cloud stands at, eased over the climb.
        double risen = Math.Clamp(Log(t) / Log(StandsAt), 0.0, 1.0);
        double standing = TopWhenStanding();
        double scale = ball * Math.Pow(law / standing / ball, risen);

        // Past standing the film's cloud creeps on up; the real one has stopped.
        double lofts = t > StandsAt ? standing / top : 1.0;

        // The stratosphere flattens a big one, and the height it does not make goes into width.
        double squash = MushroomCloud.CapSquash(MushroomCloud.DrawnCloudTop(yieldKt), yieldKt);
        double spread = Math.Pow(Math.Min(1.0 / Math.Sqrt(squash), 1.8), risen);

        double topMetres = scale * top * lofts;
        double seat = 0.0;
        double seatMetres = 0.0;
        double stretch = scale * lofts;

        // A ball that went off higher than the film's starts where it did and ends where a cloud of that height
        // stands; only what is under it is stretched or squeezed to reach the ground.
        double born = BallCentre() * ball;
        if (hob > born || born > ball)
        {
            double started = hob + ((_keys[0].Top - BallCentre()) * ball);
            double least = scale * _keys[0].Top;
            double climbed = ((scale * top * lofts) - least) / Math.Max(law - least, 1.0);
            topMetres = started + ((Math.Max(stands, started) - started) * Math.Clamp(climbed, 0.0, 1.0));
            topMetres = Math.Max(topMetres, stretch * (top - under) * 1.02);
            seat = under / high;
            seatMetres = topMetres - (stretch * (top - under));
        }

        return new Frame(from, from + 1, share, Log(b.T) - Log(a.T), Log(t), t,
                         half * scale * spread, (seat > 0.0 ? seatMetres + ((high - under) * stretch) : high * stretch),
                         topMetres, across * scale * spread, topMetres - (0.5 * stretch * (top - under)), seat, seatMetres);
    }

    /// <summary>
    /// Which keyframes a burst under water is between and how large they are drawn. A water film's times are
    /// seconds and its lengths <see cref="SeaBurst.FilmMetres"/>, both its own test's.
    /// </summary>
    public Frame At(in SeaBurst sea, double age)
    {
        double ends = _keys[^1].T;
        double t = Math.Max(age, 0.0) / sea.Slowness;
        double held = Math.Min(t, ends);

        int from = 0;
        while (from < _keys.Length - 2 && _keys[from + 1].T <= held) from++;
        Key a = _keys[from];
        Key b = _keys[from + 1];
        double share = Smoothed(from, Math.Clamp((Log(held) - Log(a.T)) / (Log(b.T) - Log(a.T)), 0.0, 1.0));

        // Before the first keyframe the dome is still coming up from the sea.
        double up = sea.Size * SeaBurst.FilmMetres * Math.Clamp(Math.Pow(t / Math.Max(_keys[0].T, 1.0e-6), 0.6), 0.02, 1.0);

        // Past the last the surge runs on outwards, slowing, and settles.
        double on = Math.Max(t / ends, 1.0);
        double across = sea.Size * SeaBurst.FilmMetres * Math.Pow(on, 0.25) * (sea.Domes ? 1.0 : ShallowWidth);
        up *= Math.Pow(on, -0.15);

        double top = Between(a.Top, b.Top, share) * up;
        return new Frame(from, from + 1, share, Log(b.T) - Log(a.T), Log(t), t,
                         Between(a.Half, b.Half, share) * across, Between(a.High, b.High, share) * up,
                         top, Between(a.Out, b.Out, share) * across, 0.5 * top, 0.0, 0.0);
    }

    // A curve through the keys' heights rather than a straight line between two of them: log-spaced keys and a
    // decelerating cloud step the climb rate at every key, 42.5% of it in one frame on the shallow film. A share
    // and not a height, because the shader mixes the two keyframe volumes by this same number. See
    // docs/BURST-FILMS.md.
    private double Smoothed(int from, double linear)
    {
        double a = _keys[from].Top;
        double b = _keys[from + 1].Top;
        double span = b - a;
        if (Math.Abs(span) < 1.0e-9) return linear;

        double logA = Log(_keys[from].T);
        double logB = Log(_keys[from + 1].T);
        bool hasBefore = from > 0;
        bool hasAfter = from + 2 < _keys.Length;

        double smooth = Monotone(hasBefore ? _keys[from - 1].Top : a, a, b, hasAfter ? _keys[from + 2].Top : b,
                                 hasBefore ? logA - Log(_keys[from - 1].T) : 0.0, logB - logA,
                                 hasAfter ? Log(_keys[from + 2].T) - logB : 0.0, linear);

        return Math.Clamp((smooth - a) / span, 0.0, 1.0);
    }

    // Fritsch-Carlson: the keys either side set the slope, held inside a circle of radius three about the
    // secant, which is what stops a cubic through rising keys from dipping between two of them.
    private static double Monotone(double before, double a, double b, double after,
                                   double spanBefore, double span, double spanAfter, double share)
    {
        double secant = (b - a) / span;
        double toA = spanBefore > 0.0 ? (a - before) / spanBefore : secant;
        double fromB = spanAfter > 0.0 ? (after - b) / spanAfter : secant;

        double slopeA = toA * secant <= 0.0 ? 0.0 : (toA + secant) / 2.0;
        double slopeB = secant * fromB <= 0.0 ? 0.0 : (secant + fromB) / 2.0;

        if (secant == 0.0)
        {
            slopeA = 0.0;
            slopeB = 0.0;
        }
        else
        {
            double overA = slopeA / secant;
            double overB = slopeB / secant;
            double over = (overA * overA) + (overB * overB);
            if (over > 9.0)
            {
                double hold = 3.0 / Math.Sqrt(over);
                slopeA = hold * overA * secant;
                slopeB = hold * overB * secant;
            }
        }

        double squared = share * share;
        double cubed = squared * share;
        return (((2.0 * cubed) - (3.0 * squared) + 1.0) * a)
               + ((cubed - (2.0 * squared) + share) * span * slopeA)
               + (((-2.0 * cubed) + (3.0 * squared)) * b)
               + ((cubed - squared) * span * slopeB);
    }

    /// <summary>How long a burst under water is drawn for (s): its film, and as long again to thin away.</summary>
    public static double LastsAtSea(in SeaBurst sea) => 2.0 * SeaFilmSeconds * sea.Slowness;

    /// <summary>How much of one is left, from 1 to 0.</summary>
    public static double FadeAtSea(in SeaBurst sea, double age)
    {
        double left = 2.0 - (Math.Max(age, 0.0) / (SeaFilmSeconds * sea.Slowness));
        return Math.Clamp(left / 0.9, 0.0, 1.0);
    }

    private const double SeaFilmSeconds = 150.0;

    // The shallow film's column and surge are both this much too wide against Baker's: 610 m and, at four minutes,
    // 5.6 km across.
    private const double ShallowWidth = 0.8;

    // How high in the film the ball is born.
    private double BallCentre() => _keys[0].Top - _keys[0].Out;

    private double TopWhenStanding()
    {
        for (int i = 1; i < _keys.Length; i++)
        {
            if (_keys[i].T < StandsAt) continue;
            double share = (StandsAt - _keys[i - 1].T) / (_keys[i].T - _keys[i - 1].T);
            return Between(_keys[i - 1].Top, _keys[i].Top, share);
        }

        return _keys[^1].Top;
    }

    /// <summary>The fireball's radius (m), grown from nothing over the first instants.</summary>
    public static double BallMetres(double yieldKt, double age, double burstHeight, double airRatio)
    {
        double full = MushroomCloud.PeakFireballRadius(yieldKt, burstHeight, airRatio);
        double grown = Math.Clamp(age / Math.Max(MushroomCloud.GrowthSeconds(yieldKt, airRatio), 1.0e-3), 0.0, 1.0);
        return full * Math.Max(Math.Pow(grown, 0.4), 0.05);
    }

    /// <summary>
    /// The hottest gas (K). Fitted by eye to test films rather than to a law: white for the first two units of
    /// film time, orange to about five, and dark by ten.
    /// </summary>
    public static double Kelvin(double filmTime) => 700.0 + (5200.0 / (1.0 + Math.Pow(Math.Max(filmTime, 0.0) / 1.9, 1.05)));

    /// <summary>How much of the fire still shows through the smoke closing over it, from 1 towards 0.</summary>
    public static double FireShows(double filmTime) => 1.0 / (1.0 + Math.Pow(Math.Max(filmTime, 0.0) / 3.2, 3.0));

    /// <summary>
    /// How far the water in the cloud has condensed, from 0 to 1: a cap starts the colour of its own fumes and
    /// whitens as it climbs into the cold, and in dry air it hardly does.
    /// </summary>
    public static double Condensed(double filmTime, double dryness)
        => Math.Clamp((filmTime - 6.0) / 60.0, 0.0, 1.0) * (1.0 - (0.75 * Math.Clamp(dryness, 0.0, 1.0)));

    private static double Log(double t) => Math.Log(1.0 + Math.Max(t, 0.0));

    private static double Between(double a, double b, double share) => a + ((b - a) * share);
}
