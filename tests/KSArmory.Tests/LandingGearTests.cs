using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// The F-16's wheels against flat ground. The craft is posed with every hub exactly its radius above
/// the ground, which is where the springs carry the static weight with nothing compressed, so any
/// push beyond that is the tyres' and the step's own.
/// </summary>
public class LandingGearTests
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
}
