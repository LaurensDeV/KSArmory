using Brutal.Numerics;

namespace KSArmory.Tests;

/// <summary>
/// A craft on its wheels driven over a plane as a rigid body, stepped as the engine does: the wheels' impulse
/// written in, then a whole frame of gravity and motion.
/// </summary>
internal class WheeledBody
{
    private const double Gravity = 9.81;

    public readonly LandingGear Gear;
    public double3 At, Velocity, Spin;

    // Velocity Verlet, whose step ends half a step of gravity faster than the body moved.
    public bool AsKsaMovesIt;
    public doubleQuat Body2World = doubleQuat.Identity;
    private readonly double3 _normal, _inertia, _com;
    private readonly double _mass;

    /// <param name="inertia">About the centre of mass: yaw, roll, pitch.</param>
    /// <param name="com">The centre of mass in the part, whose origin stands on the ground.</param>
    public WheeledBody(LandingGearProfile wheels, double mass, double3 inertia, double3 com, double slopeDeg = 0.0, bool acrossIt = false)
    {
        Gear = new LandingGear(wheels);
        _mass = mass;
        _inertia = inertia;
        _com = com;
        double a = slopeDeg * Math.PI / 180.0;
        doubleQuat lean = doubleQuat.CreateFromAxisAngle(acrossIt ? new double3(0, 1, 0) : new double3(0, 0, 1), a);
        _normal = lean * new double3(1, 0, 0);
        Body2World = lean;
        At = _normal * (wheels.Wheels[0].Radius - wheels.Wheels[0].Hub.X + com.X);
    }

    public double3 Forward => Body2World * new double3(0, 1, 0);
    public double3 Left => Body2World * new double3(0, 0, 1);
    public double3 Up => Body2World * new double3(1, 0, 0);
    public double Speed => Vec.Dot(Velocity, Forward);
    public double HeightOffGround => Vec.Dot(At, _normal);
    public double LeanDeg => Vec.AngleBetween(Up, _normal) * 180.0 / Math.PI;

    /// <summary>What the air does to it, body frame about the centre of mass, over the step to come.</summary>
    protected virtual (double3 Force, double3 Moment) Air(double dt) => (Vec.Zero, Vec.Zero);

    public void Step(double throttle, double steer, double brake, double dt = 1.0 / 60.0)
    {
        double3 worldUp = new(1, 0, 0);
        doubleQuat world2Body = doubleQuat.Inverse(Body2World);
        GearWheel[] wheels = Gear.Profile.Wheels;
        var contacts = new WheelContact[wheels.Length];
        var hubs = new double3[wheels.Length];
        double3 fall = world2Body * (worldUp * -Gravity);
        double3 v = world2Body * Velocity, w = world2Body * Spin;
        for (int i = 0; i < wheels.Length; i++)
        {
            hubs[i] = wheels[i].Hub - _com;
            double3 hub = At + (Body2World * hubs[i]);
            contacts[i] = new WheelContact(true, Vec.Dot(hub, _normal) / Vec.Dot(worldUp, _normal), world2Body * worldUp,
                                           v + Vec.Cross(w, hubs[i]));
        }
        if (AsKsaMovesIt)
        {
            double3 mean = LandingGear.TrueVelocity(v, fall, dt) - v;
            for (int i = 0; i < contacts.Length; i++) contacts[i] = contacts[i] with { HubVelocity = contacts[i].HubVelocity + mean };
        }
        LandingGear.Tilt(contacts, hubs);
        GearImpulse j = Gear.Step(steer, brake, contacts, hubs, new double3(1, 0, 0), new double3(0, 1, 0), _mass, Gravity, dt,
                                  (new double3(1 / _inertia.X, 0, 0), new double3(0, 1 / _inertia.Y, 0), new double3(0, 0, 1 / _inertia.Z)), throttle, fall);
        (double3 force, double3 moment) = Air(dt);
        double3 linear = j.Linear + (force * dt), angular = j.Angular + (moment * dt);
        Velocity += (Body2World * linear / _mass) - (worldUp * (Gravity * dt));
        Spin += Body2World * new double3(angular.X / _inertia.X, angular.Y / _inertia.Y, angular.Z / _inertia.Z);
        At += Velocity * dt;
        if (AsKsaMovesIt) At += worldUp * (0.5 * Gravity * dt * dt);
        double rate = Vec.Len(Spin);
        if (rate > 1e-12) Body2World = doubleQuat.Normalize(doubleQuat.CreateFromAxisAngle(Spin / rate, rate * dt) * Body2World);
    }

    public void Run(double seconds, double throttle = 0.0, double steer = 0.0, double brake = 0.0, double dt = 1.0 / 60.0)
    {
        for (double t = 0.0; t < seconds; t += dt) Step(throttle, steer, brake, dt);
    }
}
