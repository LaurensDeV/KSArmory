using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// A proximity-fused missile bursts where it passes nearest its target, not where it first comes
/// within the fuse's reach of it.
/// </summary>
[Collection("catalogue")]
public class ClosestApproachBurstTests
{
    private const double Radius = 8.0;

    // The planet's motion, oblique to every course flown here.
    private static readonly double3 Carrier = new(29_800 * 0.6, 29_800 * 0.8, 0);

    private readonly record struct Burst(RoundState State, double Miss, double Range, double AlongTrack,
                                         double3 Velocity, double3 TargetVelocity, double3 Offset);

    private static MunitionProfile Unsteered(string name)
    {
        MunitionProfile munition = Catalogue.MunitionNamed(name).Copy();
        munition.NavConstant = 0f;
        munition.GravityCompensation = 0f;
        munition.BoostSeconds = 0f;
        munition.BoostAccel = 0f;
        munition.DragK = 0f;
        munition.FuseArmSeconds = 0f;
        return munition;
    }

    /// <summary>
    /// Flies a round at a target 600 m off that passes <paramref name="offset"/> to one side of its course.
    /// <see cref="Burst.Range"/> is measured here, off both positions at the instant of the burst.
    /// </summary>
    private static Burst Fly(MunitionProfile munition, double offset, double speed = 800.0, double targetSpeed = 200.0,
                             double3 carrier = default, double dt = 1.0 / 60.0, double lifetime = 5.0)
    {
        double3 targetVelocity = carrier + new double3(targetSpeed, 0, 0);
        double3 target = new(600, offset, 0);
        double3 platform = Vec.Zero;
        var round = new Interceptor(Vec.Zero, carrier + new double3(speed, 0, 0), new object(), 1, Vec.Zero, carrier)
        {
            Munition = munition,
        };

        for (double t = 0; t < lifetime && round.State == RoundState.Flying; t += dt)
        {
            // The world has moved on before the round is stepped, as the engine hands it over.
            target += targetVelocity * dt;
            platform += carrier * dt;
            round.Update(dt, new TargetState(target, targetVelocity, Radius), Vec.Zero, carrier, platform, munition);
        }

        double3 atBurst = InFrame.AtBurst(target, targetVelocity, round.DetonationElapsedInFrame);
        double3 toTarget = atBurst - round.PositionEcl;
        double3 closing = Vec.Unit(round.VelocityEcl - targetVelocity);
        return new Burst(round.State, round.MissDistance, Vec.Len(toTarget), Vec.Dot(toTarget, closing),
                         round.VelocityEcl, targetVelocity, toTarget);
    }

    [Theory]
    [InlineData("AIM9J")]
    [InlineData("AIM120C")]
    [InlineData("57E6")]
    [InlineData("AGM88")]
    public void OnAHittingCourseItBurstsAtTheTargetRatherThanAtTheEdgeOfTheFusesReach(string name)
    {
        MunitionProfile munition = Unsteered(name);

        Burst burst = Fly(munition, offset: 0.0);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.True(burst.Range < 0.5, $"burst {burst.Range:F1} m from a target it was flying straight into "
                                       + $"(fuse {munition.FuseRadius} m + body {Radius} m)");
        Assert.Equal(burst.Range, burst.Miss, 3);
    }

    [Theory]
    [InlineData(4.0)]
    [InlineData(12.0)]
    [InlineData(21.0)]
    public void PassingToOneSideItBurstsWithTheTargetAbeam(double offset)
    {
        Burst burst = Fly(Unsteered("AIM120C"), offset);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.InRange(burst.Range, offset - 0.1, offset + 0.1);
        Assert.InRange(burst.AlongTrack, -0.1, 0.1);
    }

    [Fact]
    public void PassingOutsideTheFusesReachItNeverBursts()
        => Assert.Equal(RoundState.Flying, Fly(Unsteered("AIM120C"), offset: 14.0 + Radius + 0.5).State);

    [Theory]
    [InlineData("AIM9J")]
    [InlineData("AIM120C")]
    [InlineData("57E6")]
    public void SteeredAtACrossingTargetItBurstsWhereItPassedNearest(string name)
    {
        MunitionProfile munition = Catalogue.MunitionNamed(name);
        double3 target = new(5000, 0, 0);
        double3 targetVelocity = new(0, 220, 0);
        var round = new Interceptor(Vec.Zero, new double3(250, 0, 0), new object(), 1, Vec.Zero, Vec.Zero) { Munition = munition };
        const double dt = 1.0 / 60.0;

        for (double t = 0; t < 30.0 && round.State == RoundState.Flying; t += dt)
        {
            target += targetVelocity * dt;
            round.Update(dt, new TargetState(target, targetVelocity, Radius), Vec.Zero, Vec.Zero, Vec.Zero, munition);
        }

        double3 toTarget = InFrame.AtBurst(target, targetVelocity, round.DetonationElapsedInFrame) - round.PositionEcl;
        double along = Vec.Dot(toTarget, Vec.Unit(round.VelocityEcl - targetVelocity));

        Assert.Equal(RoundState.Detonated, round.State);
        Assert.InRange(along, -0.1, 0.1);
    }

    /// <summary>A tail chase closing slower than a sub-step can show still waits for the nearest point.</summary>
    [Fact]
    public void ClosingSlowlyItWaitsForTheNearestPoint()
    {
        Burst burst = Fly(Unsteered("AIM120C"), offset: 5.0, speed: 230.0, targetSpeed: 200.0, lifetime: 25.0);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.InRange(burst.Range, 4.9, 5.1);
    }

    /// <summary>One whose fuse arms when the nearest point is already behind it has nothing to wait for.</summary>
    [Fact]
    public void ArmingPastTheNearestPointItBurstsAtOnce()
    {
        MunitionProfile munition = Unsteered("AIM120C");
        // Nearest at 1.0 s, at 600 m/s of closing speed; armed 6 m past it.
        munition.FuseArmSeconds = 1.01f;

        Burst burst = Fly(munition, offset: 5.0);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.InRange(burst.Range, 5.1, 12.0);
        Assert.True(burst.AlongTrack < 0.0);
    }

    [Theory]
    [InlineData(1.0 / 60.0)]
    [InlineData(1.0 / 23.0)]
    [InlineData(1.0 / 144.0)]
    [InlineData(0.3)]
    public void ThePlanetsMotionAndTheFrameRateMoveNothing(double dt)
    {
        MunitionProfile munition = Unsteered("AIM120C");

        Burst still = Fly(munition, offset: 9.0);
        Burst carried = Fly(munition, offset: 9.0, carrier: Carrier, dt: dt);

        Assert.Equal(RoundState.Detonated, carried.State);
        Assert.InRange(carried.Range, still.Range - 0.05, still.Range + 0.05);
        Assert.InRange(carried.AlongTrack, -0.1, 0.1);
    }

    /// <summary>
    /// <see cref="Fragmentation.FuzeLead"/> is taken from the nearest point, so burst anywhere else the
    /// band leaves from the wrong place and passes the target by.
    /// </summary>
    [Theory]
    [InlineData("AIM9J", 6.0)]
    [InlineData("AIM120C", 10.0)]
    [InlineData("57E6", 10.0)]
    public void TheFragmentsReachATargetItPasses(string name, double offset)
    {
        MunitionProfile munition = Unsteered(name);
        FragmentSpray spray = FragmentSpray.Of(munition);

        Burst burst = Fly(munition, offset);
        double3 lead = Fragmentation.FuzeLead(spray, burst.Velocity, burst.TargetVelocity, burst.Miss);
        FragmentLoad load = Fragmentation.OnPart(spray, lead, burst.Velocity, burst.Velocity - burst.TargetVelocity,
                                                 burst.Offset, presentedAreaM2: 6.0, airKgPerM3: 0.0);

        Assert.True(load.ExpectedHits > 1.0, $"{load.ExpectedHits:F1} fragments on a part {burst.Range:F1} m away");
    }
}
