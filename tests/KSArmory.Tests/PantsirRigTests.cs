using System.Xml.Linq;
using Brutal.Numerics;
using Xunit;
using Xunit.Abstractions;

namespace KSArmory.Tests;

/// <summary>
/// The Pantsir's truck driven over a plane.
/// </summary>
public class PantsirRigTests(ITestOutputHelper output)
{
    private const double Mass = 30_000.0, Gravity = 9.81, Dt = 1.0 / 60.0;

    // The part's 2.9 x 10 x 2.8 m mass box about its centre: yaw, roll, pitch.
    private static readonly double3 Inertia = new(Mass / 12 * (100 + 7.84), Mass / 12 * (8.41 + 7.84), Mass / 12 * (8.41 + 100));

    private sealed class Truck(double slopeDeg = 0.0, bool acrossIt = false)
        : WheeledBody(PantsirRig.Wheels, Mass, Inertia, Vec.Zero, slopeDeg, acrossIt);

    [Theory]
    [InlineData(1.0 / 144.0)]
    [InlineData(1.0 / 60.0)]
    [InlineData(1.0 / 30.0)]
    [InlineData(0.09)]
    public void LeftAloneItStandsStillAtTheHeightItsWheelsWereModelledAt(double dt)
    {
        var truck = new Truck();
        truck.Run(10.0, dt: dt);
        output.WriteLine($"{truck.HeightOffGround:F4} m, {Vec.Len(truck.Velocity):E1} m/s, lean {truck.LeanDeg:F3}");
        Assert.InRange(truck.HeightOffGround, 0.0, 0.025);
        Assert.True(Vec.Len(truck.Velocity) < 0.01);
        Assert.True(truck.LeanDeg < 0.05);
    }

    [Theory]
    [InlineData(1.0 / 144.0)]
    [InlineData(1.0 / 30.0)]
    [InlineData(0.09)]
    public void ShakenItSettlesAtAnyStepTheGameHandsIt(double dt)
    {
        var truck = new Truck { Spin = new double3(0, 0.4, 0.3), Velocity = new double3(-0.5, 0, 0) };
        truck.Run(6.0, dt: dt);
        output.WriteLine($"{truck.HeightOffGround:F4} m, {Vec.Len(truck.Spin):E1} rad/s, lean {truck.LeanDeg:F3}");
        Assert.True(Vec.Len(truck.Spin) < 0.01);
        Assert.True(truck.LeanDeg < 0.1);
    }

    [Fact]
    public void ItReachesTheKamazsTopSpeedAndNoMore()
    {
        var truck = new Truck();
        truck.Run(5.0, throttle: 1.0);
        double early = truck.Speed;
        truck.Run(75.0, throttle: 1.0);
        output.WriteLine($"{early:F1} m/s after 5 s, {truck.Speed:F1} after 80, leaning {truck.LeanDeg:F2}");
        Assert.InRange(early, 6.0, 15.0);
        Assert.InRange(truck.Speed, 20.0, 25.2);
        Assert.True(Math.Abs(Vec.Dot(truck.At, new double3(0, 0, 1))) < 0.5);
    }

    [Fact]
    public void BackwardIsSlowerThanForward()
    {
        var truck = new Truck();
        truck.Run(15.0, throttle: -1.0);
        output.WriteLine($"{truck.Speed:F2} m/s");
        Assert.InRange(truck.Speed, -4.1, -3.0);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-1.0, 0.0)]
    public void TheBrakesAndTheOppositeKeyBothStopIt(double throttle, double brake)
    {
        var truck = new Truck();
        truck.Run(10.0, throttle: 1.0);
        double from = truck.Speed, start = truck.At.Y;
        double t = 0.0;
        while (truck.Speed > 0.5 && t < 20.0)
        {
            truck.Step(throttle, 0.0, brake);
            t += Dt;
        }
        output.WriteLine($"{from:F1} m/s stopped in {t:F2} s and {truck.At.Y - start:F1} m, leaning {truck.LeanDeg:F2}");
        Assert.InRange(t, from / (0.65 * Gravity), from / (0.35 * Gravity));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    public void ItTurnsTheWayAskedOnTheCircleItsFrontWheelsPointRound(double steer)
    {
        var truck = new Truck();
        truck.Run(2.0, steer: steer);
        truck.Run(4.0, throttle: 0.15, steer: steer);
        double yaw = Vec.Dot(truck.Spin, truck.Up), radius = truck.Speed / Math.Abs(yaw);
        output.WriteLine($"{truck.Speed:F2} m/s, {yaw:F3} rad/s, radius {radius:F1} m, steer {truck.Gear.SteerAngle * 180 / Math.PI:F1}");
        // Turning left is about +up.
        Assert.Equal(Math.Sign(steer), Math.Sign(yaw));
        Assert.InRange(radius, 11.0, 18.0);
    }

    [Fact]
    public void FullLockAtFullSpeedLeavesItUprightAndTurning()
    {
        var truck = new Truck();
        truck.Run(60.0, throttle: 1.0);
        truck.Run(6.0, throttle: 1.0, steer: 1.0);
        output.WriteLine($"{truck.Speed:F1} m/s, {Vec.Dot(truck.Spin, truck.Up):F3} rad/s, lean {truck.LeanDeg:F2}, "
                         + $"travel {string.Join(' ', truck.Gear.Travel.Select(t => $"{t * 1000:F0}"))}");
        Assert.True(truck.LeanDeg < 6.0);
        Assert.True(Vec.Dot(truck.Spin, truck.Up) > 0.05);
        Assert.True(Math.Abs(Vec.Dot(truck.Velocity, truck.Left)) < 2.0);
    }

    [Theory]
    [InlineData(15.0, false, 1.0 / 60.0)]
    [InlineData(-15.0, false, 1.0 / 60.0)]
    [InlineData(15.0, true, 1.0 / 60.0)]
    [InlineData(15.0, true, 1.0 / 25.0)]
    public void ItParksOnASlope(double slopeDeg, bool acrossIt, double dt)
    {
        var truck = new Truck(slopeDeg, acrossIt);
        truck.Run(3.0, dt: dt);
        double3 from = truck.At;
        truck.Run(20.0, dt: dt);
        output.WriteLine($"crept {Vec.Len(truck.At - from) * 1000:F1} mm in 20 s, lean {truck.LeanDeg:F2}");
        Assert.True(Vec.Len(truck.At - from) < 0.1);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(10.0)]
    public void MovedAsKsaMovesItAParkedTruckIsStillUnderTheReading(double slopeDeg)
    {
        var truck = new Truck(slopeDeg) { AsKsaMovesIt = true };
        truck.Run(6.0, brake: 1.0);
        double3 from = truck.At;
        truck.Run(10.0, brake: 1.0);

        double3 fall = new double3(-Gravity, 0, 0);
        Assert.True(Vec.Len(truck.At - from) < 0.002, $"crept {Vec.Len(truck.At - from) * 1000:F1} mm");
        Assert.True(Vec.Len(truck.Velocity) > 0.0707, $"reads {Vec.Len(truck.Velocity):F3} m/s, which KSA would park by itself");
        Assert.True(Vec.Len(LandingGear.TrueVelocity(truck.Velocity, fall, Dt)) < 0.01);
    }

    [Fact]
    public void ItClimbsAQuarterSlope()
    {
        var truck = new Truck(slopeDeg: -14.0);
        double3 from = truck.At;
        truck.Run(10.0, throttle: 1.0);
        output.WriteLine($"{truck.Speed:F2} m/s, climbed {Vec.Dot(truck.At - from, new double3(1, 0, 0)):F1} m");
        Assert.True(truck.Speed > 2.0);
        Assert.True(Vec.Dot(truck.At - from, new double3(1, 0, 0)) > 5.0);
    }

    [Fact]
    public void TheSecondAxleTurnsLessAndTheRearOnesNotAtAll()
    {
        var truck = new Truck();
        truck.Run(2.0, steer: 1.0);
        Assert.Equal(25.0, truck.Gear.SteerAngleOf(0) * 180 / Math.PI, 3);
        Assert.Equal(17.4, truck.Gear.SteerAngleOf(2) * 180 / Math.PI, 1);
        Assert.Equal(0.0, truck.Gear.SteerAngleOf(4));
        Assert.Equal(0.0, truck.Gear.SteerAngleOf(7));
    }

    [Fact]
    public void ALeftSteerPointsTheWheelsLeftAndTheRollCarriesTheirTopsForward()
    {
        var truck = new Truck();
        truck.Run(1.0, throttle: 0.2);
        truck.Gear.Spin.AsSpan().Fill(0.1);
        (_, doubleQuat rolled) = PantsirRig.WheelPose(truck.Gear, 1);
        Assert.True((rolled * new double3(1, 0, 0)).Y > 0.0);

        truck.Run(1.0, steer: 1.0);
        truck.Gear.Spin.AsSpan().Clear();
        (_, doubleQuat steered) = PantsirRig.WheelPose(truck.Gear, 1);
        Assert.True((steered * new double3(0, 1, 0)).Z > 0.0);
    }

    [Fact]
    public void ItWillNotLowerItsLegsWhileItRolls()
    {
        var legs = new LevellingLegs();
        Assert.True(legs.Planted);
        legs.Toggle();
        Assert.False(legs.Planted);
        for (int i = 0; i < 300; i++) legs.Step(Dt, 0.0);
        Assert.True(legs.Stowed);

        legs.Toggle();
        Assert.False(legs.Stowed);
        for (int i = 0; i < 300; i++) legs.Step(Dt, 3.0);
        Assert.Equal(1.0, legs.Phase);
        Assert.False(legs.Stowed, "told to come down, it still drives on instead of braking");
        for (int i = 0; i < 300; i++) legs.Step(Dt, 0.0);
        Assert.True(legs.Planted);
    }

    [Fact]
    public void ThePartStandsItsWheelsAndLegsWhereTheRigDoes()
    {
        XElement part = Declared("KSArmoryAssets.xml");
        for (int i = 0; i < PantsirRig.Wheels.Wheels.Length; i++)
        {
            XElement wheel = part.Descendants("SubPart").Single(s => (string?)s.Attribute("Key") == PantsirRig.WheelKeyPrefix + (i + 1));
            Same(PantsirRig.Wheels.Wheels[i].Hub, Vector(wheel.Descendants("Position").Single()));
            Assert.Equal(PantsirRig.Wheels.Wheels[i].Hub.Z > 0.0, wheel.Descendants("Rotation").Any());
        }
        for (int i = 0; i < PantsirRig.Legs.Length; i++)
        {
            XElement leg = part.Descendants("SubPart").Single(s => (string?)s.Attribute("Key") == PantsirRig.LegKeyPrefix + (i + 1));
            Same(PantsirRig.Legs[i], Vector(leg.Descendants("Position").Single()));
        }
    }

    [Fact]
    public void ThePlateUnderTheLegsReachesTheGroundAndNothingElseDoes()
    {
        double Bottom(XElement box) => Vector(box.Element("LocationAsmb")!).X - ((double)box.Element("LengthX")!.Attribute("M")! / 2);
        List<XElement> boxes = [.. Declared("KSArmoryGameData.xml").Descendants("Box")];
        XElement plate = boxes.Single(b => (string?)b.Attribute("Key") == "KSArmory_PantsirFootCollider");

        Assert.Equal(0.0, Bottom(plate), 9);
        // Past the springs' travel, or the pads and not the tyres carry it.
        Assert.All(boxes.Where(b => b != plate), b => Assert.True(Bottom(b) > PantsirRig.Wheels.BumpTravel));
    }

    // KSA breaks a part where the momentum a contact took, over the box's area and 10 ms, passes about 9 MPa.
    [Fact]
    public void SetDownHardItsPadsAreWideEnoughNotToBreakIt()
    {
        double Side(XElement box, string side) => (double)box.Element(side)!.Attribute("M")!;
        double Pascals(XElement box, double speed) => Mass * speed / (Side(box, "LengthY") * Side(box, "LengthZ") * 0.01);
        List<XElement> boxes = [.. Declared("KSArmoryGameData.xml").Descendants("Box")];

        List<XElement> pads = [.. boxes.Where(b => ((string)b.Attribute("Key")!).StartsWith("KSArmory_Pantsir"))];
        Assert.Equal(3, pads.Count);
        Assert.All(pads, p => Assert.True(Pascals(p, 8.0) < 4.5e6, (string?)p.Attribute("Key")));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(3.0)]
    public void DroppedOnItsWheelsTheBumpStopsCatchItBeforeThePadsDo(double metresPerSecond)
    {
        double pads = Declared("KSArmoryGameData.xml").Descendants("Box")
            .Where(b => ((string)b.Attribute("Key")!).StartsWith("KSArmory_PantsirBogieCollider"))
            .Min(b => Vector(b.Element("LocationAsmb")!).X - ((double)b.Element("LengthX")!.Attribute("M")! / 2));

        var truck = new Truck();
        truck.Velocity = new double3(-metresPerSecond, 0, 0);
        double lowest = truck.HeightOffGround;
        for (int i = 0; i < 60; i++)
        {
            truck.Step(0.0, 0.0, 1.0);
            lowest = Math.Min(lowest, truck.HeightOffGround);
        }
        output.WriteLine($"{metresPerSecond} m/s: down to {lowest * 1000:F0} mm, pads at {pads * 1000:F0}");
        Assert.True(lowest > -pads, $"sank {-lowest * 1000:F0} mm onto the pads");
    }

    private static XElement Declared(string file)
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at is not null && !File.Exists(Path.Combine(at.FullName, "src", "KSArmory", file))) at = at.Parent;
        Assert.NotNull(at);
        return XDocument.Load(Path.Combine(at.FullName, "src", "KSArmory", file)).Root!
            .Elements("Part").Single(p => (string?)p.Attribute("Id") == PantsirRig.PartId);
    }

    private static double3 Vector(XElement e) =>
        new((double?)e.Attribute("X") ?? 0.0, (double?)e.Attribute("Y") ?? 0.0, (double?)e.Attribute("Z") ?? 0.0);

    private static void Same(double3 a, double3 b) => Assert.True(Vec.Len(a - b) < 1e-6, $"{a} against {b}");
}
