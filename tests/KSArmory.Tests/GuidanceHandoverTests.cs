using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// <see cref="MunitionProfile.Terminal"/>: a round that changes guidance on the way in.
///
/// <para>What the handover has to buy is a <em>behaviour</em> change rather than a label: the
/// midcourse mode and the terminal one differ in what steers the round, so each property is pinned
/// against the same flight with no handover declared.</para>
/// </summary>
public class GuidanceHandoverTests
{
    private static readonly object TargetHandle = new();
    private static readonly double3 NoGravity = new(0, 0, 0);

    // Datalinked out to the basket, then its own seeker: the AIM-120's shape, and the one a pack
    // describes with <Terminal>.
    private static MunitionProfile Amraam(TerminalPhase? terminal) => new()
    {
        Name = "two-phase",
        DisplayName = "two-phase",
        DragK = 0f,
        Guidance = GuidanceMode.CommandLink,
        Band = SeekerBand.Radar,
        SeekerFovDeg = 40f,
        NavConstant = 4f,
        MaxLateralG = 30f,
        BoostSeconds = 3f,
        BoostAccel = 200f,
        SeparationSeconds = 0.2f,
        FuseRadius = 10f,
        FuseArmSeconds = 0.5f,
        MaxFlightSeconds = 60f,
        Terminal = terminal,
    };

    // Flies down +X with the target held at a fixed offset, so the range closes only by the round's
    // own travel and the handover's range bound is the only thing that can trip.
    private static Interceptor Fly(MunitionProfile munition, double3 targetOffset, double seconds)
    {
        var round = new Interceptor(
            positionEcl: default,
            velocityEcl: new double3(munition.LaunchSpeed, 0, 0),
            TargetHandle,
            tube: 1,
            platformEcl: default,
            frameVelocityEcl: default) { Munition = munition };

        const double dt = 1.0 / 60.0;
        for (double t = 0.0; t < seconds && round.State == RoundState.Flying; t += dt)
        {
            round.Update(dt, new TargetState(targetOffset, Vec.Zero, 5.0, TargetHandle),
                         NoGravity, frameVelocityEcl: default, platformEcl: default, munition);
        }

        return round;
    }

    [Fact]
    public void ItFliesOnTheProfilesModeUntilTheHandoverRange()
    {
        MunitionProfile m = Amraam(new TerminalPhase(GuidanceMode.Seeker, RangeMetres: 2_000f, AfterSeconds: 0f));

        Interceptor far = Fly(m, new double3(20_000, 0, 0), seconds: 0.5);
        Assert.False(far.InTerminalPhase);
        Assert.Equal(GuidanceMode.CommandLink, ((IProjectile)far).Guidance);

        Interceptor near = Fly(m, new double3(1_500, 0, 0), seconds: 0.5);
        Assert.True(near.InTerminalPhase);
        Assert.Equal(GuidanceMode.Seeker, ((IProjectile)near).Guidance);
    }

    [Fact]
    public void ItHandsOverOnTimeWhenThatIsWhatTheWeaponStates()
    {
        MunitionProfile m = Amraam(new TerminalPhase(GuidanceMode.Seeker, RangeMetres: 0f, AfterSeconds: 2f));

        Assert.False(Fly(m, new double3(20_000, 0, 0), seconds: 1.0).InTerminalPhase);
        Assert.True(Fly(m, new double3(20_000, 0, 0), seconds: 2.5).InTerminalPhase);
    }

    /// <summary>
    /// The round is flown past its target, so the range opens again after the handover. Handing
    /// back would lose the seeker at the same range it gained it and oscillate there.
    /// </summary>
    [Fact]
    public void AHandoverIsOneWay()
    {
        MunitionProfile m = Amraam(new TerminalPhase(GuidanceMode.Seeker, RangeMetres: 600f, AfterSeconds: 0f));
        double3 abeam = new(0, 400, 0);

        Interceptor round = Fly(m, abeam, seconds: 6.0);

        Assert.True(Vec.Len(abeam - round.PositionEcl) > 600.0);
        Assert.True(round.InTerminalPhase);
    }

    /// <summary>
    /// The difference the handover makes, flown: a command link has no gimbal limit to lose, and
    /// the seeker it hands over to does.
    /// </summary>
    [Fact]
    public void OffAxisItSteersOnTheLinkAndStopsOnceItIsItsOwnSeeker()
    {
        double3 abeam = new(0, 3_000, 0);

        Interceptor linked = Fly(Amraam(null), abeam, seconds: 0.5);
        Assert.True(linked.SeekerInView);
        Assert.True(Vec.Len(linked.SteeringCommandEcl) > 0.0);

        MunitionProfile handing = Amraam(new TerminalPhase(GuidanceMode.Seeker, RangeMetres: 5_000f, AfterSeconds: 0f));
        Interceptor seeking = Fly(handing, abeam, seconds: 0.5);
        Assert.True(seeking.InTerminalPhase);
        Assert.False(seeking.SeekerInView);
        Assert.Equal(0.0, Vec.Len(seeking.SteeringCommandEcl));
    }

    [Fact]
    public void NoDecoyCanTakeItUntilItIsFlyingOnItsOwnSeeker()
    {
        MunitionProfile m = Amraam(new TerminalPhase(GuidanceMode.Seeker, RangeMetres: 2_000f, AfterSeconds: 0f));

        Assert.False(m.Seducible);
        Assert.False(m.SeducibleAs(GuidanceMode.CommandLink));
        Assert.True(m.SeducibleAs(GuidanceMode.Seeker));

        Assert.False(((IProjectile)Fly(m, new double3(20_000, 0, 0), seconds: 0.5)).Seducible);
        Assert.True(((IProjectile)Fly(m, new double3(1_500, 0, 0), seconds: 0.5)).Seducible);
    }

    [Fact]
    public void ARoundWithNoTerminalPhaseDeclaredNeverChangesMode()
    {
        MunitionProfile m = Amraam(null);

        Interceptor round = Fly(m, new double3(1_500, 0, 0), seconds: 0.5);
        Assert.False(round.InTerminalPhase);
        Assert.Equal(GuidanceMode.CommandLink, ((IProjectile)round).Guidance);
        Assert.Equal(GuidanceMode.CommandLink, m.GuidanceAt(terminal: true));
    }

    [Theory]
    [InlineData(2_000f, 0f, 1.0, 1_900.0, true)]
    [InlineData(2_000f, 0f, 90.0, 2_100.0, false)]
    [InlineData(0f, 8f, 9.0, 40_000.0, true)]
    [InlineData(0f, 8f, 7.0, 10.0, false)]
    [InlineData(0f, 0f, 90.0, 1.0, false)]
    public void EitherBoundHandsOverAndNeitherBoundNeverDoes(
        float rangeMetres, float afterSeconds, double age, double range, bool reached)
    {
        Assert.Equal(reached, new TerminalPhase(GuidanceMode.Seeker, rangeMetres, afterSeconds).Reached(age, range));
    }
}
