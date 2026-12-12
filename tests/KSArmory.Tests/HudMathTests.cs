using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class HudMathTests
{
    private static readonly double3 North = new(0, 1, 0), East = new(0, 0, 1), Up = new(1, 0, 0);

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(1, 0, 90)]
    [InlineData(0, -1, 180)]
    [InlineData(-1, 0, 270)]
    public void HeadingRunsNorthThroughEast(double east, double north, double expected)
        => Assert.Equal(expected, HudMath.HeadingDeg(North * north + East * east, North, East), 6);

    [Fact]
    public void StraightUpHasNoHeading() => Assert.True(double.IsNaN(HudMath.HeadingDeg(Up, North, East)));

    [Fact]
    public void CalibratedAirspeedIsTrueAirspeedAtSeaLevelAndLessAboveIt()
    {
        Assert.Equal(200 * HudMath.KnotsPerMetrePerSecond, HudMath.CalibratedKnots(200, 1.0), 6);
        Assert.Equal(100 * HudMath.KnotsPerMetrePerSecond, HudMath.CalibratedKnots(200, 0.25), 6);
    }

    [Fact]
    public void ARungIsItsAngleAboveTheHorizon()
        => Assert.Equal(30.0, double.RadiansToDegrees(Vec.AngleBetween(HudMath.Rung(North, Up, 30), North)), 6);

    [Fact]
    public void TheRangeArcIsWholeAtTwelveThousandFeetAndGoneAtTheTarget()
    {
        Assert.Equal(1.0, HudMath.RangeArcFraction(12000 / HudMath.FeetPerMetre), 6);
        Assert.Equal(0.5, HudMath.RangeArcFraction(6000 / HudMath.FeetPerMetre), 6);
        Assert.Equal(0.0, HudMath.RangeArcFraction(0), 6);
    }

    [Fact]
    public void TheClosureCaretMovesAClockHourPerHundredKnots()
        => Assert.Equal(Math.PI / 6, HudMath.ClosureCaretRad(100 / HudMath.KnotsPerMetrePerSecond), 6);

    [Fact]
    public void ClosingIsPositiveWhenTheRangeFalls()
        => Assert.True(HudMath.Closing(Vec.Zero, new(0, 100, 0), new(0, 1000, 0), new(0, 50, 0)) > 0);
}
