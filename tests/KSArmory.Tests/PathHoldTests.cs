using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class PathHoldTests
{
    private static readonly double3 Up = new(0, 0, 1), East = new(1, 0, 0);
    private static readonly double3 Planet = new(12_000.0, -25_000.0, 9_000.0);
    private const double G = 9.81;

    /// <summary>
    /// The F-35B on the lift and drag KSA gives it, and a KSA autopilot that brakes onto its target and so trails one that
    /// keeps turning.
    /// </summary>
    private sealed class Jet
    {
        // It settles at 16.2 degrees of incidence when aimed at 17, and at 23.7 when aimed at 25, as flown.
        private const double ShareNotReached = 0.05;

        public double3 Velocity = East * 230.0, Nose = East, Roof = Up, Spin = Vec.Zero;
        public double3 Carried = Vec.Zero;
        public double Kilograms = 20_800.0, KgPerM3 = 0.75, Throttle = 0.7, LiftShare = 1.0, ExtraDrag = 0.0, Height, Lowest, Step = 1.0 / 60.0;
        public readonly PathHold Law = new();
        public bool HoldsItsNose, HoldsNothing;
        private double3 _nose, _roof;
        private bool _aimed;
        private double _pitch, _roll, _yaw;

        public double Speed => Vec.Len(Velocity);
        public double Climb => Vec.Dot(Velocity, Up);
        public double ClimbDeg => Math.Asin(Climb / Speed) * 180.0 / Math.PI;
        public double Incidence => FlightHold.To(Nose, Roof, Velocity).Incidence;
        public double Slip => FlightHold.To(Nose, Roof, Velocity).Slip;
        public double Heading => Math.Atan2(-Velocity.Y, Velocity.X) * 180.0 / Math.PI;
        public double BankDeg => PathHold.BankOf(Roof, Vec.Unit(Velocity), Up);

        public Jet Fly(double seconds, double pitch = 0.0, double roll = 0.0, double yaw = 0.0, Action<Jet>? each = null, bool hard = false)
        {
            for (double t = 0.0; t < seconds; t += Step)
            {
                double dt = Step;
                (_pitch, _roll, _yaw) = (FlightHold.Eased(_pitch, pitch, dt), FlightHold.Eased(_roll, roll, dt), FlightHold.Eased(_yaw, yaw, dt));
                if (!_aimed) (_nose, _roof, _aimed) = (Nose, Roof, true);
                (double p, double r, double y) = (FlightHold.Asked(_pitch), FlightHold.Asked(_roll), FlightHold.Asked(_yaw));
                if (HoldsItsNose || !Law.TryStep(Up, Nose, Roof, Velocity + Carried, Carried, KgPerM3, Kilograms, G, F35BRig.CruiseNewtons, F35BRig.CruiseNewtons * Throttle,
                                                 p, r, y, hard, !HoldsNothing, dt, out double3 nose, out double3 roof))
                    (nose, roof) = FlightHold.Step(_nose, _roof, Nose, Roof, Velocity + Carried, Carried, KgPerM3, Kilograms, p, r, y, dt);
                (_nose, _roof) = (nose, roof);
                Turn(dt);
                Push(dt);
                each?.Invoke(this);
            }
            return this;
        }

        private void Turn(double dt)
        {
            double3 right = Vec.Cross(Nose, Roof), towards = Vec.Cross(_nose, _roof);
            double shy = -ShareNotReached * FlightHold.To(_nose, _roof, Velocity).Incidence * Math.PI / 180.0;
            double3 nose = Turned(_nose, towards, shy), roof = Turned(_roof, towards, shy);
            double3 off = (Vec.Cross(Nose, nose) + Vec.Cross(Roof, roof) + Vec.Cross(right, towards)) * 0.5;
            Spin += Chased(off, Nose, 2.5, dt) + Chased(off, right, 1.2, dt) + Chased(off, Roof, 0.8, dt);
            double turn = Vec.Len(Spin) * dt;
            if (turn <= 0.0) return;
            double3 axis = Vec.Unit(Spin);
            Nose = Turned(Nose, axis, turn);
            Roof = Vec.Unit(Vec.RejectFrom(Turned(Roof, axis, turn), Nose));
        }

        private static double3 Turned(double3 v, double3 axis, double by)
            => Vec.Unit((v * Math.Cos(by)) + (Vec.Cross(axis, v) * Math.Sin(by)) + (axis * (Vec.Dot(axis, v) * (1.0 - Math.Cos(by)))));

        private double3 Chased(double3 off, double3 axis, double radiansPerS2, double dt)
        {
            double left = Vec.Dot(off, axis);
            double wanted = Math.CopySign(Math.Sqrt(2.0 * Math.Abs(left) * radiansPerS2), left) * 0.9;
            return axis * Math.Clamp(wanted - Vec.Dot(Spin, axis), -radiansPerS2 * dt, radiansPerS2 * dt);
        }

        private void Push(double dt)
        {
            double q = 0.5 * KgPerM3 * Speed * Speed, incidence = Incidence;
            double3 along = Vec.Unit(Velocity), lift = Vec.Unit(Vec.RejectFrom(Roof, along)), side = Vec.Cross(along, lift);
            double3 force = lift * (q * LiftShare * FlightHold.LiftAt(incidence)) - along * (q * (ExtraDrag + FlightHold.DragAt(incidence)))
                            - side * (q * 0.8 * Slip) + Nose * (F35BRig.CruiseNewtons * Throttle);
            Velocity += (force / Kilograms - Up * G) * dt;
            Height += Climb * dt;
            Lowest = Math.Min(Lowest, Height);
        }
    }

    [Theory]
    [InlineData(130.0, 1.1, 20_800.0)]
    [InlineData(230.0, 0.75, 20_800.0)]
    [InlineData(300.0, 1.2, 20_800.0)]
    [InlineData(230.0, 0.75, 27_000.0)]
    public void HandsOffItFliesLevel(double speed, double kgPerM3, double kilograms)
    {
        Jet jet = new Jet { Velocity = East * speed, KgPerM3 = kgPerM3, Kilograms = kilograms }.Fly(20.0);
        Assert.InRange(jet.Height, -30.0, 30.0);
        Assert.InRange(jet.Climb, -1.0, 1.0);
        Assert.InRange(jet.BankDeg, -0.5, 0.5);
    }

    [Fact]
    public void HoldingTheNoseInsteadSinks()
        => Assert.True(new Jet { HoldsItsNose = true }.Fly(20.0).Height < -150.0);

    [Theory]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    public void ABankLeftAloneIsALevelTurn(double way)
    {
        Jet jet = new Jet().Fly(4.0).Fly(0.6, roll: way);
        (double height, double heading, double speed) = (jet.Height, jet.Heading, jet.Speed);
        jet.Fly(10.0);
        double level = 10.0 * G * Math.Tan(jet.BankDeg * Math.PI / 180.0) / speed * 180.0 / Math.PI;
        Assert.InRange(jet.BankDeg * way, 45.0, 62.0);
        Assert.InRange(jet.Height - height, -40.0, 40.0);
        Assert.InRange((jet.Heading - heading) / level, 0.8, 1.2);
        Assert.InRange(jet.Slip, -1.5, 1.5);
    }

    [Fact]
    public void HoldingTheNoseInsteadFallsOutOfTheSameTurn()
    {
        Jet jet = new Jet { HoldsItsNose = true }.Fly(4.0).Fly(0.6, roll: 1.0);
        double height = jet.Height;
        Assert.True(jet.Fly(10.0).Height - height < -300.0);
    }

    [Fact]
    public void ABankIsKeptWhereItWasLeft()
    {
        Jet jet = new Jet().Fly(2.0).Fly(0.5, roll: 1.0).Fly(1.0);
        double bank = jet.BankDeg;
        Assert.InRange(jet.Fly(15.0).BankDeg, bank - 2.0, bank + 2.0);
    }

    [Theory]
    [InlineData(0.8, 1.0, 230.0)]
    [InlineData(0.9, -1.0, 230.0)]
    [InlineData(0.8, 1.0, 140.0)]
    public void HeldOverTooFarItOpensOutToATurnItCanHold(double seconds, double way, double speed)
    {
        Jet jet = new Jet { Velocity = East * speed, KgPerM3 = 1.0, Throttle = 1.0 }.Fly(3.0).Fly(seconds, roll: way);
        double height = jet.Height;
        jet.Fly(12.0);
        Assert.InRange(jet.BankDeg * way, 30.0, 72.0);
        Assert.InRange(jet.Height - height, -90.0, 40.0);
        Assert.InRange(jet.ClimbDeg, -2.0, 2.0);
    }

    [Fact]
    public void LoadedAndHighItStillOnlyKeepsATurnItCanHold()
    {
        // All eleven stores, 6.6 km up: the drag that held it at 240 m/s in the turn, as flown.
        Jet jet = new Jet { Velocity = East * 245.0, KgPerM3 = 0.6, Kilograms = 24_400.0, Throttle = 1.0, ExtraDrag = 2.1 }
            .Fly(4.0).Fly(0.9, roll: 1.0).Fly(3.0);
        double height = jet.Height;
        jet.Fly(10.0);
        Assert.InRange(jet.Climb, -5.0, 3.0);
        Assert.InRange(jet.Height - height, -60.0, 20.0);
    }

    [Fact]
    public void ATapOfTheRollKeyComesBackLevel()
        => Assert.InRange(new Jet().Fly(2.0).Fly(0.07, roll: 1.0).Fly(3.0).BankDeg, -0.5, 0.5);

    [Theory]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    public void APullLetGoKeepsTheClimbItMade(double way)
    {
        Jet jet = new Jet().Fly(2.0).Fly(0.8, pitch: way).Fly(1.0);
        double climb = jet.ClimbDeg;
        Assert.True(climb * way > 5.0, $"climbing at {climb:0.0}");
        Assert.InRange(jet.Fly(4.0).ClimbDeg, climb - 2.5, climb + 2.5);
    }

    [Fact]
    public void APullReachesTheAirframesGAndNoMore()
    {
        double most = 0.0;
        new Jet { Velocity = East * 280.0, KgPerM3 = 1.0 }.Fly(2.0).Fly(2.0, pitch: 1.0, each: j => most = Math.Max(most, j.Incidence));
        (_, double limit) = FlightHold.Incidences(20_800.0, 1.0, 280.0);
        Assert.InRange(most, limit - 4.0, limit + 2.0);
    }

    [Fact]
    public void ARollGoesAllTheWayRoundWithoutFallingOut()
    {
        Jet jet = new Jet().Fly(3.0);
        double height = jet.Height;
        jet.Fly(4.4, roll: 1.0).Fly(6.0);
        Assert.InRange(jet.Height - height, -120.0, 20.0);
        Assert.InRange(jet.ClimbDeg, -1.0, 1.0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoKeysHeldTogetherTakeItPastItsStall(bool holdsItsNose)
    {
        double most = 0.0;
        void Watch(Jet j) => most = Math.Max(most, Math.Abs(j.Incidence));
        var random = new Random(4);
        for (int run = 0; run < 12; run++)
        {
            Jet jet = new Jet { Velocity = East * (120.0 + run * 15.0), KgPerM3 = 1.0, HoldsItsNose = holdsItsNose };
            for (int i = 0; i < 25; i++)
                jet.Fly(0.2 + random.NextDouble() * 1.5, random.Next(-1, 2), random.Next(-1, 2), random.Next(-1, 2), Watch, hard: random.Next(2) == 0);
        }
        Assert.True(most < FlightHold.MostIncidenceDeg + 6.0, $"{most:0.0}");
    }

    [Fact]
    public void ToldToHoldAClimbItCannotItMushesDownLevelAndDoesNotFall()
    {
        Jet jet = new Jet { Throttle = 0.0, KgPerM3 = 1.1, Velocity = East * 160.0 }.Fly(25.0);
        Assert.InRange(jet.BankDeg, -1.0, 1.0);
        Assert.InRange(jet.Incidence, 5.0, 21.0);
    }

    [Fact]
    public void HandedOverSinkingItLevelsOff()
        => Assert.InRange(new Jet { Velocity = Vec.Unit(East - Up * 0.06) * 125.0, KgPerM3 = 1.1, Throttle = 1.0 }.Fly(12.0).Climb, -1.0, 1.0);

    [Theory]
    [InlineData(1.0, false)]
    [InlineData(-1.0, false)]
    [InlineData(1.0, true)]
    public void ATurnKeyTurnsItForAsLongAsItIsHeldAndThenItFliesStraight(double way, bool holdsNothing)
    {
        Jet jet = new Jet { Velocity = East * 210.0, KgPerM3 = 1.1, Throttle = 1.0, HoldsNothing = holdsNothing }.Fly(3.0);
        (double height, double heading, double speed) = (jet.Height, jet.Heading, jet.Speed);
        jet.Fly(10.0, yaw: way);
        Assert.InRange((jet.Heading - heading) * way, 65.0, 110.0);
        Assert.InRange(jet.Speed - speed, -15.0, 15.0);
        Assert.InRange(jet.Height - height, -30.0, 30.0);

        heading = jet.Fly(2.5).Heading;
        Assert.InRange(jet.BankDeg, -2.0, 2.0);
        Assert.InRange(jet.Fly(3.0).Heading - heading, -0.5, 0.5);
        Assert.InRange(jet.Slip, -1.0, 1.0);
    }

    // Clean on half its fuel, clean on all of it, and with a store on every station: 236 m/s became 205 in nine seconds.
    [Theory]
    [InlineData(17_800.0, 0.0, 1.0, 4.2)]
    [InlineData(20_800.0, 0.0, 1.0, 3.7)]
    [InlineData(24_300.0, 2.6, 0.84, 2.1)]
    public void ATurnKeyAsksNoMoreThanTheEngineCanKeepUp(double kilograms, double extraDrag, double liftShare, double leastG)
    {
        Jet jet = new Jet { Velocity = East * 245.0, KgPerM3 = 0.77, Kilograms = kilograms, ExtraDrag = extraDrag, LiftShare = liftShare, Throttle = 1.0 }
            .Fly(3.0).Fly(3.0, yaw: 1.0);
        double speed = jet.Speed;
        jet.Fly(8.0, yaw: 1.0);
        Assert.True(jet.Speed > speed - 12.0, $"{speed:0} to {jet.Speed:0} m/s");
        Assert.InRange(jet.Law.Load, leastG, 4.8);
    }

    [Fact]
    public void APullHeldOnKeepsItsSpeedUnlessItIsAskedToBeHard()
    {
        (double eased, double most) = Turned(hard: false);
        (double hard, double hardest) = Turned(hard: true);
        Assert.InRange(eased, -25.0, 0.0);
        Assert.True(hard < -60.0, $"{hard:0}");
        Assert.True(most > 0.85 * hardest, $"{most:0.0} g of {hardest:0.0}");

        static (double Lost, double Most) Turned(bool hard)
        {
            double most = 0.0;
            Jet jet = new Jet { Velocity = East * 210.0, KgPerM3 = 1.1, Throttle = 1.0 }.Fly(3.0).Fly(0.85, roll: 1.0);
            double speed = jet.Speed;
            jet.Fly(9.0, pitch: 1.0, hard: hard, each: j => most = Math.Max(most, j.Law.Load));
            return (jet.Speed - speed, most);
        }
    }

    [Fact]
    public void APullOutOfADiveIsNotEasedBeforeItIsLevel()
    {
        double least = double.PositiveInfinity, pulled = 0.0;
        new Jet { Velocity = Vec.Unit(East - Up) * 260.0, Nose = Vec.Unit(East - Up), Roof = Vec.Unit(East + Up), KgPerM3 = 1.0, Throttle = 1.0 }
            .Fly(1.0).Fly(8.0, pitch: 1.0, each: j =>
            {
                if (j.ClimbDeg > -15.0) return;
                pulled += j.Step;
                if (pulled > 1.0) least = Math.Min(least, j.Law.Load);
            });
        Assert.True(pulled > 2.0, $"{pulled:0.0} s");
        Assert.True(least > 5.8, $"{least:0.0} g");
    }

    [Fact]
    public void SlowAndPulledHardTheNoseComesUpToFiftyDegrees()
    {
        (double eased, double hardest) = (0.0, 0.0);
        new Jet { Velocity = East * 110.0, KgPerM3 = 1.0 }.Fly(1.0).Fly(6.0, pitch: 1.0, each: j => eased = Math.Max(eased, j.Incidence));
        new Jet { Velocity = East * 110.0, KgPerM3 = 1.0 }.Fly(1.0).Fly(6.0, pitch: 1.0, hard: true, each: j => hardest = Math.Max(hardest, j.Incidence));
        Assert.InRange(eased, 23.0, 31.0);
        Assert.InRange(hardest, 42.0, 53.0);
    }

    [Fact]
    public void ItRollsFarSlowerWhileItPulls()
    {
        Assert.True(Rolled(0.0) > 1.6 * Rolled(1.0), $"{Rolled(0.0):0} and {Rolled(1.0):0} degrees");

        static double Rolled(double pitch)
        {
            Jet jet = new Jet { Velocity = East * 280.0, KgPerM3 = 1.0, Throttle = 1.0 }.Fly(1.0).Fly(1.0, pitch: pitch);
            double before = jet.BankDeg;
            return jet.Fly(0.8, pitch: pitch, roll: 1.0).BankDeg - before;
        }
    }

    [Fact]
    public void ARollCoastsToAStop()
    {
        Jet jet = new Jet().Fly(3.0).Fly(0.5, roll: 1.0);
        double let = jet.BankDeg, soon = jet.Fly(0.2).BankDeg, stopped = jet.Fly(1.0).BankDeg;
        Assert.True(soon - let > 6.0, $"{soon - let:0.0}");
        Assert.InRange(stopped - let, 10.0, 28.0);
    }

    [Fact]
    public void HoldingNothingItFliesOnItsOwnWeightOfLift()
    {
        Jet jet = new Jet { HoldsNothing = true }.Fly(4.0).Fly(0.5, roll: 1.0).Fly(1.0);
        (double bank, double heading, double height) = (jet.BankDeg, jet.Heading, jet.Height);
        jet.Fly(8.0);
        Assert.InRange(jet.BankDeg, bank - 4.0, bank + 4.0);
        Assert.InRange(jet.Law.Load, 0.8, 1.2);
        Assert.True(jet.Heading - heading > 5.0, $"{jet.Heading - heading:0.0}");
        Assert.InRange(jet.Height - height, -260.0, -40.0);
    }

    [Fact]
    public void AnUnevenFrameRateDoesNotShakeIt()
    {
        var jet = new Jet();
        (double least, double most) = (double.PositiveInfinity, double.NegativeInfinity);
        for (int i = 0; i < 1200; i++)
        {
            jet.Step = i % 2 == 0 ? 1.0 / 120.0 : 1.0 / 40.0;
            jet.Fly(jet.Step * 0.5);
            if (i > 900) (least, most) = (Math.Min(least, jet.Incidence), Math.Max(most, jet.Incidence));
        }
        Assert.InRange(most - least, 0.0, 0.3);
    }

    [Fact]
    public void ThePlanetsMotionIsNotAnAirspeed()
    {
        Jet still = new Jet().Fly(2.0).Fly(0.6, roll: 1.0).Fly(1.0, pitch: 1.0).Fly(2.0);
        Jet carried = new Jet { Carried = Planet }.Fly(2.0).Fly(0.6, roll: 1.0).Fly(1.0, pitch: 1.0).Fly(2.0);
        Assert.True((still.Velocity - carried.Velocity).Length() < 0.01);
    }

    [Fact]
    public void BelowFlyingSpeedItLeavesTheJetToTheNoseHold()
    {
        var law = new PathHold();
        Assert.False(law.TryStep(Up, East, Up, East * 55.0, Vec.Zero, 1.1, 20_800.0, G, F35BRig.CruiseNewtons, 0.0, 0, 0, 0, false, true, 0.02, out _, out _));
        Assert.True(law.TryStep(Up, East, Up, East * 80.0, Vec.Zero, 1.1, 20_800.0, G, F35BRig.CruiseNewtons, 0.0, 0, 0, 0, false, true, 0.02, out _, out _));
        Assert.True(law.TryStep(Up, East, Up, East * 65.0, Vec.Zero, 1.1, 20_800.0, G, F35BRig.CruiseNewtons, 0.0, 0, 0, 0, false, true, 0.02, out _, out _));
        Assert.False(law.TryStep(Up, East, Up, East * 55.0, Vec.Zero, 1.1, 20_800.0, G, F35BRig.CruiseNewtons, 0.0, 0, 0, 0, false, true, 0.02, out _, out _));
    }
}
