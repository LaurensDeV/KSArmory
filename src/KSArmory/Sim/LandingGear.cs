using Brutal.Numerics;

namespace KSArmory;

/// <summary>What one wheel's hub, at its rest point on the craft, sees of the ground this step.</summary>
/// <param name="HubHeight">The rest point's height above what is under it, along the ground's up.</param>
/// <param name="GroundUp">The ground's up, in the craft's body frame.</param>
/// <param name="HubVelocity">The rest point's velocity over the ground, in the craft's body frame.</param>
public readonly record struct WheelContact(bool Valid, double HubHeight, double3 GroundUp, double3 HubVelocity);

/// <summary>One wheel: its hub at rest in the part, its radius, and whether it steers, brakes or is driven.</summary>
public readonly record struct GearWheel(double3 Hub, double Radius, bool Steers, bool Brakes, bool Driven = false);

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

    /// <summary>The engine's pull from rest, in g; zero on a craft its wheels do not drive.</summary>
    public double DriveG { get; init; } = 0.0;

    public double PowerW { get; init; } = 0.0;
    public double TopSpeed { get; init; } = 0.0;
    public double ReverseTopSpeed { get; init; } = 0.0;

    /// <summary>Whether it holds itself still with nothing asked of it, as a vehicle in gear does.</summary>
    public bool Parks { get; init; } = false;

    /// <summary>The share of the tyres' grip a full lock asks for at speed: under one for what would lean over first.</summary>
    public double SteerOverGrip { get; init; } = 1.0;

    /// <summary>The speed, m/s, by which the steered wheels swivel free, as a jet's nose wheel does; zero for never.</summary>
    public double SwivelsFreeAt { get; init; } = 0.0;

    /// <summary>
    /// How far above the craft's centre of mass its weight really rides, m: what the tyres' pull
    /// leans it about, for a part whose centre of mass is not where the vehicle's would be.
    /// </summary>
    public double WeightHeight { get; init; } = 0.0;
}

/// <summary>What a step asks of the craft: an impulse through its centre of mass and one about it, body frame.</summary>
public readonly record struct GearImpulse(double3 Linear, double3 Angular);

/// <summary>
/// A craft's wheels, stepped once a physics step against the ground under each hub: a
/// spring-damper per wheel along the craft's up carrying its share of the weight at rest, and a tyre
/// whose drive, brake and side grip share one friction circle of <c>grip x load</c>. An aircraft's profile
/// drives and parks nothing, because it is pushed by its engine and has to roll freely from a standstill;
/// a truck's does both, as KSACars' <c>BuggyDrive</c> does.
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

    // The share of the top speed over which the engine's pull fades out.
    private const double LimiterBand = 0.03;

    // Rolling faster than this against the throttle is braked before it is driven, m/s.
    private const double RollingAway = 0.5;

    // Under this with nothing asked of it, a craft that parks is held, m/s.
    private const double ParkingSpeed = 1.0;

    /// <summary>KSA's own longest frame, past which the tyres' settling overshoots whatever the springs do.</summary>
    public const double LongestStep = 1.0 / 30.0;

    public LandingGearProfile Profile { get; } = profile;

    /// <summary>The foremost steering wheel's angle, radians, left positive.</summary>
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
    /// <param name="throttle">-1 full reverse, +1 full forward; against the way it rolls, the brakes.</param>
    /// <param name="fall">Gravity as a vector, body frame, which on a slope is what the tyres hold it against.</param>
    public GearImpulse Step(double steer, double brake, ReadOnlySpan<WheelContact> contacts, ReadOnlySpan<double3> hubs,
                            double3 up, double3 forward, double mass, double gravity, double dt,
                            (double3 X, double3 Y, double3 Z) inverseInertia, double throttle = 0.0, double3 fall = default)
    {
        if (fall.Equals(Vec.Zero)) fall = up * -gravity;
        int steps = Substeps(dt);
        double h = dt / steps;
        Span<WheelContact> now = stackalloc WheelContact[contacts.Length];
        contacts.CopyTo(now);
        GearImpulse total = default;
        for (int k = 0; k < steps; k++)
        {
            GearImpulse j = StepOnce(steer, brake, throttle, now, hubs, up, forward, mass, gravity, fall, inverseInertia, h);
            total = new GearImpulse(total.Linear + j.Linear, total.Angular + j.Angular);
            if (k + 1 < steps) Carry(now, hubs, j, mass, fall, inverseInertia, h);
        }
        return total;
    }

    /// <summary>
    /// How fast a craft is really going. KSA moves one by velocity Verlet, so at rest on its springs it reads
    /// half a step of gravity; left in, the dampers push against it and a parked craft creeps up any slope.
    /// </summary>
    public static double3 TrueVelocity(double3 read, double3 fall, double dt) => read - (fall * (0.5 * dt));

    /// <summary>
    /// Gives every wheel the plane that best fits the ground under them all for its up: along
    /// straight up, a craft rolling down a slope closes on the ground at the slope's share of its speed
    /// as far as its dampers know.
    /// </summary>
    public static void Tilt(Span<WheelContact> contacts, ReadOnlySpan<double3> hubs)
    {
        int n = contacts.Length;
        if (n < 3 || hubs.Length != n) return;

        Span<double3> under = stackalloc double3[n];
        double3 straightUp = Vec.Zero, centre = Vec.Zero;
        for (int i = 0; i < n; i++)
        {
            if (!contacts[i].Valid || !double.IsFinite(contacts[i].HubHeight)) return;
            under[i] = hubs[i] - (contacts[i].GroundUp * contacts[i].HubHeight);
            straightUp += contacts[i].GroundUp;
            centre += under[i] / n;
        }
        if (!(Vec.Len(straightUp) > 1e-9)) return;
        straightUp = Vec.Unit(straightUp);

        // Least squares of height over two level axes, exact through three points.
        double3 a = Vec.AnyPerpendicular(straightUp), b = Vec.Cross(straightUp, a);
        double aa = 0.0, ab = 0.0, bb = 0.0, ah = 0.0, bh = 0.0;
        for (int i = 0; i < n; i++)
        {
            double3 d = under[i] - centre;
            double x = Vec.Dot(d, a), y = Vec.Dot(d, b), h = Vec.Dot(d, straightUp);
            aa += x * x;
            ab += x * y;
            bb += y * y;
            ah += x * h;
            bh += y * h;
        }
        double det = (aa * bb) - (ab * ab);
        if (!(det > 1e-9)) return;
        double alongA = ((bb * ah) - (ab * bh)) / det, alongB = ((aa * bh) - (ab * ah)) / det;
        double3 normal = Vec.Unit(straightUp - (a * alongA) - (b * alongB));
        if (Vec.Dot(normal, straightUp) < 0.5) return;

        for (int i = 0; i < n; i++)
        {
            contacts[i] = contacts[i] with
            {
                GroundUp = normal,
                HubHeight = contacts[i].HubHeight * Vec.Dot(normal, contacts[i].GroundUp),
            };
        }
    }

    // Each wheel's ground carried through a substep: the ground does not move, so only the craft does.
    private static void Carry(Span<WheelContact> contacts, ReadOnlySpan<double3> hubs, GearImpulse j,
                              double mass, double3 fall, (double3 X, double3 Y, double3 Z) inverseInertia, double h)
    {
        double3 l = j.Angular;
        double3 dv = (j.Linear / mass) + (fall * h);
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

    private double LoadOn(int i, in WheelContact c, double3 up, double mass, double share, double omega, double gravity)
    {
        if (!Reaches(i, c, up, out double tilt, out double compression)) return 0.0;
        double sized = mass * Math.Max(share, Profile.MinSpringShare);
        double k = sized * omega * omega;
        double damping = 2.0 * Profile.DampingRatio * sized * omega;
        double closing = -Vec.Dot(c.HubVelocity, c.GroundUp) / Math.Max(tilt, 0.2);
        double spring = (mass * share * gravity) + (k * compression) + (damping * closing);
        if (compression > Profile.BumpTravel) spring += Profile.BumpStopFactor * k * (compression - Profile.BumpTravel);
        return Math.Clamp(spring, 0.0, MaxLoadFactor * sized * gravity);
    }

    // The steered wheels and the rest each hold their share at rest against slipping sideways, split between their
    // own by load. Split evenly, the wheel a turn lightens loses its half and the turn tightens until the craft goes over.
    private void SideHold(ReadOnlySpan<double> share, ReadOnlySpan<double> loads, Span<double> hold)
    {
        double free = Profile.SwivelsFreeAt > 0.0
            ? Math.Max(0.0, 1.0 - (ForwardSpeed * ForwardSpeed / (Profile.SwivelsFreeAt * Profile.SwivelsFreeAt)))
            : 1.0;
        for (int i = 0; i < hold.Length; i++)
        {
            bool steers = Profile.Wheels[i].Steers;
            double group = 0.0, on = 0.0;
            for (int o = 0; o < hold.Length; o++)
            {
                if (Profile.Wheels[o].Steers != steers) continue;
                group += share[o];
                on += loads[o];
            }
            hold[i] = on > 0.0 ? group * loads[i] / on * (steers ? free : 1.0) : 0.0;
        }
    }

    private GearImpulse StepOnce(double steer, double brake, double throttle, ReadOnlySpan<WheelContact> contacts, ReadOnlySpan<double3> hubs,
                                 double3 up, double3 forward, double mass, double gravity, double3 fall,
                                 (double3 X, double3 Y, double3 Z) inverseInertia, double dt)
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

        double pull = brake > 0.0 ? 0.0 : Pull(throttle, mass, gravity);
        int driven = 0;
        for (int i = 0; i < n; i++)
        {
            if (Profile.Wheels[i].Driven && Reaches(i, contacts[i], up, out _, out _)) driven++;
        }

        double omega = SpringRate(dt);
        Span<double> loads = stackalloc double[n];
        for (int i = 0; i < n; i++) loads[i] = LoadOn(i, contacts[i], up, mass, share[i], omega, gravity);
        Span<double> hold = stackalloc double[n];
        SideHold(share, loads, hold);

        double3 linear = Vec.Zero, angular = Vec.Zero;
        for (int i = 0; i < n; i++)
        {
            GearWheel wheel = Profile.Wheels[i];
            WheelContact c = contacts[i];
            if (!Reaches(i, c, up, out _, out double compression))
            {
                Grounded[i] = false;
                Travel[i] = MoveToward(Travel[i], -Profile.DroopTravel, 1.5 * dt);
                continue;
            }

            Grounded[i] = true;
            Travel[i] = Math.Min(compression, Profile.BumpTravel);

            double m = mass * share[i];
            double load = loads[i];

            double3 normal = c.GroundUp;
            double3 heading = wheel.Steers ? doubleQuat.CreateFromAxisAngle(up, SteerAngleOf(i)) * forward : forward;
            double3 along = Vec.Unit(Vec.RejectFrom(heading, normal));
            double3 side = Vec.Cross(normal, along);
            double vAlong = Vec.Dot(c.HubVelocity, along);
            double vSide = Vec.Dot(c.HubVelocity, side);

            double3 contact = hubs[i] - (up * (wheel.Radius - Travel[i]));
            double3 arm = contact - (up * Profile.WeightHeight);
            double limit = Profile.Grip * load;
            // The slope's pull is held outright: left to the slip it makes, a parked craft creeps down any slope.
            double slip = hold[i] * MassFelt(arm, side, mass, inverseInertia) * vSide * Settle / dt;
            double fSide = Math.Clamp(-slip - (m * Vec.Dot(fall, side)), -limit, limit);
            double spare = Math.Sqrt(Math.Max((limit * limit) - (fSide * fSide), 0.0));
            double fAlong = Math.Clamp(Along(wheel, throttle, brake, pull, driven, vAlong, Vec.Dot(fall, along), m, load, dt), -spare, spare);

            double3 tyre = (along * fAlong) + (side * fSide);
            linear += ((normal * load) + tyre) * dt;
            angular += (Vec.Cross(contact, normal * load) + Vec.Cross(arm, tyre)) * dt;
            Spin[i] += vAlong / wheel.Radius * dt;
        }

        return new GearImpulse(linear, angular);
    }

    // How much of the craft a push at the end of an arm has to move. A tall narrow one rolls away from it, and
    // pushed as though it did not, its tyres overshoot, saturate and leave nothing for the brakes.
    private static double MassFelt(double3 arm, double3 push, double mass, (double3 X, double3 Y, double3 Z) inverseInertia)
    {
        double3 turn = Vec.Cross(arm, push);
        double3 spin = new(Vec.Dot(inverseInertia.X, turn), Vec.Dot(inverseInertia.Y, turn), Vec.Dot(inverseInertia.Z, turn));
        return 1.0 / ((1.0 / mass) + Vec.Dot(turn, spin));
    }

    // Whether a wheel's travel lets it touch, and how far up from rest the ground then holds it.
    private bool Reaches(int i, WheelContact c, double3 up, out double tilt, out double compression)
    {
        tilt = c.Valid ? Vec.Dot(up, c.GroundUp) : 0.0;
        compression = tilt > 0.2 ? Profile.Wheels[i].Radius - (c.HubHeight / tilt) : double.NegativeInfinity;
        return compression >= -Profile.DroopTravel;
    }

    // The engine's pull at the driven wheels together: its launch from rest, its power once rolling, and
    // nothing past the top speed.
    private double Pull(double throttle, double mass, double gravity)
    {
        if (!(Profile.DriveG > 0.0) || throttle == 0.0) return 0.0;

        double launch = Profile.DriveG * gravity * mass;
        if (throttle > 0.0)
        {
            if (ForwardSpeed <= -RollingAway) return 0.0;
            double limiter = (Profile.TopSpeed - ForwardSpeed) / (LimiterBand * Profile.TopSpeed);
            return throttle * Math.Min(launch, Profile.PowerW / Math.Max(ForwardSpeed, 1.0)) * Math.Clamp(limiter, 0.0, 1.0);
        }
        if (ForwardSpeed >= RollingAway) return 0.0;
        double reversing = (Profile.ReverseTopSpeed + ForwardSpeed) / (LimiterBand * Profile.ReverseTopSpeed);
        return throttle * Math.Min(launch, Profile.PowerW / Math.Max(-ForwardSpeed, 1.0)) * Math.Clamp(reversing, 0.0, 1.0);
    }

    // A tyre's push along the way it points. A brake stops the wheel and no more, so a braked craft standing
    // on a slope is held there.
    private double Along(GearWheel wheel, double throttle, double brake, double pull, int driven,
                         double vAlong, double fallAlong, double m, double load, double dt)
    {
        double braking = Math.Min(brake, 1.0);
        if (Profile.DriveG > 0.0 && throttle * ForwardSpeed < 0.0 && Math.Abs(ForwardSpeed) >= RollingAway)
        {
            braking = Math.Max(braking, Math.Min(Math.Abs(throttle), 1.0));
        }
        double resist = wheel.Brakes && braking > 0.0 ? Profile.BrakeG * braking : Profile.RollingResistance;

        if (braking <= 0.0)
        {
            if (Profile.Parks && throttle == 0.0 && Math.Abs(ForwardSpeed) < ParkingSpeed) return -m * ((vAlong * Settle / dt) + fallAlong);
        }
        double push = braking <= 0.0 && wheel.Driven && driven > 0 ? pull / driven : 0.0;
        double toStop = m * ((vAlong / dt) + fallAlong);
        return push - Math.Clamp(toStop, -resist * load, resist * load);
    }

    /// <summary>
    /// How far a wheel turns with the foremost one at <see cref="SteerAngle"/>, radians: every steering axle
    /// about one point level with the middle of the axles that do not, so none is dragged sideways.
    /// </summary>
    public double SteerAngleOf(int wheel)
    {
        GearWheel w = Profile.Wheels[wheel];
        if (!w.Steers) return 0.0;

        double lead = double.NegativeInfinity, rear = 0.0;
        int fixedWheels = 0;
        foreach (GearWheel o in Profile.Wheels)
        {
            if (o.Steers) lead = Math.Max(lead, o.Hub.Y);
            else { rear += o.Hub.Y; fixedWheels++; }
        }
        if (fixedWheels == 0 || w.Hub.Y >= lead) return SteerAngle;
        rear /= fixedWheels;
        return Math.Atan(Math.Tan(SteerAngle) * (w.Hub.Y - rear) / (lead - rear));
    }

    /// <summary>
    /// The most the steering wheel turns at a speed, radians: the angle whose turn asks the profile's share
    /// of its tyres' grip, so a flick at speed neither scrubs the craft nor tips it.
    /// </summary>
    public double SteerLock(double forwardSpeed, double gravity)
    {
        double lockRad = Profile.MaxSteerDeg * Math.PI / 180.0;
        double v2 = forwardSpeed * forwardSpeed;
        if (!(v2 > 1.0)) return lockRad;
        double held = Math.Atan(Wheelbase() * Profile.Grip * Profile.SteerOverGrip * gravity / v2);
        return Math.Min(lockRad, held);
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
