using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class AirframeTests
{
    private static readonly object TargetHandle = new();
    private static readonly double3 NoGravity = new(0, 0, 0);
    private static readonly double3 Along = new(300, 0, 0);
    private static readonly double3 Across = new(0, 100, 0);

    private static MunitionProfile Missile(float lag = 0f, float alphaDeg = 0f) => new()
    {
        Name = "test", DisplayName = "test", DragK = 0f,
        LateralGPerKpa = 0.12f, AirframeLagSeconds = lag, MaxAngleOfAttackDeg = alphaDeg,
    };

    [Fact]
    public void WithNoLagTheBodyTakesTheCommandAtOnce()
    {
        Assert.Equal(Across, Airframe.Respond(Vec.Zero, Across, Along, 1000.0, 0.005, Missile()));
    }

    [Fact]
    public void TheLagReachesOneLessOneOverEAfterItsTimeConstant()
    {
        double3 got = Airframe.Respond(Vec.Zero, Across, Along, 1000.0, 0.25, Missile(lag: 0.25f));

        Assert.Equal(100.0 * (1.0 - Math.Exp(-1.0)), Vec.Len(got), 9);
    }

    [Fact]
    public void TheLagDoesNotDependOnTheSubStep()
    {
        MunitionProfile m = Missile(lag: 0.3f);
        double3 once = Airframe.Respond(Vec.Zero, Across, Along, 1000.0, 0.1, m);

        double3 tenths = Vec.Zero;
        for (int i = 0; i < 10; i++) tenths = Airframe.Respond(tenths, Across, Along, 1000.0, 0.01, m);

        Assert.Equal(Vec.Len(once), Vec.Len(tenths), 9);
    }

    [Fact]
    public void ALaggedTurnStaysSquareToTheFlightPathAndUnderTheLimit()
    {
        double3 got = Airframe.Respond(new double3(0, 80, 0), Across, new double3(300, 300, 0), 20.0, 0.1,
                                       Missile(lag: 0.3f));

        Assert.True(Math.Abs(Vec.Dot(got, Vec.Unit(new double3(300, 300, 0)))) < 1e-9);
        Assert.True(Vec.Len(got) <= 20.0 + 1e-9);
    }

    [Fact]
    public void InducedDragIsZeroWithoutAPullOrAnAngle()
    {
        Assert.Equal(Vec.Zero, Airframe.InducedDrag(Vec.Zero, Along, 1.0, Missile(alphaDeg: 20f)));
        Assert.Equal(Vec.Zero, Airframe.InducedDrag(Across, Along, 1.0, Missile()));
    }

    [Fact]
    public void AFullPullCostsItsSizeTimesTheTangentOfTheMaxAngleAgainstTheAirflow()
    {
        MunitionProfile m = Missile(alphaDeg: 20f);
        double full = m.LateralGPerKpa * (0.5e-3 * 1.225 * 300.0 * 300.0) * 9.80665;

        double3 drag = Airframe.InducedDrag(new double3(0, full, 0), Along, 1.0, m);

        Assert.Equal(full * Math.Tan(double.DegreesToRadians(20.0)), Vec.Len(drag), 6);
        Assert.True(Vec.Dot(drag, Along) < 0.0);
    }

    // GuidanceDiscriminationTests' crosser, breaking hard away at 1.2 km. Closer than about 800 m the break
    // moves it too little against the fuse for any lag to matter, and the outcome flickers with the fuse geometry.
    private static (RoundState State, double Closest) FlyAgainstABreak(MunitionProfile munition, double breakAt = 1200.0)
    {
        var round = new Interceptor(new double3(0, 0, 0), new double3(munition.LaunchSpeed, 0, 0), TargetHandle,
                                    tube: 1, platformEcl: default, frameVelocityEcl: default) { Munition = munition };

        double3 targetPos = new(2500, 0, 0);
        double3 targetVel = new(0, 250, 0);
        bool breaking = false;

        const double dt = 1.0 / 60.0;
        double t = 0.0;
        double closest = double.MaxValue;

        while (round.State == RoundState.Flying && t < 30.0)
        {
            double range = Vec.Len(targetPos - round.PositionEcl);
            closest = Math.Min(closest, range);
            breaking |= range < breakAt;

            if (breaking)
            {
                // 9 g square to its own velocity, turning away from the round.
                double3 away = Vec.RejectFrom(targetPos - round.PositionEcl, targetVel);
                targetVel += Vec.Unit(away.Equals(Vec.Zero) ? new double3(0, 0, 1) : away) * (9.0 * 9.80665 * dt);
            }
            targetPos += targetVel * dt;

            round.Update(dt, new TargetState(targetPos, targetVel, 5.0), NoGravity, frameVelocityEcl: default,
                         platformEcl: default, munition, 1.0);
            t += dt;
        }

        return (round.State, closest);
    }

    [Fact]
    public void AnAirframeThatTurnsAtOnceHitsATargetBreakingLate()
    {
        Assert.Equal(RoundState.Detonated, FlyAgainstABreak(Missile()).State);
    }

    [Fact]
    public void AShippedLagStillHitsTheSameBreak()
    {
        Assert.Equal(RoundState.Detonated, FlyAgainstABreak(Missile(lag: 0.3f)).State);
    }

    [Fact]
    public void ASlowAirframeIsBeatenByTheSameBreak()
    {
        var (state, closest) = FlyAgainstABreak(Missile(lag: 1.5f));

        Assert.NotEqual(RoundState.Detonated, state);
        Assert.True(closest > 50.0, $"a 1.5 s airframe still passed within {closest:F1} m");
    }

    [Fact]
    public void TurningCostsTheRoundSpeed()
    {
        static double SpeedAfterAPull(float alphaDeg)
        {
            MunitionProfile m = Missile(alphaDeg: alphaDeg);
            m.BoostSeconds = 0f;
            var round = new Interceptor(new double3(0, 0, 0), new double3(600, 0, 0), TargetHandle,
                                        tube: 1, platformEcl: default, frameVelocityEcl: default) { Munition = m };

            // Abeam and holding still, so it pulls hard the whole way.
            for (int i = 0; i < 60; i++)
            {
                round.Update(1.0 / 60.0, new TargetState(new double3(0, 3000, 0), Vec.Zero, 5.0), NoGravity,
                             frameVelocityEcl: default, platformEcl: default, m, 1.0);
            }

            return Vec.Len(round.VelocityEcl);
        }

        double free = SpeedAfterAPull(0f);
        double paid = SpeedAfterAPull(20f);

        Assert.True(paid < free - 50.0, $"a second of hard pull left {paid:F0} m/s against {free:F0} m/s free");
    }
}
