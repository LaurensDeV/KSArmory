using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class FlightHoldTests
{
    private static readonly double3 Ahead = new(0, 1, 0), Up = new(1, 0, 0), Right = new(0, 0, -1);
    private static readonly double3 Planet = new(12_000.0, -25_000.0, 9_000.0);
    private const double SeaLevel = 1.225, Kilograms = 20_000.0;

    // Followed exactly, so the target is what the jet does.
    private static (double3 Nose, double3 Roof) Fly(double3 air, double pitch, double roll, double yaw, double seconds,
                                                    double3 carried = default)
    {
        (double3 nose, double3 roof) = (Ahead, Up);
        for (double t = 0.0; t < seconds; t += 0.02)
            (nose, roof) = FlightHold.Step(nose, roof, nose, roof, air + carried, carried, SeaLevel, Kilograms, pitch, roll, yaw, 0.02);
        return (nose, roof);
    }

    [Fact]
    public void TheWingIsHeldShortOfItsStallHoweverLongTheStickIsPulled()
    {
        (double3 nose, double3 roof) = Fly(Ahead * 150.0, pitch: 1.0, 0.0, 0.0, seconds: 10.0);
        Assert.Equal(FlightHold.MostIncidenceDeg, FlightHold.To(nose, roof, Ahead * 150.0).Incidence, 3);

        (nose, roof) = Fly(Ahead * 150.0, pitch: -1.0, 0.0, 0.0, seconds: 10.0);
        Assert.Equal(FlightHold.LeastIncidenceDeg, FlightHold.To(nose, roof, Ahead * 150.0).Incidence, 3);
    }

    [Fact]
    public void TheStickTurnsItTheWayItIsPushed()
    {
        Assert.True(Vec.Dot(Fly(Ahead * 150.0, 1.0, 0.0, 0.0, 0.3).Nose, Up) > 0.05);
        Assert.True(Vec.Dot(Fly(Ahead * 150.0, 0.0, 1.0, 0.0, 1.0).Roof, Right) > 0.3);
        Assert.True(Vec.Dot(Fly(Ahead * 150.0, 0.0, 0.0, 1.0, 1.0).Nose, Right) > 0.05);
    }

    [Fact]
    public void LetGoItKeepsTheAttitudeItHas()
    {
        (double3 nose, double3 roof) = Fly(Ahead * 150.0, 0.0, 0.0, 0.0, seconds: 5.0);
        Assert.True((nose - Ahead).Length() < 1e-9 && (roof - Up).Length() < 1e-9);
    }

    [Fact]
    public void TheNoseFollowsTheAirRoundAndLeavesNoSlip()
    {
        double3 air = Vec.Unit(Ahead + Right * 0.2) * 150.0;
        (double3 nose, double3 roof) = Fly(air, 0.0, 0.0, 0.0, seconds: 1.0);
        Assert.Equal(0.0, FlightHold.To(nose, roof, air).Slip, 6);
    }

    [Fact]
    public void ACraftTooSlowForItsWingIsNotTurnedByTheAir()
    {
        (double3 nose, double3 _) = Fly(Up * -30.0, 0.0, 0.0, 0.0, seconds: 5.0);
        Assert.True((nose - Ahead).Length() < 1e-9);
    }

    [Fact]
    public void TheTargetWaitsForAJetThatIsNotFollowing()
    {
        (double3 nose, double3 roof) = (Ahead, Up);
        for (int i = 0; i < 500; i++) (nose, roof) = FlightHold.Step(nose, roof, Ahead, Up, Ahead * 20.0, Vec.Zero, SeaLevel, Kilograms, 0.0, 1.0, 0.0, 0.02);
        Assert.InRange(Math.Acos(Vec.Dot(roof, Up)) * 180.0 / Math.PI, 26.0, 32.0);
    }

    [Fact]
    public void AJetThatCannotPullStillRolls()
    {
        (double3 nose, double3 roof) = (Ahead, Up);
        for (int i = 0; i < 500; i++) (nose, roof) = FlightHold.Step(nose, roof, Ahead, Up, Ahead * 20.0, Vec.Zero, SeaLevel, Kilograms, 1.0, 1.0, 0.0, 0.02);
        Assert.InRange(Math.Acos(Vec.Dot(nose, Ahead)) * 180.0 / Math.PI, 7.0, 10.0);
        Assert.True(Math.Acos(Vec.Dot(roof, Up)) * 180.0 / Math.PI > 15.0);
    }

    [Fact]
    public void LettingGoOfARollGivesUpTheLeadItWasTurnedWith()
    {
        (double3 nose, double3 roof) = (Ahead, Up);
        for (int i = 0; i < 100; i++) (nose, roof) = FlightHold.Step(nose, roof, Ahead, Up, Ahead * 20.0, Vec.Zero, SeaLevel, Kilograms, 0.0, 1.0, 0.0, 0.02);
        double lead = Math.Acos(Vec.Dot(roof, Up));

        for (double stick = 1.0; stick != 0.0;)
        {
            stick = FlightHold.Eased(stick, 0.0, 0.02);
            (nose, roof) = FlightHold.Step(nose, roof, Ahead, Up, Ahead * 20.0, Vec.Zero, SeaLevel, Kilograms, 0.0, stick, 0.0, 0.02);
        }
        Assert.True(Math.Acos(Vec.Dot(roof, Up)) < lead / 2.0);
    }

    [Theory]
    [InlineData(300.0, SeaLevel)]
    [InlineData(400.0, 0.7)]
    public void FastItIsHeldToTheAirframesGAndNotToTheStall(double speed, double kgPerM3)
    {
        (double least, double most) = FlightHold.Incidences(Kilograms, kgPerM3, speed);
        Assert.InRange(most, 4.0, FlightHold.MostIncidenceDeg - 4.0);
        Assert.Equal(FlightHold.LeastGs / FlightHold.MostGs, FlightHold.LiftAt(least) / FlightHold.LiftAt(most), 6);

        (_, double twice) = FlightHold.Incidences(Kilograms, kgPerM3, speed * Math.Sqrt(2.0));
        Assert.Equal(FlightHold.LiftAt(most) / 2.0, FlightHold.LiftAt(twice), 6);
    }

    [Theory]
    [InlineData(-6.0)]
    [InlineData(3.0)]
    [InlineData(28.0)]
    [InlineData(40.0)]
    public void AnIncidenceAndTheLiftItGivesReadBackToEachOther(double degrees)
        => Assert.Equal(degrees, FlightHold.IncidenceFor(FlightHold.LiftAt(degrees)), 6);

    [Fact]
    public void PastItsBestTheWingLiftsLessAndNoMoreIsAskedOfIt()
    {
        Assert.True(FlightHold.LiftAt(50.0) < FlightHold.LiftAt(FlightHold.MostLiftDeg));
        Assert.Equal(FlightHold.MostLiftDeg, FlightHold.IncidenceFor(1_000.0));
    }

    [Fact]
    public void ItRollsSlowlyNearItsLimitOfG()
    {
        Assert.Equal(1.0, FlightHold.RollShare(1.0));
        Assert.Equal(1.0, FlightHold.RollShare(4.5));
        Assert.Equal(25.0, FlightHold.RollShare(FlightHold.MostGs) * FlightHold.RollDegPerSecond, 6);
        Assert.InRange(FlightHold.RollShare(-5.25), 0.25, 0.95);
    }

    [Fact]
    public void AKeyComesOnAndGoesOffGraduallyAndAcrossAtOnce()
    {
        double stick = 0.0;
        for (int i = 0; i < 5; i++) stick = FlightHold.Eased(stick, 1.0, 0.02);
        Assert.InRange(stick, 0.1, 0.5);
        for (int i = 0; i < 50; i++) stick = FlightHold.Eased(stick, 1.0, 0.02);
        Assert.Equal(1.0, stick);
        for (int i = 0; i < 7; i++) stick = FlightHold.Eased(stick, 0.0, 0.02);
        Assert.InRange(stick, 0.5, 0.8);
        for (int i = 0; i < 5; i++) stick = FlightHold.Eased(stick, -1.0, 0.02);
        Assert.True(stick <= 0.0);
    }

    [Fact]
    public void ThePlanetsMotionIsNotAnAirspeed()
    {
        (double3 still, double3 _) = Fly(Ahead * 150.0, 1.0, 0.5, 0.2, 3.0);
        (double3 carried, double3 _) = Fly(Ahead * 150.0, 1.0, 0.5, 0.2, 3.0, Planet);
        Assert.True((still - carried).Length() < 1e-9);
    }
}
