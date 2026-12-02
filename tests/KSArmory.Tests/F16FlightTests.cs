using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// The F-16 flown headlessly on its own panels and control law, in its part frame: +X up, +Y the nose, +Z
/// the left wing. The engine holds the speed unless it is off.
/// </summary>
public class F16FlightTests
{
    // The empty mass and the fuel are placed in KSArmoryGameData.xml to put it here, measured in game.
    internal static readonly double3 Com = new(1.97, -1.943, 0.0);
    internal const double Mass = 12000;
    private static readonly double3 Inertia = new(85552, 12875, 75674);
    internal const double Density = 0.909;
    internal const double Sound = 328.6;

    // In game the law runs once a frame and the surfaces move on the frame after, from the UI pass.
    private const double Frame = 1.0 / 60.0;

    internal sealed class Flight
    {
        private double _sinceFrame = Frame;
        public int PitchReversals;
        private double _lastPitch;
        public double3 Position;
        public double3 Velocity;
        public double3 Spin;
        public double3 X = new(1, 0, 0), Y = new(0, 1, 0), Z = new(0, 0, 1);
        public readonly F16Actuators Actuators = new();
        public readonly FlyByWire Wire = new(F16Rig.Law);

        public double3 ToBody(double3 w) => new(Vec.Dot(w, X), Vec.Dot(w, Y), Vec.Dot(w, Z));
        public double3 ToWorld(double3 b) => X * b.X + Y * b.Y + Z * b.Z;
        public double PitchRate => -Spin.Z;
        public double RollRate => Spin.Y;
        public double PitchDeg => Math.Asin(Math.Clamp(Y.X, -1, 1)) * 180 / Math.PI;
        public double BankDeg => Math.Atan2(Z.X, X.X) * 180 / Math.PI;
        public double Alpha => Math.Atan2(-ToBody(Velocity).X, ToBody(Velocity).Y);
        public bool EngineOff, GearDown, Unflown;
        public double NormalLoadG;

        // Set, the engine is the turbofan at this throttle; unset, it holds the speed.
        public double? Throttle;
        public double3 Disturbance;

        public Flight(double speed)
        {
            Velocity = new(0, speed, 0);
            Actuators.ToggleGear();
            for (int i = 0; i < 800; i++) Actuators.Step(0.01, 0, 0, 0);
        }

        public void Step(double dt, double pitchKey, double rollKey, double yawKey)
        {
            double3 air = ToBody(Velocity);
            double speed = Vec.Len(air);
            double sideslip = Math.Atan2(-air.Z, air.Y);
            _sinceFrame += dt;
            if (_sinceFrame >= Frame)
            {
                _sinceFrame -= Frame;
                if (Unflown) Actuators.Step(Frame, 0, 0, 0);
                else Actuators.Step(Frame, Wire.Pitch, Wire.Roll, Wire.Yaw, Alpha * 180 / Math.PI);
                Wire.Step(Frame, pitchKey, rollKey, yawKey,
                          new FlightSample(PitchRate, RollRate, -Spin.X, Alpha, sideslip, speed, 0.5 * Density * speed * speed,
                                           NormalLoadG, X.X, OnGround: false, GearDown));
                if (Math.Abs(Wire.Pitch - _lastPitch) > 0.5 && Math.Sign(Wire.Pitch) != Math.Sign(_lastPitch)) PitchReversals++;
                _lastPitch = Wire.Pitch;
            }

            double3 force = Vec.Zero, moment = Vec.Zero;
            foreach (LiftingPanel p in F16Rig.Panels)
            {
                double3 arm = p.Centre - Com;
                double3 f = FixedWing.Force(p, air + Vec.Cross(Spin, arm),
                                            p.Surface is { } key ? Actuators.Degrees(key) * Math.PI / 180 : 0, Density, Sound);
                force += f;
                moment += Vec.Cross(arm, f);
            }
            force += FixedWing.BodyForce(new double3(0, 1, 0), new double3(1, 0, 0), air, Density, Sound, F16Rig.BodyDragArea);
            if (Throttle is { } throttle)
                force += new double3(0, Turbofan.At(F16Rig.Engine, throttle, Density, speed / Sound).ThrustN, 0);
            else if (!EngineOff) force += new double3(0, -Vec.Dot(force, new double3(0, 1, 0)), 0);

            NormalLoadG = force.X / (Mass * 9.81);
            double3 accel = ToWorld(force) / Mass + new double3(-9.81, 0, 0);
            Velocity += accel * dt;
            Position += Velocity * dt;
            double3 iw = new(Inertia.X * Spin.X, Inertia.Y * Spin.Y, Inertia.Z * Spin.Z);
            double3 torque = moment + Disturbance - Vec.Cross(Spin, iw);
            Spin += new double3(torque.X / Inertia.X, torque.Y / Inertia.Y, torque.Z / Inertia.Z) * dt;

            double3 w = ToWorld(Spin);
            double angle = Vec.Len(w) * dt;
            if (angle > 0)
            {
                double3 axis = w / Vec.Len(w);
                X = Turn(X, axis, angle);
                Y = Turn(Y, axis, angle);
                Z = Vec.Unit(Vec.Cross(X, Y));
                Y = Vec.Unit(Vec.Cross(Z, X));
                X = Vec.Unit(X);
            }
        }

        private static double3 Turn(double3 v, double3 k, double a)
            => v * Math.Cos(a) + Vec.Cross(k, v) * Math.Sin(a) + k * (Vec.Dot(k, v) * (1 - Math.Cos(a)));

        public void Fly(double seconds, double pitch = 0, double roll = 0, double yaw = 0)
        {
            for (double t = 0; t < seconds; t += 0.005) Step(0.005, pitch, roll, yaw);
        }
    }

    private static double PitchUpMoment(double alphaDeg, double pitchRate = 0, double stabDeg = 0)
    {
        double a = alphaDeg * Math.PI / 180;
        double3 air = new(-200 * Math.Sin(a), 200 * Math.Cos(a), 0);
        double3 spin = new(0, 0, -pitchRate);
        double moment = 0;
        foreach (LiftingPanel p in F16Rig.Panels)
        {
            double3 arm = p.Centre - Com;
            double defl = p.Surface is "StabL" or "StabR" ? stabDeg * Math.PI / 180 : 0;
            moment -= Vec.Cross(arm, FixedWing.Force(p, air + Vec.Cross(spin, arm), defl, Density, Sound)).Z;
        }
        return moment;
    }

    // Relaxed static stability: the strakes and forebody put the neutral point ahead of the centre of mass.
    [Fact]
    public void MoreAngleOfAttackPitchesTheNoseFurtherUp() => Assert.True(PitchUpMoment(6) > PitchUpMoment(2));

    [Fact]
    public void TheStaticMarginIsAFewPercentNegative()
    {
        const double MeanChord = 2.873;
        double margin = (NeutralPointY() - Com.Y) / MeanChord;
        Assert.InRange(margin, 0.02, 0.06);
    }

    [Fact]
    public void WithoutTheComputerItPitchesAway()
    {
        var unflown = new Flight(200) { Unflown = true };
        unflown.Fly(6);
        var flown = new Flight(200);
        flown.Fly(6);
        Assert.True(Math.Abs(unflown.Alpha) > 3 * Math.Abs(flown.Alpha) + 0.1);
    }

    [Fact]
    public void PitchingUpIsResisted() => Assert.True(PitchUpMoment(2, pitchRate: 0.3) < PitchUpMoment(2));

    [Fact]
    public void TrailingEdgeUpStabsPitchTheNoseUp() => Assert.True(PitchUpMoment(2, stabDeg: -10) > PitchUpMoment(2));

    [Fact]
    public void LeftAloneItHoldsOneG()
    {
        var f = new Flight(200);
        f.Fly(10);
        Assert.InRange(f.NormalLoadG, 0.9, 1.1);
        Assert.InRange(f.PitchDeg, -4, 4);
    }

    // At 200 m/s and 3 km the wing reaches its 25° limit before nine g.
    [Fact]
    public void FullBackStickPullsHardWithoutPassingTheAlphaLimit()
    {
        var f = new Flight(200);
        f.Fly(2);
        double most = 0;
        for (int i = 0; i < 300; i++)
        {
            f.Step(0.005, 1, 0, 0);
            most = Math.Max(most, f.Alpha);
        }
        Assert.InRange(f.NormalLoadG, 5, 9.5);
        Assert.InRange(most * 180 / Math.PI, 0, 28);
    }

    [Fact]
    public void FastFullBackStickPullsNineG()
    {
        var f = new Flight(320);
        f.Fly(2);
        double most = 0;
        for (int i = 0; i < 500; i++)
        {
            f.Step(0.005, 1, 0, 0);
            most = Math.Max(most, f.NormalLoadG);
        }
        Assert.InRange(f.NormalLoadG, 8, 9.5);
        Assert.InRange(most, 8, 10);
    }

    [Fact]
    public void FullForwardStickPushesMinusThreeG()
    {
        var f = new Flight(320);
        f.Fly(2);
        double least = 0;
        for (int i = 0; i < 500; i++)
        {
            f.Step(0.005, -1, 0, 0);
            least = Math.Min(least, f.NormalLoadG);
        }
        Assert.InRange(f.NormalLoadG, -3.5, -2.5);
        Assert.InRange(least, -4, -2.5);
    }

    [Fact]
    public void LettingGoReturnsToOneGWithoutHunting()
    {
        var f = new Flight(200);
        f.Fly(2);
        f.Fly(1.5, pitch: 1);
        f.PitchReversals = 0;
        f.Fly(4);
        Assert.InRange(f.NormalLoadG, 0.8, 1.2);
        Assert.InRange(f.PitchReversals, 0, 1);
    }

    [Fact]
    public void FullRollStickRollsRightFast()
    {
        var f = new Flight(200);
        f.Fly(2);
        f.Fly(1.0, roll: 1);
        Assert.InRange(f.RollRate * 180 / Math.PI, 120, 200);
    }

    [Fact]
    public void LettingGoOfTheRollStopsIt()
    {
        var f = new Flight(200);
        f.Fly(2);
        f.Fly(0.5, roll: 1);
        f.Fly(1.5);
        Assert.InRange(Math.Abs(f.RollRate), 0, 0.05);
    }

    [Fact]
    public void SlowItStillHoldsOneG()
    {
        var f = new Flight(110);
        f.Fly(10);
        Assert.InRange(f.NormalLoadG, 0.9, 1.1);
    }

    // Judged only while it is flying: an engine-off pull runs out of airspeed, and a tailslide is past any law.
    [Fact]
    public void SlowingWithTheStickHeldBackItStopsShortOfTheStall()
    {
        var f = new Flight(110) { EngineOff = true };
        double most = 0;
        for (int i = 0; i < 4000 && Vec.Len(f.Velocity) > 70; i++)
        {
            f.Step(0.005, 1, 0, 0);
            most = Math.Max(most, f.Alpha);
        }
        Assert.InRange(most * 180 / Math.PI, 0, 28);
    }

    [Fact]
    public void AWheelTouchingInTheFlareDoesNotMoveTheStabs()
    {
        var air = new FlyByWire(F16Rig.Law);
        var touched = new FlyByWire(F16Rig.Law);
        for (int i = 0; i < 200; i++)
        {
            air.Step(0.01, 0.3, 0, 0, new FlightSample(0.1, 0, 0, 0.2, 0, 75, 3400, 1.2, 1, OnGround: false, GearDown: true));
            touched.Step(0.01, 0.3, 0, 0, new FlightSample(0.1, 0, 0, 0.2, 0, 75, 3400, 1.2, 1, OnGround: i >= 199, GearDown: true));
        }
        Assert.Equal(air.Pitch, touched.Pitch, 3);
        Assert.NotEqual(0.3, air.Pitch, 2);
    }

    // The trace that departed: full back stick through a loop, let go at about 135 m/s.
    [Fact]
    public void LettingGoSlowAfterALoopDoesNotHuntTheStabs()
    {
        var f = new Flight(140);
        f.Fly(2);
        f.Fly(3, pitch: 1);
        f.PitchReversals = 0;
        f.Fly(4);
        Assert.InRange(f.PitchReversals, 0, 1);
        Assert.InRange(f.NormalLoadG, 0.7, 1.3);
    }

    [Fact]
    public void FullRollStickAtLowSpeedDoesNotHunt()
    {
        var f = new Flight(130);
        f.Fly(2);
        f.Fly(1, roll: 1);
        f.Fly(2);
        Assert.InRange(Math.Abs(f.RollRate), 0, 0.05);
    }

    [Fact]
    public void LettingGoOfAFullRollStopsItWithinThirtyDegrees()
    {
        var f = new Flight(200);
        f.Fly(2);
        f.Fly(1, roll: 1);
        double released = f.BankDeg;
        f.Fly(3);
        Assert.InRange(Math.Abs(f.BankDeg - released), 0, 30);
    }

    // A steady roll moment, as a store on one wing gives: 2 kN m, under a tenth of a degree of flaperon.
    [Fact]
    public void HandsOffItHoldsTheWingsAgainstASteadyRollMoment()
    {
        var f = new Flight(160) { Disturbance = new double3(0, -2000, 0) };
        f.Fly(30);
        Assert.InRange(Math.Abs(f.BankDeg), 0, 10);
    }

    // Where lift added by angle of attack acts, along the nose: the centre of mass behind it is unstable.
    private static double NeutralPointY()
    {
        double sum = 0, moment = 0;
        foreach (LiftingPanel p in F16Rig.Panels)
        {
            double Lift(double deg)
            {
                double a = deg * Math.PI / 180;
                return FixedWing.Force(p, new double3(-200 * Math.Sin(a), 200 * Math.Cos(a), 0), 0, Density, Sound).X;
            }
            double d = Lift(4) - Lift(2);
            sum += d;
            moment += d * p.Centre.Y;
        }
        return moment / sum;
    }

    // Flown in game, a full pull with full rudder slipped 15° and departed through 47° of angle of attack.
    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(1, -1, 1)]
    [InlineData(1, 1, 0)]
    public void PullingWithRudderOrRollStaysInsideTheLimits(double pitch, double roll, double yaw)
    {
        var f = new Flight(240);
        f.Fly(2);
        double worstBeta = 0, worstAlpha = 0;
        for (int i = 0; i < 1200; i++)
        {
            f.Step(0.005, pitch, roll, yaw);
            double3 air = f.ToBody(f.Velocity);
            worstBeta = Math.Max(worstBeta, Math.Abs(Math.Atan2(-air.Z, air.Y)));
            worstAlpha = Math.Max(worstAlpha, Math.Abs(f.Alpha));
        }
        Assert.InRange(worstAlpha * 180 / Math.PI, 0, 28);
        Assert.InRange(worstBeta * 180 / Math.PI, 0, 8);
    }
}
