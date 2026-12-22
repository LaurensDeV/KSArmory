using Brutal.Numerics;
using Xunit;
using Xunit.Abstractions;

namespace KSArmory.Tests;

/// <summary>
/// The F-16's wheels against flat ground. The craft is posed with every hub exactly its radius above
/// the ground, which is where the springs carry the static weight with nothing compressed, so any
/// push beyond that is the tyres' and the step's own.
/// </summary>
public class LandingGearTests(ITestOutputHelper output)
{
    private const double Mass = 13_400.0, Gravity = 9.81, Dt = 1.0 / 60.0;

    private static readonly double3 Up = new(1, 0, 0), Forward = new(0, 1, 0);

    // The mass box's centre, which the part puts the centre of mass at.
    private static readonly double3 Com = new(1.95, -1.934, 0.0);

    private static readonly (double3, double3, double3) InverseInertia =
        (new double3(1.0 / 9_300, 0, 0), new double3(0, 1.0 / 9_300, 0), new double3(0, 0, 1.0 / 240_000));

    private static (WheelContact[] Contacts, double3[] Hubs) OnFlatGround(double3 velocity, double drop = 0.0)
    {
        GearWheel[] wheels = F16Rig.Wheels.Wheels;
        WheelContact[] contacts = new WheelContact[wheels.Length];
        double3[] hubs = new double3[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            hubs[i] = wheels[i].Hub - Com;
            contacts[i] = new WheelContact(true, wheels[i].Radius + drop, Up, velocity);
        }
        return (contacts, hubs);
    }

    private static GearImpulse Step(LandingGear gear, double3 velocity, double steer = 0.0, double brake = 0.0, double drop = 0.0)
    {
        (WheelContact[] contacts, double3[] hubs) = OnFlatGround(velocity, drop);
        return gear.Step(steer, brake, contacts, hubs, Up, Forward, Mass, Gravity, Dt, InverseInertia);
    }

    [Fact]
    public void StandingStillTheSpringsCarryTheWeightAndNothingElse()
    {
        GearImpulse j = Step(new LandingGear(F16Rig.Wheels), Vec.Zero);
        Assert.Equal(Mass * Gravity * Dt, Vec.Dot(j.Linear, Up), 6);
        Assert.Equal(0.0, Vec.Dot(j.Linear, Forward), 9);
    }

    [Fact]
    public void FromAStandstillNothingHoldsItBackFromTheEngine()
    {
        // The car's drive parks a car under 1 m/s; an aircraft has to roll from rest on thrust alone.
        GearImpulse j = Step(new LandingGear(F16Rig.Wheels), new double3(0, 0.05, 0));
        Assert.True(Math.Abs(Vec.Dot(j.Linear, Forward)) < 0.03 * Mass * Gravity * Dt);
    }

    [Fact]
    public void RollingFreeLosesLittleAndBrakingLosesMuchMore()
    {
        double free = -Vec.Dot(Step(new LandingGear(F16Rig.Wheels), new double3(0, 30, 0)).Linear, Forward) / (Mass * Dt);
        double braked = -Vec.Dot(Step(new LandingGear(F16Rig.Wheels), new double3(0, 30, 0), brake: 1.0).Linear, Forward) / (Mass * Dt);
        Assert.InRange(free, 0.0, 0.03 * Gravity);
        Assert.True(braked > 0.3 * Gravity, $"braked at {braked:F2} m/s2");
    }

    [Fact]
    public void ASidewaysSlideIsHeldBackByTheTyres()
    {
        GearImpulse j = Step(new LandingGear(F16Rig.Wheels), new double3(0, 10, 1.0));
        Assert.True(Vec.Dot(j.Linear, new double3(0, 0, 1)) < 0.0);
    }

    [Fact]
    public void WellOffTheGroundTheWheelsDoNothing()
    {
        GearImpulse j = Step(new LandingGear(F16Rig.Wheels), Vec.Zero, drop: 5.0);
        Assert.Equal(0.0, Vec.Len(j.Linear), 12);
    }

    [Fact]
    public void TheNoseWheelSteersTheWayAsked()
    {
        LandingGear gear = new(F16Rig.Wheels);
        for (int k = 0; k < 30; k++) Step(gear, new double3(0, 5, 0), steer: 1.0);
        Assert.True(gear.SteerAngle > 0.2);
    }

    [Fact]
    public void ATiltedPlaneThroughThreeWheelsIsTakenForTheirGround()
    {
        (WheelContact[] contacts, double3[] hubs) = OnFlatGround(Vec.Zero);
        contacts[0] = contacts[0] with { HubHeight = contacts[0].HubHeight + 0.4 };
        LandingGear.Tilt(contacts, hubs);
        Assert.True(Vec.Dot(contacts[0].GroundUp, Up) < 0.999);
        Assert.True(Vec.Len(contacts[0].GroundUp - contacts[1].GroundUp) < 1e-12);
    }

    // Flown: full thrust on grass crushed the nose tyre flat at 14 m/s, and the nose ploughed in.
    [Fact]
    public void TheNoseOleoHoldsTheWeightFullThrustPutsOnIt()
    {
        GearWheel[] wheels = F16Rig.Wheels.Wheels;
        var contacts = new WheelContact[wheels.Length];
        var hubs = new double3[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            hubs[i] = wheels[i].Hub - Com;
            double squeeze = wheels[i].Steers ? 0.12 : 0.0;
            contacts[i] = new WheelContact(true, wheels[i].Radius - squeeze, Up, Vec.Zero);
        }
        var gear = new LandingGear(F16Rig.Wheels);
        double standing = Vec.Dot(gear.Step(0, 0, contacts, hubs, Up, Forward, Mass, Gravity, Dt, InverseInertia).Linear, Up) / Dt;
        // Ten m/s2 of thrust on a centre of mass 2 m up, over a 4 m wheelbase: about 63 kN more on the nose.
        Assert.True(standing - Mass * Gravity > 0.4 * 63_000);
    }

    // The empty jet's box with its fuel along the middle: heavy, 2 m up on its tyres and very easily rolled.
    private static WheeledBody Jet() => new(F16Rig.Wheels, Mass, new double3(230_000, 11_100, 225_000), Com);

    [Theory]
    [InlineData(1.0 / 144.0)]
    [InlineData(1.0 / 60.0)]
    [InlineData(1.0 / 30.0)]
    public void RollingWithALittleRockItSettlesAndTheBrakesStopIt(double dt)
    {
        WheeledBody jet = Jet();
        jet.Velocity = new double3(0, 27, 0);
        jet.Spin = new double3(0, 0.02, 0);
        jet.Run(3.0, dt: dt);
        double rocking = Vec.Len(jet.Spin) * 180.0 / Math.PI, from = jet.Speed;
        jet.Run(3.0, brake: 1.0, dt: dt);
        output.WriteLine($"rocking {rocking:F2} deg/s after 3 s, {from:F1} to {jet.Speed:F1} m/s in 3 s of braking, lean {jet.LeanDeg:F1}");
        Assert.True(rocking < 0.5, $"still rocking at {rocking:F1} deg/s");
        Assert.True(from - jet.Speed > 9.0, $"3 s of braking took off {from - jet.Speed:F1} m/s");
    }

    // The same jet with its own wings, fin and flight controls.
    private sealed class RollingJet(double density, double slopeDeg = 0.0)
        : WheeledBody(F16Rig.Wheels, Mass, new double3(230_000, 11_100, 225_000), Com, slopeDeg, acrossIt: true)
    {
        private const double Sound = 330.0;
        private readonly F16Actuators _actuators = new();
        private readonly FlyByWire _wire = new(F16Rig.Law);
        private double _loadG;
        public double PitchKey, YawKey;
        public double ThrustG;

        protected override (double3 Force, double3 Moment) Air(double dt)
        {
            doubleQuat world2Body = doubleQuat.Inverse(Body2World);
            double3 air = world2Body * Velocity, spin = world2Body * Spin;
            double speed = Vec.Len(air), alpha = Math.Atan2(-air.X, air.Y);
            _wire.Step(dt, PitchKey, 0.0, YawKey,
                       new FlightSample(-spin.Z, spin.Y, -spin.X, alpha, Math.Atan2(-air.Z, air.Y), speed,
                                        0.5 * density * speed * speed, _loadG, Up.X, OnGround: Gear.Grounded.Any(g => g), GearDown: true));
            _actuators.Step(dt, _wire.Pitch, _wire.Roll, _wire.Yaw, alpha * 180.0 / Math.PI);
            double3 force = Vec.Zero, moment = Vec.Zero;
            foreach (LiftingPanel p in F16Rig.Panels)
            {
                double3 arm = p.Centre - Com;
                double3 f = FixedWing.Force(p, air + Vec.Cross(spin, arm),
                                            p.Surface is { } key ? _actuators.Degrees(key) * Math.PI / 180.0 : 0.0, density, Sound);
                force += f;
                moment += Vec.Cross(arm, f);
            }
            _loadG = force.X / (Mass * 9.81);
            // In game the jet pulls to one side under power as if its engine pushed 4 cm off its centre of mass.
            double3 push = new(0, ThrustG * Mass * 9.81, 0);
            force += push;
            moment += Vec.Cross(new double3(0, 0, 0.04), push);
            return (force, moment);
        }
    }

    // Every 5 m/s from a crawl to lift-off, on the plateau it is flown on and at sea level, level and across a
    // slope: the speed that tips it moves with the air, and a slope finds what level ground hides.
    [Theory]
    [InlineData(0.85, 0.0)]
    [InlineData(1.225, 0.0)]
    [InlineData(0.85, 3.7)]
    [InlineData(1.225, 3.7)]
    public void FullPedalAndThenTheOtherWayKeepsItOnItsWheels(double density, double slope)
    {
        foreach (double pitch in new[] { 0.0, -1.0 })
        foreach (double brake in new[] { 0.0, 1.0 })
        foreach (double pedal in new[] { 1.0, -1.0 })
        {
            double worst = 0.0, at = 0.0;
            string turns = "";
            for (double speed = 5.0; speed <= 105.0; speed += 5.0)
            {
                (double lean, double turned) = AtFullPedal(speed, pitch, brake, pedal, density, slope);
                if (lean > worst) (worst, at) = (lean, speed);
                if (speed % 20.0 == 0.0) turns += $" {speed}:{turned:F2}";
            }
            output.WriteLine($"air {density}, slope {slope}, stick {pitch}, brake {brake}, pedal {pedal}: most lean {worst:F1} deg, at {at} m/s; turned, g{turns}");
            Assert.True(worst < 8.0, $"leant {worst:F0} deg at {at} m/s, stick {pitch}, brake {brake}, pedal {pedal}");
        }
    }

    private static (double Lean, double TurnedG) AtFullPedal(double speed, double pitch, double brake, double pedal, double density, double slope)
    {
        var jet = new RollingJet(density, slope) { Velocity = new double3(0, speed, 0), PitchKey = pitch, ThrustG = brake > 0.0 ? 0.0 : 0.12 };
        double most = 0.0, turned = 0.0;
        for (int k = 0; k < 600; k++)
        {
            jet.YawKey = k < 300 ? pedal : -pedal;
            jet.Step(0.0, -jet.YawKey, k < 60 ? 0.0 : brake);
            most = Math.Max(most, jet.LeanDeg);
            if (k == 299) turned = Math.Abs(Vec.Dot(jet.Spin, jet.Up)) * jet.Speed / 9.81;
        }
        return (most, turned);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.0, -1.0)]
    [InlineData(3.7, 0.0)]
    [InlineData(3.7, -1.0)]
    [InlineData(-3.7, -1.0)]
    public void AFullThrottleRollStaysOnItsWheelsWithNobodySteering(double slope, double pitch)
    {
        var jet = new RollingJet(0.85, slope) { PitchKey = pitch, ThrustG = 0.75 };
        double most = 0.0, veer = 0.0;
        for (int k = 0; k < 900 && jet.Speed < 95.0; k++)
        {
            jet.Step(0.0, 0.0, 0.0);
            most = Math.Max(most, jet.LeanDeg);
            veer = Math.Max(veer, Math.Abs(Vec.Dot(jet.Spin, jet.Up)) * 180.0 / Math.PI);
        }
        output.WriteLine($"slope {slope}, stick {pitch}: most lean {most:F1} deg, veered at {veer:F1} deg/s, reached {jet.Speed:F0} m/s");
        Assert.True(most < 8.0, $"leant {most:F0} deg");
    }

    // Near lift-off a rise in the ground throws the jet up for a moment, and a pedal held through it must not
    // become the rudder it would be in flight.
    [Theory]
    [InlineData(70.0, 1.0, 3.0)]
    [InlineData(85.0, 1.0, 3.0)]
    [InlineData(85.0, -1.0, 5.0)]
    [InlineData(95.0, 1.0, 5.0)]
    public void AHopWithThePedalHeldComesBackDownOnItsWheels(double speed, double pedal, double upwards)
    {
        var jet = new RollingJet(0.85) { Velocity = new double3(0, speed, 0), YawKey = pedal, ThrustG = 0.12 };
        double most = 0.0, roll = 0.0;
        int off = 0;
        for (int k = 0; k < 480; k++)
        {
            if (k == 150) jet.Velocity += new double3(upwards, 0, 0);
            jet.Step(0.0, -pedal, 0.0);
            most = Math.Max(most, jet.LeanDeg);
            if (jet.Gear.Grounded.Any(g => g)) continue;
            off++;
            roll = Math.Max(roll, Math.Abs(Vec.Dot(jet.Spin, jet.Forward)) * 180.0 / Math.PI);
        }
        output.WriteLine($"thrown up at {upwards} m/s doing {speed}, pedal {pedal}: off its wheels {off / 60.0:F1} s, rolling {roll:F0} deg/s there, most lean {most:F1} deg");
        Assert.True(off > 10, "never left the ground");
        Assert.True(most < 8.0, $"leant {most:F0} deg");
    }
}
