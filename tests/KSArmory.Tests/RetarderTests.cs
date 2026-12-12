using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// The Snakeye tail's linkage. The meshes are separate bodies placed one by one, so the only thing holding
/// them together on screen is that the poses agree on where each pin is.
/// </summary>
public class RetarderTests
{
    // The Mk 82's own numbers, so a mesh drawn off these is the one the export was modelled against.
    private static Retarder Snakeye => new()
    {
        BladeMarker = "Blade",
        HingeStation = -1.045,
        HingeRadius = 0.058,
        OpenDeg = 85.0,
        StrutAnchor = 0.200,
        StrutLength = 0.225,
        FootRadius = 0.055,
        CollarHalfLength = 0.020,
        SpringStop = -1.015,
    };

    private static readonly double[] Openings = [0.0, 0.1, 0.33, 0.5, 0.8, 1.0];

    private static double3 Apply(FittingPose pose, double3 meshPoint)
        => pose.Position + (pose.Rotation * new double3(meshPoint.X * pose.Scale.X, meshPoint.Y * pose.Scale.Y,
                                                          meshPoint.Z * pose.Scale.Z));

    private static void Near(double3 expected, double3 actual, double tolerance = 1e-9)
        => Assert.True(Vec.Len(expected - actual) < tolerance, $"expected {expected}, got {actual}");

    [Fact]
    public void AClosedBladeSitsWhereItsMeshWasModelled()
    {
        FittingPose closed = Snakeye.Blade(0, 0.0);

        Near(new double3(-1.045, 0, 0), closed.Position);
        Near(new double3(0, 1, 0), closed.Rotation * new double3(0, 1, 0));
    }

    [Fact]
    public void ABladeTurnsAboutItsHingePin()
    {
        double3 hingeInMesh = new(0, 0.058, 0);
        foreach (int k in (int[])[0, 1, 2, 3])
        {
            double3 closed = Apply(Snakeye.Blade(k, 0.0), hingeInMesh);
            foreach (double open in Openings) Near(closed, Apply(Snakeye.Blade(k, open), hingeInMesh));
        }
    }

    [Fact]
    public void AnOpenBladeStandsAtItsAngleWithItsForwardEndOut()
    {
        FittingPose open = Snakeye.Blade(0, 1.0);
        double3 along = open.Rotation * new double3(1, 0, 0);

        Assert.Equal(85.0, double.RadiansToDegrees(Math.Atan2(along.Y, along.X)), 9);
    }

    [Fact]
    public void TheStrutsFarEyeIsOnTheBladesLugAtEveryOpeningAndRoll()
    {
        double3 lugInBlade = new(0.200, 0.055, 0);
        double3 farEyeInStrut = new(0.225, 0, 0);
        foreach (int k in (int[])[0, 1, 2, 3])
        {
            foreach (double open in Openings)
            {
                Near(Apply(Snakeye.Blade(k, open), lugInBlade), Apply(Snakeye.Strut(k, open), farEyeInStrut));
            }
        }
    }

    [Fact]
    public void TheStrutsFootRidesTheCollarAndTheCollarSlidesAft()
    {
        double last = double.PositiveInfinity;
        foreach (double open in Openings)
        {
            FittingPose collar = Snakeye.Collar(open);
            Near(new double3(collar.Position.X, 0.055, 0), Snakeye.Strut(0, open).Position);
            Assert.True(collar.Position.X < last || open == 0.0);
            last = collar.Position.X;
        }

        Assert.Equal(-0.620, Snakeye.Collar(0.0).Position.X, 3);
    }

    [Fact]
    public void TheSpringIsItsModelledLengthClosedAndKeepsItsAftEndOnTheStop()
    {
        Retarder tail = Snakeye;
        double closedLength = tail.Collar(0.0).Position.X - 0.020 - -1.015;

        Assert.Equal(1.0, tail.Spring(0.0).Scale.X, 12);
        foreach (double open in Openings)
        {
            FittingPose spring = tail.Spring(open);
            Assert.Equal(tail.Collar(open).Position.X - 0.020, spring.Position.X, 12);
            Assert.Equal(-1.015, Apply(spring, new double3(-closedLength, 0, 0)).X, 9);
        }
        Assert.True(tail.Spring(1.0).Scale.X < 0.5);
    }

    [Fact]
    public void BladesAreSpreadEvenlyRoundTheBody()
    {
        double3 tipInMesh = new(0.5, 0.1, 0);
        double3 first = Apply(Snakeye.Blade(0, 0.6), tipInMesh);
        double3 second = Apply(Snakeye.Blade(1, 0.6), tipInMesh);

        Assert.Equal(first.X, second.X, 9);
        Assert.Equal(90.0, double.RadiansToDegrees(Vec.AngleBetween(first with { X = 0 }, second with { X = 0 })), 9);
    }

    [Fact]
    public void TheArmingVaneStandsStillOnTheRackAndTurnsAboutTheNoseOnceLetGo()
    {
        ArmingVane vane = new() { Marker = "Vane", RevsPerSecond = 10.0 };

        Near(new double3(0, 1, 0), vane.At(0.0).Rotation * new double3(0, 1, 0));
        Near(new double3(0, 0, 1), vane.At(0.025).Rotation * new double3(0, 1, 0));
        Near(new double3(1, 0, 0), vane.At(0.025).Rotation * new double3(1, 0, 0));
    }

    [Fact]
    public void TheChuteOpenFractionIsTheDragsAndNothingWithoutOne()
    {
        MunitionProfile none = new() { Name = "n", DisplayName = "n" };
        MunitionProfile chute = new() { Name = "c", DisplayName = "c", ChuteSinkMetresPerSecond = 85f, ChuteOpensSeconds = 0.5f };

        Assert.Equal(0.0, none.ChuteOpenFraction(10.0));
        Assert.Equal(0.0, chute.ChuteOpenFraction(0.4));
        Assert.Equal(0.5, chute.ChuteOpenFraction(1.0), 9);
        Assert.Equal(1.0, chute.ChuteOpenFraction(9.0));
    }
}
