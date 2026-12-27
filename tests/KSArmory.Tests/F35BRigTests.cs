using System.Xml.Linq;
using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// The F-35B's hinges, sequences and lift. The geometry is generated from its Blender rig, so what is pinned here is
/// the sign of every motion and the balance the conversion is flown on.
/// </summary>
public class F35BRigTests
{
    private static readonly double3 AftEdge = new(0, -0.5, 0);

    private static HingedSurface Surface(string key) => F35BRig.Surfaces.Single(s => s.Key == key);

    private static Door TheDoor(string key) => F35BRig.Doors.Single(d => d.Key == key);

    private static bool Near(double3 a, double3 b, double by = 1e-9) => Vec.Len(a - b) < by;

    private static double3 Swung(Door door, double3 edge, double gear, double hover, double bay)
        => doubleQuat.CreateFromAxisAngle(door.Axis, door.Degrees(gear, hover, bay) * Math.PI / 180.0) * edge;

    private static void Run(F35BActuators moves, double seconds)
    {
        for (double t = 0.0; t < seconds; t += 0.02) moves.Step(0.02, 0, 0, 0);
    }

    [Fact]
    public void TheHelmLooksOutOfTheNoseWithTheRightWingRightAndTheBellyDown()
    {
        Assert.True(Near(F35BRig.HelmRotation * new double3(1, 0, 0), new double3(0, 1, 0)));
        Assert.True(Near(F35BRig.HelmRotation * new double3(0, 1, 0), new double3(0, 0, -1)));
        Assert.True(Near(F35BRig.HelmRotation * new double3(0, 0, 1), new double3(-1, 0, 0)));
    }

    [Theory]
    [InlineData("StabilatorL")]
    [InlineData("StabilatorR")]
    [InlineData("FlaperonL")]
    [InlineData("FlaperonR")]
    public void APositiveAnglePutsTheTrailingEdgeDown(string key)
        => Assert.True((Surface(key).Rotation(10.0) * AftEdge).X < -0.05);

    [Theory]
    [InlineData("RudderL")]
    [InlineData("RudderR")]
    public void APositiveRudderSwingsItsTrailingEdgeLeft(string key)
        => Assert.True((Surface(key).Rotation(10.0) * AftEdge).Z > 0.05);

    [Fact]
    public void TheStickMovesEachSurfaceTheWayAPilotExpects()
    {
        Assert.True(F35BRig.Deflection("StabilatorL", 1, 0, 0) < 0);
        Assert.True(F35BRig.Deflection("StabilatorR", 1, 0, 0) < 0);
        Assert.True(F35BRig.Deflection("FlaperonL", 0, 1, 0) > 0);
        Assert.True(F35BRig.Deflection("FlaperonR", 0, 1, 0) < 0);
        Assert.True(F35BRig.Deflection("RudderL", 0, 0, 1) < 0);
        Assert.True(F35BRig.Deflection("RudderR", 0, 0, 1) < 0);
    }

    [Theory]
    [InlineData("FlaperonL")]
    [InlineData("FlaperonR")]
    public void TheFlapsDroopForLandingAndFurtherForTheHover(string key)
    {
        Door flap = TheDoor(key);
        double clean = Swung(flap, AftEdge, 0, 0, 0).X, landing = Swung(flap, AftEdge, 1, 0, 0).X, hovering = Swung(flap, AftEdge, 1, 1, 0).X;
        Assert.Equal(0.0, clean, 6);
        Assert.True(landing < -0.1);
        Assert.True(hovering < landing - 0.05);
    }

    [Fact]
    public void TheFanDoorOpensUpwardsFromItsHingeBehindTheFan()
    {
        Door door = TheDoor("LiftFanDoor");
        Assert.True(door.Hinge.Y < F35BRig.FanAt.Y);
        Assert.True(Swung(door, new double3(0, 1, 0), 1, 1, 0).X > 0.5);
    }

    [Fact]
    public void ABayOpensForAStoreAndItsInnerDoorForTheLiftToo()
    {
        foreach (string side in new[] { "L", "R" })
        {
            Assert.Equal(0.0, TheDoor("BayDoorOuter" + side).Degrees(1, 1, 0), 6);
            Assert.True(Math.Abs(TheDoor("BayDoorOuter" + side).Degrees(1, 0, 1)) > 45);
            Assert.True(Math.Abs(TheDoor("BayDoorInner" + side).Degrees(1, 1, 0)) > 20);
            Assert.True(Math.Abs(TheDoor("BayDoorInner" + side).Degrees(1, 0, 1)) > 45);
        }
    }

    [Fact]
    public void EveryDoorIsShutInForwardFlight()
    {
        foreach (Door door in F35BRig.Doors) Assert.Equal(0.0, door.Degrees(0, 0, 0), 6);
    }

    [Fact]
    public void AConversionWaitsForTheSpeedThatCarriesIt()
    {
        F35BActuators moves = new() { HoverCommanded = false, Airspeed = 0.0 };
        moves.StartHovering();
        moves.HoverCommanded = false;
        Run(moves, 20.0);
        Assert.Equal(F35BRig.LeastHover(0.0), moves.Hover, 6);
        Assert.True(moves.LiftLit);

        moves.Airspeed = F35BRig.WingBorneSpeed;
        Run(moves, 20.0);
        Assert.Equal(0.0, moves.Hover);

        moves.HoverCommanded = true;
        moves.Airspeed = F35BRig.ConvertBelowSpeed + 1.0;
        Run(moves, 20.0);
        Assert.True(moves.Waiting);
        Assert.Equal(0.0, moves.Hover);

        moves.Airspeed = F35BRig.ConvertBelowSpeed - 1.0;
        Run(moves, 20.0);
        Assert.Equal(1.0, moves.Hover);

        static void Run(F35BActuators moves, double seconds)
        {
            for (double t = 0.0; t < seconds; t += 0.02) moves.Step(0.02, 0.0, 0.0, 0.0);
        }
    }

    // Height lost at worst, the seconds it takes and the fastest it sinks, at full throttle from a still hover: the lift jets,
    // the hover hold's own attitude and the wing's lift as KSA was measured to give it.
    private static (double Lost, double Seconds, double Sank) Switch(double kilograms, double kgPerM3)
    {
        F35BActuators moves = new() { Airspeed = 0.0 };
        moves.StartHovering();
        moves.HoverCommanded = false;
        double3 up = new(1, 0, 0), ahead = new(0, 1, 0), air = Vec.Zero;
        double height = 0.0, lowest = 0.0, sank = 0.0, t = 0.0;
        for (; t < 120.0 && moves.Hover > 0.0; t += 0.02)
        {
            (double3 nose, double3 belly) = HoverHold.Attitude(up, ahead, air, Vec.Zero, 0.0, 0.0, brake: false, default, FlightHold.LiftPerG(kilograms, kgPerM3, Vec.Len(air)));
            double speed = Vec.Len(air), pressure = 0.5 * kgPerM3 * speed * speed;
            double3 push = ahead * 178_000.0;
            if (moves.LiftLit)
            {
                double fan = F35BRig.FanShare(moves.Hover);
                push = F35BRig.LiftNozzleAt(moves.Hover).Rotation * new double3(1, 0, 0) * F35BRig.NozzleNewtons
                       + (F35BRig.FanPush * F35BRig.FanNewtons + up * (2.0 * F35BRig.RollPostNewtons)) * fan;
            }
            double3 force = -belly * push.X + nose * push.Y - up * (9.80665 * kilograms);
            if (speed > 1.0)
            {
                double3 way = air / speed;
                double lift = pressure * 3.0 * Math.Clamp(FlightHold.To(nose, -belly, air).Incidence, -5.0, 20.0);
                force += Vec.Unit(-belly - way * Vec.Dot(-belly, way)) * lift - way * (pressure * 3.0 + Math.Abs(lift) * 0.15);
            }
            air += force * (0.02 / kilograms);
            height += air.X * 0.02;
            (lowest, sank) = (Math.Min(lowest, height), Math.Min(sank, air.X));
            (moves.Airspeed, moves.Climb) = (Vec.Len(air), air.X);
            moves.Step(0.02, 0.0, 0.0, 0.0);
        }
        return (-lowest, t, -sank);
    }

    [Theory]
    [InlineData(20_850.0, 1.225)]
    [InlineData(24_300.0, 1.225)]
    [InlineData(24_300.0, 0.85)]
    public void ASwitchToForwardFlightKeepsItsHeight(double kilograms, double kgPerM3)
    {
        (double lost, double seconds, double sank) = Switch(kilograms, kgPerM3);
        Assert.True(lost < 15.0 && seconds < 65.0 && sank < 3.0, $"lost {lost:F0} m in {seconds:F0} s, sinking at {sank:F1}");
    }

    // The way in, hands off, from the fastest it converts at: the height hold on the lift jets through the wing letting go.
    [Theory]
    [InlineData(18_000.0, 1.225)]
    [InlineData(20_850.0, 1.1)]
    public void ASwitchToTheHoverKeepsItsHeightAndEndsStanding(double kilograms, double kgPerM3)
    {
        F35BActuators moves = new() { Airspeed = F35BRig.ConvertBelowSpeed - 2.0, HoverCommanded = true };
        HeightHold hold = new();
        double3 up = new(1, 0, 0), ahead = new(0, 1, 0), air = ahead * (F35BRig.ConvertBelowSpeed - 2.0), nose = ahead, roof = up;
        double share = kgPerM3 / 1.225, height = 0.0, least = 0.0, most = 0.0, throttle = 0.3, pushed = 0.0;
        for (double t = 0.0; t < 90.0; t += 0.02)
        {
            double speed = Vec.Len(air), pressure = 0.5 * kgPerM3 * speed * speed;
            double3 force = up * (-9.80665 * kilograms);
            double3 wanted;
            if (moves.LiftLit)
            {
                (wanted, double3 belly) = HoverHold.Attitude(up, ahead, air, Vec.Zero, 0.0, 0.0, brake: true, default, FlightHold.LiftPerG(kilograms, kgPerM3, speed));
                double3 push = F35BRig.LiftPush(moves.Hover), blown = (roof * push.X) + (nose * push.Y);
                double full = Math.Max(blown.X, 0.05 * F35BRig.NozzleNewtons);
                throttle = F35BRig.ThrottleFor(hold.Step(height, 300.0, touching: false, air.X, 0.0, kilograms, 9.80665, pushed, 0.02), full, share, share);
                double given = F35BRig.ThrustShare(throttle, share, share);
                pushed = blown.X * given;
                force += blown * given;
            }
            else
            {
                double needed = FlightHold.IncidenceFor(FlightHold.LiftPerG(kilograms, kgPerM3, speed)) * Math.PI / 180.0;
                double3 way = air / speed;
                wanted = Vec.Unit((way * Math.Cos(needed)) + (Vec.Unit(up - (way * Vec.Dot(up, way))) * Math.Sin(needed)));
                throttle = Math.Max(0.0, throttle - (0.25 * 0.02));
                force += nose * (F35BRig.CruiseNewtons * F35BRig.ThrustShare(throttle, share, share));
            }
            nose = Vec.Unit(nose + ((wanted - nose) * (0.02 / 0.8)));
            roof = Vec.Unit(up - (nose * Vec.Dot(up, nose)));
            if (speed > 1.0)
            {
                double3 way = air / speed;
                double incidence = FlightHold.To(nose, roof, air).Incidence;
                force += (Vec.Unit(roof - (way * Vec.Dot(roof, way))) * (pressure * FlightHold.LiftAt(incidence))) - (way * (pressure * FlightHold.DragAt(incidence)));
            }
            air += force * (0.02 / kilograms);
            height += air.X * 0.02;
            (least, most) = (Math.Min(least, height), Math.Max(most, height));
            (moves.Airspeed, moves.Climb) = (Vec.Len(air), air.X);
            moves.Step(0.02, 0.0, 0.0, 0.0);
        }
        Assert.Equal(1.0, moves.Hover);
        Assert.InRange(least, -15.0, 0.0);
        Assert.InRange(most, 0.0, 25.0);
        Assert.True(Vec.Len(air) < 1.0, $"{Vec.Len(air):0.0} m/s");
    }

    [Fact]
    public void NoLegMovesUntilEveryGearDoorIsFullyOpen()
    {
        Door[] doors = [.. F35BRig.Doors.Where(d => d.Gear.Length > 0 && d.Lift.Length == 0)];
        Assert.Equal(6, doors.Length);

        int moving = 0;
        for (int i = 0; i <= 200; i++)
        {
            double phase = i / 200.0, legs = F35BRig.GearLegs(phase);
            if (F35BRig.Gear.All(t => Same(t.At(legs), t.At(0.0)))) continue;

            moving++;
            foreach (Door door in doors) Assert.Equal(door.Gear[^1], door.Degrees(phase, 0.0, 0.0), 6);
        }
        Assert.True(moving > 100);

        static bool Same((double3 Position, doubleQuat Rotation) a, (double3 Position, doubleQuat Rotation) b)
            => (a.Position - b.Position).Length() < 1e-4 && Math.Abs(doubleQuat.Dot(a.Rotation, b.Rotation)) > 1.0 - 1e-5;
    }

    [Fact]
    public void TheGearEndsAtItsRestPoseWithTheWheelsBelowTheBelly()
    {
        foreach (GearTrack track in F35BRig.Gear)
        {
            (double3 down, doubleQuat turned) = track.At(1.0);
            Assert.True(Math.Abs(turned.W) > 1.0 - 1e-6, track.Key);
            Assert.True(track.At(0.0).Position.X >= down.X - 1e-6, track.Key);
        }
        Assert.True(F35BRig.Gear.Single(t => t.Key == "MainWheelL").At(0.0).Position.X > 0.9);
    }

    [Fact]
    public void TheNozzleBlowsAftInFlightAndDownInTheHover()
    {
        double3 exhaust = new(-1, 0, 0);
        Assert.True(Near(F35BRig.LiftNozzleAt(0.0).Rotation * exhaust, new double3(0, -1, 0), 0.01));
        Assert.True((F35BRig.LiftNozzleAt(1.0).Rotation * exhaust).X < -0.99);
    }

    [Fact]
    public void TheLiftNeverPitchesTheJetWhileTheNozzleTurns()
    {
        double weightedArm = F35BRig.FanNewtons * 4.2;
        for (double hover = F35BRig.LiftLitFrom; hover <= 1.0; hover += 0.01)
        {
            (double3 at, doubleQuat turned) = F35BRig.LiftNozzleAt(hover);
            double share = F35BRig.FanShare(hover);
            double3 moment = Moment(at, turned * new double3(1, 0, 0), F35BRig.NozzleNewtons)
                             + Moment(F35BRig.FanAt, F35BRig.FanPush, share * F35BRig.FanNewtons)
                             + Moment(F35BRig.RollPostAt, new double3(1, 0, 0), share * 2 * F35BRig.RollPostNewtons);
            Assert.True(Math.Abs(moment.Z) < 0.05 * weightedArm, $"{moment.Z:F0} N m at {hover:F2}");
        }
        Assert.True(F35BRig.FanShare(F35BRig.LiftLitFrom) < 0.05);
        Assert.True(F35BRig.FanShare(1.0) > 0.99);
    }

    private static double3 Moment(double3 at, double3 push, double newtons)
        => double3.Cross(at - F35BRig.CentreOfMass, push * newtons);

    [Fact]
    public void TheEnginesChangeOverBeforeTheNozzleTurns()
    {
        F35BActuators moves = new() { HoverCommanded = true };
        while (!moves.LiftLit) moves.Step(0.02, 0, 0, 0);
        double3 exhaust = F35BRig.LiftNozzleAt(moves.Hover).Rotation * new double3(-1, 0, 0);
        Assert.True(Near(exhaust, new double3(0, -1, 0), 0.03));
    }

    [Fact]
    public void ABayOpensWhenAskedAndShutsItselfAfterwards()
    {
        F35BActuators moves = new();
        moves.AskBay(left: true);
        Run(moves, F35BRig.BaySeconds + 0.1);
        Assert.True(moves.BayOpen(left: true));
        Assert.False(moves.BayOpen(left: false));

        Run(moves, F35BRig.BayHoldSeconds + F35BRig.BaySeconds + 0.2);
        Assert.Equal(0.0, moves.Bay(left: true));
    }

    [Fact]
    public void TheAfterburnerIsOnlyLitPastDryThrustAndDoesNotFlickerThere()
    {
        Assert.False(F35BRig.Reheat(0.6, lit: false));
        Assert.True(F35BRig.Reheat(1.0, lit: false));
        Assert.True(F35BRig.Reheat(F35BRig.DryShare, lit: true));
        Assert.False(F35BRig.Reheat(F35BRig.DryShare, lit: false));
        Assert.False(F35BRig.Reheat(0.6, lit: true));
    }

    /// <summary>The mod swaps one gas for the other as the flame does, so the flow is right at whatever pressure the height leaves the chamber.</summary>
    [Fact]
    public void TheAfterburnerIsASecondFuelThatFlowsTwiceAsFast()
    {
        XElement[] fuels = [.. Declared("KSArmoryAssets.xml").Descendants("FixedReaction")];
        (double dry, double reheat) = (Flow(F35BRig.DryBurn), Flow(F35BRig.ReheatBurn));
        Assert.InRange(reheat / dry, 2.0, 2.5);
        Assert.Contains(Declared("KSArmoryGameData.xml").Descendants("Combustor"), c => (string?)c.Element("Reaction")?.Attribute("Ref") == F35BRig.DryBurn);

        // Flow goes by the root of molar mass at one pressure and temperature.
        double Flow(string fuel)
            => Math.Sqrt(fuels.Single(f => (string?)f.Attribute("Id") == fuel).Descendants("MolarMass").Select(m => (double)m.Attribute("GPerMol")!).Distinct().Single());
    }

    // KSA's Earth at the ground, 30,000 and 50,000 feet and 16 km: the speed of sound and the air.
    private static readonly (double Sound, double Air) Ground = (340.3, 1.225), Cruising = (303.1, 0.458), Ceiling = (295.1, 0.186), Above = (295.1, 0.161);

    private static double Newtons((double Sound, double Air) at, double mach, bool reheat)
        => F35BRig.CruiseNewtons * (reheat ? 1.0 : F35BRig.DryShare) * F35BRig.Lapse(mach * at.Sound, at.Sound, at.Air, reheat);

    private static double Drag((double Sound, double Air) at, double mach, double incidence)
        => 0.5 * at.Air * Math.Pow(mach * at.Sound, 2) * FlightHold.DragAt(incidence);

    [Fact]
    public void StandingOnTheGroundItHasAllOfItsThrust()
        => Assert.Equal(1.0, F35BRig.Lapse(0.0, Ground.Sound, Ground.Air, reheat: true), 2);

    [Fact]
    public void WithoutItsAfterburnerItGoesALittleSupersonicAndNoMore()
    {
        Assert.True(Newtons(Cruising, 1.0, reheat: false) > Drag(Cruising, 1.0, 1.0));
        Assert.True(Newtons(Cruising, 1.3, reheat: false) < Drag(Cruising, 1.3, 0.0));
        Assert.True(Newtons(Cruising, 1.55, reheat: true) > Drag(Cruising, 1.55, 0.0));
    }

    [Fact]
    public void AtItsCeilingItKeepsUpAndAboveItItDoesNot()
    {
        double Level((double Sound, double Air) at, double mach)
            => Drag(at, mach, FlightHold.IncidenceFor(9.75 * 17_900.0 / (0.5 * at.Air * Math.Pow(mach * at.Sound, 2))));
        double Spare((double Sound, double Air) at) => Enumerable.Range(0, 9).Max(i => Newtons(at, 0.8 + (0.1 * i), reheat: true) / Level(at, 0.8 + (0.1 * i)));
        Assert.InRange(Spare(Ceiling), 1.0, 1.2);
        Assert.InRange(Spare(Above), 0.0, 1.0);
        Assert.Equal(0.0, F35BRig.Lapse(440.0, 300.0, 0.03, reheat: true));
        Assert.Equal(0.0, F35BRig.Lapse(400.0, 0.0, 0.0, reheat: true));
    }

    [Theory]
    [InlineData(1.0, 1.0)]
    [InlineData(0.7, 0.62)]
    [InlineData(1.2, 0.85)]
    [InlineData(0.2, 0.15)]
    public void AThrottleSolvedForAPushGivesIt(double lapse, double air)
    {
        for (double share = 0.1; share < 1.0; share += 0.2)
        {
            double throttle = F35BRig.ThrottleFor(share * lapse * 100_000.0, 100_000.0, lapse, air);
            Assert.Equal(share * lapse, F35BRig.ThrustShare(throttle, lapse, air), 6);
        }
        Assert.Equal(lapse, F35BRig.ThrustShare(1.0, lapse, air), 6);
        Assert.Equal(1.0, F35BRig.ThrottleFor(1e9, 100_000.0, lapse, air));
    }

    [Fact]
    public void HoveringItPushesStraightUpWithMoreThanItWeighs()
    {
        double3 push = F35BRig.LiftPush(1.0);
        Assert.InRange(push.X, 21_500.0 * 9.81, 27_000.0 * 9.81);
        Assert.True(Math.Abs(push.Y) < 0.03 * push.X, $"{push.Y:0}");
        Assert.True(F35BRig.LiftPush(F35BRig.LiftLitFrom).Y > 0.95 * F35BRig.NozzleNewtons);
    }

    // Metres a second, the speed of sound and the air: near the ground, at 4.6 km, and at 11.5.
    [Theory]
    [InlineData(300.0, 340.0, 1.225, 1.0)]
    [InlineData(324.0, 340.0, 1.225, 0.5)]
    [InlineData(345.0, 340.0, 1.225, 0.1)]
    [InlineData(258.0, 322.0, 0.77, 1.0)]
    [InlineData(450.0, 295.0, 0.336, 1.0)]
    [InlineData(472.0, 295.0, 0.336, 0.5)]
    [InlineData(500.0, 295.0, 0.336, 0.1)]
    [InlineData(300.0, 0.0, 0.0, 1.0)]
    public void ItsEngineEasesOffAtItsSpeedLimits(double airspeed, double soundSpeed, double kgPerM3, double share)
        => Assert.Equal(share, F35BRig.SpeedShare(airspeed, soundSpeed, kgPerM3), 1);

    [Theory]
    [InlineData(340.294, 340.294, 1.225, 661.0)]
    [InlineData(100.0, 340.294, 1.225, 194.4)]
    [InlineData(295.07, 295.07, 0.3639, 341.0)]
    public void CalibratedAirspeedIsWhatTheAirRamsUp(double airspeed, double soundSpeed, double kgPerM3, double knots)
        => Assert.InRange(F35BRig.CalibratedKnots(airspeed, soundSpeed, kgPerM3), knots - 1.0, knots + 1.0);

    [Fact]
    public void NothingMovesInAPause()
    {
        F35BActuators moves = new() { GearDownCommanded = false, HoverCommanded = true };
        moves.AskBay(left: true);
        moves.Step(0.0, 1, 1, 1);
        Assert.Equal((1.0, 0.0, 0.0), (moves.GearDown, moves.Hover, moves.Bay(left: true)));
    }

    [Fact]
    public void EveryPylonBelongsToAStation()
    {
        Assert.Equal("Pylon1L", F35BRig.PylonFor("_f35bStationPylon1L"));
        Assert.Null(F35BRig.PylonFor("_f35bStationBayBombL"));
        Assert.All(F35BRig.Pylons, p => Assert.StartsWith(F35BRig.StationPrefix, p.Station));
    }

    private static XElement Declared(string file)
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at is not null && !File.Exists(Path.Combine(at.FullName, "src", "KSArmory", file))) at = at.Parent;
        Assert.NotNull(at);
        return XElement.Load(Path.Combine(at.FullName, "src", "KSArmory", file));
    }
}
