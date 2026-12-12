using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// The F-16's hinges, gear travel and control mixing. The geometry is generated from its Blender
/// rig, so what is pinned here is the sign of every motion: a surface going the wrong way compiles,
/// draws, and is only noticed by somebody who knows which way an aileron should move.
/// </summary>
public class F16RigTests
{
    private static HingedSurface Surface(string key) => F16Rig.Surfaces.Single(s => s.Key == key);

    private static bool Near(double3 a, double3 b) => Vec.Len(a - b) < 1e-9;

    [Fact]
    public void TheHelmLooksOutOfTheNoseWithTheRightWingRightAndTheBellyDown()
    {
        Assert.True(Near(F16Rig.HelmRotation * new double3(1, 0, 0), new double3(0, 1, 0)));
        Assert.True(Near(F16Rig.HelmRotation * new double3(0, 1, 0), new double3(0, 0, -1)));
        Assert.True(Near(F16Rig.HelmRotation * new double3(0, 0, 1), new double3(-1, 0, 0)));
    }

    [Theory]
    [InlineData("StabL", -1.0)]
    [InlineData("StabR", -1.0)]
    [InlineData("FlaperonL", -1.0)]
    [InlineData("FlaperonR", -1.0)]
    [InlineData("LEFL", 1.0)]
    [InlineData("LEFR", 1.0)]
    public void APositiveAnglePutsTheFarEdgeDown(string key, double farEdgeAlongY)
    {
        HingedSurface s = Surface(key);
        double3 edge = new(0, 0.5 * farEdgeAlongY, 0);
        Assert.True((s.Rotation(10.0) * edge).X < -0.05);
    }

    [Fact]
    public void APositiveRudderSwingsItsTrailingEdgeLeft()
    {
        Assert.True((Surface("Rudder").Rotation(10.0) * new double3(0, -0.5, 0)).Z > 0.05);
    }

    [Fact]
    public void PullingBackRaisesBothStabilatorTrailingEdges()
    {
        Assert.True(F16Rig.Deflection("StabL", 1, 0, 0, 0) < 0);
        Assert.True(F16Rig.Deflection("StabR", 1, 0, 0, 0) < 0);
    }

    [Fact]
    public void RollingRightLowersTheLeftFlaperonAndRaisesTheRight()
    {
        Assert.True(F16Rig.Deflection("FlaperonL", 0, 1, 0, 0) > 0);
        Assert.True(F16Rig.Deflection("FlaperonR", 0, 1, 0, 0) < 0);
        Assert.True(F16Rig.Deflection("StabL", 0, 1, 0, 0) > F16Rig.Deflection("StabR", 0, 1, 0, 0));
    }

    [Fact]
    public void YawingRightSwingsTheRudderRight()
    {
        Assert.True(F16Rig.Deflection("Rudder", 0, 0, 1, 0) < 0);
    }

    [Fact]
    public void EveryGearTrackStartsAtItsRestPose()
    {
        foreach (GearTrack track in F16Rig.Gear)
        {
            (double3 _, doubleQuat rotation) = track.At(0.0);
            Assert.True(Math.Abs(rotation.W) > 1.0 - 1e-6, track.Key);
            Assert.Equal(85, track.Poses.Length);
        }
    }

    [Fact]
    public void BetweenTwoSamplesTheGearInterpolates()
    {
        GearTrack strut = F16Rig.Gear.Single(t => t.Key == "MainGearLStrut");
        double phase = 40.5 / 84.0;
        double3 mid = strut.At(phase).Position;
        double3 expected = (strut.Poses[40].Position + strut.Poses[41].Position) * 0.5;
        Assert.True(Near(mid, expected));
    }

    [Fact]
    public void TheGearTakesItsWholeTimeAndStopsAtEachEnd()
    {
        F16Actuators a = new();
        a.ToggleGear();
        a.Step(F16Rig.GearSeconds / 2, 0, 0, 0);
        Assert.Equal(0.5, a.GearPhase, 6);
        a.Step(F16Rig.GearSeconds, 0, 0, 0);
        Assert.Equal(1.0, a.GearPhase, 9);
        a.ToggleGear();
        a.Step(F16Rig.GearSeconds * 2, 0, 0, 0);
        Assert.Equal(0.0, a.GearPhase, 9);
    }

    [Fact]
    public void APausedWorldMovesNothing()
    {
        F16Actuators a = new();
        a.ToggleGear();
        a.Step(0.0, 1, 1, 1);
        Assert.Equal(0.0, a.GearPhase);
        Assert.Equal(0.0, a.Degrees("Rudder"));
    }

    [Fact]
    public void ASurfaceSlewsAtItsRateAndStopsAtItsLimit()
    {
        F16Actuators a = new();
        a.ToggleGear();
        a.Step(F16Rig.GearSeconds, 0, 0, 0);
        a.Step(0.1, 0, 0, 1);
        Assert.Equal(-F16Rig.SurfaceDegPerSecond * 0.1, a.Degrees("Rudder"), 9);
        a.Step(5.0, 0, 0, 1);
        Assert.Equal(-30.0, a.Degrees("Rudder"), 9);
    }
}
