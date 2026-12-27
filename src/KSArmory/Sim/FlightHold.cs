using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// The attitude a jet in forward flight is held at: the stick turns it, letting go keeps it, and the airflow bounds it.
/// KSA turns a craft for as long as a key is held, which carries a wing past its stall in three seconds.
/// </summary>
public static class FlightHold
{
    public const double PitchDegPerSecond = 25.0, RollDegPerSecond = 120.0;

    /// <summary>What KSA's own autopilot may turn it at: above what the stick asks, or the jet never catches its target up.</summary>
    public const double CatchUpDegPerSecond = 240.0;

    /// <summary>The incidence it is kept within where the air is too thin or slow for <see cref="MostGs"/>.</summary>
    public const double MostIncidenceDeg = 30.0, LeastIncidenceDeg = -8.0;

    /// <summary>The F-35B's limit. The least is an estimate.</summary>
    public const double MostGs = 7.0, LeastGs = -3.0;

    // KSA's own aerodynamics on the clean F-35B, in square metres at each incidence, under Mach 1.3. The wing lifts most at 40.
    private static readonly double[] Degrees = [0, 2, 4, 6, 8, 10, 12, 15, 17, 20, 25, 30, 35, 40, 50];
    private static readonly double[] Lifts = [0, 7.0, 14.3, 22.2, 27.6, 32.3, 36.6, 42.9, 46.9, 52.2, 59.2, 63.8, 66.7, 67.9, 65.0];
    private static readonly double[] Drags = [2.0, 2.2, 2.9, 4.3, 5.8, 7.6, 9.7, 13.4, 16.2, 20.8, 29.3, 38.3, 48.0, 58.1, 78.2];
    private const int BestLift = 13;

    /// <summary>The incidence its wing lifts most at.</summary>
    public const double MostLiftDeg = 40.0;

    // Square metres a degree near level, which is what a small correction is worth.
    private const double LiftPerDegree = 3.4;

    // What a turn that keeps its speed may still cost, metres a second squared, and the least it pulls: flat out there is
    // no push left over to turn on.
    private const double MayCost = 1.0, LeastTurnGs = 2.5;

    /// <summary>The sideslip a full pedal holds; none is left with it centred, so a banked jet follows its own turn.</summary>
    public const double PedalDeg = 5.0;

    // Metres a second over which the airflow takes charge: slower, it says nothing about where a jet should point.
    private const double AirFrom = 40.0, AirWhole = 80.0;

    // Degrees the target may run ahead of the jet on a full stick, and on the last of one let go. KSA slows a turn by how
    // near its target is, so a fast turn needs a long lead, and stops holding the roll with the nose 15 off.
    private const double PitchLead = 8.0, RollLead = 32.0, PitchStop = 3.0, RollStop = 8.0;

    // Seconds a key takes to reach full stick, to come off it, and to come off it for the opposite one: a key is all or
    // nothing, and a jet stopped as fast as one comes up stops dead.
    private const double StickOn = 0.35, StickOff = 0.4, StickAcross = 0.12;

    /// <summary>A stick axis moved toward what its keys ask, -1 to 1.</summary>
    public static double Eased(double stick, double keys, double dt)
    {
        double by = dt / (keys * stick < 0.0 ? StickAcross : keys == 0.0 ? StickOff : StickOn);
        return stick < keys ? Math.Min(keys, stick + by) : Math.Max(keys, stick - by);
    }

    /// <summary>What an eased stick asks: little near its middle, so a turn starts and ends gently.</summary>
    public static double Asked(double eased) => eased * Math.Abs(eased);

    /// <summary>The incidences that keep it within its limits of g, in air of <paramref name="kgPerM3"/>.</summary>
    public static (double Least, double Most) Incidences(double massKg, double kgPerM3, double airspeed)
    {
        double perG = LiftPerG(massKg, kgPerM3, airspeed);
        return (Math.Max(LeastIncidenceDeg, IncidenceFor(LeastGs * perG)), Math.Min(MostIncidenceDeg, IncidenceFor(MostGs * perG)));
    }

    /// <summary>
    /// The most incidence it can turn at for long: the one whose drag <paramref name="newtons"/> of push carries, with
    /// <paramref name="extraDrag"/> square metres on it that a clean jet has not.
    /// </summary>
    public static double Lasting(double massKg, double kgPerM3, double airspeed, double newtons, double extraDrag = 0.0)
    {
        double pascals = 0.5 * Math.Max(1e-6, kgPerM3) * airspeed * airspeed;
        double carried = Read(Drags, Degrees, Drags.Length, ((newtons + (massKg * MayCost)) / pascals) - extraDrag);
        return Math.Max(carried, IncidenceFor(LeastTurnGs * LiftPerG(massKg, kgPerM3, airspeed)));
    }

    /// <summary>The clean jet's drag, square metres.</summary>
    public static double DragAt(double incidenceDeg) => Read(Degrees, Drags, Drags.Length, Math.Abs(incidenceDeg));

    /// <summary>The clean jet's lift, square metres.</summary>
    public static double LiftAt(double incidenceDeg) => Math.Sign(incidenceDeg) * Read(Degrees, Lifts, Lifts.Length, Math.Abs(incidenceDeg));

    /// <summary>The incidence that lifts this many square metres, or the one that lifts most.</summary>
    public static double IncidenceFor(double squareMetres)
        => Math.Sign(squareMetres) * Read(Lifts, Degrees, BestLift + 1, Math.Abs(squareMetres));

    /// <summary>The lift that carries one g, square metres.</summary>
    public static double LiftPerG(double massKg, double kgPerM3, double airspeed)
        => massKg * 9.80665 / (0.5 * Math.Max(1e-6, kgPerM3) * airspeed * airspeed);

    /// <summary>What a small change of one g takes near level, degrees.</summary>
    public static double DegreesPerG(double massKg, double kgPerM3, double airspeed) => LiftPerG(massKg, kgPerM3, airspeed) / LiftPerDegree;

    // Where x falls in one rising column of a table, read off the other.
    private static double Read(double[] from, double[] to, int rows, double x)
    {
        if (!(x > from[0])) return to[0];
        for (int i = 1; i < rows; i++)
        {
            if (x < from[i]) return to[i - 1] + ((to[i] - to[i - 1]) * (x - from[i - 1]) / (from[i] - from[i - 1]));
        }
        return to[rows - 1];
    }

    /// <summary>
    /// The share of its roll rate it keeps while it pulls: near its limit of g the real one is flown at 25 degrees a second,
    /// a pilot's rule rather than its computer's.
    /// </summary>
    public static double RollShare(double load)
        => 1.0 - ((1.0 - (LoadedRollDegPerSecond / RollDegPerSecond)) * Math.Clamp((Math.Abs(load) - RollsFreelyUntil) / (RollsSlowlyFrom - RollsFreelyUntil), 0.0, 1.0));

    private const double LoadedRollDegPerSecond = 25.0, RollsFreelyUntil = 0.7 * MostGs, RollsSlowlyFrom = 0.8 * MostGs;

    /// <summary>How far a roll stick turns, this step, a target already leading the jet by <paramref name="leadDeg"/>.</summary>
    public static double RollLed(double leadDeg, double stick, double dt)
        => Led(leadDeg, stick, RollDegPerSecond * dt, RollLead, RollStop);

    /// <summary>
    /// The next target. <paramref name="nose"/> and <paramref name="roof"/> are the last one, and
    /// <paramref name="flownNose"/> and <paramref name="flownRoof"/> where the jet really points; all unit and square.
    /// Pitch is nose up, roll right wing down and yaw nose right, each -1 to 1.
    /// </summary>
    public static (double3 Nose, double3 Roof) Step(double3 nose, double3 roof, double3 flownNose, double3 flownRoof,
                                                    double3 velocity, double3 airVelocity, double kgPerM3, double massKg,
                                                    double pitch, double roll, double yaw, double dt)
    {
        double up = pitch == 0.0 ? 0.0
            : Led(Deg(Math.Atan2(Vec.Dot(nose, flownRoof), Vec.Dot(nose, flownNose))), pitch, PitchDegPerSecond * dt, PitchLead, PitchStop);
        (double3 n, double3 r) = Turned(nose, roof, up, 0.0);

        double over = roll == 0.0 ? 0.0
            : Led(Deg(Math.Atan2(Vec.Dot(Vec.Cross(flownRoof, r), n), Vec.Dot(flownRoof, r))), roll, RollDegPerSecond * dt, RollLead, RollStop);
        (n, r) = Turned(n, r, 0.0, over);

        double3 air = velocity - airVelocity;
        (double least, double most) = Incidences(massKg, kgPerM3, Vec.Len(air));
        return WithinTheAir(n, r, air, yaw, least, most);
    }

    /// <summary>The incidence and the sideslip of a jet pointing this way, degrees: nose above the airflow, and nose right of it.</summary>
    public static (double Incidence, double Slip) To(double3 nose, double3 roof, double3 air)
    {
        double3 right = Vec.Cross(nose, roof);
        double ahead = Vec.Dot(air, nose);
        return (Deg(Math.Atan2(-Vec.Dot(air, roof), ahead)), Deg(Math.Atan2(-Vec.Dot(air, right), ahead)));
    }

    /// <summary>
    /// The nearest attitude the wing can fly at in this airflow: no slip but what the pedals ask, and an incidence short
    /// of its stall. At a walking pace, any.
    /// </summary>
    public static (double3 Nose, double3 Roof) WithinTheAir(double3 nose, double3 roof, double3 air, double yaw,
                                                            double least = LeastIncidenceDeg, double most = MostIncidenceDeg)
    {
        double share = Math.Clamp((Vec.Len(air) - AirFrom) / (AirWhole - AirFrom), 0.0, 1.0);
        if (share <= 0.0) return (nose, roof);

        double3 right = Vec.Cross(nose, roof);
        double left = (To(nose, roof, air).Slip - yaw * PedalDeg) * share * Math.PI / 180.0;
        nose = Vec.Unit(nose * Math.Cos(left) - right * Math.Sin(left));

        double incidence = To(nose, roof, air).Incidence;
        double back = (Math.Clamp(incidence, least, most) - incidence) * share;
        return Turned(nose, roof, back, 0.0);
    }

    private static (double3 Nose, double3 Roof) Turned(double3 nose, double3 roof, double upDeg, double rightDeg)
    {
        double up = upDeg * Math.PI / 180.0, over = rightDeg * Math.PI / 180.0;
        double3 n = Vec.Unit(nose * Math.Cos(up) + roof * Math.Sin(up));
        double3 r = roof * Math.Cos(up) - nose * Math.Sin(up);
        r = r * Math.Cos(over) + Vec.Cross(n, r) * Math.Sin(over);
        return (n, Vec.Unit(r - n * Vec.Dot(r, n)));
    }

    // How far a stick turns a target already leading the jet by this much.
    private static double Led(double lead, double stick, double full, double most, double stop)
    {
        double leash = stop + ((most - stop) * Math.Abs(stick));
        return Math.Clamp(lead + (stick * full), -leash, leash) - lead;
    }

    private static double Deg(double radians) => radians * 180.0 / Math.PI;
}
