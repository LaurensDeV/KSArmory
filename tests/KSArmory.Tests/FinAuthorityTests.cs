using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class FinAuthorityTests
{
    private static readonly object TargetHandle = new();
    private static readonly double3 NoGravity = new(0, 0, 0);

    // GuidanceDiscriminationTests' crosser, with no drag so the air changes nothing but the turn.
    private static (RoundState State, double Closest) FlyCrossing(float gPerKpa, double densityRatio)
    {
        var munition = new MunitionProfile { Name = "test", DisplayName = "test", DragK = 0f, LateralGPerKpa = gPerKpa };

        var round = new Interceptor(new double3(0, 0, 0), new double3(munition.LaunchSpeed, 0, 0), TargetHandle,
                                    tube: 1, platformEcl: default, frameVelocityEcl: default) { Munition = munition };

        double3 targetStart = new(2500, 0, 0);
        double3 targetVel = new(0, 250, 0);

        const double dt = 1.0 / 60.0;
        double t = 0.0;
        double closest = double.MaxValue;

        while (round.State == RoundState.Flying && t < 30.0)
        {
            double3 targetPos = targetStart + targetVel * t;
            closest = Math.Min(closest, Vec.Len(targetPos - round.PositionEcl));
            round.Update(dt, new TargetState(targetPos, targetVel, 5.0), NoGravity, frameVelocityEcl: default,
                         platformEcl: default, munition, densityRatio);
            t += dt;
        }

        return (round.State, closest);
    }

    [Fact]
    public void AnAirLimitedMissileStillHitsTheCrosserAtSeaLevel()
    {
        Assert.Equal(RoundState.Detonated, FlyCrossing(0.12f, 1.0).State);
    }

    [Fact]
    public void AnAirLimitedMissileMissesTheCrosserInAHundredthOfTheAir()
    {
        var (state, closest) = FlyCrossing(0.12f, 0.01);

        Assert.NotEqual(RoundState.Detonated, state);
        Assert.True(closest > 100.0, $"passed within {closest:F0} m on a hundredth of the air");
    }

    [Fact]
    public void WithNoAirLimitTheSameThinAirStillHits()
    {
        Assert.Equal(RoundState.Detonated, FlyCrossing(0f, 0.01).State);
    }

    [Fact]
    public void ZeroIgnoresTheAirAndAPositiveValueIsNothingInVacuum()
    {
        var free = new MunitionProfile { Name = "test", DisplayName = "test", MaxLateralG = 30f };
        var winged = new MunitionProfile { Name = "test", DisplayName = "test", MaxLateralG = 30f, LateralGPerKpa = 0.1f };

        Assert.Equal(free.MaxLateralAccel, free.LateralAccelLimit(500.0, 0.0));
        Assert.Equal(0.0, winged.LateralAccelLimit(500.0, 0.0));
        Assert.Equal(0.0, winged.LateralAccelLimit(double.NaN, 1.0));
    }

    [Fact]
    public void TheLimitIsLinearInDynamicPressureUnderTheStructuralCap()
    {
        var winged = new MunitionProfile { Name = "test", DisplayName = "test", MaxLateralG = 30f, LateralGPerKpa = 0.1f };

        // 0.5 * 1.225 * 0.1 * 300^2 = 5.5125 kPa, so 0.55125 g.
        Assert.Equal(0.55125 * 9.80665, winged.LateralAccelLimit(300.0, 0.1), 5);
        Assert.Equal(2.0 * winged.LateralAccelLimit(300.0, 0.1), winged.LateralAccelLimit(300.0, 0.2), 9);
        Assert.Equal(winged.MaxLateralAccel, winged.LateralAccelLimit(1500.0, 1.0));
    }

    [Fact]
    public void ATailKitSteersNothingAboveTheAir()
    {
        var kit = new MunitionProfile { Name = "kit", DisplayName = "kit", Guidance = GuidanceMode.Inertial, NavConstant = 3f, MaxLateralG = 0.4f, LateralGPerKpa = 0.014f };
        double3 toAim = new(400, 0, -5000);
        double3 gravity = new(0, 0, -9.8);
        double3 velocity = new(250, 0, -50);

        double3 inAir = TailKit.Command(toAim, -velocity, velocity, gravity, Vec.Zero, kit, 1.0);
        double3 inVacuum = TailKit.Command(toAim, -velocity, velocity, gravity, Vec.Zero, kit, 0.0);

        Assert.True(Vec.Len(inAir) > 0.0);
        Assert.Equal(0.0, Vec.Len(inVacuum));
    }
}
