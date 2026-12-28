using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// The mushroom clouds standing in the world, and what draws them.
///
/// <para>This holds where each one is and how old it is; <see cref="MushroomCloud"/> says what
/// shape that age makes, and <see cref="CloudPass"/> raymarches it. This class draws only the
/// fireball's light.</para>
///
/// <para><b>Everything is body-fixed.</b> The burst is converted to the body's rotating frame once,
/// and every position after that is an offset in it — so the cloud stands over the ground it was
/// made on, through the planet's spin and its 29.8 km/s around the star.</para>
///
/// <para>Advanced on <b>simulated</b> time. A cloud is a thing in the world rather than a viewing
/// duration, so it freezes with a pause and slows with the panel's slow-motion.</para>
/// </summary>
internal static class NuclearClouds
{
    private sealed class Cloud
    {
        public required Celestial Body;
        public required double3 BurstCcf;
        public required double3 Up;
        public double ChargeKg;

        // How far over the ground it went off, below zero under water. The cloud stands on the ground or
        // the sea's surface, which is where every height in its shape is measured from.
        public double Height;
        public double3 GroundCcf => BurstCcf - (Up * Height);

        // The air at the burst against sea level: a ball of debris rather than a mushroom under
        // MushroomCloud.ThinAirRatioFor, and a bigger fireball the thinner it is.
        public double AirRatio = 1.0;

        // The scale height of the air it went off in (m), which is what that threshold goes by: a body whose
        // air thins more slowly than Earth's stands a mushroom in thinner air.
        public double ScaleHeightMetres = MushroomCloud.ReferenceScaleHeightMetres;

        // The air at the burst and its body's speed of sound, which its blast front runs in.
        public AmbientAir BurstAir = AmbientAir.SeaLevel;
        public double SoundMetresPerSecond = BlastWave.SoundMetresPerSecond;
        public BlastFront Front => BlastFront.For(AirChargeKg, BurstAir, SoundMetresPerSecond, Math.Max(Height, 0.0));

        // How deep the sea is under a burst below its surface. Zero for any other.
        public double WaterDepth;

        // The pull where it went off, which the film's clock and a sea burst's whole scale run on.
        public double Gravity = Medium.StandardGravity;
        public SeaBurst? Sea => WaterDepth > 0.0
                                    ? new SeaBurst(MushroomCloud.KilotonsFor(ChargeKg), -Height, WaterDepth, Gravity)
                                    : null;
        public double AirChargeKg => ChargeKg * (Sea?.AirShare ?? 1.0);

        // How dry the air it went off in is for condensation (BurstRegime.Dryness).
        public double Dryness;
        public double Kilotons => MushroomCloud.KilotonsFor(ChargeKg);
        public MushroomCloud.Shape ShapeAt(double age)
            => MushroomCloud.At(ChargeKg, age, Math.Max(Height, 0.0), AirRatio, Front, ScaleHeightMetres);
        public MushroomCloud.Shape Shape => ShapeAt(Age);

        // Whether the film is what draws it, which decides whose clock its life and its fading run on.
        public bool FromFilm => Sea is null && !MushroomCloud.IsThin(AirRatio, ScaleHeightMetres) && BurstVolumes.Ready;

        // How much of what is actually drawn is left, and whether it has gone. The film's own clock where it
        // plays -- its climb and a stand on top of it, both scaled by yield -- and the march's flat 537 s
        // where the march stands in for it.
        public double Fade => Sea is { } sea ? BurstFilm.FadeAtSea(sea, Age)
                              : FromFilm ? BurstFilm.Fade(Kilotons, Gravity, Age)
                              : Shape.Fade;

        public bool Over => Sea is { } ending ? Age > Math.Max(BurstFilm.LastsAtSea(ending), ending.WavesLast)
                            : FromFilm ? Age > BurstFilm.Lasts(Kilotons, Gravity)
                            : Age > 0.0 && Shape.Spent;

        // Which way this one leans, fixed per cloud so the column does not wander.
        public required double3 Downwind;

        // Lifted off the sea rather than the ground, so the column is spray rather than dirt.
        public bool Water;

        public double Age;

        // Which cloud this is, across frames: an index moves when an older one expires.
        public int Serial = ++_serials;
    }

    private static int _serials;

    /// <summary>
    /// Whether any burst's ionised air stands between a radar and a contact. The region rides up
    /// with the fireball into the cap, so it is centred on the cap as the cloud has it now.
    /// </summary>
    public static bool BlacksOut(double3 radarEcl, double3 contactEcl)
    {
        foreach (Cloud cloud in _clouds)
        {
            if (cloud.Sea is not null) continue;

            double radius = FireballBlackout.Radius(cloud.ChargeKg, cloud.Age);
            if (!(radius > 0.0)) continue;

            try
            {
                double3 ground = cloud.Body.GetPositionEcl()
                                 + cloud.GroundCcf.Transform(cloud.Body.GetCce2Ccf().Inverse());
                double3 up = cloud.Up.Transform(cloud.Body.GetCce2Ccf().Inverse());
                double3 centre = ground
                                 + (Vec.Unit(up) * CapHeight(cloud.ChargeKg, cloud.Age, cloud.Height, cloud.AirRatio,
                                                             cloud.Gravity, cloud.ScaleHeightMetres));

                if (FireballBlackout.Blocks(radarEcl, contactEcl, centre, radius)) return true;
            }
            catch
            {
                // A body gone from under a cloud blinds nothing.
            }
        }

        return false;
    }

    /// <summary>The newest burst's age and charge: its cloud if it grew one, else its fireball.</summary>
    public static bool TryNewest(out double ageSeconds, out double chargeKg)
        => TryNewest(out ageSeconds, out chargeKg, out _);

    /// <summary>How thick the air one cloud went off in is, against sea level's: what its front has to pile up.</summary>
    public static double AirRatioAt(int index)
        => index >= 0 && index < _clouds.Count ? _clouds[index].AirRatio : 1.0;

    /// <summary>How dry one standing cloud's air was for condensation, in [0, 1].</summary>
    public static double DrynessAt(int index)
        => index >= 0 && index < _clouds.Count ? _clouds[index].Dryness : 0.0;

    /// <summary>The newest burst's shape as it is drawn, against its own front.</summary>
    public static bool TryNewestShape(out MushroomCloud.Shape shape)
    {
        shape = default;
        if (_clouds.Count > 0) { shape = _clouds[^1].Shape; return true; }
        if (_burning.Count > 0) { shape = _burning[^1].Shape; return true; }
        return false;
    }

    /// <summary>As above, with how far over the ground it went off.</summary>
    public static bool TryNewest(out double ageSeconds, out double chargeKg, out double heightMetres)
    {
        ageSeconds = 0.0;
        chargeKg = 0.0;
        heightMetres = 0.0;

        if (_clouds.Count > 0)
        {
            ageSeconds = _clouds[^1].Age;
            chargeKg = _clouds[^1].ChargeKg;
            heightMetres = _clouds[^1].Height;
            return true;
        }

        if (_burning.Count > 0)
        {
            ageSeconds = _burning[^1].Age;
            chargeKg = _burning[^1].ChargeKg;
            heightMetres = _burning[^1].Height;
            return true;
        }

        return false;
    }

    /// <summary>The identity of the cloud at <paramref name="index"/>, or zero when there is none.</summary>
    public static int SerialAt(int index) => index >= 0 && index < _clouds.Count ? _clouds[index].Serial : 0;

    private static readonly List<Cloud> _clouds = [];

    // Which way the wind aloft blows at a place, in the body's own frame, off where the burst is
    // rather than a clock. One rule for the column and the fallout under it, so they cannot disagree.
    private static double3 DownwindAt(double3 burstCcf)
    {
        // The vertical is out from the centre; the other two only have to be perpendicular to it,
        // since the shape is symmetric about its axis.
        double3 up = Vec.Unit(burstCcf);
        double3 east = Vec.Unit(Vec.AnyPerpendicular(up));
        double3 north = Vec.Unit(Vec.Cross(up, east));

        double bearing = Math.Tau * ((Math.Abs(burstCcf.X) + Math.Abs(burstCcf.Z)) * 0.001 % 1.0);

        return Vec.Unit((east * Math.Cos(bearing)) + (north * Math.Sin(bearing)));
    }


    // Every burst still burning, not the same list as the clouds: an airless burst flashes for
    // MushroomCloud.VacuumFlashSeconds and grows no column.
    private sealed class Burning
    {
        public required Celestial Body;
        public required double3 BurstCcf;
        public required double ChargeKg;
        public required bool Rises;
        public double Height;
        public double AirRatio = 1.0;
        public double ScaleHeightMetres = MushroomCloud.ReferenceScaleHeightMetres;
        public double Gravity = Medium.StandardGravity;
        public AmbientAir BurstAir = AmbientAir.SeaLevel;
        public double SoundMetresPerSecond = BlastWave.SoundMetresPerSecond;
        public double Age;
        public MushroomCloud.Shape Shape
            => MushroomCloud.At(ChargeKg, Age, Height, AirRatio,
                                BlastFront.For(ChargeKg, BurstAir, SoundMetresPerSecond, Height),
                                ScaleHeightMetres);
    }

    private static readonly List<Burning> _burning = [];

    // The layer a burst high over the atmosphere lit (XRayGlow): its own clock and its own dispatch.
    private sealed class Glow
    {
        public required Celestial Body;
        public required double3 BurstCcf;
        public required double ChargeKg;
        public double Age;
    }

    private static readonly List<Glow> _glows = [];

    // The red wave a burst high in the air sends out: Sim/RedWave.cs. Its own list, since it lasts ten
    // minutes against the thin cloud's three.
    private static readonly List<Glow> _waves = [];

    /// <summary>Whether red waves are drawn at all: <c>Config.RedWave</c>.</summary>
    public static bool RedWaves { get; set; } = true;

    /// <summary>How many red waves are running. Bounds <see cref="TryWave"/>.</summary>
    public static int WaveCount => _waves.Count;

    /// <summary>One red wave: where its burst was, how far it has run and how bright it is.</summary>
    public static bool TryWave(int index, out double3 burstEcl, out double radius, out double nits, out object? body)
    {
        burstEcl = default;
        radius = 0.0;
        nits = 0.0;
        body = null;
        if (!RedWaves || index < 0 || index >= _waves.Count) return false;

        try
        {
            Glow wave = _waves[index];
            body = wave.Body;
            burstEcl = wave.Body.GetPositionEcl() + wave.BurstCcf.Transform(wave.Body.GetCce2Ccf().Inverse());
            radius = RedWave.Radius(wave.Age);
            nits = RedWave.Nits(MushroomCloud.KilotonsFor(wave.ChargeKg), wave.Age);
            return Vec.IsFinite(burstEcl) && nits > 0.0 && radius > 0.0;
        }
        catch
        {
            return false;
        }
    }

    // The aurora a burst above the atmosphere lights at each end of its field line: Sim/Aurora.cs.
    private sealed class Curtain
    {
        public required Celestial Body;
        public required double3 BurstCcf;
        public required double3 FootCcf;
        public required double3 EastCcf;
        public required double3 DipoleCentreCcf;
        public double SinLatitude;
        public double ChargeKg;
        public double Age;
        public double? Leaving;
    }

    private static readonly List<Curtain> _curtains = [];

    // Two curtains a burst, one at each end of its field line. Past this many the oldest burst's fade out
    // over LeaveSeconds rather than vanish, so SkyDispatch.MostOf has room for them while they go.
    private const int MaxCurtains = 8;
    private const double LeaveSeconds = 3.0;

    /// <summary>How many auroral curtains are glowing. Bounds <see cref="TryAurora"/>.</summary>
    public static int AuroraCount => _curtains.Count;

    /// <summary>
    /// One curtain: where its foot is on the ground, which way its arc runs, the sine of its magnetic
    /// latitude, how bright it is and how old, and the body it is over.
    /// </summary>
    public static bool TryAurora(int index, out double3 footEcl, out double3 eastEcl, out double3 dipoleCentreEcl,
                                 out double sinLatitude, out double nits, out double age, out object? body)
    {
        footEcl = default;
        dipoleCentreEcl = default;
        eastEcl = default;
        sinLatitude = 0.0;
        nits = 0.0;
        age = 0.0;
        body = null;
        if (index < 0 || index >= _curtains.Count) return false;

        try
        {
            Curtain c = _curtains[index];
            body = c.Body;
            age = c.Age;
            sinLatitude = c.SinLatitude;
            footEcl = c.Body.GetPositionEcl() + c.FootCcf.Transform(c.Body.GetCce2Ccf().Inverse());
            dipoleCentreEcl = c.Body.GetPositionEcl() + c.DipoleCentreCcf.Transform(c.Body.GetCce2Ccf().Inverse());
            eastEcl = Vec.Unit(c.EastCcf.Transform(c.Body.GetCce2Ccf().Inverse()));
            nits = Aurora.Strength(MushroomCloud.KilotonsFor(c.ChargeKg), c.Age)
                   * (c.Leaving is { } gone ? Math.Clamp(1.0 - (gone / LeaveSeconds), 0.0, 1.0) : 1.0);

            return Vec.IsFinite(footEcl) && Vec.IsFinite(eastEcl) && nits > 0.0;
        }
        catch
        {
            return false;
        }
    }

    // Adds a burst to the one still going off that it is part of, if any: its fireball, glow, curtains and
    // cloud, each found by the same test against where its own burst was.
    private static bool JoinTheSameBurst(Celestial body, double3 burstCcf, double chargeKg)
    {
        Burning? same = null;
        foreach (Burning one in _burning)
        {
            if (ReferenceEquals(one.Body, body)
                && MushroomCloud.IsTheSameBurst(Vec.Len(burstCcf - one.BurstCcf), one.Age, one.ChargeKg + chargeKg))
            {
                same = one;
                break;
            }
        }

        if (same is null) return false;

        bool Near(Celestial other, double3 otherCcf) => ReferenceEquals(other, body)
                                                        && Vec.Len2(otherCcf - same.BurstCcf) < 1.0;

        same.ChargeKg += chargeKg;
        foreach (Glow glow in _glows) if (Near(glow.Body, glow.BurstCcf)) glow.ChargeKg += chargeKg;
        foreach (Glow wave in _waves) if (Near(wave.Body, wave.BurstCcf)) wave.ChargeKg += chargeKg;
        foreach (Curtain curtain in _curtains) if (Near(curtain.Body, curtain.BurstCcf)) curtain.ChargeKg += chargeKg;
        foreach (Cloud cloud in _clouds) if (Near(cloud.Body, cloud.BurstCcf)) cloud.ChargeKg += chargeKg;

        Log.Info($"nuclear burst {Vec.Len(burstCcf - same.BurstCcf):F1} m from one {same.Age:F2} s old and inside "
                 + $"its fireball, so it is that one -- now {MushroomCloud.KilotonsFor(same.ChargeKg):F2} kt");
        return true;
    }

    // Both ends of a burst's field line, as curtains to draw.
    private static void Light(Celestial body, double3 burstCcf, double chargeKg)
    {
        MagneticDipole field = KsaWorld.DipoleOf(body);
        double footRadius = body.MeanRadius + Aurora.BottomAltitude(KsaWorld.BodyAirOf(body));
        Span<double3> feet = stackalloc double3[2];
        int count = field.Footpoints(burstCcf, footRadius, feet);

        for (int i = 0; i < count; i++)
        {
            if (_curtains.Count(c => c.Leaving is null) >= MaxCurtains)
            {
                _curtains.First(c => c.Leaving is null).Leaving = 0.0;
            }

            _curtains.Add(new Curtain
            {
                Body = body,
                BurstCcf = burstCcf,
                FootCcf = feet[i],
                EastCcf = field.EastAt(feet[i]),
                DipoleCentreCcf = field.Centre,
                SinLatitude = field.SinLatitude(feet[i]),
                ChargeKg = chargeKg,
            });
        }

        if (count > 0)
        {
            Log.Info($"nuclear burst over the air: its debris runs along the field and lights an aurora at "
                     + $"{count} end(s) of its field line"
                     + (count > 1
                            ? $", the far one {Vec.AngleBetween(feet[0], feet[1]) * body.MeanRadius / 1000.0:F0} km away, on L {field.L(burstCcf):F2}"
                            : string.Empty));
        }
    }

    // How many glowing layers are drawn at once; each is a full-screen dispatch.
    private const int MaxGlows = 4;

    /// <summary>How many layers are glowing. Bounds <see cref="TryGlow"/>.</summary>
    public static int GlowCount => _glows.Count;

    /// <summary>
    /// One glowing layer: where the burst that lit it is, how bright the layer is under it, and how
    /// much of that is still green.
    /// </summary>
    public static bool TryGlow(int index, out double3 burstEcl, out double nits, out double green, out object? body)
    {
        body = null;
        burstEcl = default;
        nits = 0.0;
        green = 0.0;
        if (index < 0 || index >= _glows.Count) return false;

        try
        {
            Glow glow = _glows[index];
            body = glow.Body;
            burstEcl = glow.Body.GetPositionEcl() + glow.BurstCcf.Transform(glow.Body.GetCce2Ccf().Inverse());

            double over = Vec.Len(glow.BurstCcf) - glow.Body.MeanRadius - XRayGlow.LayerAltitude(KsaWorld.BodyAirOf(glow.Body));
            nits = XRayGlow.Strength(MushroomCloud.KilotonsFor(glow.ChargeKg), over, glow.Age);
            green = XRayGlow.GreenShare(glow.Age);

            return Vec.IsFinite(burstEcl) && nits > 0.0;
        }
        catch
        {
            return false;
        }
    }

    // The ground each burst burned, its own list because it outlives the cloud and the fireball.
    private sealed class Scorch
    {
        public required Celestial Body;
        public required double3 BurstCcf;
        public required double3 Downwind;
        public double ChargeKg;

        // Whether there was air over it, which decides what law says how far it reaches.
        public bool Airless;

        // How much of a surface burst made it: an air burst burns the ground and drops no fallout.
        public double Coupling = 1.0;

        public double Radius => ReachOf(ChargeKg, Airless);

        public static double ReachOf(double chargeKg, bool airless)
            => airless ? AirlessBurst.ScorchRadius(chargeKg) : Warhead.LethalRadius(chargeKg);

        // How far the burned patch's centre stands above the sea, so the drawing can leave the
        // water alone. Past anything reachable on a body with no sea.
        public double OverSea = NoSea;
    }

    private const double NoSea = 1.0e9;

    private static readonly List<Scorch> _scorches = [];

    // How many marks stand at once, oldest dropped: unlike a cloud a mark never expires. Not low,
    // because a mark is dispatched over its own screen footprint.
    private const int MaxScorches = 12;

    /// <summary>How many patches of burned ground stand. Bounds <see cref="TryScorch"/>.</summary>
    public static int ScorchCount => _scorches.Count;

    /// <summary>
    /// One of them: where it is now, and how wide. Under air its radius is the warhead's lethal
    /// radius; in vacuum, how far the radiation reaches.
    /// </summary>
    public static bool TryScorch(int index, out double3 centreEcl, out double radiusMetres,
                                 out double3 downwindEcl, out double overSeaMetres, out bool airless,
                                 out double coupling)
    {
        coupling = 1.0;
        airless = false;
        centreEcl = default;
        radiusMetres = 0.0;
        downwindEcl = default;
        overSeaMetres = NoSea;

        if (index < 0 || index >= _scorches.Count) return false;

        try
        {
            Scorch one = _scorches[index];

            centreEcl = one.Body.GetPositionEcl()
                        + one.BurstCcf.Transform(one.Body.GetCce2Ccf().Inverse());
            radiusMetres = one.Radius;

            // A DIRECTION, so only the rotation applies -- the body's position would carry the
            // ecliptic's 29.8 km/s into what is meant to be a unit vector.
            downwindEcl = Vec.Unit(one.Downwind.Transform(one.Body.GetCce2Ccf().Inverse()));
            overSeaMetres = one.OverSea;
            airless = one.Airless;
            coupling = one.Coupling;

            return Vec.IsFinite(centreEcl) && radiusMetres > 0.0 && Vec.IsFinite(downwindEcl);
        }
        catch
        {
            return false;
        }
    }

    // A burst inside a mark already there is the same mark, as the clouds merge; charges add.
    private static void Burn(Celestial body, double3 burstCcf, double chargeKg, bool airless,
                             double coupling = 1.0)
    {
        for (int i = 0; i < _scorches.Count; i++)
        {
            Scorch standing = _scorches[i];
            if (!ReferenceEquals(standing.Body, body)) continue;

            if (standing.Airless != airless) continue;

            double reach = Scorch.ReachOf(standing.ChargeKg + chargeKg, airless);
            if (Vec.Len2(burstCcf - standing.BurstCcf) > reach * reach) continue;

            standing.ChargeKg += chargeKg;
            standing.Coupling = Math.Max(standing.Coupling, coupling);
            return;
        }

        if (_scorches.Count >= MaxScorches) _scorches.RemoveAt(0);

        Log.Info($"ground marked to {Scorch.ReachOf(chargeKg, airless):F0} m, "
                 + (airless ? "as far as its radiation reaches in vacuum" : "its lethal radius"));

        _scorches.Add(new Scorch
        {
            Body = body,
            BurstCcf = burstCcf,
            Downwind = DownwindAt(burstCcf),
            ChargeKg = chargeKg,
            Airless = airless,
            Coupling = coupling,
            OverSea = KsaWorld.TrySeaLevel(body, out double sea)
                          ? Vec.Len(burstCcf) - body.MeanRadius - sea
                          : NoSea,
        });
    }

    /// <summary>How many bursts are still alight, over any kind of body. Bounds <see cref="TryBurning"/>.</summary>
    public static int BurningCount => _burning.Count;

    /// <summary>
    /// One of them: where it is and what its fireball is doing. What the whiteout is read off, so
    /// a burst on an airless body blinds a viewer exactly as one in air does.
    /// </summary>
    public static bool TryBurning(int index, out double3 burstEcl, out MushroomCloud.Flash flash)
        => TryBurning(index, out burstEcl, out flash, out _, out _);

    /// <summary>The air one burning ball went off in, against the reference; zero with none.</summary>
    public static double BurningAir(int index)
        => index >= 0 && index < _burning.Count ? _burning[index].AirRatio : 1.0;

    /// <summary>
    /// The burning ball as the shorter overload gives it, with the body it burst over, which is where
    /// its daylight is read, and its charge, which is what its light is reckoned from.
    /// </summary>
    public static bool TryBurning(int index, out double3 burstEcl, out MushroomCloud.Flash flash,
                                  out Celestial? body, out double chargeKg)
    {
        burstEcl = default;
        flash = default;
        body = index >= 0 && index < _burning.Count ? _burning[index].Body : null;
        chargeKg = index >= 0 && index < _burning.Count ? _burning[index].ChargeKg : 0.0;

        if (index < 0 || index >= _burning.Count) return false;

        try
        {
            Burning one = _burning[index];

            burstEcl = one.Body.GetPositionEcl()
                       + one.BurstCcf.Transform(one.Body.GetCce2Ccf().Inverse());
            flash = MushroomCloud.FlashAt(one.ChargeKg, one.Age, one.Height, one.AirRatio, one.ScaleHeightMetres);

            return Vec.IsFinite(burstEcl);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Whether a burning ball, indexed as <see cref="TryBall"/> is, went off in air too thin for a
    /// mushroom, so it is drawn as a debris shell rather than marched as a cloud.
    /// </summary>
    public static bool BallIsThin(int index)
        => index >= 0 && index < _burning.Count
           && MushroomCloud.IsThin(_burning[index].AirRatio, _burning[index].ScaleHeightMetres);

    /// <summary>How high over the ground under it a burst's cap is drawn (m), which is where its fire is.</summary>
    public static double CapHeight(double chargeKg, double age, double burstHeight, double airRatio, double gravity,
                                   double scaleHeightMetres)
        => !MushroomCloud.IsThin(airRatio, scaleHeightMetres)
           && BurstVolumes.TryFrame(MushroomCloud.KilotonsFor(chargeKg), age, burstHeight, airRatio, gravity,
                                    out BurstFilm.Frame frame)
               ? frame.MiddleMetres
               : MushroomCloud.At(chargeKg, age, burstHeight, airRatio, scaleHeightMetres).CapCentre;

    /// <summary>
    /// How high over the burst's ground its cloud is drawn now (m), and never under the fireball's own size.
    /// A height below zero is a depth under water.
    /// </summary>
    public static double HeightNow(double chargeKg, double age, double burstHeight, double airRatio, double gravity)
        => UnderwaterAt(chargeKg, burstHeight, gravity) is { } sea
           ? Math.Max(BurstVolumes.TryFrame(sea, age, out BurstFilm.Frame spray) ? spray.TopMetres : sea.TopMetres,
                      0.1 * sea.TopMetres)
           : BurstVolumes.TryFrame(MushroomCloud.KilotonsFor(chargeKg), age, burstHeight, airRatio, gravity,
                                   out BurstFilm.Frame frame)
               ? Math.Max(frame.TopMetres, Math.Max(burstHeight, 0.0) + (2.0 * Warhead.FireballRadius(chargeKg)))
               : ChaseView.CloudHeightNow(chargeKg, age, burstHeight);

    /// <summary>
    /// Whether a burst goes off under enough water to be a <see cref="SeaBurst"/>, whose fireball nobody sees.
    /// <paramref name="burstHeight"/> is as <see cref="Begin"/> takes it.
    /// </summary>
    public static bool Drowns(double3 burstEcl, Vehicle? near, double chargeKg, Celestial? known, double burstHeight)
        => UnderwaterAt(chargeKg, burstHeight, Medium.StandardGravity) is not null
           && Detonation.BodyFor(near, known) is { } body && KsaWorld.HasAtmosphere(body)
           && KsaWorld.TryDepths(body, burstEcl, out _, out double water)
           && UnderwaterAt(chargeKg, -Math.Min(-burstHeight, water),
                           Vec.Len(KsaWorld.GravityAt(body, burstEcl))) is not null;

    /// <summary>The burst a height below zero is, or null for one that is not under water at all.</summary>
    public static SeaBurst? UnderwaterAt(double chargeKg, double burstHeight, double gravity)
    {
        double kt = MushroomCloud.KilotonsFor(chargeKg);
        return chargeKg >= MushroomCloud.ThresholdKg && -burstHeight > SeaBurst.LeastDepth(kt)
                   ? new SeaBurst(kt, -burstHeight, -burstHeight, gravity)
                   : null;
    }

    /// <summary>
    /// How much of a simulated burst's fire still shows through its own smoke, indexed as <see cref="TryBall"/>
    /// is; zero for a ball that is not drawn from a film.
    /// </summary>
    public static double FireShows(int index)
    {
        if (index < 0 || index >= _burning.Count) return 0.0;

        Burning one = _burning[index];
        return one.Rises && !MushroomCloud.IsThin(one.AirRatio, one.ScaleHeightMetres)
               && BurstVolumes.TryFrame(MushroomCloud.KilotonsFor(one.ChargeKg), one.Age, one.Height, one.AirRatio,
                                        one.Gravity, out BurstFilm.Frame frame)
                   ? BurstFilm.FireShows(frame.FilmTime)
                   : 0.0;
    }

    /// <summary>
    /// Where one of <see cref="TryBurning"/>'s fireballs is now: at the cap's centre, where the
    /// cloud pass draws its fire, for a burst that grows a cap; at the burst for one that does not.
    /// The glare round the ball is centred here. With its radius, so the glare can ask how much of
    /// the ball is hidden.
    /// </summary>
    public static bool TryBall(int index, out double3 ballEcl, out double radiusMetres)
    {
        ballEcl = default;
        radiusMetres = 0.0;
        if (index < 0 || index >= _burning.Count) return false;

        try
        {
            Burning one = _burning[index];
            radiusMetres = MushroomCloud.FlashAt(one.ChargeKg, one.Age, one.Height, one.AirRatio,
                                                 one.ScaleHeightMetres).Radius;

            // Measured from the ground under it, where the cap's heights are.
            double3 up = Vec.Unit(one.BurstCcf);
            double3 ballCcf = one.Rises
                                  ? one.BurstCcf + (up * (CapHeight(one.ChargeKg, one.Age, one.Height, one.AirRatio,
                                                                   one.Gravity, one.ScaleHeightMetres)
                                                          - one.Height))
                                  : one.BurstCcf;

            ballEcl = one.Body.GetPositionEcl() + ballCcf.Transform(one.Body.GetCce2Ccf().Inverse());
            return Vec.IsFinite(ballEcl);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>How old one of <see cref="TryBurning"/>'s bursts is, or NaN.</summary>
    public static double BurningAge(int index)
        => index >= 0 && index < _burning.Count ? _burning[index].Age : double.NaN;

    // The newest burst worth pointing a camera at, not the newest cloud: an airless burst grows no
    // column. Body-fixed like the clouds.
    private static (Celestial Body, double3 BurstCcf, double3 Up, AirlessBurst.Extent Drawn)? _watch;

    /// <summary>How many clouds are standing. Diagnostic.</summary>
    public static int Count => _clouds.Count;

    /// <summary>How old one standing cloud is (s), on the simulated clock; zero past the end.</summary>
    public static double AgeOf(int index) => index >= 0 && index < _clouds.Count ? _clouds[index].Age : 0.0;

    /// <summary>
    /// How far one cloud's blast front has got, and where it started: what the pass bends the light
    /// at. The charge rides out with it, because how hard the front still is depends on it.
    /// </summary>
    public static bool TryFront(int index, out double3 burstEcl, out double3 up, out double frontMetres,
                                out double chargeKg)
        => TryFront(index, out burstEcl, out up, out frontMetres, out chargeKg, out _);

    /// <summary>As above, with how far over the ground it went off, where the front meets it.</summary>
    public static bool TryFront(int index, out double3 burstEcl, out double3 up, out double frontMetres,
                                out double chargeKg, out double heightMetres)
    {
        heightMetres = index >= 0 && index < _clouds.Count ? Math.Max(_clouds[index].Height, 0.0) : 0.0;

        // Air too thin for a column is too thin for a front worth seeing: it bends light by the density
        // it piles up, and at 100 km there is a millionth of sea level's to pile. Its reach is the sea-level
        // law's besides, crawling out at the speed of sound under a ball of debris that formed long before.
        if (index >= 0 && index < _clouds.Count
            && MushroomCloud.IsThin(_clouds[index].AirRatio, _clouds[index].ScaleHeightMetres))
        {
            burstEcl = default;
            up = default;
            frontMetres = 0.0;
            chargeKg = 0.0;
            return false;
        }
        burstEcl = default;
        up = default;
        frontMetres = 0.0;
        chargeKg = 0.0;

        if (index < 0 || index >= _clouds.Count) return false;

        Cloud cloud = _clouds[index];

        try
        {
            burstEcl = cloud.Body.GetPositionEcl()
                       + (cloud.Sea is null ? cloud.BurstCcf : cloud.GroundCcf).Transform(cloud.Body.GetCce2Ccf().Inverse());
            up = cloud.Up.Transform(cloud.Body.GetCce2Ccf().Inverse());
            chargeKg = cloud.AirChargeKg;
            frontMetres = cloud.Front.Radius(cloud.Age);

            return Vec.IsFinite(burstEcl) && Vec.IsFinite(up) && frontMetres > 0.0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Whether this burst's air was too thin for a mushroom, so its debris is drawn as a glowing shell
    /// (<see cref="TryDebris"/>) rather than marched as a cloud.
    /// </summary>
    public static bool IsThin(int index)
        => index >= 0 && index < _clouds.Count
           && MushroomCloud.IsThin(_clouds[index].AirRatio, _clouds[index].ScaleHeightMetres);

    /// <summary>
    /// A thin-air burst's debris shell: where its centre is, which way the field runs through it, how
    /// big it is, how it looks, and the body it is over. False once it has faded.
    /// </summary>
    public static bool TryDebris(int index, out double3 centreEcl, out double3 fieldEcl, out double radius,
                                 out DebrisShell.Look look, out object? body)
        => TryDebris(index, out centreEcl, out fieldEcl, out radius, out look, out body, out _);

    /// <summary>
    /// As above, and where the field rather than the air holds the debris (<see cref="DebrisBubble"/>),
    /// the bubble instead of the shell: centred on the burst, and <paramref name="clipAltitude"/> the
    /// X-ray layer it is cut off at where it runs into air. Zero for the shell.
    /// </summary>
    public static bool TryDebris(int index, out double3 centreEcl, out double3 fieldEcl, out double radius,
                                 out DebrisShell.Look look, out object? body, out double clipAltitude)
    {
        centreEcl = default;
        fieldEcl = default;
        radius = 0.0;
        look = default;
        body = null;
        clipAltitude = 0.0;
        if (!IsThin(index)) return false;

        Cloud cloud = _clouds[index];
        try
        {
            body = cloud.Body;
            MagneticDipole field = KsaWorld.DipoleOf(cloud.Body);
            double3 fieldCcf = field.Exists ? field.FieldDirection(cloud.BurstCcf) : cloud.Up;
            fieldEcl = Vec.Unit(fieldCcf.Transform(cloud.Body.GetCce2Ccf().Inverse()));

            BodyAir air = KsaWorld.BodyAirOf(cloud.Body);
            double tesla = field.Tesla(cloud.BurstCcf);
            if (DebrisBubble.FieldShare(tesla, cloud.BurstAir.Pascals) >= 0.5)
            {
                DebrisBubble.Look bubble = DebrisBubble.At(cloud.ChargeKg, cloud.Age, tesla);
                if (bubble.Spent) return false;

                look = new DebrisShell.Look(bubble.Radiance, bubble.Colour, 0.0,
                                            bubble.Held ? DebrisBubble.Stretch : 1.0);
                radius = bubble.Across;
                clipAltitude = Math.Max(XRayGlow.LayerAltitude(air), 1.0);
                centreEcl = cloud.Body.GetPositionEcl() + cloud.BurstCcf.Transform(cloud.Body.GetCce2Ccf().Inverse());
                return Vec.IsFinite(centreEcl) && Vec.IsFinite(fieldEcl) && radius > 0.0;
            }

            look = DebrisShell.At(cloud.ChargeKg, cloud.Age, cloud.Height, cloud.AirRatio);
            if (look.Spent) return false;

            MushroomCloud.Shape shape = cloud.Shape;
            radius = shape.CapRadius;

            centreEcl = cloud.Body.GetPositionEcl()
                        + (cloud.GroundCcf + (cloud.Up * shape.CapCentre)).Transform(cloud.Body.GetCce2Ccf().Inverse());

            return Vec.IsFinite(centreEcl) && Vec.IsFinite(fieldEcl) && radius > 0.0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// One standing cloud by index, in the order they were made. <see cref="Count"/> bounds it.
    ///
    /// <para>The pass draws them one dispatch each, so it needs them all rather than the newest —
    /// a six-warhead bus makes six of these.</para>
    ///
    /// <para><paramref name="groundEcl"/> is the ground under the burst, not the burst: the shape's
    /// heights are all measured from there, which for an air burst is a long way below it.</para>
    /// </summary>
    public static bool TryAt(int index, out double3 groundEcl, out double3 up, out double radiusMetres,
                             out double ageSeconds, out MushroomCloud.Shape shape,
                             out double3 downwind, out MushroomCloud.Flash flash, out double heat,
                             out bool water)
    {
        flash = default;
        heat = 0.0;
        water = false;

        downwind = default;

        groundEcl = default;
        up = default;
        radiusMetres = 0.0;
        ageSeconds = 0.0;
        shape = default;

        if (index < 0 || index >= _clouds.Count) return false;

        Cloud cloud = _clouds[index];

        try
        {
            groundEcl = cloud.Body.GetPositionEcl()
                       + cloud.GroundCcf.Transform(cloud.Body.GetCce2Ccf().Inverse());
            up = cloud.Up.Transform(cloud.Body.GetCce2Ccf().Inverse());
            ageSeconds = cloud.Age;
            shape = cloud.Shape;

            // The ball, so the pass can light the cloud from inside it while it burns.
            flash = MushroomCloud.FlashAt(cloud.ChargeKg, cloud.Age, cloud.Height, cloud.AirRatio,
                                          cloud.ScaleHeightMetres);
            heat = MushroomCloud.Incandescence(cloud.ChargeKg, cloud.Age);
            water = cloud.Water;

            // Chosen at the burst rather than per frame, so the column leans one way for its whole
            // life instead of wandering.
            downwind = cloud.Downwind.Transform(cloud.Body.GetCce2Ccf().Inverse());

            // The bound as the risen cloud has it, which is also what the lean is measured against;
            // the shader grows it for its march, as MushroomCloud.GrownBound does.
            double kt = MushroomCloud.KilotonsFor(cloud.ChargeKg);
            radiusMetres = MushroomCloud.RisenBound(kt, cloud.Height, cloud.AirRatio, cloud.ScaleHeightMetres);

            return Vec.IsFinite(groundEcl) && Vec.IsFinite(up) && Vec.IsFinite(downwind)
                   && radiusMetres > 0.0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>One burst under water: where on the sea it came up, which way is up and how old it is.</summary>
    public static bool TrySea(int index, out SeaBurst sea, out double3 surfaceEcl, out double3 upEcl, out double age,
                              out double seaRadius)
    {
        sea = default;
        surfaceEcl = default;
        upEcl = default;
        age = 0.0;
        seaRadius = 0.0;
        if (index < 0 || index >= _clouds.Count || _clouds[index].Sea is not { } is_) return false;

        try
        {
            Cloud cloud = _clouds[index];
            doubleQuat toCce = cloud.Body.GetCce2Ccf().Inverse();
            sea = is_;
            surfaceEcl = cloud.Body.GetPositionEcl() + cloud.GroundCcf.Transform(toCce);
            upEcl = cloud.Up.Transform(toCce);
            age = cloud.Age;
            seaRadius = Vec.Len(cloud.GroundCcf);
            return Vec.IsFinite(surfaceEcl) && Vec.IsFinite(upEcl);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Whether a standing burst, by index, went off under water.</summary>
    public static bool IsUnderwater(int index) => index >= 0 && index < _clouds.Count && _clouds[index].Sea is not null;

    /// <summary>One standing cloud as <see cref="BurstVolumes"/> plays it: where, which way, how big and how old.</summary>
    public readonly record struct Standing(double3 GroundEcl, double3 UpEcl, double3 DownwindEcl, double BodyRadius,
                                           double Kilotons, double Age, double Height, double AirRatio, double Gravity,
                                           double Fade, double StemShare,
                                           double Dryness, bool Water, int Serial, SeaBurst? Sea,
                                           double FrontMetres, double DustReachMetres, double SoundMetresPerSecond);

    /// <summary>One standing cloud by index, in the order they were made.</summary>
    public static bool TryBurst(int index, out Standing burst)
    {
        burst = default;
        if (index < 0 || index >= _clouds.Count) return false;

        Cloud cloud = _clouds[index];
        try
        {
            doubleQuat toCce = cloud.Body.GetCce2Ccf().Inverse();

            // The stem's share is read at an age the march's own model still answers for: a film cloud's life
            // is its own and runs past MushroomCloud.LifeFor, where the shape comes back empty and would take
            // the stem out from under a cap that is still standing.
            MushroomCloud.Shape shape =
                cloud.ShapeAt(Math.Min(cloud.Age, MushroomCloud.LifeFor(cloud.Kilotons) * 0.999));
            burst = new Standing(cloud.Body.GetPositionEcl() + cloud.GroundCcf.Transform(toCce),
                                 cloud.Up.Transform(toCce), cloud.Downwind.Transform(toCce), cloud.Body.MeanRadius,
                                 cloud.Kilotons, cloud.Age, cloud.Height, cloud.AirRatio, cloud.Gravity,
                                 cloud.Fade, shape.StemShare, cloud.Dryness, cloud.Water, cloud.Serial, cloud.Sea,
                                 cloud.Front.Radius(cloud.Age),
                                 BlastWave.DustReachMetres(cloud.AirChargeKg, Math.Max(cloud.Height, 0.0),
                                                           cloud.BurstAir.Pascals),
                                 cloud.SoundMetresPerSecond);
            return Vec.IsFinite(burst.GroundEcl) && Vec.IsFinite(burst.UpEcl) && Vec.IsFinite(burst.DownwindEcl);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// The newest burst, as a camera has to frame it: where it is, which way is up there, how far
    /// across the whole thing reaches and how high its top stands.
    ///
    /// <para>Separate from <see cref="TryNewest"/>, the shader's, which has nothing to march on an
    /// airless body. Both width and height, because a dust dome is four times wider than it is tall.</para>
    /// </summary>
    public static bool TryWatch(out double3 burstEcl, out double3 up,
                                out double radiusMetres, out double topMetres,
                                out double3 downwindEcl)
    {
        burstEcl = default;
        up = default;
        radiusMetres = 0.0;
        topMetres = 0.0;
        downwindEcl = default;

        if (_watch is not { } watch || watch.Drawn.Empty) return false;

        try
        {
            burstEcl = watch.Body.GetPositionEcl()
                       + watch.BurstCcf.Transform(watch.Body.GetCce2Ccf().Inverse());
            up = watch.Up.Transform(watch.Body.GetCce2Ccf().Inverse());
            radiusMetres = watch.Drawn.RadiusMetres;
            topMetres = watch.Drawn.TopMetres;

            // A direction, so only the rotation applies.
            downwindEcl = Vec.Unit(DownwindAt(watch.BurstCcf)
                                       .Transform(watch.Body.GetCce2Ccf().Inverse()));

            return Vec.IsFinite(burstEcl) && Vec.IsFinite(up) && radiusMetres > 0.0
                   && Vec.IsFinite(downwindEcl);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Starts whatever a burst leaves standing, if the charge is big enough to have left anything.
    ///
    /// <para>Silent for a conventional warhead. On a body with no air this hands over to
    /// <see cref="BurstEjecta"/>.</para>
    /// </summary>
    /// <param name="burstHeight">
    /// How far over the ground or the sea it went off, where the caller measured it better than a
    /// position part-way through a step allows; measured here where it is not given. Below zero is how far
    /// under the sea.
    /// </param>
    public static void Begin(double3 burstEcl, Vehicle? near, double chargeKg, Celestial? known = null,
                             double? burstHeight = null)
    {
        if (chargeKg < MushroomCloud.ThresholdKg) return;
        BurstVolumes.Want();
        if (Detonation.BodyFor(near, known) is not { } body) return;
        if (!Vec.IsFinite(burstEcl)) return;

        try
        {
            double3 burstCcf = (burstEcl - body.GetPositionEcl()).Transform(body.GetCce2Ccf());
            if (!Vec.IsFinite(burstCcf) || Vec.Len2(burstCcf) < 1.0) return;

            // No air refuses a cloud: a mushroom is buoyant and has nothing to rise through.
            // WHAT IT WENT OFF ON OR IN, which decides what it leaves. Only land is burned: on the
            // sea there is nothing to stain, and a mark projected off the depth buffer there lies
            // on the water's surface.
            double leastDepth = SeaBurst.LeastDepth(MushroomCloud.KilotonsFor(chargeKg));
            BurstSetting setting = KsaWorld.SettingOf(body, burstEcl, leastDepth);
            if (KsaWorld.TryDepths(body, burstEcl, out double depth, out double waterDepth))
            {
                if (burstHeight is { } told && double.IsFinite(told)) depth = -told;

                // The bottom, not the depth asked for. Drowns and GroundReflectionAt both judge it on the
                // clamped depth, so a gate on the asked-for one raises a full column out of a puddle AND
                // lets KSA's own explosion go off over it.
                depth = Math.Min(depth, waterDepth);
                setting = depth > leastDepth ? BurstSetting.Underwater : BurstSetting.WaterSurface;
            }

            // How far over the ground or the sea it went off. Only in air: an airless burst has its
            // own answer, and BurstEjecta asks for it below.
            BodyAir air = KsaWorld.BodyAirOf(body);
            bool hasAir = KsaWorld.HasAtmosphere(body) && BurstRegime.AirBears(air);

            // Nothing to burn, to lift or to reflect from on a body with no surface: whatever height the
            // mean sphere gives a burst over a gas giant, it is free air (BodyTraits.HasSurface).
            bool onGround = air.Traits.HasSurface;
            double kt = MushroomCloud.KilotonsFor(chargeKg);
            double height = !hasAir ? 0.0 : burstHeight is { } given && double.IsFinite(given)
                                                 ? Math.Max(given, 0.0)
                                                 : KsaWorld.BurstHeightOf(body, burstEcl);
            double airRatio = hasAir ? KsaWorld.AirDensityRatioAt(body, burstEcl) : 0.0;
            double gravity = Vec.Len(KsaWorld.GravityAt(body, burstEcl));
            double scaleHeight = hasAir && air.ScaleHeightMetres > 0.0
                                     ? air.ScaleHeightMetres
                                     : MushroomCloud.ReferenceScaleHeightMetres;
            AmbientAir burstAir = hasAir ? KsaWorld.AirAt(body, burstEcl) : AmbientAir.None;
            double sound = air.SoundMetresPerSecond;
            double dryness = hasAir ? BurstRegime.Dryness(air, Vec.Len(burstCcf) - body.MeanRadius) : 1.0;
            bool thin = hasAir && MushroomCloud.IsThin(airRatio, scaleHeight);
            double3 up = Vec.Unit(burstCcf);
            if (hasAir && setting == BurstSetting.Underwater)
            {
                BeginUnderwater(body, up, chargeKg, depth, waterDepth);
                return;
            }

            double3 groundCcf = burstCcf - (up * height);
            double coupling = onGround ? MushroomCloud.GroundCoupling(kt, height) : 0.0;

            // Each warhead its own source even inside one burst: doses add.
            double overGround = hasAir ? height : Math.Max(KsaWorld.HeightAboveTerrain(body, burstEcl), 0.0);
            double3 fallGround = burstCcf - (up * overGround);
            Radioactivity.Begin(body, burstEcl, burstCcf, fallGround, up, DownwindAt(fallGround),
                                chargeKg, onGround ? MushroomCloud.GroundCoupling(kt, overGround) : 0.0, hasAir,
                                thin);

            // A burst inside one still going off is the same event (MushroomCloud.IsTheSameBurst): its
            // yield is added to the fireball's light, the glow, the aurora and the cloud that burst
            // started. A later bomb on the same spot is its own burst.
            if (JoinTheSameBurst(body, burstCcf, chargeKg))
            {
                if (setting == BurstSetting.Land && coupling > 0.01) Burn(body, groundCcf, chargeKg, !hasAir, coupling);
                if (hasAir) BurstSound.Begin(body, burstEcl, chargeKg, height);
                return;
            }

            // Registered before the fork, because a fireball happens either way -- and rises with
            // the cap wherever a cap is grown, which is in air and not deep under the sea.
            // High enough that its X-rays run down to the air before they stop, it lights a layer of it --
            // unless so far out that the layer would not show, which would still cost a full screen.
            double layer = XRayGlow.LayerAltitude(KsaWorld.BodyAirOf(body));
            double overLayer = Vec.Len(burstCcf) - body.MeanRadius - layer;
            if (hasAir && Aurora.Lights(airRatio)) Light(body, burstCcf, chargeKg);

            if (hasAir && RedWave.Lights(airRatio))
            {
                if (_waves.Count >= MaxGlows) _waves.RemoveAt(0);
                _waves.Add(new Glow { Body = body, BurstCcf = burstCcf, ChargeKg = chargeKg });
            }

            if (hasAir && XRayGlow.Lights(airRatio)
                && XRayGlow.Strength(kt, overLayer, XRayGlow.RiseSeconds) > XRayGlow.FaintestNits)
            {
                if (_glows.Count >= MaxGlows) _glows.RemoveAt(0);
                _glows.Add(new Glow { Body = body, BurstCcf = burstCcf, ChargeKg = chargeKg });
                Log.Info($"nuclear burst over the air: its X-rays light the layer {layer / 1000.0:F0} km "
                         + $"up, {XRayGlow.Strength(kt, overLayer, 2.0):F2} "
                         + "nits under it at first, red for minutes");
            }

            _burning.Add(new Burning
            {
                Body = body,
                BurstCcf = burstCcf,
                ChargeKg = chargeKg,
                Rises = hasAir,
                Height = height,
                AirRatio = hasAir ? airRatio : 0.0,
                ScaleHeightMetres = scaleHeight,
                Gravity = gravity,
                BurstAir = hasAir ? burstAir : AmbientAir.SeaLevel,
                SoundMetresPerSecond = hasAir ? sound : BlastWave.SoundMetresPerSecond,
            });

            // As far as the fireball reached the ground: an air burst's leaves no crater or fallout.
            if (setting == BurstSetting.Land && coupling > 0.01) Burn(body, groundCcf, chargeKg, !hasAir, coupling);

            if (!hasAir)
            {
                // Above the GROUND, not above the mean sphere: what decides a surface burst is
                // whether the fireball touches the terrain that is there, and on the Moon the two
                // differ by kilometres.
                AirlessBurst.Extent thrown = BurstEjecta.Begin(
                    body, burstCcf, chargeKg, KsaWorld.HeightAboveTerrain(body, burstEcl));

                _watch = (body, burstCcf, Vec.Unit(burstCcf), thrown);
                return;
            }

            // Heard whether or not it joins a cloud already standing: a bomb dropped on the one before
            // still goes off. Coincident bursts are made one bang by the sound itself, and whether a
            // high one is heard at all is the pressure its front brings to the camera.
            BurstSound.Begin(body, burstEcl, chargeKg, height);

            _clouds.Add(new Cloud
            {
                Body = body,
                BurstCcf = burstCcf,
                Up = up,
                Height = height,
                AirRatio = airRatio,
                ScaleHeightMetres = scaleHeight,
                Gravity = gravity,
                BurstAir = burstAir,
                SoundMetresPerSecond = sound,
                Dryness = dryness,
                Downwind = DownwindAt(groundCcf),
                ChargeKg = chargeKg,
                Water = setting == BurstSetting.WaterSurface && !thin,
            });

            Log.Info($"nuclear burst on {body.Id}: "
                     + (thin
                            ? $"in air {airRatio:G2} of sea level's -- too thin for a column: a ball of debris, "
                              + $"the fireball {MushroomCloud.BallInAir(airRatio):F2}x its sea-level size"
                            : setting == BurstSetting.WaterSurface
                            ? (coupling < 0.5
                                   ? "in the air over the sea -- spray, not dirt, under it, and nothing burned"
                                   : "on the sea -- a white column of spray, and nothing burned")
                            : "over land -- a column of lifted ground, and the ground burned"));
            Log.Info($"  {height:F0} m over the surface: "
                     + $"{coupling:P0} a surface burst, dust column {MushroomCloud.StemShare(kt, height):P0} "
                     + $"of a surface burst's stem (fallout-safe from {MushroomCloud.FalloutSafeHeight(kt):F0} m)");

            // No particle collar round the foot: the raymarch draws the skirt, and particles are drawn
            // after KSA's clouds without being tested against them.

            // And the condensation shell over the first couple of seconds, which is why a
            // photograph of a burst that early is a white dome rather than a ball of fire.
            if (!thin && dryness < 0.5) BurstEjecta.BeginWilson(body, burstCcf, chargeKg);

            // Under the tropopause a column is about as tall as it is wide, so one number frames it
            // both ways; an anvil is wider than it stands.
            _watch = (body, groundCcf, up,
                      new AirlessBurst.Extent(Math.Max(MushroomCloud.DrawnCloudTop(kt),
                                                       MushroomCloud.DrawnCapAcross(kt) * 0.5),
                                              MushroomCloud.TallestDrawn(kt, height, airRatio, scaleHeight)));

            // At its largest, not at age zero, where the ramp is at 60%.
            MushroomCloud.Flash peak = MushroomCloud.FlashAt(chargeKg, MushroomCloud.GrowthSeconds(kt, airRatio),
                                                            height, airRatio, scaleHeight);

            // What is drawn, with the law beside it: they differ by MushroomCloud.DrawnScale.
            double burstAlt = Vec.Len(burstCcf) - body.MeanRadius;

            Log.Info($"nuclear cloud: {kt:F2} kt at {burstAlt:F0} m altitude, rising to "
                     + $"{MushroomCloud.TallestDrawn(kt, height, airRatio, scaleHeight) / 1000.0:F2} km, "
                     + (thin
                            ? "its debris "
                              + $"{2.0 * MushroomCloud.At(chargeKg, MushroomCloud.LifeFor(kt) * 0.9, height, airRatio, scaleHeight).CapTube / 1000.0:F2} km across "
                            : $"cap {MushroomCloud.DrawnCapAcross(kt) / 1000.0:F2} km across ")
                     + $"(drawn at {MushroomCloud.DrawnScale:P0} of the law's "
                     + $"{MushroomCloud.CloudTop(kt) / 1000.0:F2} km)");
            Log.Info($"  fireball {peak.Radius:F0} m for "
                     + $"{MushroomCloud.FlashSeconds(kt, hasAir ? airRatio : 0.0, scaleHeight):F1} s, "
                     + $"glow {peak.Glow:F0}, light {(Fireball.LightAccepted ? "on" : "STOOD DOWN")}, "
                     + $"white-hot {MushroomCloud.WhiteHotSeconds(kt, airRatio):F1} s, "
                     + $"grown by {MushroomCloud.GrowthSeconds(kt, airRatio):F2} s");
        }
        catch (Exception e)
        {
            Log.Warn($"nuclear cloud: could not start one ({e.Message})");
        }
    }

    // A burst under water leaves no fireball, no mushroom and no mark: a column of spray, the surge that falls
    // out of it, the waves, and as much blast as gets out of the water.
    private static void BeginUnderwater(Celestial body, double3 up, double chargeKg, double depth, double waterDepth)
    {
        BurstVolumes.Want(wet: true);
        double kt = MushroomCloud.KilotonsFor(chargeKg);
        KsaWorld.TrySeaLevel(body, out double level);
        double3 surfaceCcf = up * (body.MeanRadius + level);
        double3 surfaceEcl = body.GetPositionEcl() + surfaceCcf.Transform(body.GetCce2Ccf().Inverse());

        double gravity = Vec.Len(KsaWorld.GravityAt(body, surfaceEcl));

        // What the surge carries, as a surface burst of that share of the yield would lay it.
        double kept = new SeaBurst(kt, depth, waterDepth, gravity).FalloutShare;
        Radioactivity.Begin(body, surfaceEcl, surfaceCcf, surfaceCcf, up, DownwindAt(surfaceCcf), chargeKg * kept,
                            1.0, hasAir: true, thin: false, underWater: true);

        // One going off inside another's bubble is part of it.
        foreach (Cloud one in _clouds)
        {
            if (one.Sea is not { } same || !ReferenceEquals(one.Body, body) || one.Age > 0.5 * same.Slowness) continue;
            if (Vec.Len(surfaceCcf - one.GroundCcf) > SeaBurst.BubbleMetres(same.Kilotons)) continue;

            one.ChargeKg += chargeKg;
            Log.Info($"nuclear burst under the sea beside one just gone off -- now {MushroomCloud.KilotonsFor(one.ChargeKg):F2} kt");
            return;
        }

        Cloud cloud = new()
        {
            Body = body,
            BurstCcf = surfaceCcf - (up * depth),
            Up = up,
            Height = -depth,
            WaterDepth = waterDepth,
            Gravity = gravity,
            AirRatio = KsaWorld.AirDensityRatioAt(body, surfaceEcl),
            BurstAir = KsaWorld.AirAt(body, surfaceEcl),
            SoundMetresPerSecond = KsaWorld.BodyAirOf(body).SoundMetresPerSecond,
            Downwind = DownwindAt(surfaceCcf),
            ChargeKg = chargeKg,
            Dryness = BurstRegime.Dryness(KsaWorld.BodyAirOf(body), level),
            Water = true,
        };
        _clouds.Add(cloud);

        SeaBurst sea = cloud.Sea!.Value;
        if (cloud.AirChargeKg >= MushroomCloud.ThresholdKg * LeastHeardShare)
        {
            BurstSound.Begin(body, surfaceEcl, cloud.AirChargeKg);
        }

        _watch = (body, surfaceCcf, up, new AirlessBurst.Extent(sea.TopMetres * (sea.Domes ? 2.0 : 0.6), sea.TopMetres));

        Log.Info($"nuclear burst under the sea on {body.Id}: {sea.Kilotons:F2} kt {depth:F0} m down in {waterDepth:F0} m of water, "
                 + (sea.Domes ? "a dome and plumes" : "a hollow column") + $" to {sea.TopMetres:F0} m, a surge to "
                 + $"{sea.SurgeMetres:F0} m, {sea.AirShare:P0} of it into the air");
        Log.Info($"  a hole {2.0 * sea.CraterRadius:F0} m across and {sea.CraterDepth:F0} m deep at "
                 + $"{0.12 * sea.WavePeriod:F1} s, then waves {sea.WaveLength:F0} m long at {sea.CrestSpeed:F0} m/s, "
                 + $"{sea.WaveHeight(1000.0):F1} m high 1 km out, the train {2.0 * sea.TrainHalfWidth(120.0):F0} m "
                 + "across two minutes on");
    }

    // A burst's share in the air below this many thresholds is a sound nobody hears.
    private const double LeastHeardShare = 0.01;

    /// <summary>Advances every cloud, fireball, glow, wave and aurora.</summary>
    public static void Update(double dtSim)
    {
        if (!double.IsFinite(dtSim)) return;

        Radioactivity.Update(dtSim);

        for (int i = _curtains.Count - 1; i >= 0; i--)
        {
            Curtain c = _curtains[i];
            c.Age += Math.Max(dtSim, 0.0);
            if (c.Leaving is { } gone) c.Leaving = gone + Math.Max(dtSim, 0.0);
            if (c.Age >= Aurora.LifeSeconds || c.Leaving >= LeaveSeconds) _curtains.RemoveAt(i);
        }

        for (int i = _waves.Count - 1; i >= 0; i--)
        {
            _waves[i].Age += Math.Max(dtSim, 0.0);
            if (_waves[i].Age >= RedWave.LifeSeconds) _waves.RemoveAt(i);
        }

        for (int i = _glows.Count - 1; i >= 0; i--)
        {
            _glows[i].Age += Math.Max(dtSim, 0.0);
            if (_glows[i].Age >= XRayGlow.LifeSeconds) _glows.RemoveAt(i);
        }

        if (_clouds.Count == 0 && _burning.Count == 0)
        {
            Fireball.Clear();
            return;
        }

        double step = Math.Max(0.0, dtSim);

        for (int i = _burning.Count - 1; i >= 0; i--)
        {
            _burning[i].Age += step;
            if (MushroomCloud.FlashAt(_burning[i].ChargeKg, _burning[i].Age, _burning[i].Height,
                                      _burning[i].AirRatio, _burning[i].ScaleHeightMetres).Spent)
            {
                _burning.RemoveAt(i);
            }
        }

        // The light is re-submitted per frame, so a frame with no flash in it has to say so.
        bool lit = false;

        for (int i = _clouds.Count - 1; i >= 0; i--)
        {
            Cloud cloud = _clouds[i];
            cloud.Age += step;

            if (cloud.Over) { _clouds.RemoveAt(i); continue; }
            if (cloud.Sea is not null) continue;

            // A thin-air burst is drawn as its debris shell alone, so it ends when the shell does.
            if (MushroomCloud.IsThin(cloud.AirRatio, cloud.ScaleHeightMetres) && cloud.Age >= DebrisShell.LifeSeconds)
            {
                _clouds.RemoveAt(i);
                continue;
            }

            MushroomCloud.Flash flash = MushroomCloud.FlashAt(cloud.ChargeKg, cloud.Age, cloud.Height,
                                                             cloud.AirRatio, cloud.ScaleHeightMetres);
            if (flash.Spent) continue;

            lit = true;

            // The ball is the cap: one object at two ages. On a law of its own the ball stops while
            // the cap it has become climbs away, leaving the ember in the stem.
            double3 riseCcf = cloud.Up * CapHeight(cloud.ChargeKg, cloud.Age, cloud.Height, cloud.AirRatio,
                                                   cloud.Gravity, cloud.ScaleHeightMetres);

            Fireball.Draw(cloud.Body.GetPositionEcl()
                          + (cloud.GroundCcf + riseCcf)
                                .Transform(cloud.Body.GetCce2Ccf().Inverse()),
                          flash.Radius,
                          new float3((float)flash.Colour.X, (float)flash.Colour.Y,
                                     (float)flash.Colour.Z),
                          (float)flash.Glow);
        }

        if (!lit) Fireball.Clear();
    }

    /// <summary>Forgets every cloud, for a scene that no longer contains them.</summary>
    public static void Clear()
    {
        _clouds.Clear();
        _burning.Clear();
        _scorches.Clear();
        _glows.Clear();
        _waves.Clear();
        _curtains.Clear();
        Radioactivity.Clear();
        _watch = null;
        BurstFlash.Reset();
        BurstSound.Clear();
        BlastArrivals.Clear();
        BlastShake.Clear();
        Fireball.Clear();
    }
}
