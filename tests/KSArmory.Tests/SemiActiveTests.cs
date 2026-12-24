using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// <see cref="GuidanceMode.SemiActive"/>: a round that holds its target on the launcher's own
/// transmission, so what defeats it is breaking the <em>illuminator's</em> track rather than its own.
///
/// <para>Each property is pinned by a pair — the same engagement illuminated and not — because a
/// round that hits while lit proves only that it can fly.</para>
/// </summary>
public class SemiActiveTests
{
    private static readonly object TargetHandle = new();
    private static readonly double3 NoGravity = new(0, 0, 0);

    private static MunitionProfile Sparrow() => new()
    {
        Name = "sarh",
        DisplayName = "sarh",
        DragK = 0f,
        Guidance = GuidanceMode.SemiActive,
        Band = SeekerBand.Radar,
        SeekerFovDeg = 60f,
        NavConstant = 4f,
        MaxLateralG = 25f,
        BoostSeconds = 3f,
        BoostAccel = 250f,
        SeparationSeconds = 0.2f,
        FuseRadius = 12f,
        FuseArmSeconds = 0.5f,
        MaxFlightSeconds = 40f,
    };

    /// <param name="illuminated">
    /// Whether the launcher is lighting the target, as a function of flight time: a set that shuts
    /// down part way, or one that never lit it at all.
    /// </param>
    private static (RoundState State, double Closest, bool SteeredWhileDark) Fly(
        Func<double, bool> illuminated, MunitionProfile? profile = null, double crossingSpeed = 0.0)
    {
        MunitionProfile munition = profile ?? Sparrow();

        var round = new Interceptor(
            positionEcl: default,
            velocityEcl: new double3(munition.LaunchSpeed, 0, 0),
            TargetHandle,
            tube: 1,
            platformEcl: default,
            frameVelocityEcl: default) { Munition = munition };

        double3 At(double t) => new(6_000, 800 + (crossingSpeed * t), 0);
        double3 velocity = new(0, crossingSpeed, 0);

        const double dt = 1.0 / 60.0;
        double t = 0.0;
        bool steeredWhileDark = false;

        while (round.State == RoundState.Flying && t < 30.0)
        {
            double next = t + dt;
            round.Update(dt, new TargetState(At(next), velocity, 5.0, TargetHandle,
                                             Emitting: true, Illuminated: illuminated(next)),
                         NoGravity, frameVelocityEcl: default, platformEcl: default, munition);

            if (!illuminated(next) && Vec.Len(round.SteeringCommandEcl) > 0.0) steeredWhileDark = true;
            t = next;
        }

        // The round's own, which is measured per sub-step: sampled once a frame it reads 4 m long at
        // these closing speeds, which is most of a fuse radius.
        return (round.State, round.ClosestApproach, steeredWhileDark);
    }

    [Fact]
    public void LitTheWholeWayItHitsACrossingTarget()
    {
        (RoundState state, double closest, _) = Fly(_ => true, crossingSpeed: 150.0);

        Assert.Equal(RoundState.Detonated, state);
        Assert.True(closest < 20.0, $"closest {closest:F1} m");
    }

    /// <summary>
    /// The counter, and the whole point of the mode: the set stops lighting it and the round coasts
    /// on, where the same engagement lit is a hit.
    /// </summary>
    [Fact]
    public void TheSetShuttingDownLeavesItCoastingPastTheTarget()
    {
        (RoundState state, double closest, bool steeredWhileDark) = Fly(t => t < 2.0, crossingSpeed: 150.0);

        Assert.NotEqual(RoundState.Detonated, state);
        Assert.True(closest > 100.0, $"closest {closest:F1} m");
        Assert.False(steeredWhileDark);
    }

    /// <summary>
    /// Unlit it keeps its target rather than losing it, so illumination coming back puts it back on
    /// the engagement. A null target instead would end the flight at the first flicker.
    /// </summary>
    [Fact]
    public void IlluminationComingBackPutsItBackOnTheTarget()
    {
        (RoundState state, double closest, _) = Fly(t => t is < 1.0 or > 2.0, crossingSpeed: 150.0);

        Assert.Equal(RoundState.Detonated, state);
        Assert.True(closest < 20.0, $"closest {closest:F1} m");
    }

    /// <summary>
    /// The fuse is not the seeker: a round flown onto its target by the last of the illumination
    /// still goes off, which is what makes losing the light a miss rather than a dud.
    /// </summary>
    [Fact]
    public void TheFuseStillFiresOnATargetItIsNoLongerBeingShown()
    {
        MunitionProfile m = Sparrow();
        m.NavConstant = 0f;

        var round = new Interceptor(
            positionEcl: default,
            velocityEcl: new double3(200, 0, 0),
            TargetHandle,
            tube: 1,
            platformEcl: default,
            frameVelocityEcl: default) { Munition = m };

        const double dt = 1.0 / 60.0;
        for (double t = 0.0; t < 10.0 && round.State == RoundState.Flying; t += dt)
        {
            round.Update(dt, new TargetState(new double3(1_000, 0, 0), Vec.Zero, 5.0, TargetHandle,
                                             Emitting: true, Illuminated: false),
                         NoGravity, frameVelocityEcl: default, platformEcl: default, m);
        }

        Assert.Equal(RoundState.Detonated, round.State);
    }

    /// <summary>
    /// And the flag reaches only the rounds that need it: every other mode is handed the same unlit
    /// target and flies as it always did.
    /// </summary>
    [Theory]
    [InlineData(GuidanceMode.Seeker)]
    [InlineData(GuidanceMode.CommandLink)]
    public void NoOtherModeNoticesTheIllumination(GuidanceMode mode)
    {
        MunitionProfile m = Sparrow();
        m.Guidance = mode;

        (RoundState state, double closest, _) = Fly(_ => false, m, crossingSpeed: 150.0);

        Assert.Equal(RoundState.Detonated, state);
        Assert.True(closest < 20.0, $"closest {closest:F1} m");
    }
}
