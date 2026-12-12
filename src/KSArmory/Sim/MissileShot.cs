using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// Whether a rail missile let go now would reach its target, found by flying the round itself — its boost,
/// drag, seeker cone, turn limit and fuse — against the futures the target could choose.
///
/// <para>A shot is good only if it hits in every one: the target holding the turn it is in, rolling out of
/// it, and turning tail on the shooter at its hardest
/// to run the round out of energy. A launch that needs the target to keep doing one
/// thing is a launch the target can spoil.</para>
/// </summary>
internal static class MissileShot
{
    private const double Step = 0.05;

    /// <summary>How a target could fly on from now.</summary>
    public enum Future
    {
        HoldsItsTurn,
        Straight,
        BreaksAway,
    }

    /// <summary>A shooter and target in one local frame: the air's, with gravity in it.</summary>
    public readonly record struct Geometry(double3 LaunchPosition, double3 LaunchVelocity, double3 LaunchDirection,
                                           double3 TargetPosition, double3 TargetVelocity, double3 TargetAcceleration,
                                           double TargetRadius, double TargetMaxAcceleration,
                                           double3 Gravity, double AirDensityRatio);

    public readonly record struct Verdict(bool Good, Future? Escape, double Seconds);

    public static Verdict Judge(MunitionProfile munition, in Geometry g)
    {
        double longest = 0.0;
        foreach (Future future in (Future[])[Future.HoldsItsTurn, Future.Straight, Future.BreaksAway])
        {
            if (!Hits(munition, g, future, out double seconds)) return new Verdict(false, future, seconds);
            longest = Math.Max(longest, seconds);
        }
        return new Verdict(true, null, longest);
    }

    public static bool Hits(MunitionProfile munition, in Geometry g, Future future, out double seconds)
    {
        var handle = new object();
        double3 velocity = g.LaunchVelocity + Vec.Unit(g.LaunchDirection) * munition.LaunchSpeed;
        var round = new Interceptor(g.LaunchPosition, velocity, handle, 1, g.LaunchPosition, Vec.Zero)
        {
            Munition = munition,
            LaunchFrameVelocityLocal = g.LaunchVelocity,
        };

        double3 position = g.TargetPosition, targetVelocity = g.TargetVelocity;
        double3 turn = future switch
        {
            Future.HoldsItsTurn => TurnRate(g.TargetVelocity, g.TargetAcceleration),
            _ => Vec.Zero,
        };
        seconds = 0.0;
        while (round.State == RoundState.Flying && seconds < munition.MaxFlightSeconds + Step)
        {
            if (future == Future.BreaksAway) turn = TurnTail(targetVelocity, position - g.LaunchPosition, g.TargetMaxAcceleration);
            // Sampled at the end of the step, as the frame hook hands a round its target.
            targetVelocity = Rotate(targetVelocity, turn * Step);
            position += targetVelocity * Step;
            seconds += Step;
            round.Update(Step, new TargetState(position, targetVelocity, g.TargetRadius, handle), g.Gravity,
                         Vec.Zero, g.LaunchPosition, munition, g.AirDensityRatio);
        }
        return round.State == RoundState.Detonated;
    }

    // The part of the acceleration across the flight path, as a rate of turn: a pull carried forward as a
    // fixed vector stops being across the path within a second at 9 g.
    private static double3 TurnRate(double3 velocity, double3 acceleration)
    {
        double speed2 = Vec.Dot(velocity, velocity);
        return speed2 > 1.0 ? Vec.Cross(velocity, acceleration) / speed2 : Vec.Zero;
    }

    // A turn at the target's hardest onto the bearing away from the shooter, ending there rather than
    // circling: a circle keeps the target where the round can reach it.
    private static double3 TurnTail(double3 velocity, double3 fromShooter, double maxAcceleration)
    {
        double speed = Vec.Len(velocity);
        double3 axis = Vec.Cross(velocity, fromShooter);
        if (speed < 1.0 || Vec.Len(axis) < 1e-9 * speed * Vec.Len(fromShooter))
        {
            // Dead ahead: already running. Dead astern: any way round will do.
            if (Vec.Dot(velocity, fromShooter) > 0.0) return Vec.Zero;
            axis = Vec.Cross(velocity, Math.Abs(velocity.Z) < 0.9 * speed ? new double3(0, 0, 1) : new double3(1, 0, 0));
        }
        double left = Vec.AngleBetween(velocity, fromShooter);
        double rate = Math.Min(maxAcceleration / speed, left / Step);
        return Vec.Unit(axis) * rate;
    }

    private static double3 Rotate(double3 v, double3 angle)
    {
        double a = Vec.Len(angle);
        if (a < 1e-12) return v;
        double3 k = angle / a;
        return v * Math.Cos(a) + Vec.Cross(k, v) * Math.Sin(a) + k * Vec.Dot(k, v) * (1.0 - Math.Cos(a));
    }
}
