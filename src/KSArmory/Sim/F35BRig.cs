using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// A door or flap on one hinge line, and its angle at each step of the three sequences that may move it: the
/// gear's, the conversion to hover's and the weapon bay's. An empty table takes no part.
/// </summary>
public sealed record Door(string Key, double3 Hinge, double3 Axis, double[] Gear, double[] Lift, double[] Bay)
{
    /// <summary>Which bay's doors these are, by the side its key ends in.</summary>
    public bool Left => Key.EndsWith('L');

    /// <summary>
    /// Degrees from shut. A flap's hover droop starts from its landing one, so those two add; an inner bay door
    /// opens for both the lift jets and a store, and takes the wider.
    /// </summary>
    public double Degrees(double gearDown, double hover, double bay)
    {
        double flown = At(Gear, Lift.Length == 0 ? F35BRig.GearDoors(gearDown) : gearDown) + (Lift.Length == 0 ? 0.0 : At(Lift, hover) - (Gear.Length == 0 ? 0.0 : Lift[0]));
        double stores = At(Bay, bay);
        return Math.Abs(stores) > Math.Abs(flown) ? stores : flown;
    }

    private static double At(double[] degrees, double phase)
    {
        if (degrees.Length == 0) return 0.0;
        double f = Math.Clamp(phase, 0.0, 1.0) * (degrees.Length - 1);
        int i = Math.Min((int)f, degrees.Length - 2);
        return degrees[i] + (degrees[i + 1] - degrees[i]) * (f - i);
    }
}

/// <summary>
/// The F-35B's moving parts, as its Blender rig moves them, and how its lift is shared out through the conversion.
/// </summary>
public static partial class F35BRig
{
    public const string PartId = "KSArmory_Prefab_F35B";

    /// <summary>Every body is placed in the part as <c>KSArmory_F35B_</c> plus its key.</summary>
    public const string KeyPrefix = "KSArmory_F35B_";

    public const string HelmKey = "Helm";
    public const string LiftNozzleKey = "EngineLiftNozzle";
    public const string SwivelNozzleKey = "SwivelNozzle";

    /// <summary>The two engine groups KSA flies it on, one lit at a time.</summary>
    public const string CruiseEngine = "F35BCruise", LiftEngine = "F35BLift";

    /// <summary>A station that hangs a store in a bay, or on a pylon or rail the airframe draws itself.</summary>
    public const string StationPrefix = "_f35bStation", BayPrefix = "_f35bStationBay";

    // Placeholders for how long each takes, not measured off the aircraft.
    public const double GearSeconds = 6.0, ConversionSeconds = 8.0, BaySeconds = 1.2;

    /// <summary>How long a bay stays open after the last store asked for it.</summary>
    public const double BayHoldSeconds = 2.0;

    public const double SurfaceDegPerSecond = 60.0;

    /// <summary>The doors are open and the nozzle has not begun to turn: the lift engines take over here.</summary>
    public const double LiftLitFrom = 0.2;

    /// <summary>The fuel its engines leave, kg, so that a jet without any can still be steered down: the attitude jets draw on the same tank.</summary>
    public const double ReserveKg = 60.0;

    /// <summary>The fuel it warns at, kg.</summary>
    public const double LowFuelKg = 900.0;

    /// <summary>The least the fan and the roll posts are run at while lit, since a chamber with no pressure has no flow.</summary>
    public const double LeastFanShare = 0.02;

    /// <summary>Turns a second at full lift. The real fan's would only strobe.</summary>
    public const double FanTurnsPerSecond = 4.0;

    /// <summary>KSA flies a control part along its +X with its +Y to the right: here the nose, the right wing and the belly.</summary>
    public static readonly doubleQuat HelmRotation = new(-0.5, -0.5, 0.5, 0.5);

    // The nozzle's mouth from its bearing, and the turn from an engine's -X exhaust onto the way it faces.
    private static readonly double3 NozzleMouth = new(0.0, -1.06, 0.0);
    private static readonly doubleQuat ExhaustAft = doubleQuat.CreateFromAxisAngle(new double3(0, 0, 1), Math.PI / 2.0);

    /// <summary>How far the gear doors are open. They are all the way open before a leg moves, or it swings through them.</summary>
    public static double GearDoors(double gearDown) => Math.Clamp(gearDown / GearDoorShare, 0.0, 1.0);

    /// <summary>How far down the legs are.</summary>
    public static double GearLegs(double gearDown) => Math.Clamp((gearDown - GearDoorShare) / (1.0 - GearDoorShare), 0.0, 1.0);

    private const double GearDoorShare = 0.3;

    /// <summary>
    /// The least hover share a jet in the air keeps at <paramref name="airspeed"/>, metres a second, on its way to forward
    /// flight: at full throttle the nozzles and the wing carry it between them, 20.8 t and fourteen degrees. One
    /// loaded or in thin air is <paramref name="sinking"/> all the same, metres a second, and keeps more of it down.
    /// </summary>
    public static double LeastHover(double airspeed, double sinking = 0.0)
    {
        double carried = airspeed >= WingBorneSpeed ? 0.0 : LiftLitFrom + 0.48 * (1.0 - Math.Pow(Math.Max(0.0, airspeed) / WingBorneSpeed, 2));
        double fading = Math.Clamp((ConvertBelowSpeed - airspeed) / (ConvertBelowSpeed - WingBorneSpeed), 0.0, 1.0);
        return Math.Min(MostWhileSinking, carried + SinkGain * Math.Max(0.0, sinking + 1.0) * fading);
    }

    // More would leave a sinking jet nothing to gain speed with, and it is speed that ends the sinking.
    private const double MostWhileSinking = 0.85, SinkGain = 0.15;

    /// <summary>
    /// Whether the afterburner is lit: past the F135's 28,000 lbf dry of its 43,000, and out a little under it so a throttle
    /// resting there does not flicker.
    /// </summary>
    public static bool Reheat(double throttle, bool lit) => throttle > (lit ? DryShare - 0.02 : DryShare);

    public const double DryShare = 28.0 / 43.0;

    /// <summary>The throttle a jet just switched to forward flight is left at: all it has without its afterburner.</summary>
    public const double DryThrottle = 0.65;

    // A textbook turbofan's (Mattingly), and none of it F135 data: thrust goes by the pressure the air is rammed to, and
    // falls away once that heats it past ThrottleRatio. How far a dash gets without reheat, and the height it goes out
    // at, are set by what is published of the F-35: Mach 1.2, and 50,000 ft.
    private const double ThrottleRatio = 1.07, HotLoss = 3.5, MostRam = 1.25;
    private const double DryFadesFrom = 1.0, DryFadesPerMach = 1.0, LeastDry = 0.2;
    private const double WholeAbove = 0.135, OutBelow = 0.07;

    /// <summary>The share of its sea-level thrust the engine still has at this speed and in this air.</summary>
    public static double Lapse(double airspeed, double soundSpeed, double kgPerM3, bool reheat)
    {
        if (!(soundSpeed > 1.0)) return 0.0;
        double mach = airspeed / soundSpeed, rammed = 1.0 + (0.2 * mach * mach);
        double air = AirShare(soundSpeed, kgPerM3), heat = soundSpeed * soundSpeed / (SeaLevelSound * SeaLevelSound) * rammed;
        double share = air * Math.Pow(rammed, 3.5) * (heat <= ThrottleRatio ? 1.0 : 1.0 - (HotLoss * (heat - ThrottleRatio) / heat));
        if (!reheat) share *= Math.Max(LeastDry, 1.0 - (DryFadesPerMach * Math.Max(0.0, mach - DryFadesFrom)));
        return Math.Clamp(share, 0.0, MostRam) * Math.Clamp((air - OutBelow) / (WholeAbove - OutBelow), 0.0, 1.0);
    }

    /// <summary>The air's pressure over sea level's, and so the share of its lift a hovering jet has.</summary>
    public static double AirShare(double soundSpeed, double kgPerM3) => Math.Min(MostRam, kgPerM3 * soundSpeed * soundSpeed / 1.4 / SeaLevelPascals);

    /// <summary>The share of sea level's pressure at 50,000 ft, the F-35's ceiling.</summary>
    public const double CeilingAir = 0.1145;

    /// <summary>The F-35B's speed limits.</summary>
    public const double MostMach = 1.6, MostKnots = 630.0;

    /// <summary>
    /// The share of full thrust that keeps it to <see cref="MostMach"/> and <see cref="MostKnots"/> calibrated: all of it
    /// until near one, half at it.
    /// </summary>
    /// <param name="airspeed">Metres a second, as <paramref name="soundSpeed"/> is.</param>
    public static double SpeedShare(double airspeed, double soundSpeed, double kgPerM3)
    {
        if (!(soundSpeed > 1.0)) return 1.0;

        double near = Math.Max(airspeed / soundSpeed / MostMach, CalibratedKnots(airspeed, soundSpeed, kgPerM3) / MostKnots);
        return Math.Clamp(0.5 + ((1.0 - near) / LimitBand), LeastSpeedShare, 1.0);
    }

    // An airspeed indicator is marked in Earth's standard air, over whatever body it flies.
    private const double SeaLevelSoundKnots = 661.47, SeaLevelSound = 340.294, SeaLevelPascals = 101_325.0;

    /// <summary>What an airspeed indicator reads, knots: the speed at sea level that rams the air up as much.</summary>
    public static double CalibratedKnots(double airspeed, double soundSpeed, double kgPerM3)
    {
        double mach = airspeed / soundSpeed;
        double rammed = AirShare(soundSpeed, kgPerM3) * (Math.Pow(1.0 + (0.2 * mach * mach), 3.5) - 1.0);
        return SeaLevelSoundKnots * Math.Sqrt(5.0 * (Math.Pow(rammed + 1.0, 2.0 / 7.0) - 1.0));
    }

    // The share of its limit the thrust falls away over, and what an engine at idle still pushes.
    private const double LimitBand = 0.06, LeastSpeedShare = 0.1;

    public const string ReheatFlame = "KSArmory_F135Reheat", DryBurn = "KSArmory_F135Burn", ReheatBurn = "KSArmory_F135ReheatBurn";

    public const string FuelTank = "F35BFuel";

    /// <summary>Metres a second above which a conversion to hover waits.</summary>
    public const double ConvertBelowSpeed = 130.0;

    public const double WingBorneSpeed = 115.0;

    /// <summary>Where the lift engine's nozzle belongs with the drawn one <paramref name="hover"/> of the way down.</summary>
    public static (double3 Position, doubleQuat Rotation) LiftNozzleAt(double hover)
    {
        (double3 bearing, doubleQuat turned) = Nozzle.Single(t => t.Key == SwivelNozzleKey).At(hover);
        return (bearing + turned * NozzleMouth, turned * ExhaustAft);
    }

    /// <summary>
    /// The share of full thrust the fan and the roll posts are run at, so the four lift jets never pitch the jet on
    /// the way through: nearly nothing with the nozzle aft, all of it hovering.
    /// </summary>
    public static double FanShare(double hover)
    {
        (double3 at, doubleQuat turned) = LiftNozzleAt(hover);
        double nozzle = NozzleNewtons * PitchArm(at, turned * new double3(1, 0, 0));
        double forward = FanNewtons * PitchArm(FanAt, FanPush) + 2.0 * RollPostNewtons * PitchArm(RollPostAt, new double3(1, 0, 0));
        return Math.Clamp(-nozzle / forward, LeastFanShare, 1.0);
    }

    /// <summary>
    /// The chamber pressure that gives <paramref name="thrust"/> of an engine's sea-level push, both shares of full:
    /// the air outside, <paramref name="air"/> of sea level's, takes the same bite out of a thrust at any pressure.
    /// </summary>
    public static double ChamberShare(double thrust, double air = 1.0) => (thrust * (1.0 - AirsBite)) + (air * AirsBite);

    /// <summary>The share of its full sea-level push an engine gives at a throttle, its chamber at <see cref="ChamberShare"/> of <paramref name="lapse"/>.</summary>
    public static double ThrustShare(double throttle, double lapse, double air)
        => Math.Max(0.0, ((throttle * ChamberShare(lapse, air)) - (air * AirsBite)) / (1.0 - AirsBite));

    /// <summary>The throttle that gives <paramref name="wanted"/> newtons of a full throttle's <paramref name="most"/>, at sea level.</summary>
    public static double ThrottleFor(double wanted, double most, double lapse, double air)
        => Math.Clamp(ChamberShare(wanted / Math.Max(1.0, most), air) / ChamberShare(lapse, air), 0.0, 1.0);

    /// <summary>What the lift engines push with at full throttle at sea level, newtons, in part space: through the roof and out of the nose.</summary>
    public static double3 LiftPush(double hover)
    {
        double fan = FanShare(hover);
        return (FanPush * (FanNewtons * fan)) + new double3(2.0 * RollPostNewtons * fan, 0.0, 0.0)
               + (LiftNozzleAt(hover).Rotation * new double3(NozzleNewtons, 0.0, 0.0));
    }

    // Sea-level air over the vacuum push, per square metre of nozzle mouth.
    private const double AirsBite = 0.101 / 1.451;

    // Metres about the span line through the centre of mass, positive nose down.
    private static double PitchArm(double3 at, double3 push)
        => (at.X - CentreOfMass.X) * push.Y - (at.Y - CentreOfMass.Y) * push.X;

    /// <summary>
    /// Degrees a surface is put over for the stick, -1 to 1 each: pitch nose up, roll right and yaw right. They are
    /// drawn only; KSA's thrusters do the turning.
    /// </summary>
    public static double Deflection(string key, double pitch, double roll, double yaw)
    {
        double side = key.EndsWith('L') ? 1.0 : -1.0;
        if (key.StartsWith("Stabilator", StringComparison.Ordinal)) return -15.0 * pitch + 6.0 * side * roll;
        if (key.StartsWith("Flaperon", StringComparison.Ordinal)) return 16.0 * side * roll;
        return key.StartsWith("Rudder", StringComparison.Ordinal) ? -20.0 * yaw : 0.0;
    }

    /// <summary>The body the airframe draws under a store on <paramref name="station"/>, or null for one with none.</summary>
    public static string? PylonFor(string station)
    {
        foreach ((string key, string body) in Pylons)
        {
            if (key == station) return body;
        }
        return null;
    }
}

/// <summary>What an F-35B has been told to do and how far through each it is. Stepped on simulated time.</summary>
public sealed class F35BActuators
{
    private readonly double[] _surfaces = new double[F35BRig.Surfaces.Length];
    private readonly double[] _bay = new double[2], _bayHeld = new double[2];

    public bool GearDownCommanded { get; set; } = true;
    public bool HoverCommanded { get; set; }

    /// <summary>0 up with its doors shut, 1 down and locked.</summary>
    public double GearDown { get; private set; } = 1.0;

    /// <summary>0 wing-borne, 1 hovering.</summary>
    public double Hover { get; private set; }

    /// <summary>Metres a second through the air, or null standing on the ground, where a conversion waits for nothing.</summary>
    public double? Airspeed { get; set; }

    /// <summary>Metres a second upwards.</summary>
    public double Climb { get; set; }

    public double FanTurnRadians { get; private set; }

    public bool LiftLit => Hover >= F35BRig.LiftLitFrom;

    /// <summary>Whether it is on its way between hover and forward flight, or held part of the way.</summary>
    public bool Switching => Hover != (HoverCommanded ? 1.0 : 0.0);

    /// <summary>Told to hover and still too fast for it: its doors stay shut until it has slowed.</summary>
    public bool Waiting => HoverCommanded && !LiftLit && Airspeed > F35BRig.ConvertBelowSpeed;

    public double Bay(bool left) => _bay[left ? 0 : 1];

    public bool BayOpen(bool left) => Bay(left) >= 1.0;

    public double SurfaceDegrees(int surface) => _surfaces[surface];

    /// <summary>Opens a bay, and keeps it open for <see cref="F35BRig.BayHoldSeconds"/> from the last call.</summary>
    public void AskBay(bool left) => _bayHeld[left ? 0 : 1] = F35BRig.BayHoldSeconds;

    /// <summary>A craft loaded while it was hovering, which is all of this a save remembers.</summary>
    public void StartHovering()
    {
        HoverCommanded = true;
        Hover = 1.0;
    }

    public void Step(double dt, double pitch, double roll, double yaw)
    {
        if (!(dt > 0.0)) return;

        GearDown = Toward(GearDown, GearDownCommanded ? 1.0 : 0.0, dt / F35BRig.GearSeconds);
        double least = Airspeed is { } speed && LiftLit ? F35BRig.LeastHover(speed, -Climb) : 0.0;
        double most = Waiting ? 0.0 : 1.0;
        Hover = Toward(Hover, HoverCommanded ? most : least, dt / F35BRig.ConversionSeconds);
        for (int side = 0; side < _bay.Length; side++)
        {
            // Only an open bay runs its clock down, so a short hold never shuts one before it has opened.
            if (_bay[side] >= 1.0) _bayHeld[side] = Math.Max(0.0, _bayHeld[side] - dt);
            _bay[side] = Toward(_bay[side], _bayHeld[side] > 0.0 ? 1.0 : 0.0, dt / F35BRig.BaySeconds);
        }

        for (int i = 0; i < _surfaces.Length; i++)
        {
            HingedSurface s = F35BRig.Surfaces[i];
            double want = Math.Clamp(F35BRig.Deflection(s.Key, pitch, roll, yaw), s.MinDeg, s.MaxDeg);
            _surfaces[i] = Toward(_surfaces[i], want, F35BRig.SurfaceDegPerSecond * dt);
        }

        if (LiftLit)
        {
            double turns = F35BRig.FanTurnsPerSecond * F35BRig.FanShare(Hover) * dt;
            FanTurnRadians = (FanTurnRadians + turns * Math.Tau) % Math.Tau;
        }
    }

    private static double Toward(double from, double to, double by)
        => from < to ? Math.Min(to, from + by) : Math.Max(to, from - by);
}
