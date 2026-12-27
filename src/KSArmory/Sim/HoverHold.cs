using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// The attitude a hovering jet is held at: level, leant by the stick, and leant against its own drift with the stick
/// centred, so that letting go stops it over the ground. KSA's own holds follow the velocity, and so tip a
/// hovering craft over, or stop its turning and leave it at whatever angle it has.
/// </summary>
public static class HoverHold
{
    /// <summary>How far a full stick leans it.</summary>
    public const double StickDeg = 10.0;

    public const double TurnDegPerSecond = 20.0;

    /// <summary>The most it leans to stop itself.</summary>
    public const double MostBrakeDeg = 8.0;

    // Radians for each metre a second it drifts and each metre it is off its place. The attitude jets take a second or two
    // to follow a lean, and a harder one swings past.
    private const double BrakeRadiansPerMs = 0.025, BackRadiansPerMetre = 0.0015;

    /// <summary>
    /// The heading a direction has over the ground, turned right by <paramref name="turnRadians"/>. False looking
    /// straight up or down, which have none.
    /// </summary>
    public static bool TryHeading(double3 up, double3 toward, double turnRadians, out double3 heading)
    {
        double3 level = toward - (up * Vec.Dot(toward, up));
        heading = level;
        if (Vec.Len(level) < 0.05) return false;

        level = Vec.Unit(level);
        heading = (level * Math.Cos(turnRadians)) + (Vec.Cross(level, up) * Math.Sin(turnRadians));
        return true;
    }

    /// <summary>
    /// One step of the hold: the heading it keeps, and where the nose and the roof point. The heading is carried and not the
    /// nose, which leaning both ways at once turns a little: carried back, that adds up to a spin.
    /// </summary>
    public static (double3 Heading, double3 Nose, double3 Roof) Step(double3 up, double3 heading, double3 velocity, double3 groundVelocity,
                                                                     double pitch, double roll, double yaw, bool brake, double3 off = default,
                                                                     double liftPerG = double.PositiveInfinity)
    {
        double3 air = velocity - groundVelocity;
        (heading, _) = FlightHold.WithinTheAir(heading, up, air - (up * Vec.Dot(air, up)), yaw);
        (double3 nose, double3 belly) = Attitude(up, heading, velocity, groundVelocity, pitch, roll, brake, off, liftPerG);
        (nose, double3 roof) = FlightHold.WithinTheAir(nose, -belly, air, yaw);
        return (heading, nose, roof);
    }

    /// <summary>
    /// Where the nose and the belly point. <paramref name="up"/> and <paramref name="heading"/> are unit and square;
    /// pitch is nose up and roll right wing down, each -1 to 1, and <paramref name="off"/> is how far it is from the place it
    /// keeps, metres. <paramref name="liftPerG"/> is what its wing must lift to carry it, square metres.
    /// </summary>
    public static (double3 Nose, double3 Belly) Attitude(double3 up, double3 heading, double3 velocity, double3 groundVelocity,
                                                         double pitch, double roll, bool brake, double3 off = default,
                                                         double liftPerG = double.PositiveInfinity)
    {
        double3 right = Vec.Cross(heading, up), drift = velocity - groundVelocity;
        double wing = WingShare(Vec.Len(drift)), most = brake ? MostBrakeDeg * (1.0 - wing) : 0.0;
        double ahead = Lean(-pitch, Vec.Dot(drift, heading), Vec.Dot(off, heading), most) - (wing * Trim(Vec.Dot(drift, up), liftPerG) * Math.PI / 180.0);
        double across = Lean(roll, Vec.Dot(drift, right), Vec.Dot(off, right), most);

        double3 roof = Vec.Unit(up + (heading * Math.Tan(ahead)) + (right * Math.Tan(across)));
        return (Vec.Unit(heading - (roof * Vec.Dot(heading, roof))), -roof);
    }

    // The most degrees the nose rides above level with the wing carrying it, which it must be by the time the nozzles stop:
    // no more than its weight needs, or a light jet balloons. At speed that is all the leaning there is.
    private const double WingTrimDeg = 11.0;

    // Higher while it sinks and lower while it climbs, so that neither a full load nor an empty one leaves its height.
    private static double Trim(double climb, double liftPerG)
        => Math.Min(WingTrimDeg, FlightHold.IncidenceFor(liftPerG)) - Math.Clamp(0.8 * climb, -3.0, 3.0);

    private static double WingShare(double speed) => Math.Clamp((speed - 30.0) / 60.0, 0.0, 1.0);

    private static double Lean(double stick, double drift, double off, double mostDeg)
    {
        if (stick != 0.0) return Math.Clamp(stick, -1.0, 1.0) * StickDeg * Math.PI / 180.0;
        double most = mostDeg * Math.PI / 180.0;
        return Math.Clamp((-drift * BrakeRadiansPerMs) - (off * BackRadiansPerMetre), -most, most);
    }
}

/// <summary>The place over the ground a hovering jet goes back to once it has stopped.</summary>
public sealed class StationHold
{
    // Metres a second it has stopped at, and those it is called stopped at anyway once it has had these seconds to, since
    // a steady push never lets it. Metres it is sent back from: pushed further, it keeps where it is.
    private const double StoppedBelow = 0.5, NearlyBelow = 4.0, SlowFor = 6.0, Furthest = 20.0;

    private bool _kept;
    private double _slow;

    /// <summary>How far it is from its place, metres; nothing while it is flown or still stopping.</summary>
    public double3 Off { get; private set; } = Vec.Zero;

    public void Step(double3 drift, bool flown, double dt)
    {
        _slow = flown || Vec.Len(drift) > NearlyBelow ? 0.0 : _slow + dt;
        if (flown || (!_kept && Vec.Len(drift) > StoppedBelow && _slow < SlowFor)) (_kept, Off) = (false, Vec.Zero);
        else
        {
            Off = _kept ? Off + (drift * dt) : Vec.Zero;
            _kept = Vec.Len(Off) < Furthest;
        }
    }
}
