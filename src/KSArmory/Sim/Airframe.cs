using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// What a steering round's body does with the turn it is commanded: it gets there after a lag, and
/// the angle of attack that holds the turn drags it back.
/// </summary>
internal static class Airframe
{
    /// <summary>
    /// The lateral acceleration the body has after <paramref name="seconds"/>, following
    /// <paramref name="command"/> by <see cref="MunitionProfile.AirframeLagSeconds"/>, square to the
    /// flight path and under <paramref name="limit"/>.
    /// </summary>
    /// <param name="achieved">What the body had at the start of the step.</param>
    /// <param name="localVelocity">The round's velocity through the air.</param>
    /// <param name="limit">What the air and the structure allow now (m/s²).</param>
    public static double3 Respond(double3 achieved, double3 command, double3 localVelocity, double limit,
                                  double seconds, MunitionProfile munition)
    {
        if (!Vec.IsFinite(command)) command = Vec.Zero;
        if (!(munition.AirframeLagSeconds > 0f) || !Vec.IsFinite(achieved)) return command;

        // Exact for a held command, so the sub-step length does not change the lag.
        double follow = 1.0 - Math.Exp(-seconds / munition.AirframeLagSeconds);
        double3 next = achieved + ((command - achieved) * follow);

        if (!Vec.Len2(localVelocity).Equals(0.0)) next = Vec.RejectFrom(next, localVelocity);
        return Vec.ClampLength(next, Math.Max(0.0, limit));
    }

    /// <summary>
    /// The drag the angle of attack holding <paramref name="lateral"/> costs, along the airflow (m/s²).
    /// Normal force is taken as linear in the angle up to <see cref="MunitionProfile.MaxAngleOfAttackDeg"/>,
    /// where it reaches what <see cref="MunitionProfile.LateralGPerKpa"/> gives, and is tilted back by it.
    /// </summary>
    public static double3 InducedDrag(double3 lateral, double3 localVelocity, double densityRatio,
                                      MunitionProfile munition)
    {
        if (!(munition.MaxAngleOfAttackDeg > 0f) || !(munition.LateralGPerKpa > 0f)) return Vec.Zero;

        double speed = Vec.Len(localVelocity);
        double pull = Vec.Len(lateral);
        if (!(speed > 1e-6) || !(pull > 0.0) || !double.IsFinite(pull)) return Vec.Zero;

        double kpa = 0.5e-3 * Medium.ReferenceDensityKgPerM3 * densityRatio * speed * speed;
        double airLimit = munition.LateralGPerKpa * kpa * 9.80665;
        if (!(airLimit > 0.0) || !double.IsFinite(airLimit)) return Vec.Zero;

        double alpha = Math.Min(1.0, pull / airLimit) * double.DegreesToRadians(munition.MaxAngleOfAttackDeg);
        return localVelocity * (-pull * Math.Tan(alpha) / speed);
    }
}
