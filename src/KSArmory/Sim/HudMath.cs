using Brutal.Numerics;

namespace KSArmory;

/// <summary>The numbers an F-16's HUD shows, in the units it shows them.</summary>
public static class HudMath
{
    public const double FeetPerMetre = 3.28084;
    public const double KnotsPerMetrePerSecond = 1.943844;
    public const double FeetPerNauticalMile = 6076.12;

    /// <summary>The target range the gun sight's range arc unwinds from, ft.</summary>
    public const double RangeArcFullFeet = 12000.0;

    /// <summary>How far the closure caret moves round the pipper per knot, rad: a clock-hour per 100 kt.</summary>
    public const double CaretRadPerKnot = Math.PI / 6.0 / 100.0;

    /// <summary>
    /// What the airspeed scale reads: calibrated airspeed, taken as equivalent airspeed, which is the same
    /// below about Mach 0.6 and a few knots under it above.
    /// </summary>
    /// <param name="densityRatio">The air's density over sea level's.</param>
    public static double CalibratedKnots(double trueAirspeed, double densityRatio)
        => trueAirspeed * Math.Sqrt(Math.Max(densityRatio, 0.0)) * KnotsPerMetrePerSecond;

    /// <summary>Compass heading of a direction, 0 to 360, north through east; NaN looking straight up or down.</summary>
    public static double HeadingDeg(double3 direction, double3 north, double3 east)
    {
        double n = Vec.Dot(direction, north), e = Vec.Dot(direction, east);
        if (n * n + e * e < 1e-12) return double.NaN;
        double deg = double.RadiansToDegrees(Math.Atan2(e, n));
        return deg < 0.0 ? deg + 360.0 : deg;
    }

    /// <summary>
    /// Where a rung of the pitch ladder points: <paramref name="pitchDeg"/> above the horizon along a
    /// heading, so a rung drawn there lies on the real horizon's parallel.
    /// </summary>
    /// <param name="level">Unit, horizontal, along the heading.</param>
    public static double3 Rung(double3 level, double3 up, double pitchDeg)
    {
        double p = double.DegreesToRadians(pitchDeg);
        return level * Math.Cos(p) + up * Math.Sin(p);
    }

    /// <summary>How much of the pipper's range arc is left: whole at 12,000 ft and out, none at the target.</summary>
    public static double RangeArcFraction(double rangeMetres)
        => Math.Clamp(rangeMetres * FeetPerMetre / RangeArcFullFeet, 0.0, 1.0);

    /// <summary>
    /// The closure caret's angle clockwise from twelve o'clock, rad: a clock-hour per 100 kt closing,
    /// anticlockwise opening, held inside half a turn either way.
    /// </summary>
    public static double ClosureCaretRad(double closingMetresPerSecond)
        => Math.Clamp(closingMetresPerSecond * KnotsPerMetrePerSecond * CaretRadPerKnot, -Math.PI, Math.PI);

    /// <summary>The closing speed, positive closing, between two positions moving at two velocities.</summary>
    public static double Closing(double3 ownPosition, double3 ownVelocity, double3 targetPosition, double3 targetVelocity)
    {
        double3 offset = targetPosition - ownPosition;
        double range = Vec.Len(offset);
        return range > 0.0 ? -Vec.Dot(targetVelocity - ownVelocity, offset) / range : 0.0;
    }
}
