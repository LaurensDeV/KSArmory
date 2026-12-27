using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>The F-35B's hover hold, in an east-north-up frame with the jet heading north.</summary>
public class HoverHoldTests
{
    private static readonly double3 East = new(1, 0, 0), North = new(0, 1, 0), Up = new(0, 0, 1);

    private static (double3 Nose, double3 Belly) Held(double3 drift = default, double pitch = 0, double roll = 0, bool brake = true)
        => HoverHold.Attitude(Up, North, drift, default, pitch, roll, brake);

    [Fact]
    public void LeftAloneItStandsLevelOnItsHeading()
    {
        (double3 nose, double3 belly) = Held();
        Assert.True(Vec.Len(nose - North) < 1e-12);
        Assert.True(Vec.Len(belly + Up) < 1e-12);
    }

    [Fact]
    public void TheStickLeansItsLiftTheWayItIsPushed()
    {
        Assert.True(Held(pitch: 1).Nose.Z > 0.1);
        Assert.True(Vec.Dot(-Held(pitch: -1).Belly, North) > 0.1);
        Assert.True(Vec.Dot(-Held(roll: 1).Belly, East) > 0.1);
        Assert.Equal(HoverHold.StickDeg, Math.Asin(Held(pitch: 1).Nose.Z) * 180 / Math.PI, 6);
    }

    [Fact]
    public void WithTheStickCentredItLeansAgainstItsDriftAndNeverFurtherThanTheBrake()
    {
        Assert.True(Vec.Dot(-Held(North * 3).Belly, North) < -0.05);
        Assert.True(Vec.Dot(-Held(East * 3).Belly, East) < -0.05);
        Assert.Equal(HoverHold.MostBrakeDeg, Math.Asin(Held(North * 25).Nose.Z) * 180 / Math.PI, 6);
        Assert.True(Vec.Len(Held(North * 25, brake: false).Nose - North) < 1e-12);
    }

    [Theory]
    [InlineData(30.0, 5.0)]
    [InlineData(45.0, 5.0)]
    [InlineData(10.0, 10.0)]
    public void LeaningBothWaysAtOnceDoesNotTurnIt(double ahead, double across)
    {
        double3 heading = North, travel = Vec.Unit((North * ahead) + (East * across)), velocity = (North * ahead) + (East * across);
        for (int i = 0; i < 1_000; i++) (heading, _, _) = HoverHold.Step(Up, heading, velocity, Vec.Zero, 0, 0, 0, brake: true);

        // Only ever round to the way it is going, and only as fast as its wing would turn it.
        double turned = Math.Acos(Math.Clamp(Vec.Dot(heading, North), -1, 1)), most = Math.Acos(Vec.Dot(travel, North));
        Assert.InRange(turned, 0.0, most + 1e-6);
        Assert.True(Vec.Dot(heading, East) >= -1e-9);
        if (ahead < 40.0) Assert.Equal(0.0, turned, 6);
    }

    [Fact]
    public void AtTheSpeedItsWingCarriesItTheNoseIsUpByNoMoreForBraking()
    {
        double braking = Math.Asin(Held(North * 100).Nose.Z), converting = Math.Asin(Held(North * 100, brake: false).Nose.Z);
        Assert.InRange(braking * 180 / Math.PI, 5.0, FlightHold.MostIncidenceDeg - 4.0);
        Assert.Equal(converting, braking, 9);
    }

    // The two velocities each carry the planet's 29.8 km/s.
    [Fact]
    public void ItReadsTheDriftOverTheGroundAndNotTheFramesOwnMotion()
    {
        double3 frame = new(29_800, -4_000, 1_200), drift = new(1.5, -2.0, 0.4);
        (double3 nose, double3 belly) = HoverHold.Attitude(Up, North, drift + frame, frame, 0, 0, true);
        Assert.True(Vec.Len(nose - Held(drift).Nose) < 1e-9);
        Assert.True(Vec.Len(belly - Held(drift).Belly) < 1e-9);
    }

    [Fact]
    public void ItComesToAStopAndStaysThere()
    {
        double3 velocity = new(6, -9, 0), roof = Up;
        for (double t = 0; t < 25; t += 0.02)
        {
            double3 want = -Held(velocity).Belly;
            roof = Vec.Unit(roof + ((want - roof) * (0.02 / 1.0)));
            velocity += new double3(roof.X, roof.Y, 0) * (9.8 * 0.02);
        }
        Assert.True(Vec.Len(velocity) < 0.1, $"{Vec.Len(velocity):F2} m/s");
    }

    [Theory]
    [InlineData(1.0, 0.5)]
    [InlineData(-3.0, 6.0)]
    public void ASteadyWindDoesNotCarryItOffItsPlace(double east, double north)
    {
        // Pushed at a quarter of a metre a second squared: held on its speed alone it would drift at one a second for ever.
        double3 velocity = new(east, north, 0), roof = Up, at = Vec.Zero, kept = Vec.Zero, wind = Vec.Unit(new double3(1, 1, 0)) * 0.25;
        StationHold station = new();
        for (double t = 0; t < 120; t += 0.02)
        {
            station.Step(velocity, flown: false, 0.02);
            if (station.Off.Equals(Vec.Zero)) kept = at;
            (_, double3 belly) = HoverHold.Attitude(Up, North, velocity, default, 0, 0, true, station.Off);
            roof = Vec.Unit(roof + ((-belly - roof) * 0.02));
            velocity += (new double3(roof.X, roof.Y, 0) * (9.8 * 0.02)) + (wind * 0.02);
            at += velocity * 0.02;
        }
        Assert.InRange(Vec.Len(at - kept), 0.0, 19.0);
        Assert.True(Vec.Len(velocity) < 0.1, $"{Vec.Len(velocity):F2} m/s");
    }

    [Fact]
    public void FlownItKeepsNoPlaceAndPushedTooFarItTakesANewOne()
    {
        StationHold station = new();
        station.Step(East * 0.5, flown: false, 0.02);
        station.Step(East * 0.5, flown: false, 1.0);
        Assert.Equal(0.5, station.Off.X, 9);
        station.Step(East * 0.5, flown: true, 1.0);
        Assert.Equal(Vec.Zero, station.Off);
        station.Step(East * 0.5, flown: false, 0.02);
        for (int i = 0; i < 3; i++) station.Step(East * 15.0, flown: false, 1.0);
        Assert.Equal(Vec.Zero, station.Off);
    }

    [Fact]
    public void AHeadingIsTakenOverTheGroundAndTurnsRight()
    {
        Assert.True(HoverHold.TryHeading(Up, new(0, 5, 3), Math.PI / 2, out double3 heading));
        Assert.True(Vec.Len(heading - East) < 1e-12);
        Assert.False(HoverHold.TryHeading(Up, Up, 0, out _));
    }
}
