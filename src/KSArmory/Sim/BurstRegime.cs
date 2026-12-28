namespace KSArmory;

/// <summary>
/// Which of a burst's behaviours the air it went off in switches on, each keyed on the physics that
/// decides it rather than on one density: pressure for the blast, the fireball against the scale height
/// for the mushroom, and the column above for whether X-rays escape. Each gives Earth's threshold on
/// Earth and moves by what actually differs on another body.
/// </summary>
internal static class BurstRegime
{
    /// <summary>
    /// Whether a body's air does anything to a burst at all. A declared atmosphere height is not air: KSA
    /// gives Io, Triton and Pluto one, and at 7e-9 to 1e-4 of Earth's sea level there is no front to run, no
    /// column to rise and nothing to carry a sound. Every other regime here already reads those as vacuum;
    /// only the airless renderer was left out, so a burst there was drawn as an air burst in no air.
    /// </summary>
    public static bool AirBears(BodyAir body)
        => body.HasAir && body.SeaLevelDensity > LeastBearingAir * AmbientAir.ReferenceDensityKgPerM3;

    /// <summary>
    /// The thinnest sea-level air a burst does anything in, against Earth's. A thousandth of Earth's is the
    /// air about 48 km up there -- already well above <see cref="MushroomCloud.ThinAirRatio"/>, where the
    /// mushroom stops -- so a body whose whole atmosphere is thinner than that has none a burst can use.
    /// </summary>
    public const double LeastBearingAir = 1.0e-3;

    /// <summary>Whether the burst makes a blast at all.</summary>
    public static bool Blasts(double chargeKg, AmbientAir burstAir) => BlastAltitude.Efficiency(chargeKg, burstAir) > 0.0;

    /// <summary>
    /// Whether the burst stands as a mushroom rather than rising as a ball
    /// (<see cref="MushroomCloud.ThinAirRatioFor"/>). Air nobody could read stands one: a failed lookup
    /// should not be what turns a column into a ball.
    /// </summary>
    public static bool StandsAsMushroom(AmbientAir burstAir, double scaleHeightMetres)
        => !burstAir.Known || !MushroomCloud.IsThin(burstAir.DensityRatio, scaleHeightMetres);

    // Condensation needs the moist air under the tropopause, which on Earth is about 11 km, 0.25 of sea
    // level's density; by 16 km, 0.13, the air is dry. Keyed on density so a wet body's tropopause lands
    // where its air thins to the same.
    private const double WetAbove = 0.25;
    private const double DryBelow = 0.13;

    /// <summary>
    /// How dry the air at the burst is for condensation, from none to one: one on a body that raises
    /// none at all, and from 11 to 16 km on Earth, above which Tightrope's ball raised no white cap and
    /// no Wilson cloud. It removes condensation and never the ground's own dust.
    /// </summary>
    public static double Dryness(BodyAir body, double burstAltitude)
    {
        if (!body.Condenses) return 1.0;

        double air = body.AirAt(burstAltitude).DensityRatio;
        if (!(air < WetAbove)) return 0.0;
        if (!(air > DryBelow)) return 1.0;

        double x = Math.Log(WetAbove / air) / Math.Log(WetAbove / DryBelow);
        return x * x * (3.0 - (2.0 * x));
    }

    /// <summary>
    /// Whether the burst is above enough air for its X-rays to escape to the layer rather than being
    /// stopped round the ball: the column above it lighter than the one <see cref="XRayGlow.AirRatio"/>
    /// has under Earth's scale height, over the body's opacity.
    /// </summary>
    public static bool XRaysEscape(BodyAir body, double burstAltitude)
    {
        if (!body.HasAir) return true;

        double threshold = XRayGlow.AirRatio * AmbientAir.ReferenceDensityKgPerM3
                           * MushroomCloud.ReferenceScaleHeightMetres
                           / Math.Max(body.Traits.XRayOpacity, 1.0e-6);
        return body.ColumnAbove(burstAltitude) < threshold;
    }
}
