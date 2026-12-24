using BepuUtilities;
using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// A craft's wheels against the ground under each of them, terrain or launch pad: read, stepped through
/// <see cref="LandingGear"/>, and the push written into its state. Only from <see cref="AttitudeHook"/>'s
/// window, the one whose writes the worker does not overwrite.
/// </summary>
internal static class WheelGround
{
    /// <param name="LowestHub">The lowest hub's height over what is under it, m; not a number with no ground found.</param>
    /// <param name="Moving">How fast the craft is really going over the ground, m/s.</param>
    /// <param name="Turning">And turning, rad/s.</param>
    public readonly record struct Reading(double LowestHub, double Moving, double Turning);

    /// <summary>Has KSA park a craft at its next step, as it does one that has read still for a second.</summary>
    public static void Park(Vehicle craft)
    {
        PhysicsStates states = craft.GetPhysicsStatesMutable();
        states.Props.MotionlessTime = 1f;
    }

    public static double SpeedOverGround(Vehicle craft)
    {
        PhysicsStates states = craft.GetPhysicsStatesMutable();
        PhysicsStates.GetStatesCcf(in states.Origin, in states.Kinematic, out _, out double3 velocityCcf, out _);
        return Vec.Len(velocityCcf);
    }

    public static Reading Push(Vehicle craft, Celestial body, Part part, LandingGear gear, double steer, double brake,
                               double throttle, double dt)
    {
        double lowestHub = double.NaN;
        PhysicsStates states = craft.GetPhysicsStatesMutable();
        PhysicsStates.GetStatesCcf(in states.Origin, in states.Kinematic,
                                   out double3 positionCcf, out double3 velocityCcf, out doubleQuat body2Ccf);
        doubleQuat ccf2Body = body2Ccf.Inverse();
        doubleQuat body2Phys = states.Kinematic.Body2Phys;
        double3 spinBody = states.Kinematic.AngularVelocityPhys.Transform(body2Phys.Inverse());
        double gravity = Vec.Len(KsaWorld.GravityAt(craft, KsaWorld.PositionEcl(craft)));
        double3 fall = ccf2Body * (Vec.Unit(positionCcf) * -gravity);
        double3 velocityBody = LandingGear.TrueVelocity(velocityCcf.Transform(ccf2Body), fall, dt);
        double moving = Vec.Len(velocityBody), turning = Vec.Len(spinBody);

        double3 com = craft.CenterOfMassAsmb;
        doubleQuat part2Asmb = part.Asmb2VehicleAsmb;
        double3 partOrigin = part.PositionVehicleAsmb;
        double3 up = part2Asmb * new double3(1, 0, 0);
        double3 forward = part2Asmb * new double3(0, 1, 0);

        double mass = craft.TotalMass;
        Symmetric3x3 inverse = Symmetric3x3.Invert(craft.TotalMassPropsBody.Inertia);
        (double3 X, double3 Y, double3 Z) rows = (new double3(inverse.XX, inverse.YX, inverse.ZX),
                                                  new double3(inverse.YX, inverse.YY, inverse.ZY),
                                                  new double3(inverse.ZX, inverse.ZY, inverse.ZZ));

        doubleQuat ccf2Cce = body.GetCcf2Cce();
        TerrainHeights ground = new(body, accurate: true);
        LaunchPads pads = LaunchPads.On(body);

        GearWheel[] wheels = gear.Profile.Wheels;
        Span<WheelContact> contacts = stackalloc WheelContact[wheels.Length];
        Span<double3> hubs = stackalloc double3[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            hubs[i] = partOrigin + (part2Asmb * wheels[i].Hub) - com;
            double3 atCcf = positionCcf + (body2Ccf * hubs[i]);
            double radius = Vec.Len(atCcf);
            if (!(radius > 0.0)) continue;
            double3 dirCcf = atCcf / radius;
            if (!ground.TryHeight(dirCcf.Transform(ccf2Cce), out double height)) continue;

            double hubHeight = radius - (body.MeanRadius + height);
            if (pads.TryHeightOver(atCcf, out double overPad)) hubHeight = Math.Min(hubHeight, overPad);
            contacts[i] = new WheelContact(true, hubHeight, ccf2Body * dirCcf, velocityBody + Vec.Cross(spinBody, hubs[i]));
            if (!(hubHeight >= lowestHub)) lowestHub = hubHeight;
        }
        LandingGear.Tilt(contacts, hubs);

        GearImpulse impulse = gear.Step(steer, brake, contacts, hubs, up, forward, mass, gravity, dt, rows, throttle, fall);
        double3 dv = impulse.Linear / mass;
        double3 l = impulse.Angular;
        double3 dw = new(Vec.Dot(rows.X, l), Vec.Dot(rows.Y, l), Vec.Dot(rows.Z, l));
        if (!Vec.IsFinite(dv) || !Vec.IsFinite(dw)) return new Reading(lowestHub, moving, turning);

        states.Kinematic.VelocityPhys += dv.Transform(body2Phys);
        states.Kinematic.AngularVelocityPhys += dw.Transform(body2Phys);
        return new Reading(lowestHub, moving, turning);
    }
}
