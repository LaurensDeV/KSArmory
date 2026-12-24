namespace KSArmory;

/// <summary>What a fly-by-wire law asks of the craft at full stick, and how hard it works for it.</summary>
/// <param name="ReferencePascals">The dynamic pressure the gains are set for; above it they scale down as one over it.</param>
/// <param name="MaxAlpha">The angle of attack the pitch law will not pull past, rad; it pushes the nose down beyond it.</param>
/// <param name="AlphaGain">Pitch rate, rad/s, asked per radian past <paramref name="MaxAlpha"/> or <paramref name="MinAlpha"/>.</param>
/// <param name="MaxPitchRate">With the gear down, where the law commands a pitch rate, its full stick, rad/s.</param>
/// <param name="MaxLoadG">With the gear up, where it commands a load, full back stick; full forward is <paramref name="MinLoadG"/>.</param>
/// <param name="LoadGain">How much pitch rate, as a share of the steady turn's, the law adds per g it is short.</param>
/// <param name="PedalShare">The share of the rudder's travel full pedal gives at no angle of attack.</param>
/// <param name="RudderWashoutAlpha">The angle of attack the pedals have washed out by, rad.</param>
/// <param name="WheelsTurnG">On its wheels full pedal asks for the yaw rate of a turn this hard, g, rather than for rudder.</param>
/// <param name="WheelsYawGain">How much rudder, of its whole travel, each rad/s short of that yaw rate gets.</param>
/// <param name="WheelsNoseDownPascals">On its wheels, the dynamic pressure up to which full forward stick may have all the stabs.</param>
/// <param name="OnsetGPerSecond">How fast the commanded load may build, as the real control law's prefilter limits it.</param>
public sealed record FlyByWireLaw(double MaxPitchRate, double MaxLoadG, double MinLoadG, double LoadGain, double OnsetGPerSecond,
                                  double MaxRollRate, double MaxAlpha,
                                  double MinAlpha, double AlphaGain, double PitchGain,
                                  double PitchIntegral, double RollGain, double RollIntegral, double SideslipGain, double YawDamping,
                                  double PedalShare, double RudderWashoutAlpha, double WheelsTurnG, double WheelsYawGain, double WheelsNoseDownPascals,
                                  double ReferencePascals, double EngageSpeed, double BlendSpeed, double StickRate);

/// <summary>What the law reads off the craft each step.</summary>
/// <param name="PitchRate">Rad/s, nose up; <paramref name="RollRate"/> right wing down; <paramref name="YawRate"/> nose right.</param>
/// <param name="AlphaRad">The wing's angle of attack; <paramref name="SideslipRad"/> positive with the air from the right.</param>
/// <param name="NormalLoadG">What the air and the engine push the craft by through its top, in g: one in level flight.</param>
/// <param name="LevelG">What gravity alone would ask of it there, the cosine of its pitch times that of its bank.</param>
public readonly record struct FlightSample(double PitchRate, double RollRate, double YawRate, double AlphaRad,
                                           double SideslipRad, double Speed, double DynamicPressure, double NormalLoadG,
                                           double LevelG, bool OnGround, bool GearDown);

/// <summary>
/// The F-16's own flight control law, near enough: with the gear up the stick commands a load, one g let go
/// and nine at full back, so the jet holds its flight path hands-off; with the gear down, a pitch rate for
/// take-off and landing. Roll is a rate about the flight path, held at zero let go, with a slow trim for a
/// lopsided load. Neither passes the angle of attack the real limiter stops at. The pedals wash out as the
/// angle of attack builds, and the rudder flies the sideslip out and damps the yaw, or the Dutch roll rings on;
/// on its wheels they ask for a turn the jet can stand up to instead. The airframe it flies is unstable in pitch, as the real one is, so the
/// law is what holds it. Keys are all or nothing, so the stick eases towards them. Below
/// <see cref="FlyByWireLaw.EngageSpeed"/> the keys move the surfaces directly, for taxiing; the law takes
/// over across <see cref="FlyByWireLaw.BlendSpeed"/>, and a wheel touching does not hand the stabs back,
/// because a flare's held stick handed to them raw pitches the nose straight up.
/// </summary>
public sealed class FlyByWire
{
    private readonly FlyByWireLaw _law;
    private const double RollTrimBand = 0.05;

    // Off its wheels for less than this it is hopping rather than flying, s: near lift-off a rise in the ground
    // throws it up for up to two, flown.
    private const double HopSeconds = 3.0;
    private double _sinceWheels = double.PositiveInfinity;

    private double _pitchStick, _rollStick, _yawStick, _pitchTrim, _rollTrim, _loadG = 1.0;

    public FlyByWire(FlyByWireLaw law) => _law = law;

    /// <summary>The surfaces' commands from the last step, each -1 to 1 as <see cref="F16Rig.Deflection"/> takes them.</summary>
    public double Pitch { get; private set; }
    public double Roll { get; private set; }
    public double Yaw { get; private set; }

    public bool Engaged { get; private set; }

    /// <param name="pitchKey">-1 to 1, nose up.</param>
    /// <param name="rollKey">-1 to 1, right wing down.</param>
    /// <param name="yawKey">-1 to 1, nose right.</param>
    public void Step(double dt, double pitchKey, double rollKey, double yawKey, in FlightSample s)
    {
        if (!(dt > 0.0)) return;

        double ease = _law.StickRate * dt;
        _pitchStick += Math.Clamp(pitchKey - _pitchStick, -ease, ease);
        _rollStick += Math.Clamp(rollKey - _rollStick, -ease, ease);
        _yawStick += Math.Clamp(yawKey - _yawStick, -ease, ease);

        _sinceWheels = s.OnGround ? 0.0 : _sinceWheels + dt;
        bool rolling = _sinceWheels < HopSeconds;

        // Pressing the nose down unloads the mains, whose track is what holds the jet up in a turn.
        double press = rolling ? _law.WheelsNoseDownPascals / Math.Max(s.DynamicPressure, 1.0) : double.PositiveInfinity;
        double stabs = Math.Max(_pitchStick, -press);

        double authority = Math.Clamp((s.Speed - _law.EngageSpeed) / _law.BlendSpeed, 0.0, 1.0);
        Engaged = authority > 0.0;
        if (!Engaged)
        {
            _pitchTrim = _rollTrim = 0.0;
            _loadG = 1.0;
            (Pitch, Roll, Yaw) = (stabs, _rollStick, _yawStick);
            return;
        }

        double schedule = Math.Clamp(_law.ReferencePascals / Math.Max(s.DynamicPressure, 1.0), 0.15, 1.5);
        _loadG += Math.Clamp(CommandedLoadG - _loadG, -_law.OnsetGPerSecond * dt, _law.OnsetGPerSecond * dt);
        // The flight path turns at this; on top of it the nose may only close the angle of attack on its limit.
        double pathRate = Gravity * (s.NormalLoadG - s.LevelG) / Math.Max(s.Speed, 30.0);
        double pitchWanted = Math.Clamp(s.GearDown ? Math.Max(RateCommand(s), -press / (_law.PitchGain * schedule)) : LoadCommand(s),
                                        pathRate + _law.AlphaGain * (_law.MinAlpha - s.AlphaRad),
                                        pathRate + _law.AlphaGain * (_law.MaxAlpha - s.AlphaRad));
        double pitchError = pitchWanted - s.PitchRate;
        // On the wheels the ground holds the nose, so trimming against it only winds up.
        if (!s.OnGround) _pitchTrim = Math.Clamp(_pitchTrim + _law.PitchIntegral * schedule * pitchError * dt, -1.0, 1.0);
        double pitch = Math.Clamp(_pitchTrim + _law.PitchGain * schedule * pitchError, -1.0, 1.0);

        double rollError = _rollStick * _law.MaxRollRate - s.RollRate;
        // Trimmed only near a steady hold, so a roll moment is held out and stopping a roll is not wound into it.
        if (!s.OnGround && _rollStick == 0.0 && Math.Abs(rollError) < RollTrimBand)
            _rollTrim = Math.Clamp(_rollTrim + _law.RollIntegral * schedule * rollError * dt, -0.5, 0.5);
        double roll = Math.Clamp(_rollTrim + _law.RollGain * schedule * rollError, -1.0, 1.0);

        // The pedals wash out as the angle of attack builds, as the real law's do: rudder in a hard pull
        // slips the jet past what its tail can hold.
        double pedals = Math.Clamp((_law.RudderWashoutAlpha - Math.Abs(s.AlphaRad)) / _law.RudderWashoutAlpha, 0.0, 1.0);
        // On its wheels the rudder can turn the jet harder than its narrow track stands, and let go it holds it straight.
        // In a hop it holds it straight whatever the pedals ask, or it comes down across its path and goes over.
        double turn = s.OnGround ? _yawStick : 0.0;
        double yaw = Math.Clamp(rolling
                                    ? schedule * _law.WheelsYawGain * (turn * _law.WheelsTurnG * Gravity / Math.Max(s.Speed, 1.0) - s.YawRate)
                                    : _law.PedalShare * pedals * _yawStick
                                      + schedule * (_law.SideslipGain * s.SideslipRad - _law.YawDamping * (s.YawRate - CoordinatedYawRate(s))),
                                -1.0, 1.0);

        Pitch = stabs + (pitch - stabs) * authority;
        Roll = _rollStick + (roll - _rollStick) * authority;
        Yaw = _yawStick + (yaw - _yawStick) * authority;
    }

    /// <summary>The load the stick asks for with the gear up, g.</summary>
    public double CommandedLoadG => _pitchStick >= 0.0
        ? 1.0 + _pitchStick * (_law.MaxLoadG - 1.0)
        : 1.0 + _pitchStick * (1.0 - _law.MinLoadG);

    // The load as a pitch rate: the steady turn's for it, and more for the g still missing.
    private double LoadCommand(in FlightSample s)
    {
        double perG = Gravity / Math.Max(s.Speed, 30.0);
        return perG * (_loadG - s.LevelG) + _law.LoadGain * perG * (_loadG - s.NormalLoadG);
    }

    private double RateCommand(in FlightSample s)
        => _pitchStick * Math.Min(_law.MaxPitchRate, _law.MaxLoadG * Gravity / Math.Max(s.Speed, 1.0));

    private const double Gravity = 9.81;

    // A roll about the flight path rather than the nose: at an angle of attack it carries this much yaw, or
    // the roll trades the angle of attack for sideslip.
    private static double CoordinatedYawRate(in FlightSample s)
        => s.RollRate * Math.Tan(Math.Clamp(s.AlphaRad, -0.6, 0.6));

}
