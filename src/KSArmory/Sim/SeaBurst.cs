namespace KSArmory;

/// <summary>
/// A nuclear burst under water: how big its column and surge stand, the waves it raises, and what of it
/// reaches the air. From Glasstone and Dolan (1977), chapters II and VI, and the two tests its films are of:
/// Crossroads Baker, 23 kt at 27 m in 60 m of water, and Hardtack Wahoo, 9 kt at 150 m.
/// </summary>
/// <param name="Kilotons">The yield.</param>
/// <param name="Depth">How far under the surface it went off (m).</param>
/// <param name="WaterDepth">How deep the sea is there (m).</param>
/// <param name="Gravity">The body's pull there (m/s²).</param>
public readonly record struct SeaBurst(double Kilotons, double Depth, double WaterDepth, double Gravity)
{
    /// <summary>A film's own unit of length (m): <c>tools/burstsim/water.py</c> works in hundreds of metres.</summary>
    public const double FilmMetres = 100.0;

    // Depths over the cube root of the yield, m/kt^(1/3). Shallower than the first the fireball breaks the
    // surface at once and makes the cloud of a surface burst; past the second the gas has cooled before it
    // arrives, which throws up a dome and plumes in place of a hollow column.
    private const double LeastScaled = 4.0;
    private const double DomeScaled = 45.7;

    private const double ShallowKt = 23.0;
    private const double ShallowScaled = 11.0;
    private const double DeepKt = 9.0;
    private const double DeepScaled = 72.0;

    // The published wavelengths go as this power of the yield, near the fourth root a bubble held in by
    // gravity follows, and columns and surges are taken to go with them.
    private const double LengthPower = 0.288;

    private double Cube => Math.Cbrt(Math.Max(Kilotons, 1.0e-9));

    /// <summary>The depth over the cube root of the yield (m/kt^(1/3)), which is what its look goes by.</summary>
    public double ScaledDepth => Math.Max(Depth, 0.0) / Cube;

    /// <summary>How deep a burst has to be before it is one of these rather than a surface burst (m).</summary>
    public static double LeastDepth(double kilotons) => LeastScaled * Math.Cbrt(Math.Max(kilotons, 0.0));

    /// <summary>How far across the bubble of gas swells before the sea closes on it (m).</summary>
    public static double BubbleMetres(double kilotons) => 78.0 * Math.Pow(Math.Max(kilotons, 0.0), 0.25);

    /// <summary>Whether it throws up a dome and plumes rather than a hollow column.</summary>
    public bool Domes => ScaledDepth >= DomeScaled;

    // Froude: a length here is the fourth root of energy over weight.
    private double Pull => Math.Max(Gravity, 1.0e-3) / Medium.StandardGravity;

    /// <summary>How many times larger than its film's own test it stands.</summary>
    public double Size => Math.Pow(Kilotons / (Domes ? DeepKt : ShallowKt), LengthPower) * Math.Pow(Pull, -0.25)
                          * (Domes
                                 ? Math.Min(Math.Pow(DeepScaled / ScaledDepth, 0.7), 1.3)
                                 : Math.Min(Math.Pow(ShallowScaled / Math.Max(ScaledDepth, 1.0e-6), 0.25), 1.0));

    /// <summary>How many times slower than its film's own test it goes: everything here falls.</summary>
    public double Slowness => Math.Sqrt(Size / Pull);

    /// <summary>How much of what it leaves radioactive comes down with the surge. The sea keeps the rest.</summary>
    public double FalloutShare => Domes ? 0.03 : 0.10;

    /// <summary>How high its column or plumes reach (m).</summary>
    public double TopMetres => (Domes ? 550.0 : 2300.0) * Size;

    /// <summary>How far its surge has rolled out by the time it slows (m).</summary>
    public double SurgeMetres => (Domes ? 1800.0 : 3100.0) * Size;

    /// <summary>
    /// How much of the yield goes into the air as blast. Fitted to three published depths: 35 ft/kt^(1/3),
    /// where the gas stops venting, 1/e; Baker's, less than half; and 150 ft/kt^(1/3), nothing to speak of.
    /// </summary>
    public double AirShare => Math.Exp(-ScaledDepth / 10.7);

    /// <summary>The wavelength of the largest waves (m).</summary>
    public double WaveLength => 308.0 * Math.Pow(Kilotons, LengthPower) * Math.Pow(Pull, -0.25);

    private double WaveNumber => Math.Tau / WaveLength;

    // How much the bottom is felt: 1 over deep water, falling to kd over shallow.
    private double Shoaling => Math.Tanh(WaveNumber * Math.Max(WaterDepth, 1.0));

    /// <summary>How fast a crest runs (m/s).</summary>
    public double CrestSpeed => Math.Sqrt(Gravity / WaveNumber * Shoaling);

    /// <summary>How fast the train of them runs (m/s): with the crests in shallow water, at half their speed over deep.</summary>
    public double GroupSpeed
    {
        get
        {
            double kd = 2.0 * WaveNumber * Math.Max(WaterDepth, 1.0);
            return 0.5 * CrestSpeed * (1.0 + (kd > 50.0 ? 0.0 : kd / Math.Sinh(kd)));
        }
    }

    /// <summary>
    /// Crest to trough times the distance (m²), which stays put as the ring spreads. The bottom limits it
    /// where the water is shallow, fitted there to Baker's measured waves, and past the deepest the deep-water
    /// law is given for they fall off with the depth of the burst.
    /// </summary>
    public double WaveHeightTimesRange
        => Math.Min(3763.0 * Math.Pow(Kilotons, 0.54), 65.5 * Math.Max(WaterDepth, 0.0) * Math.Pow(Kilotons, 0.25))
           * Math.Min(259.0 * Math.Pow(Kilotons, 0.25) / Math.Max(Depth, 1.0), 1.0);

    /// <summary>The highest a wave of this length stands before it breaks (m), crest to trough: Miche's limit.</summary>
    public double BreakingHeight => 0.142 * WaveLength * Shoaling;

    /// <summary>Crest to trough of the largest wave at a distance (m).</summary>
    public double WaveHeight(double range)
        => Math.Min(WaveHeightTimesRange / Math.Max(range, 1.0), BreakingHeight);

    // How far out the first crest starts.
    private double WaveStart => 0.08 * WaveLength;

    /// <summary>How far out the middle of the train is (m).</summary>
    public double TrainAt(double age) => WaveStart + (GroupSpeed * Math.Max(age, 0.0));

    /// <summary>
    /// How far the train reaches either side of its middle (m). A nuclear burst raises a broad band of
    /// wavelengths at once and the long ones outrun the short, so the packet stretches in step with how far
    /// it has run rather than with the root of its age: at 10 km out there are crests enough to count.
    /// </summary>
    public double TrainHalfWidth(double age)
        => (0.45 * WaveLength) + (Spreads * (TrainAt(age) - WaveStart));

    // How much of the distance run the packet stretches by. A first crest 10 km out then has about nine
    // behind it, which is what the Crossroads and Wigwam photographs show.
    private const double Spreads = 0.35;

    /// <summary>How far through the train's crests a place is (rad): zero on the first.</summary>
    public double WavePhase(double range, double age) => WaveNumber * (range - CrestAt(age));

    /// <summary>How long the waves are still worth drawing (s).</summary>
    public double WavesLast => 420.0 * Slowness;

    /// <summary>How much of them there is, from 0 to 1: they rise as the water heaves up, and are let go at the end.</summary>
    public double WavesRisen(double age)
        => Math.Clamp(age / (2.0 * Slowness), 0.0, 1.0) * Math.Clamp((WavesLast - age) / (0.2 * WavesLast), 0.0, 1.0);

    /// <summary>How long one of the largest waves takes to pass (s).</summary>
    public double WavePeriod => WaveLength / Math.Max(CrestSpeed, 1.0e-6);

    /// <summary>
    /// How far across the hole blown in the sea reaches (m): Crossroads Baker's stood about 600 m across,
    /// which is 0.4 of that burst's wavelength. The two are the same length because the hole is what sets
    /// the first wave.
    /// </summary>
    public double CraterRadius => 0.4 * WaveLength;

    /// <summary>
    /// How deep the hole stands at its middle (m). It is the trough the first crest came out of, so it is
    /// that crest's own height at the rim — which for Baker is 28.7 m, against 28 m measured 300 m out.
    /// </summary>
    public double CraterDepth => WaveHeight(CraterRadius);

    /// <summary>
    /// How much of the hole there is, from nothing up to one and back. The hole and the wave fall under the
    /// same gravity, so its life is a fixed share of a wave period whatever the yield or the body — which is
    /// also what lets <c>KSArmorySea.comp</c> read the clock off how far the first crest has run.
    /// </summary>
    public double CraterShows(double age)
    {
        double p = Math.Max(age, 0.0) / (DeepestAt * WavePeriod);
        return p <= 0.0 ? 0.0 : p * Math.Exp(1.0 - p);
    }

    // Wave periods to the hole's deepest. Baker's was open about ten seconds of a 32 s period.
    private const double DeepestAt = 0.12;

    /// <summary>
    /// The hole and the rim thrown out of it, as a share of <see cref="CraterDepth"/>: one deep at the middle,
    /// level at the rim radius, and standing 0.135 proud a root of two further out, where the water went.
    /// </summary>
    public static double Bowl(double overRadius)
    {
        double u = Math.Max(overRadius, 0.0);
        return ((u * u) - 1.0) * Math.Exp(-u * u);
    }

    /// <summary>How far out the hole still moves the sea (m): past this <see cref="Bowl"/> is under a part in 500.</summary>
    public double CraterReach => 2.6 * CraterRadius;

    /// <summary>How far out the first crest has got (m), which <see cref="WavePhase"/> is measured from.</summary>
    public double CrestAt(double age) => WaveStart + (CrestSpeed * Math.Max(age, 0.0));

    /// <summary>The wave number of the largest waves (rad/m).</summary>
    public double Waviness => WaveNumber;

    /// <summary>How far the shock has lifted the skin of the sea into spray (m): the white disc, gone in seconds.</summary>
    public double CrackMetres(double age)
    {
        double run = ShockMetresPerSecond * Math.Max(age, 0.0);
        return run <= Depth ? 0.0 : Math.Min(Math.Sqrt((run * run) - (Depth * Depth)), 0.4 * SurgeMetres);
    }

    /// <summary>How white that disc still is.</summary>
    public double CrackShows(double age) => Math.Exp(-Math.Max(age, 0.0) / (0.9 * Slowness));

    /// <summary>How far out the water the column fell back into is boiled white (m).</summary>
    public double BoiledMetres(double age)
        => SurgeMetres * (0.15 + (0.35 * (1.0 - Math.Exp(-Math.Max(age, 0.0) / (40.0 * Slowness)))));

    /// <summary>How white it still is.</summary>
    public double BoiledShows(double age)
        => Math.Clamp(age / Slowness, 0.0, 1.0) * Math.Exp(-Math.Max(age, 0.0) / (220.0 * Slowness));

    // The cube root of the share that gets into the air, which its front and the mist behind it go by.
    private double AirCube => Math.Cbrt(Math.Max(Kilotons * AirShare, 0.0));

    /// <summary>How long the mist its front leaves in damp air lasts (s): Baker's hid the column for its first seconds.</summary>
    public double MistSeconds => 3.2 * AirCube;

    /// <summary>How far out that mist has reached (m), always inside the front it condenses behind.</summary>
    public double MistMetres(double age)
    {
        double most = 720.0 * Math.Max(AirCube, 1.0e-3);
        return most * (1.0 - Math.Exp(-600.0 * Math.Max(age, 0.0) / most));
    }

    /// <summary>
    /// The fireball's light coming up through the water, against a sunlit white of about three: seen for a few
    /// frames from Baker's depth, and from Wahoo's not at all.
    /// </summary>
    public double LightInWater(double age)
        => age < 0.0 ? 0.0 : 90.0 * Math.Exp(-ScaledDepth / 9.0) * Math.Exp(-age / (0.05 * Math.Sqrt(Cube)));

    /// <summary>
    /// How high the sea stands over its own level (m), a distance out and an age on: the hole the burst
    /// blows and closes, and the train of waves running out of it.
    /// <c>KSArmorySea.comp</c> draws the same expression.
    /// </summary>
    public double SurfaceAt(double range, double age)
    {
        if (!(age > 0.0) || age > WavesLast || !(range >= 0.0)) return 0.0;

        double hole = CraterDepth * CraterShows(age) * Bowl(range / Math.Max(CraterRadius, 1.0e-6));

        double off = (range - TrainAt(age)) / TrainHalfWidth(age);
        if (Math.Abs(off) > 3.0) return hole;

        return hole + (0.5 * WaveHeight(range) * Math.Exp(-off * off) * Peaked(WavePhase(range, age))
                       * WavesRisen(age));
    }

    /// <summary>One wave, two from trough to crest and level on average, narrower at the crest as one in shallow water is.</summary>
    public static double Peaked(double phase) => (Math.Exp(2.0 * (Math.Cos(phase) - 1.0)) - 0.3085) * 2.037;

    /// <summary>
    /// The shock in the water at a distance (Pa). Cole's law for TNT, taken to just over half the yield, which
    /// comes within 4% of both published figures: 18.6 MPa at 914 m from 100 kt, 3.2 MPa at 3,660 m from 50 kt.
    /// </summary>
    public static double ShockPascals(double kilotons, double range)
        => 52.4e6 * Math.Pow(Math.Cbrt(Math.Max(kilotons, 0.0) * 1.0e6 * 0.54) / Math.Max(range, 1.0), 1.13);

    /// <summary>
    /// What a charge has to be multiplied by for <see cref="BlastDamage.PressureRatio"/> to be that shock over what
    /// a part can take. The law goes as the cube of the distance and the shock does not, so it grows with it.
    /// </summary>
    public double ShockGain(double chargeKg, double range)
    {
        double reach = range / Math.Max(Warhead.LethalRadius(chargeKg), 1.0e-3);
        return ShockPascals(Kilotons, range) / BlastDamage.ReferencePascals * reach * reach * reach;
    }

    /// <summary>How fast that shock runs (m/s).</summary>
    public const double ShockMetresPerSecond = 1500.0;
}
