using Brutal.Numerics;

namespace KSArmory;

/// <summary>An aircraft as a pilot sees it: where it is, how it is moving, and which way its nose and top face.</summary>
/// <param name="Velocity">Through the air, not in any carried frame: the pilot's own lift is worked out from it.</param>
/// <param name="Forward">Unit, along the nose and the gun.</param>
/// <param name="Up">Unit, out of its top: the way its lift pulls.</param>
public readonly record struct JetState(double3 Position, double3 Velocity, double3 Forward, double3 Up);

/// <summary>A fixed gun's shell as the sight models it.</summary>
/// <param name="DragPerMetre">Its drag constant in sea-level air, k in dv/ds = -k·v; the pilot scales it by the air it is in.</param>
/// <param name="FireRange">The furthest the pilot will shoot from.</param>
/// <param name="HitRadius">How far from the target's centre a shell still marks it, which sets how tight a solution has to be.</param>
public readonly record struct GunSight(double MuzzleSpeed, double DragPerMetre, double FireRange, double HitRadius);

/// <summary>The stick the pilot holds, as <see cref="FlyByWire.Step"/> takes it, and why.</summary>
public readonly record struct PilotCommand(double Pitch, double Roll, double Yaw, double Throttle, bool Fire,
                                           string Mode, double RangeMetres, double OffDeg, double WantedG);

/// <summary>
/// A gun fighter's pilot for a jet whose stick commands a load, as the F-16's law does: it decides the
/// acceleration it wants across its flight path, rolls its lift onto that and pulls for it. Out of gun range
/// it leads the target; inside it, the shell's own lead, with drag. It shoots when the nose is on that lead
/// within the target's size, and pulls away from the ground before anything else.
/// </summary>
public sealed class DogfightPilot
{
    public const double MaxG = 9.0;
    public const double MinG = -3.0;

    private const double G0 = 9.81;
    private const double TurnGain = 2.0;
    private const double TrackGain = 1.2;
    private const double RollGain = 1.6;
    private const double RudderGain = 4.0;
    private const double FloorMetres = 900.0;
    private const double PullOutG = 7.0;
    private const double LeadRange = 2000.0;
    private const double ClearanceMetres = 150.0;
    private const double AvoidSeconds = 3.0;

    // A load this far from wanted is not worth rolling for, and the roll would only hunt.
    private const double RollDeadbandG = 0.4;

    private readonly GunSight _gun;

    // Held until the jets are past each other: let go once the miss looks safe, the pursuit turns straight back in.
    private double3? _breakAway;

    public DogfightPilot(GunSight gun) => _gun = gun;

    /// <summary>The air at the jet against <see cref="Medium.ReferenceDensityKgPerM3"/>, which scales the shell's drag.</summary>
    public double AirDensityRatio { get; set; } = 1.0;

    /// <param name="gravity">Acceleration due to gravity, pointing down, in the same frame as the jets.</param>
    /// <param name="foeAcceleration">What the target is accelerating by, gravity included.</param>
    /// <param name="heightMetres">Height over the ground under the jet.</param>
    public PilotCommand Fly(in JetState own, in JetState foe, double3 foeAcceleration, double3 gravity, double heightMetres)
    {
        double3 up = Vec.Unit(-gravity);
        double3 offset = foe.Position - own.Position;
        double range = Vec.Len(offset);
        double speed = Math.Max(Vec.Len(own.Velocity), 1.0);
        double climb = Vec.Dot(own.Velocity, up);

        // Where the two will be nearest, flying on as they are: inside the clearance, the pass is not taken.
        double3 closingVelocity = foe.Velocity - own.Velocity;
        double cpaSeconds = Vec.Len2(closingVelocity) > 1e-6
            ? -Vec.Dot(offset, closingVelocity) / Vec.Len2(closingVelocity) : double.PositiveInfinity;
        double3 atCpa = offset + (closingVelocity * cpaSeconds);

        if (!(cpaSeconds > 0.0)) _breakAway = null;

        string mode;
        double3 aim;
        bool gunSolution = false;
        if (heightMetres - PullOutLoss(speed, climb) < FloorMetres)
        {
            mode = "recover";
            double3 level = own.Forward - (up * Vec.Dot(own.Forward, up));
            aim = Vec.Unit(Vec.Unit(Vec.Len2(level) > 1e-6 ? level : own.Velocity) + (up * 0.7)) * 1000.0 + own.Position;
        }
        else if (cpaSeconds > 0.0
                 && (_breakAway is not null || cpaSeconds < AvoidSeconds && Vec.Len(atCpa) < ClearanceMetres
                     || range < ClearanceMetres))
        {
            mode = "avoid";
            // Chosen once, as the break starts: re-read off the jet's own axes it turns as the jet rolls, and the
            // jet barrel-rolls without ever pulling. Away from the side the other will pass on, or to its own right
            // near dead centre, which both taking diverges where a shared choice such as up collides.
            _breakAway ??= Vec.Len(atCpa) > 30.0 ? -Vec.Unit(atCpa) : Vec.Cross(own.Forward, own.Up);
            double3 away = _breakAway.Value - (own.Forward * Vec.Dot(_breakAway.Value, own.Forward));
            aim = own.Position + (own.Forward * 300.0) + (Vec.Unit(Vec.Len2(away) > 1e-6 ? away : up) * 300.0);
        }
        else if (range < LeadRange && TryGunLead(own, foe, foeAcceleration, gravity, out double3 lead))
        {
            mode = "guns";
            aim = lead;
            gunSolution = true;
        }
        else
        {
            mode = "pursue";
            double closing = -Vec.Dot(foe.Velocity - own.Velocity, offset) / Math.Max(range, 1.0);
            double leadSeconds = Math.Clamp(range / Math.Max(closing + speed, 100.0), 0.0, 3.0);
            aim = foe.Position + ((foe.Velocity - own.Velocity) * leadSeconds);
        }

        double3 toAim = Vec.Unit(aim - own.Position);
        double3 forward = own.Forward;
        double3 right = Vec.Cross(forward, own.Up);
        double off = Vec.AngleBetween(forward, toAim);

        // The nose turns at the sight line's own rate, and more for the angle still to close.
        double3 axis = Vec.Cross(forward, toAim);
        double3 turn = Vec.Len2(axis) > 1e-12 ? Vec.Unit(axis) * ((gunSolution ? TrackGain : TurnGain) * off) : Vec.Zero;
        if (mode is "pursue" or "guns" && range > 1.0)
            turn += Vec.Cross(offset, foe.Velocity - own.Velocity) / (range * range);

        // Lift has to supply the turn and hold the jet up against what gravity does across its path.
        double3 across = Vec.Cross(turn, own.Velocity);
        double3 lift = across - (gravity - (Vec.Unit(own.Velocity) * Vec.Dot(gravity, Vec.Unit(own.Velocity))));
        double liftG = Vec.Len(lift) / G0;

        double alongUp = Vec.Dot(lift, own.Up) / G0;
        double alongRight = Vec.Dot(lift, right) / G0;
        double bank = Math.Atan2(alongRight, alongUp);

        // A small push below the nose is cheaper than rolling inverted for it.
        bool push = Math.Abs(bank) > 2.4 && liftG < 2.5;
        double roll = push || liftG < RollDeadbandG ? 0.0 : Math.Clamp(RollGain * bank, -1.0, 1.0);
        if (push) roll = Math.Clamp(RollGain * (bank - Math.Sign(bank) * Math.PI), -1.0, 1.0);

        double wantedG = Math.Clamp(alongUp, MinG, MaxG);
        double pitch = wantedG >= 1.0 ? (wantedG - 1.0) / (MaxG - 1.0) : (wantedG - 1.0) / (1.0 - MinG);

        double yaw = gunSolution && off < 0.05
            ? Math.Clamp(RudderGain * Math.Atan2(Vec.Dot(toAim, right), Vec.Dot(toAim, forward)), -1.0, 1.0)
            : 0.0;

        double closingNow = -Vec.Dot(foe.Velocity - own.Velocity, offset) / Math.Max(range, 1.0);
        double throttle = range < 900.0 && closingNow > 60.0 && speed > 180.0 ? 0.3 : 1.0;

        bool fire = gunSolution && range < _gun.FireRange
                    && off < Math.Max(Math.Atan2(_gun.HitRadius, range), 0.002);

        return new PilotCommand(pitch, roll, yaw, throttle, fire, mode, range, double.RadiansToDegrees(off), wantedG);
    }

    // The height a dive loses being pulled level on a circle at PullOutG, plus the second it takes to roll upright.
    private static double PullOutLoss(double speed, double climb)
    {
        if (climb >= 0.0) return 0.0;
        double radius = speed * speed / (PullOutG * G0);
        double sinDive = Math.Min(-climb / speed, 1.0);
        return radius * (1.0 - Math.Sqrt(1.0 - sinDive * sinDive)) - climb;
    }

    /// <summary>Where to point the gun: the lead for a shell slowing as it goes, solved at its mean speed over the range.</summary>
    public bool TryGunLead(in JetState own, in JetState foe, double3 foeAcceleration, double3 gravity, out double3 aim)
    {
        double distance = Vec.Len(foe.Position - own.Position);
        aim = foe.Position;
        for (int pass = 0; pass < 3; pass++)
        {
            double meanSpeed = MeanSpeedOver(distance);
            if (!BallisticLead.TrySolve(own.Position, own.Velocity, foe.Position, foe.Velocity, foeAcceleration,
                                        meanSpeed, gravity, out aim, out double flight))
            {
                return false;
            }
            distance = meanSpeed * flight;
        }
        return Vec.IsFinite(aim);
    }

    // Under dv/ds = -k·v the shell covers s in (e^{ks} - 1)/(k·v0).
    private double MeanSpeedOver(double distance)
    {
        double k = _gun.DragPerMetre * AirDensityRatio;
        if (!(k > 0.0) || !(distance > 0.0)) return _gun.MuzzleSpeed;
        double seconds = (Math.Exp(k * distance) - 1.0) / (k * _gun.MuzzleSpeed);
        return distance / seconds;
    }
}
