using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// The thin disc that shuts each of a launcher's tubes until its round's own gas blows it out. <b>Drawn only</b>:
/// it hits nothing and slows nothing.
/// </summary>
public sealed class MuzzleCover
{
    /// <summary>Every subpart whose Id holds this is a cover, one a tube in tube order, modelled about its middle and facing +X.</summary>
    public required string Marker { get; init; }

    public required double Radius { get; init; }

    public required double MassKg { get; init; }

    /// <summary>How far inside the tube's mouth the cover's middle sits, m.</summary>
    public double Inset { get; init; }

    /// <summary>How fast the gas throws it, m/s.</summary>
    public double Speed { get; init; } = 60.0;

    /// <summary>Where one tube's cover sits, in the frame of the assembly carrying the tubes.</summary>
    public DrivePose Seat(LauncherProfile launcher, int tube)
    {
        double3 axis = TubeGeometry.TubeAxisPodFrame(launcher, tube);
        return new DrivePose(launcher.Tubes[tube].Position - (axis * Inset), FireGeometry.RotationFromNose(axis));
    }
}

/// <summary>What is under a cover: its height along <paramref name="normal"/>, m. False where nothing is known to be.</summary>
internal delegate bool GroundUnder(double3 position, out double height, out double3 normal);

/// <summary>
/// One cover in the air: thrown, tumbling, and coming to rest flat on the ground. In any frame the ground stands
/// still in, so it carries none of the planet's motion.
/// </summary>
internal sealed class ThrownCover
{
    // A flat plate's normal-force coefficient.
    private const double PlateDrag = 1.17;

    // Held by its clip as the far side lifts, so it leaves leaning and spinning about that edge.
    private const double LeanDeg = 14.0, LeanSpreadDeg = 2.0, SideSpreadDeg = 35.0;
    private const double SpinRadPerSecond = 110.0, SpinSpread = 0.2;

    private const double Bounce = 0.3, Grip = 0.6, Friction = 0.5;

    // Slower into the ground than this, m/s, it stays down and topples flat.
    private const double SettlesUnder = 0.8;

    private const double SubStepSeconds = 0.001;
    private const int MaxSubSteps = 400;

    private static readonly double3 Face = new(1, 0, 0);

    private readonly MuzzleCover _cover;
    private double3 _spinAxis;
    private double _spin;
    private bool _down;

    public double3 Position { get; private set; }
    public double3 Velocity { get; private set; }
    public doubleQuat Attitude { get; private set; }
    public double Age { get; private set; }
    public bool AtRest { get; private set; }

    /// <param name="up">Which side the clip is on, so which way it is thrown clear.</param>
    /// <param name="carried">The launcher's own velocity over the ground.</param>
    public ThrownCover(MuzzleCover cover, double3 position, doubleQuat attitude, double3 carried, double3 up, Random random)
    {
        _cover = cover;
        Position = position;
        Attitude = attitude;

        double3 outward = attitude * Face;
        double3 clip = Vec.Unit(Vec.RejectFrom(up, outward));
        if (clip.Equals(Vec.Zero)) clip = attitude * new double3(0, 1, 0);
        clip = doubleQuat.CreateFromAxisAngle(outward, double.DegreesToRadians(SideSpreadDeg * Spread(random))) * clip;

        double lean = double.DegreesToRadians(LeanDeg + (LeanSpreadDeg * Spread(random)));
        Velocity = carried + (((outward * Math.Cos(lean)) + (clip * Math.Sin(lean))) * cover.Speed);
        _spinAxis = Vec.Unit(Vec.Cross(outward, clip));
        _spin = SpinRadPerSecond * (1.0 + (SpinSpread * Spread(random)));
    }

    private static double Spread(Random random) => (2.0 * random.NextDouble()) - 1.0;

    /// <param name="airDensity">kg/m³.</param>
    public void Step(double dt, double3 gravity, double airDensity, GroundUnder ground)
    {
        if (AtRest || !(dt > 0.0) || !double.IsFinite(dt)) return;

        Age += dt;
        bool overGround = ground(Position, out double height, out double3 normal) && double.IsFinite(height);

        int steps = Math.Clamp((int)Math.Ceiling(dt / SubStepSeconds), 1, MaxSubSteps);
        for (int i = 0; i < steps && !AtRest; i++)
        {
            double3 before = Position;
            if (_down) Topple(dt / steps, Vec.Len(gravity), normal, height);
            else Fly(dt / steps, gravity, airDensity);
            height += Vec.Dot(Position - before, normal);

            if (!_down && overGround) height += Strike(height, normal);
        }
    }

    private void Fly(double h, double3 gravity, double airDensity)
    {
        double area = Math.PI * _cover.Radius * _cover.Radius;
        double3 face = Attitude * Face;
        double pressed = 0.5 * airDensity * PlateDrag * area / _cover.MassKg * Vec.Len(Velocity) * h;

        Velocity += (gravity * h) - (face * (Vec.Dot(Velocity, face) * Math.Min(pressed, 1.0)));
        Position += Velocity * h;

        // The same pressure over a disc turning about its own diameter.
        double slowing = airDensity * PlateDrag * (16.0 / 15.0) * Math.Pow(_cover.Radius, 3) / _cover.MassKg;
        _spin /= 1.0 + (slowing * _spin * h);
        Turn(_spinAxis, _spin * h);
    }

    // Its lowest edge met the ground: thrown back up, or staying down. Returns how far it was lifted out.
    private double Strike(double height, double3 normal)
    {
        double under = StandsAt(normal) - height;
        double into = -Vec.Dot(Velocity, normal);
        if (under <= 0.0) return 0.0;

        // Lifted even on its way up: a tumbling disc swings its edge down faster than its middle climbs.
        Position += normal * under;
        if (into <= 0.0) return under;

        double3 along = Velocity + (normal * into);
        _down = into < SettlesUnder;
        Velocity = (along * Grip) + (_down ? Vec.Zero : normal * (into * Bounce));
        _spin *= Grip;
        return under;
    }

    // A disc falling over on its rim while it slides to a stop.
    private void Topple(double h, double gravity, double3 normal, double height)
    {
        double3 face = Attitude * Face;
        double3 flat = Vec.Dot(face, normal) >= 0.0 ? normal : -normal;
        double tilt = Vec.AngleBetween(face, flat);

        _spin = Math.Max(_spin, 1.0) + (0.8 * gravity / _cover.Radius * Math.Cos(tilt) * h);
        double3 axis = Vec.Cross(face, flat);
        if (Vec.Len2(axis) > 1e-16) Turn(Vec.Unit(axis), Math.Min(tilt, _spin * h));

        double speed = Vec.Len(Velocity);
        Velocity = speed > Friction * gravity * h ? Velocity * (1.0 - (Friction * gravity * h / speed)) : Vec.Zero;
        Position += (Velocity * h) + (normal * (StandsAt(normal) - height));

        AtRest = tilt < 1e-3 && Velocity.Equals(Vec.Zero);
    }

    // How high its middle is with its lowest edge on the ground. The moulding is about 0.15 of its radius deep.
    private double StandsAt(double3 normal)
    {
        double lying = Math.Min(Math.Abs(Vec.Dot(Attitude * Face, normal)), 1.0);
        return _cover.Radius * (Math.Sqrt(1.0 - (lying * lying)) + (0.15 * lying));
    }

    private void Turn(double3 axis, double rad)
        => Attitude = doubleQuat.Normalize(doubleQuat.CreateFromAxisAngle(axis, rad) * Attitude);
}
