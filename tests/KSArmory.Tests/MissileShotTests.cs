using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

[Collection("catalogue")]
public class MissileShotTests
{
    private static readonly double3 Gravity = new(0, 0, -9.81);

    // Shooter at the origin flying +Y at 250 m/s, 3 km up; the target at a range and bearing off the nose,
    // flying at a heading relative to the shooter's, pulling a load across its path.
    private static MissileShot.Geometry At(double range, double offDeg, double headingDeg, double pullG)
    {
        double off = double.DegreesToRadians(offDeg), hdg = double.DegreesToRadians(headingDeg);
        double3 to = new(Math.Sin(off), Math.Cos(off), 0);
        double3 v = new double3(Math.Sin(hdg), Math.Cos(hdg), 0) * 250.0;
        double3 across = new double3(Math.Cos(hdg), -Math.Sin(hdg), 0) * (pullG * 9.81);
        return new MissileShot.Geometry(Vec.Zero, new double3(0, 250, 0), new double3(0, 1, 0),
                                        to * range, v, across, 5.0, 9.0 * 9.81, Gravity, 0.74);
    }

    [Theory]
    [InlineData("AIM9J")]
    [InlineData("AIM120C")]
    public void AHeadOnShotFromFiveKilometresIsGoodWhateverTheTargetDoes(string name)
    {
        var verdict = MissileShot.Judge(Catalogue.MunitionNamed(name), At(5000, 8, 180, 9));

        Assert.True(verdict.Good, $"escaped by {verdict.Escape}");
    }

    // Inside both the envelope and the seeker cone, which is all the fire ladder asks.
    [Fact]
    public void ACloseShotAtACrosserPullingNineGIsNot()
    {
        MunitionProfile amraam = Catalogue.MunitionNamed("AIM120C");
        Assert.InRange(1500.0, amraam.MinRange, amraam.MaxRange);
        Assert.True(24.0 < amraam.SeekerFovDeg / 2.0);

        var verdict = MissileShot.Judge(amraam, At(1500, 24, 90, 9));

        Assert.False(verdict.Good);
    }

    [Fact]
    public void AShotThatHitsATargetFlyingOnIsRefusedWhenATurnTailEscapesIt()
    {
        MunitionProfile sidewinder = Catalogue.MunitionNamed("AIM9J");
        MissileShot.Geometry g = At(800, 0, 180, 0);

        Assert.True(MissileShot.Hits(sidewinder, g, MissileShot.Future.Straight, out _));
        var verdict = MissileShot.Judge(sidewinder, g);

        Assert.False(verdict.Good);
        Assert.Equal(MissileShot.Future.BreaksAway, verdict.Escape);
    }
}
