using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// A jet's fly-by-wire in forward flight: pitch asks for g, roll for a rate and turn for a level turn that ends with its
/// key. Let go, it keeps its climb and its bank and pulls what a level turn needs, or, holding nothing, lifts its own
/// weight and no more, as a trimmed aircraft does. <see cref="FlightHold"/> keeps where the nose points instead, and so
/// loses its lift and falls out of any bank it is left in.
/// </summary>
public sealed class PathHold
{
    /// <summary>The incidence it holds a path with. More is the pilot's to ask for: past it the drag outruns the engine.</summary>
    public const double MostHandsOffDeg = 20.0;

    // Metres a second it takes over at and gives up at. Slower the wing carries too little to hold a path with.
    private const double From = 75.0, Until = 60.0;

    // The steepest bank it is left in, 2.9 g, the steepest a turn takes, and how far past upright it still comes back to
    // those rather than on over. A turn settles a degree steeper than it is asked, which makes this the real jet's 4.5 g.
    private const double MostBankDeg = 70.0, MostTurnBankDeg = 76.3, ComesBackFromDeg = 110.0;

    // Of the lift it may use, what a bank it is left in takes, and a turn of what the engine can keep up.
    private const double SpareLift = 0.7, TurnLift = 0.88;

    // Banked past this it pulls less to stay level, and past the last not at all: it is rolling through.
    private const double MostTurnCosine = 0.19, TurnsUntilDeg = 80.0, FallsFromDeg = 100.0;

    // Degrees: let go within these of level, wings and path, it goes level. A jet handed over sinking is levelled from further.
    private const double LevelBankDeg = 2.0, LevelClimbDeg = 2.0, HandedOverClimbDeg = 6.0;

    // Degrees a second it opens a bank out at, and rolls into and out of a turn; and of either, for each degree left to go.
    private const double BankDegPerSecond = 30.0, TurnDegPerSecond = 100.0, PerDegreeLeft = 3.0;

    private const double ClimbPerSecond = 0.7, MostClimbG = 1.5;

    // Degrees a pull is taken to, and one asked to be hard: the real jet is flown to 50.
    private const double MostPullDeg = 28.0, MostHardPullDeg = 50.0;

    // Seconds a pull is at its hardest, and then takes to ease to one the engine can keep up; and the dive, in degrees,
    // it does not ease in, where the ground matters more than the speed.
    private const double HardFor = 1.0, EasesOver = 1.5, DiveDeg = 10.0;

    // The airflow target may run ahead of the jet by this: KSA slows a turn by how near its target is.
    private const double PitchLead = 8.0;

    // Seconds the jet takes to answer, which the trim waits for or it winds up on every pull; and how fast it then trims.
    private const double Answers = 0.4, LoadSmoothing = 0.15, TrimPerSecond = 0.8, MostTrimDeg = 6.0;

    // Seconds its lift and drag are measured over, and the most either is believed to be off: a share, and square metres.
    private const double LearnsOver = 1.0, LeastLiftShare = 0.7, MostExtraDrag = 12.0;

    private double3 _lift = Vec.Zero, _lastAir;
    private double _lastDt, _load, _liftShare = 1.0, _extraDrag, _expected, _trimDeg, _climbDeg, _bankDeg, _sinceStick, _pulledFor;
    private bool _bankKept, _turning;

    /// <summary>Whether it has the jet, rather than the airflow being too slow for it.</summary>
    public bool Flying => !_lift.Equals(Vec.Zero);

    /// <summary>What the air and the engine push it by through its roof, g.</summary>
    public double Load => _load;

    public void Reset() => _lift = Vec.Zero;

    /// <summary>
    /// Where the nose and the roof should point, or false below flying speed. All vectors in one frame, those named for a
    /// direction unit; the stick is nose up, right wing down and a turn to the right, each -1 to 1. <paramref name="hard"/>
    /// pulls to the wing's limit whatever it costs, <paramref name="holds"/> keeps the path when let go, and
    /// <paramref name="newtons"/> is the most the engine can push and <paramref name="pushed"/> what it does.
    /// </summary>
    public bool TryStep(double3 up, double3 flownNose, double3 flownRoof, double3 velocity, double3 airVelocity,
                        double kgPerM3, double massKg, double gravity, double newtons, double pushed, double pitch, double roll, double turn,
                        bool hard, bool holds, double dt, out double3 nose, out double3 roof)
    {
        (nose, roof) = (flownNose, flownRoof);
        double3 air = velocity - airVelocity;
        double speed = Vec.Len(air);
        if (speed < (Flying ? Until : From) || !(dt > 0.0))
        {
            if (dt > 0.0) Reset();
            return Flying;
        }

        double3 ahead = air / speed;
        double3 flownLift = Vec.Unit(flownRoof - ahead * Vec.Dot(flownRoof, ahead));
        if (flownLift.Equals(Vec.Zero)) return false;

        double perG = FlightHold.DegreesPerG(massKg, kgPerM3, speed), liftPerG = FlightHold.LiftPerG(massKg, kgPerM3, speed);
        double least = Math.Max(FlightHold.LeastIncidenceDeg, FlightHold.IncidenceFor(FlightHold.LeastGs * liftPerG));
        double full = FlightHold.IncidenceFor(FlightHold.MostGs * liftPerG);
        double limit = hard && full >= FlightHold.MostLiftDeg ? MostHardPullDeg : Math.Min(hard ? MostHardPullDeg : MostPullDeg, full);
        double climb = Deg(Math.Asin(Math.Clamp(Vec.Dot(up, ahead), -1.0, 1.0)));
        double flownIncidence = FlightHold.To(flownNose, flownRoof, air).Incidence;

        if (!Flying) TakeOver(flownLift, climb, FlightHold.LiftAt(flownIncidence) / liftPerG);
        else
        {
            Feel(air, flownLift, up, gravity, dt);
            Weigh(air, ahead, up, gravity, pushed * Math.Max(0.0, Vec.Dot(flownNose, ahead)) / massKg,
                  0.5 * kgPerM3 * speed * speed / massKg, flownIncidence, liftPerG, dt);
        }
        double lasting = Math.Min(limit, FlightHold.Lasting(massKg, kgPerM3, speed, newtons, _extraDrag));
        (_lastAir, _lastDt) = (air, dt);

        _lift = Vec.Unit(_lift - ahead * Vec.Dot(_lift, ahead));
        double level = Vec.Len(up - ahead * Vec.Dot(up, ahead));
        double handsOff = Math.Min(limit, MostHandsOffDeg);
        double steepest = turn != 0.0 ? Steepest(level, FlightHold.LiftAt(Math.Min(handsOff, TurnLift * lasting)) * _liftShare / liftPerG, MostTurnBankDeg)
            : Steepest(level, FlightHold.LiftAt(Math.Min(SpareLift * handsOff, lasting)) * _liftShare / liftPerG, MostBankDeg);
        Bank(ahead, up, flownLift, level, steepest, roll, turn, holds, dt);

        double pull = Pull(limit, lasting, pitch, hard, climb, dt);
        double load = Asked(up, flownLift, level, climb, speed, gravity, pitch, roll, holds || _turning, dt);
        double incidence = FlightHold.IncidenceFor(load * liftPerG) + _trimDeg;
        if (pitch > 0.0) incidence += pitch * Math.Max(0.0, pull - incidence);
        double held = Math.Clamp(incidence, least, pitch == 0.0 ? handsOff : limit);
        if (pitch == 0.0 && held == incidence)
        {
            _expected += (load - _expected) * Math.Min(1.0, dt / Answers);
            _trimDeg = Math.Clamp(_trimDeg + ((_expected - _load) * perG * TrimPerSecond * dt), -MostTrimDeg, MostTrimDeg);
        }
        else _expected = _load;
        held = Math.Clamp(held, flownIncidence - PitchLead, flownIncidence + PitchLead);

        double a = held * Math.PI / 180.0;
        nose = (ahead * Math.Cos(a)) + (_lift * Math.Sin(a));
        roof = (_lift * Math.Cos(a)) - (ahead * Math.Sin(a));
        return true;
    }

    private void TakeOver(double3 flownLift, double climb, double load)
    {
        _lift = flownLift;
        _trimDeg = _extraDrag = 0.0;
        _liftShare = 1.0;
        _load = _expected = load;
        _climbDeg = Math.Abs(climb) < HandedOverClimbDeg ? 0.0 : climb;
        _sinceStick = Answers;
        _pulledFor = 0.0;
        _bankKept = _turning = false;
    }

    // The incidence a full stick asks: the wing's limit at first, and held on, what the engine can keep the speed up in.
    private double Pull(double limit, double lasting, double pitch, bool hard, double climb, double dt)
    {
        _pulledFor = Math.Clamp(_pulledFor + (pitch > 0.0 ? dt : -dt), 0.0, HardFor + EasesOver);
        double eased = hard ? 0.0 : Math.Clamp((_pulledFor - HardFor) / EasesOver, 0.0, 1.0);
        return limit + ((lasting - limit) * eased * Math.Clamp(1.0 + (climb / DiveDeg), 0.0, 1.0));
    }

    // What the air and the engine push it by through its roof, in g, off how its velocity has just changed.
    private void Feel(double3 air, double3 flownLift, double3 up, double gravity, double dt)
    {
        double felt = (Vec.Dot(air - _lastAir, flownLift) / (_lastDt * gravity)) + Vec.Dot(up, flownLift);
        _load += (Math.Clamp(felt, -12.0, 12.0) - _load) * Math.Min(1.0, dt / LoadSmoothing);
    }

    // The lift the clean jet has and this one lacks, and the drag it has not, off how its velocity has just changed:
    // stores hung outside take 15% of the one and double the other.
    private void Weigh(double3 air, double3 ahead, double3 up, double gravity, double pushedMs2, double perSquareMetreMs2,
                       double incidence, double liftPerG, double dt)
    {
        if (!(perSquareMetreMs2 > 0.0)) return;
        double learned = Math.Min(1.0, dt / LearnsOver);
        if (incidence > 2.0) _liftShare += (Math.Clamp(_load * liftPerG / FlightHold.LiftAt(incidence), LeastLiftShare, 1.0) - _liftShare) * learned;
        double gained = (Vec.Dot(air - _lastAir, ahead) / _lastDt) + (gravity * Vec.Dot(up, ahead));
        double extra = ((pushedMs2 - gained) / perSquareMetreMs2) - FlightHold.DragAt(incidence);
        _extraDrag += (Math.Clamp(extra, 0.0, MostExtraDrag) - _extraDrag) * learned;
    }

    // The bank a wing lifting this many g still holds its height in.
    private static double Steepest(double level, double load, double most)
        => Math.Min(most, Deg(Math.Acos(Math.Min(1.0, level / Math.Max(load, 1e-6)))));

    private void Bank(double3 ahead, double3 up, double3 flownLift, double level, double steepest, double roll, double turn,
                      bool holds, double dt)
    {
        double lead = Deg(Math.Atan2(Vec.Dot(Vec.Cross(flownLift, _lift), ahead), Vec.Dot(flownLift, _lift)));
        // Straight up or down there is no level to bank from.
        if (roll != 0.0 || level < 0.3)
        {
            if (roll != 0.0) _lift = Rolled(_lift, ahead, FlightHold.RollLed(lead, roll * FlightHold.RollShare(_load), dt));
            _bankKept = _turning = false;
            return;
        }

        double bank = BankOf(_lift, ahead, up);
        if (turn != 0.0) (_turning, _bankKept, _bankDeg) = (true, true, 0.0);
        else if (_turning && Math.Abs(bank) < 1.0) _turning = false;
        else if (!holds && !_turning)
        {
            _bankKept = false;
            return;
        }
        if (!_bankKept) (_bankKept, _bankDeg) = (true, Math.Abs(bank) < LevelBankDeg ? 0.0 : bank);

        // A bank steeper than the wing can hold up opens out until it can.
        double kept = turn != 0.0 ? steepest * turn : _bankDeg;
        if (Math.Abs(kept) < ComesBackFromDeg) kept = Math.Clamp(kept, -steepest, steepest);
        double most = _turning ? TurnDegPerSecond : BankDegPerSecond;
        double rate = Math.Clamp(Math.IEEERemainder(kept - bank, 360.0) * PerDegreeLeft, -most, most);
        _lift = Rolled(_lift, ahead, FlightHold.RollLed(lead, rate / FlightHold.RollDegPerSecond, dt));
    }

    private double Asked(double3 up, double3 flownLift, double level, double climb, double speed, double gravity,
                        double pitch, double roll, bool holds, double dt)
    {
        // Straight on is what gravity takes along the roof; a level turn, that carried by the part of the lift left upright.
        double straight = Vec.Dot(up, flownLift);
        double cosine = level > 1e-6 ? straight / level : 0.0;
        double bank = Deg(Math.Acos(Math.Clamp(cosine, -1.0, 1.0)));
        double turns = Math.Clamp((FallsFromDeg - bank) / (FallsFromDeg - TurnsUntilDeg), 0.0, 1.0)
                       * Math.Clamp((level - 0.2) / 0.2, 0.0, 1.0);
        double held = holds ? straight + ((level / Math.Max(cosine, MostTurnCosine)) - straight) * turns * (1.0 - Math.Abs(roll)) : level;

        _sinceStick = pitch != 0.0 || !holds ? 0.0 : _sinceStick + dt;
        if (pitch < 0.0) return held - (pitch * (FlightHold.LeastGs - held));
        if (pitch > 0.0 || !holds) return held;

        // The path a pull was making goes on until the wing has let go of it.
        if (_sinceStick < Answers) _climbDeg = Math.Abs(climb) < LevelClimbDeg ? 0.0 : climb;
        // Left on its side or its back it falls, and that is its path; only rolling through, it comes back to the one it had.
        else if (turns < 0.5 && roll == 0.0) _climbDeg = climb;

        double back = speed / gravity * ClimbPerSecond * (_climbDeg - climb) * Math.PI / 180.0;
        return held + (Math.Clamp(back, -MostClimbG, MostClimbG) * turns);
    }

    /// <summary>The bank of a craft whose lift points this way, degrees, right wing down.</summary>
    public static double BankOf(double3 lift, double3 ahead, double3 up)
        => Deg(Math.Atan2(Vec.Dot(lift, Vec.Cross(ahead, up)), Vec.Dot(lift, up)));

    private static double3 Rolled(double3 lift, double3 ahead, double rightDeg)
    {
        double over = rightDeg * Math.PI / 180.0;
        return Vec.Unit((lift * Math.Cos(over)) + (Vec.Cross(ahead, lift) * Math.Sin(over)));
    }

    private static double Deg(double radians) => radians * 180.0 / Math.PI;
}
