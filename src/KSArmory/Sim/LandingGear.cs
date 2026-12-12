using Brutal.Numerics;

namespace KSArmory;

/// <summary>What one wheel's hub, at its rest point on the craft, sees of the ground this step.</summary>
/// <param name="HubHeight">The rest point's height above what is under it, along the ground's up.</param>
/// <param name="GroundUp">The ground's up, in the craft's body frame.</param>
/// <param name="HubVelocity">The rest point's velocity over the ground, in the craft's body frame.</param>
public readonly record struct WheelContact(bool Valid, double HubHeight, double3 GroundUp, double3 HubVelocity);

/// <summary>One wheel: its hub at rest in the part, its radius, and whether it steers or brakes.</summary>
public readonly record struct GearWheel(double3 Hub, double Radius, bool Steers, bool Brakes);

/// <summary>An aircraft's oleos and tyres: how stiff, how damped, how far they travel and how they grip.</summary>
public sealed record LandingGearProfile(GearWheel[] Wheels)
{
    public double SpringHz { get; init; } = 1.5;
    public double DampingRatio { get; init; } = 0.6;
    public double DroopTravel { get; init; } = 0.15;
    public double BumpTravel { get; init; } = 0.20;
    public double BumpStopFactor { get; init; } = 6.0;
    public double Grip { get; init; } = 0.8;
    public double BrakeG { get; init; } = 0.6;
    public double RollingResistance { get; init; } = 0.02;
    public double MaxSteerDeg { get; init; } = 32.0;
    public double SteerRateDegPerSec { get; init; } = 60.0;

    /// <summary>
    /// The least share of the weight a wheel's spring is sized for, stiffness and load cap alike, though it
    /// carries only its static share at rest: a nose wheel holding a twentieth of a jet at a standstill
    /// takes much more when the engine pitches the weight onto it.
    /// </summary>
    public double MinSpringShare { get; init; } = 0.0;
}

/// <summary>What a step asks of the craft: an impulse through its centre of mass and one about it, body frame.</summary>
public readonly record struct GearImpulse(double3 Linear, double3 Angular);

/// <summary>
/// An aircraft's wheels, stepped once a physics step against the ground under each hub: a
/// spring-damper per wheel along the craft's up carrying its share of the weight at rest, and a tyre
/// whose brake and side grip share one friction circle of <c>grip x load</c>. KSACars' car drive
/// (<c>BuggyDrive</c>) with nothing driving the wheels and nothing parking them, because an aircraft is
/// pushed by its engine and has to roll freely from a standstill.
///
/// <para>Body frame throughout, with the origin at the centre of mass, because that is the frame the
/// impulse is written in.</para>
/// </summary>
public sealed class LandingGear(LandingGearProfile profile)
{
    // Share of a wheel's own side slip cancelled per step; each wheel cancelling all of its own couples
    // through the yaw inertia and overshoots.
    private const double Settle = 0.7;

    // A spring never pushes harder than this many times its share of the weight, so a craft placed with
    // its wheels in the ground is not thrown into the air.
    private const double MaxLoadFactor = 4.0;

    // An explicit spring-damper holds while stiffness x dt^2 + 2 x damping x dt stays under 4.
    private const double StepBudget = 3.2;

    private const int MostSubsteps = 8;

    /// <summary>KSA's own longest frame, past which the tyres' settling overshoots whatever the springs do.</summary>
    public const double LongestStep = 1.0 / 30.0;

    public LandingGearProfile Profile { get; } = profile;

    /// <summary>The steering wheel's angle, radians, left positive.</summary>
    public double SteerAngle { get; private set; }

    /// <summary>Each wheel's travel from rest, metres, up positive.</summary>
    public double[] Travel { get; } = new double[profile.Wheels.Length];

    /// <summary>Each wheel's roll about its axle, radians, forward positive.</summary>
    public double[] Spin { get; } = new double[profile.Wheels.Length];

    public bool[] Grounded { get; } = new bool[profile.Wheels.Length];

    public double ForwardSpeed { get; private set; }

    public double StableStep
    {
        get
        {
            double omega = 2.0 * Math.PI * Profile.SpringHz;
            double a = omega * omega, b = 2.0 * Profile.DampingRatio * omega;
            double springs = (Math.Sqrt((b * b) + (4.0 * a * StepBudget)) - b) / (2.0 * a);
            return Math.Min(springs, LongestStep);
        }
    }

    public int Substeps(double dt) =>
        !(dt > 0.0) ? 1 : Math.Clamp((int)Math.Ceiling(dt / StableStep), 1, MostSubsteps);

    /// <summary>
    /// Advances one engine step and returns the impulse the ground puts into the craft, in substeps
    /// between which the craft's own motion is carried forward from the impulse.
    /// </summary>
    /// <param name="steer">-1 full right, +1 full left.</param>
    /// <param name="brake">0 off, 1 full.</param>
    /// <param name="hubs">Each wheel's hub at rest, relative to the centre of mass, body frame.</param>
    /// <param name="inverseInertia">The three rows of the inverse of the craft's inertia, body frame.</param>
    public GearImpulse Step(double steer, double brake, ReadOnlySpan<WheelContact> contacts, ReadOnlySpan<double3> hubs,
                            double3 up, double3 forward, double mass, double gravity, double dt,
                            (double3 X, double3 Y, double3 Z) inverseInertia)
    {
        int steps = Substeps(dt);
        double h = dt / steps;
        Span<WheelContact> now = stackalloc WheelContact[contacts.Length];
        contacts.CopyTo(now);
        GearImpulse total = default;
        for (int k = 0; k < steps; k++)
        {
            GearImpulse j = StepOnce(steer, brake, now, hubs, up, forward, mass, gravity, h);
            total = new GearImpulse(total.Linear + j.Linear, total.Angular + j.Angular);
            if (k + 1 < steps) Carry(now, hubs, up, j, mass, gravity, inverseInertia, h);
        }
        return total;
    }

    /// <summary>
    /// Gives every wheel the ground's plane through the three points under them for its up: along
    /// straight up, a craft rolling down a slope closes on the ground at the slope's share of its speed
    /// as far as its dampers know.
    /// </summary>
    public static void Tilt(Span<WheelContact> contacts, ReadOnlySpan<double3> hubs)
    {
        if (contacts.Length != 3 || hubs.Length != 3) return;

        Span<double3> under = stackalloc double3[3];
        double3 straightUp = Vec.Zero;
        for (int i = 0; i < 3; i++)
        {
            if (!contacts[i].Valid || !double.IsFinite(contacts[i].HubHeight)) return;
            under[i] = hubs[i] - (contacts[i].GroundUp * contacts[i].HubHeight);
            straightUp += contacts[i].GroundUp;
        }

        double3 normal = Vec.Cross(under[1] - under[0], under[2] - under[0]);
        if (!(Vec.Len(normal) > 1e-9) || !(Vec.Len(straightUp) > 1e-9)) return;
        normal = Vec.Unit(normal);
        straightUp = Vec.Unit(straightUp);
        if (Vec.Dot(normal, straightUp) < 0.0) normal = -normal;
        if (Vec.Dot(normal, straightUp) < 0.5) return;

        for (int i = 0; i < 3; i++)
        {
            contacts[i] = contacts[i] with
            {
                GroundUp = normal,
                HubHeight = contacts[i].HubHeight * Vec.Dot(normal, contacts[i].GroundUp),
            };
        }
    }

    // Each wheel's ground carried through a substep: the ground does not move, so only the craft does.
    private static void Carry(Span<WheelContact> contacts, ReadOnlySpan<double3> hubs, double3 up, GearImpulse j,
                              double mass, double gravity, (double3 X, double3 Y, double3 Z) inverseInertia, double h)
    {
        double3 l = j.Angular;
        double3 dv = (j.Linear / mass) - (up * (gravity * h));
        double3 dw = new(Vec.Dot(inverseInertia.X, l), Vec.Dot(inverseInertia.Y, l), Vec.Dot(inverseInertia.Z, l));
        for (int i = 0; i < contacts.Length; i++)
        {
            if (!contacts[i].Valid) continue;
            double3 velocity = contacts[i].HubVelocity + dv + Vec.Cross(dw, hubs[i]);
            contacts[i] = contacts[i] with
            {
                HubVelocity = velocity,
                HubHeight = contacts[i].HubHeight + (Vec.Dot(velocity, contacts[i].GroundUp) * h),
            };
        }
    }

    private GearImpulse StepOnce(double steer, double brake, ReadOnlySpan<WheelContact> contacts, ReadOnlySpan<double3> hubs,
                                 double3 up, double3 forward, double mass, double gravity, double dt)
    {
        int n = Profile.Wheels.Length;
        if (!(dt > 0.0) || !(mass > 0.0) || contacts.Length != n || hubs.Length != n) return default;

        double speed = 0.0;
        int grounded = 0;
        for (int i = 0; i < n; i++)
        {
            if (!contacts[i].Valid) continue;
            speed += Vec.Dot(contacts[i].HubVelocity, forward);
            grounded++;
        }
        ForwardSpeed = grounded > 0 ? speed / grounded : ForwardSpeed;
        SteerToward(steer, gravity, dt);

        Span<double> share = stackalloc double[n];
        StaticShares(hubs, forward, share);

        double omega = SpringRate(dt);
        double3 linear = Vec.Zero, angular = Vec.Zero;
        for (int i = 0; i < n; i++)
        {
            GearWheel wheel = Profile.Wheels[i];
            WheelContact c = contacts[i];
            double tilt = c.Valid ? Vec.Dot(up, c.GroundUp) : 0.0;
            double reach = tilt > 0.2 ? c.HubHeight / tilt : double.PositiveInfinity;
            double compression = c.Valid ? wheel.Radius - reach : double.NegativeInfinity;

            if (!c.Valid || compression < -Profile.DroopTravel)
            {
                Grounded[i] = false;
                Travel[i] = MoveToward(Travel[i], -Profile.DroopTravel, 1.5 * dt);
                continue;
            }

            Grounded[i] = true;
            Travel[i] = Math.Min(compression, Profile.BumpTravel);

            double m = mass * share[i];
            double sized = mass * Math.Max(share[i], Profile.MinSpringShare);
            double k = sized * omega * omega;
            double damping = 2.0 * Profile.DampingRatio * sized * omega;
            double closing = -Vec.Dot(c.HubVelocity, c.GroundUp) / Math.Max(tilt, 0.2);
            double spring = (m * gravity) + (k * compression) + (damping * closing);
            if (compression > Profile.BumpTravel) spring += Profile.BumpStopFactor * k * (compression - Profile.BumpTravel);
            double load = Math.Clamp(spring, 0.0, MaxLoadFactor * sized * gravity);

            double3 normal = c.GroundUp;
            double3 heading = wheel.Steers ? doubleQuat.CreateFromAxisAngle(up, SteerAngle) * forward : forward;
            double3 along = Vec.Unit(Vec.RejectFrom(heading, normal));
            double3 side = Vec.Cross(normal, along);
            double vAlong = Vec.Dot(c.HubVelocity, along);
            double vSide = Vec.Dot(c.HubVelocity, side);

            double limit = Profile.Grip * load;
            double fSide = Math.Clamp(-vSide * m * Settle / dt, -limit, limit);
            double spare = Math.Sqrt(Math.Max((limit * limit) - (fSide * fSide), 0.0));
            double resist = wheel.Brakes && brake > 0.0 ? Profile.BrakeG * Math.Min(brake, 1.0) : Profile.RollingResistance;
            // It stops the wheel and no more, so a braked craft standing on a slope is held there.
            double fAlong = -Math.Sign(vAlong) * Math.Min(resist * load, Math.Abs(vAlong) * m / dt);
            fAlong = Math.Clamp(fAlong, -spare, spare);

            double3 force = (normal * load) + (along * fAlong) + (side * fSide);
            double3 contact = hubs[i] - (up * (wheel.Radius - Travel[i]));
            linear += force * dt;
            angular += Vec.Cross(contact, force) * dt;
            Spin[i] += vAlong / wheel.Radius * dt;
        }

        return new GearImpulse(linear, angular);
    }

    /// <summary>
    /// The most the steering wheel turns at a speed, radians: the angle whose turn its tyre can just
    /// hold, so a flick at speed turns the craft rather than scrubbing it.
    /// </summary>
    public double SteerLock(double forwardSpeed, double gravity)
    {
        double lockRad = Profile.MaxSteerDeg * Math.PI / 180.0;
        double v2 = forwardSpeed * forwardSpeed;
        if (!(v2 > 1.0)) return lockRad;
        double held = Math.Atan(Wheelbase() * Profile.Grip * gravity / v2);
        return Math.Min(lockRad, Math.Max(held, 1.0 * Math.PI / 180.0));
    }

    private void SteerToward(double steer, double gravity, double dt)
    {
        double wanted = Math.Clamp(steer, -1.0, 1.0) * SteerLock(ForwardSpeed, gravity);
        SteerAngle = MoveToward(SteerAngle, wanted, Profile.SteerRateDegPerSec * Math.PI / 180.0 * dt);
    }

    /// <summary>The distance between the steering wheel and the others, m.</summary>
    public double Wheelbase()
    {
        double front = 0.0, rear = 0.0;
        int nFront = 0, nRear = 0;
        foreach (GearWheel w in Profile.Wheels)
        {
            if (w.Steers) { front += w.Hub.Y; nFront++; }
            else { rear += w.Hub.Y; nRear++; }
        }
        return nFront > 0 && nRear > 0 ? Math.Abs((front / nFront) - (rear / nRear)) : 4.0;
    }

    // Each wheel's share of the weight at rest, from where the centre of mass sits between the steering
    // wheel and the others.
    private void StaticShares(ReadOnlySpan<double3> hubs, double3 forward, Span<double> share)
    {
        double front = 0.0, rear = 0.0;
        int nFront = 0, nRear = 0;
        for (int i = 0; i < hubs.Length; i++)
        {
            double y = Vec.Dot(hubs[i], forward);
            if (Profile.Wheels[i].Steers) { front += y; nFront++; }
            else { rear += y; nRear++; }
        }
        if (nFront == 0 || nRear == 0)
        {
            share.Fill(1.0 / hubs.Length);
            return;
        }
        front /= nFront;
        rear /= nRear;
        double frontShare = Math.Clamp(-rear / (front - rear), 0.05, 0.9);
        for (int i = 0; i < hubs.Length; i++)
        {
            share[i] = Profile.Wheels[i].Steers ? frontShare / nFront : (1.0 - frontShare) / nRear;
        }
    }

    // The springs' rate, softened to what this step can carry: the impulse is explicit.
    private double SpringRate(double dt)
    {
        double omega = 2.0 * Math.PI * Profile.SpringHz;
        double stiff = omega * omega * dt * dt;
        double damped = 2.0 * Profile.DampingRatio * omega * dt;
        if (!(stiff + damped > StepBudget)) return omega;
        return omega * (Math.Sqrt((damped * damped) + (4.0 * stiff * StepBudget)) - damped) / (2.0 * stiff);
    }

    private static double MoveToward(double from, double to, double step)
        => from < to ? Math.Min(from + step, to) : Math.Max(from - step, to);
}
