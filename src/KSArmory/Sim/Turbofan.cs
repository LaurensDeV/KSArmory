namespace KSArmory;

/// <summary>An afterburning turbofan's published ratings, sea level and standing still.</summary>
/// <param name="DryThrustN">Full military power.</param>
/// <param name="WetThrustN">Full afterburner.</param>
/// <param name="DryTsfc">Fuel per newton per second at military power, kg/(N s).</param>
/// <param name="WetTsfc">At full afterburner.</param>
/// <param name="AfterburnerFrom">The throttle past which the afterburner lights.</param>
public sealed record TurbofanSpec(double DryThrustN, double WetThrustN, double DryTsfc, double WetTsfc,
                                  double AfterburnerFrom);

/// <summary>
/// What a jet engine gives for a throttle in the air it is in, after Rhen's Procedural Aeronautics, which
/// makes its jets the same way: KSA burns only rockets, so the rocket's thrust and fuel flow are replaced
/// with these. Thrust lapses with density to the 0.7 and gains with ram; nothing burns without air.
/// </summary>
public static class Turbofan
{
    public const double SeaLevelDensity = 1.225;
    public const double DensityLapse = 0.7;
    public const double RamGainPerMach = 0.35;
    public const double RamMachCap = 2.0;

    /// <summary>One lb/lbf/h, the unit specific fuel consumption is published in, as kg/(N s).</summary>
    public const double PoundPerPoundHour = 1.0 / (3600.0 * 9.80665);

    /// <returns>Thrust, N, and the fuel it burns, kg/s.</returns>
    public static (double ThrustN, double FuelKgPerS) At(TurbofanSpec spec, double throttle, double densityKgPerM3, double mach)
    {
        if (!(throttle > 0.0) || !(densityKgPerM3 > 0.0)) return (0.0, 0.0);

        double t = Math.Min(throttle, 1.0);
        double lapse = Math.Pow(densityKgPerM3 / SeaLevelDensity, DensityLapse)
                       * (1.0 + RamGainPerMach * Math.Clamp(mach, 0.0, RamMachCap));
        if (t <= spec.AfterburnerFrom)
        {
            double dry = spec.DryThrustN * t / spec.AfterburnerFrom * lapse;
            return (dry, dry * spec.DryTsfc);
        }

        double f = (t - spec.AfterburnerFrom) / (1.0 - spec.AfterburnerFrom);
        double military = spec.DryThrustN * lapse, full = spec.WetThrustN * lapse;
        double thrust = military + (full - military) * f;
        double fuel = military * spec.DryTsfc + (full * spec.WetTsfc - military * spec.DryTsfc) * f;
        return (thrust, fuel);
    }
}
