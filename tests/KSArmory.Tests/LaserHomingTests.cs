using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// <see cref="GuidanceMode.LaserHoming"/>: a round that homes on a laser spot rather than on a
/// track, so what it is fired at is a mark somebody else may be holding.
///
/// <para>The flight is <see cref="GuidanceMode.SemiActive"/>'s — both ride
/// <see cref="MunitionProfile.NeedsIllumination"/> — so what is pinned here is what separates them:
/// the mark moves with whatever is being lased, and the round must see it even where it was sent by
/// hand.</para>
/// </summary>
public class LaserHomingTests
{
    private static readonly object Pod = new();
    private static readonly double3 NoGravity = new(0, 0, 0);

    private static MunitionProfile Hellfire() => new()
    {
        Name = "laser",
        DisplayName = "laser",
        DragK = 0f,
        Guidance = GuidanceMode.LaserHoming,
        SeekerFovDeg = 30f,
        NavConstant = 4f,
        MaxLateralG = 15f,
        BoostSeconds = 2f,
        BoostAccel = 250f,
        SeparationSeconds = 0.2f,
        FuseRadius = 10f,
        FuseArmSeconds = 0.5f,
        MaxFlightSeconds = 40f,
    };

    private static Interceptor Fired(MunitionProfile munition, object? at = null)
        => new(positionEcl: default,
               velocityEcl: new double3(munition.LaunchSpeed, 0, 0),
               at,
               tube: 1,
               platformEcl: default,
               frameVelocityEcl: default) { Munition = munition };

    // A mark on something moving, and the velocity of what it lies on, which is what SpotSearch
    // answers beside it: handed a bare point the round flies PN onto a place that jumps each frame.
    private static double3 Mark(double t) => new(6_000, 700 + (MarkSpeed * t), 0);
    private static readonly double3 MarkVelocity = new(0, MarkSpeed, 0);
    private const double MarkSpeed = 90.0;

    /// <param name="lasing">Whether anybody is holding the mark at that moment.</param>
    /// <returns>
    /// How near it came to the mark, which is not <c>ClosestApproach</c>: that is measured against
    /// whatever was handed in, and an unlit round is handed the place it was sent. Per frame, so a
    /// few metres optimistic at these closing speeds.
    /// </returns>
    private static (RoundState State, double MarkMiss) Fly(Func<double, bool> lasing,
                                                           MunitionProfile? profile = null)
    {
        MunitionProfile munition = profile ?? Hellfire();
        Interceptor round = Fired(munition, Pod);

        const double dt = 1.0 / 60.0;
        double t = 0.0;
        double miss = double.PositiveInfinity;

        while (round.State == RoundState.Flying && t < 30.0)
        {
            double next = t + dt;

            // What WeaponSystem.SampleTarget hands it: the spot while there is one, otherwise where
            // it was sent, unlit. The last mark is deliberately not remembered -- a spot is a place
            // somebody is holding, and a round that kept one would fly at a stale designation.
            var state = lasing(next)
                ? new TargetState(Mark(next), MarkVelocity, 0.0, Pod)
                : new TargetState(new double3(6_000, 700, 0), Vec.Zero, 0.0, Pod, Illuminated: false);

            round.Update(dt, state, NoGravity, frameVelocityEcl: default, platformEcl: default, munition);
            miss = Math.Min(miss, Vec.Len(round.PositionEcl - Mark(next)));
            t = next;
        }

        return (round.State, miss);
    }

    [Fact]
    public void ItArrivesOnAMarkThatIsMovingWithWhatIsBeingLased()
    {
        (RoundState state, double miss) = Fly(_ => true);

        Assert.Equal(RoundState.Detonated, state);
        Assert.True(miss < 20.0, $"missed the mark by {miss:F1} m");
    }

    /// <summary>
    /// The counter: the designator stops lasing and the round coasts, where the same flight marked
    /// the whole way is a hit. Its fuse is still armed, so a mark coming back is still an engagement.
    /// </summary>
    [Fact]
    public void NobodyLasingLeavesItCoastingPastTheMark()
    {
        (RoundState state, double miss) = Fly(t => t < 2.0);

        Assert.NotEqual(RoundState.Detonated, state);
        Assert.True(miss > 500.0, $"missed the mark by only {miss:F1} m");
    }

    [Fact]
    public void TheMarkComingBackPutsItBackOnTheEngagement()
    {
        (RoundState state, double miss) = Fly(t => t is < 1.0 or > 2.0);

        Assert.Equal(RoundState.Detonated, state);
        Assert.True(miss < 20.0, $"missed the mark by {miss:F1} m");
    }

    /// <summary>
    /// What separates it from every other round sent to a place: an operator's designation waives
    /// the seeker cone, because the operator has said what they want — but a laser round's target
    /// <em>is</em> the mark, so one it cannot see is one it cannot fly at.
    /// </summary>
    [Theory]
    [InlineData(GuidanceMode.LaserHoming, false)]
    [InlineData(GuidanceMode.Seeker, true)]
    public void AMarkOutsideTheSeekerConeIsNotFlownAtEvenAtADesignatedPlace(GuidanceMode mode, bool steers)
    {
        MunitionProfile munition = Hellfire();
        munition.Guidance = mode;

        Interceptor round = Fired(munition, Pod);
        round.Aimpoint = Aimpoint.OnGround(Pod, default, new double3(-400, 300, 0), Vec.Zero);

        // Behind it and off to one side, so outside any cone and with the line of sight turning:
        // dead astern PN commands nothing whatever the seeker can see. Flown past separation, before
        // which nothing steers either.
        for (double t = 0.0; t < 0.5; t += 1.0 / 60.0)
        {
            round.Update(1.0 / 60.0, new TargetState(new double3(-400, 300, 0), Vec.Zero, 0.0, Pod),
                         NoGravity, frameVelocityEcl: default, platformEcl: default, munition);
        }

        Assert.Equal(steers, round.SeekerInView);
        Assert.Equal(steers, Vec.Len(round.SteeringCommandEcl) > 0.0);
    }

    /// <summary>
    /// And the mode is what asks for light: the flag reaches it because
    /// <see cref="MunitionProfile.NeedsIllumination"/> says so, not because anything downstream
    /// tests for one mode.
    /// </summary>
    [Theory]
    [InlineData(GuidanceMode.LaserHoming, true)]
    [InlineData(GuidanceMode.SemiActive, true)]
    [InlineData(GuidanceMode.Seeker, false)]
    [InlineData(GuidanceMode.AntiRadiation, false)]
    [InlineData(GuidanceMode.CommandLink, false)]
    [InlineData(GuidanceMode.Inertial, false)]
    [InlineData(GuidanceMode.None, false)]
    public void OnlyTheTwoModesThatCannotFindATargetAloneNeedIllumination(GuidanceMode mode, bool needs)
    {
        Assert.Equal(needs, MunitionProfile.NeedsIllumination(mode));
    }

    /// <summary>
    /// A laser seeker is a seeker, so it is seduced by nothing a decoy can do: a flare is heat and
    /// chaff is a return, and neither is a spot on its code.
    /// </summary>
    [Fact]
    public void NoDecoySeducesIt()
    {
        MunitionProfile munition = Hellfire();

        // Whatever band it declares: SeekerBand defaults to Radar, so a pack writing a laser round
        // says nothing about one and a round seduced by chaff would be the quiet answer.
        foreach (SeekerBand band in Enum.GetValues<SeekerBand>())
        {
            munition.Band = band;
            Assert.False(munition.SeducibleAs(GuidanceMode.LaserHoming));
        }
    }
}
