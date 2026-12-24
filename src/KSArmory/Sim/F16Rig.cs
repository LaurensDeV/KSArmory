using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// The F-16's moving bodies: the hinges and the gear's travel are generated from its Blender rig
/// (<c>F16Rig.Generated.cs</c>); the mixing from the pilot's controls is here.
/// </summary>
public static partial class F16Rig
{
    public const string PartId = "KSArmory_Prefab_F16";

    /// <summary>Every body is placed in the part as <c>KSArmory_F16_</c> plus its key.</summary>
    public const string KeyPrefix = "KSArmory_F16_";

    public const string HelmKey = "Helm";

    public const string EngineKey = KeyPrefix + "Engine";

    /// <summary>
    /// The F100-PW-229: 79.2 kN at military power for 0.76 lb/lbf/h, 129.4 kN in full afterburner for 1.94,
    /// which it lights past 85% throttle.
    /// </summary>
    public static readonly TurbofanSpec Engine = new(
        DryThrustN: 79_200, WetThrustN: 129_400,
        DryTsfc: 0.76 * Turbofan.PoundPerPoundHour, WetTsfc: 1.94 * Turbofan.PoundPerPoundHour,
        AfterburnerFrom: 0.85);

    /// <summary>
    /// KSA steers in a forward-right-down frame; this one is the part's nose, its right wing (-Z) and
    /// its belly (-X).
    /// </summary>
    public static readonly doubleQuat HelmRotation = HelmFromAxes(new(0, 1, 0), new(0, 0, -1), new(-1, 0, 0));

    /// <summary>Door to door; a placeholder, not measured off the aircraft.</summary>
    public const double GearSeconds = 6.0;

    public const double SurfaceDegPerSecond = 60.0;

    /// <summary>
    /// The lifting surfaces the mod flies, measured off the collision hulls: each wing to the centreline,
    /// 13.1 m2 a side against the F-16's 27.87 m2, the stabilators' 5.92 m2 and the fin's 5.09. The tail
    /// sees 0.6 of the angle of attack behind the wing's downwash; the flaperons and rudder by thin-aerofoil
    /// effectiveness over the share of the span they cover. The wing reaches 1.7 before it stalls, near 30°,
    /// for the vortex lift its strakes add.
    /// </summary>
    public static readonly LiftingPanel[] Panels =
    [
        Horizontal("WingL", new(2.12, -1.90, 2.10), 13.1, 3.2, 32, 2.0, 1.0, "FlaperonL", 0.20),
        Horizontal("WingR", new(2.12, -1.90, -2.10), 13.1, 3.2, 32, 2.0, 1.0, "FlaperonR", 0.20),
        // The forebody and strakes ahead of the wing, about 12 m2 of planform, lifting by vortex well past the
        // wing's stall. They put the neutral point where the real jet has it, so it needs its computer.
        Horizontal("StrakeL", new(2.20, 1.50, 0.90), 6.0, 1.5, 70, 2.2, 1.0, null, 0.0),
        Horizontal("StrakeR", new(2.20, 1.50, -0.90), 6.0, 1.5, 70, 2.2, 1.0, null, 0.0),
        Horizontal("StabL", new(1.95, -6.08, 1.77), 2.96, 3.0, 35, 1.4, 0.6, "StabL", 1.0),
        Horizontal("StabR", new(1.95, -6.08, -1.77), 2.96, 3.0, 35, 1.4, 0.6, "StabR", 1.0),
        // Positive rudder is trailing edge left, which pushes the fin to the right, away from its normal.
        new("Fin", new(3.58, -4.77, 0.0), new(0, 1, 0), new(0, 0, 1), 5.09, 2.1, 40 * Math.PI / 180, 1.0, 1.0,
            "Rudder", -0.35),
    ];

    /// <summary>
    /// Every collider on the F-16 but one is kept out of KSA's aero mesh, whose subsonic law charges the
    /// fuselage's 2.2 m2 of front like a wall, 38 kN at 160 m/s and 3 km, and yawed the canopy into a sideslip
    /// with 86 kNm at 9°, both flown. The one left is a sphere on the centre of mass, so the mesh is never
    /// empty: KSA charges an empty one a bounding-box drag instead.
    /// </summary>
    public static bool FliesOwnAero(string colliderKey)
        => colliderKey.StartsWith("KSArmory_F16", StringComparison.Ordinal) && colliderKey != AeroAnchor;

    private const string AeroAnchor = "KSArmory_F16AeroAnchor";

    /// <summary>
    /// Cd times area along the nose, through the top and through the side, m2: 0.35 along it, which with the
    /// panels' own is an F-16's 0.0175 on 27.87 m2; broadside, its plan and side areas at a cylinder's 1.2.
    /// </summary>
    public static readonly double3 BodyDragArea = new(0.35, 18.0, 14.0);

    /// <summary>What the gear and its doors add down, m2: about an F-16's gear-down drag.</summary>
    public const double GearDragArea = 0.45;

    // On its wheels the jet goes over at about 0.45 g, and at 0.34 with the nose pressed down, so neither the nose
    // wheel nor the rudder may ask for more than this.
    private const double TurnOnWheelsG = 0.22, TyreGrip = 0.8;

    /// <summary>
    /// The F-16's: +9 g and -3 g at the stick's ends with the gear up, a pitch rate with it down, 180°/s of
    /// roll, pedals that wash out by 20° of angle of attack, and the 25° limit, short of where these wings stall.
    /// </summary>
    public static readonly FlyByWireLaw Law = new(
        MaxPitchRate: 20 * Math.PI / 180, MaxLoadG: 9.0, MinLoadG: -3.0, LoadGain: 0.5, OnsetGPerSecond: 6.0, MaxRollRate: Math.PI,
        MaxAlpha: 25 * Math.PI / 180, MinAlpha: -8 * Math.PI / 180, AlphaGain: 1.5,
        PitchGain: 2.0, PitchIntegral: 3.0, RollGain: 0.45, RollIntegral: 0.6, SideslipGain: 1.5, YawDamping: 1.0,
        PedalShare: 0.5, RudderWashoutAlpha: 20 * Math.PI / 180, WheelsTurnG: TurnOnWheelsG, WheelsYawGain: 10.0, WheelsNoseDownPascals: 500,
        ReferencePascals: 20000, EngageSpeed: 30, BlendSpeed: 20, StickRate: 8.0);

    private static LiftingPanel Horizontal(string key, double3 centre, double area, double aspect, double sweepDeg,
                                           double maxLift, double alphaShare, string? surface, double effect)
        => new(key, centre, new(0, 1, 0), new(1, 0, 0), area, aspect, sweepDeg * Math.PI / 180, maxLift, alphaShare,
               surface, effect);

    /// <summary>The wheels' subpart keys, in the order of <see cref="Wheels"/>.</summary>
    public static readonly string[] WheelKeys = ["NoseGearWheel", "MainGearLWheel", "MainGearRWheel"];

    /// <summary>
    /// The tyres on the ground at the part's origin, axles where the rig has them down: the nose wheel
    /// steers, the mains brake.
    /// </summary>
    public static readonly LandingGearProfile Wheels = new(
    [
        new GearWheel(new(0.23, 1.8258, 0.0), 0.23, Steers: true, Brakes: false),
        new GearWheel(new(0.35, -2.1726, 0.96), 0.35, Steers: false, Brakes: true),
        new GearWheel(new(0.35, -2.1726, -0.96), 0.35, Steers: false, Brakes: true),
    ]) { MinSpringShare = 0.3, Grip = TyreGrip, SteerOverGrip = TurnOnWheelsG / TyreGrip, SwivelsFreeAt = 60 };

    /// <summary>The gear phase under which the wheels are down and locked and carry the craft.</summary>
    public const double GearLocked = 0.01;

    /// <summary>
    /// Each surface's angle for a pilot's command, each axis -1 to 1: pitch nose up, roll right wing
    /// down, yaw nose right. The flaperons droop as flaps while the gear is down, as the real ones do.
    /// </summary>
    public static double Deflection(string key, double pitch, double roll, double yaw, double gearDown)
    {
        double flap = 20.0 * Math.Clamp(gearDown, 0.0, 1.0);
        return key switch
        {
            "StabL" => -20.0 * pitch + 5.0 * roll,
            "StabR" => -20.0 * pitch - 5.0 * roll,
            "FlaperonL" => flap + 20.0 * roll,
            "FlaperonR" => flap - 20.0 * roll,
            "Rudder" => -30.0 * yaw,
            _ => 0.0,
        };
    }

    /// <summary>
    /// The stabilator's own angle to the air is 0.6 of the wing's plus its deflection, and past about 24° it
    /// stalls and pushes less: so its travel into the airflow is cut as the angle of attack grows, which at
    /// 25° leaves it about 9° nose down where full travel would have stalled it.
    /// </summary>
    public static double HoldStabShortOfItsStall(double deflectionDeg, double alphaDeg)
    {
        const double StallDeg = 24.0, AlphaShare = 0.6;
        double seen = AlphaShare * alphaDeg;
        return Math.Clamp(deflectionDeg, -StallDeg - seen, StallDeg - seen);
    }

    private static doubleQuat HelmFromAxes(double3 x, double3 y, double3 z)
    {
        // Shepperd's method on the matrix whose columns are the frame's axes in the part.
        double trace = x.X + y.Y + z.Z;
        if (trace > 0)
        {
            double s = Math.Sqrt(trace + 1.0) * 2.0;
            return new((y.Z - z.Y) / s, (z.X - x.Z) / s, (x.Y - y.X) / s, 0.25 * s);
        }
        if (x.X > y.Y && x.X > z.Z)
        {
            double s = Math.Sqrt(1.0 + x.X - y.Y - z.Z) * 2.0;
            return new(0.25 * s, (y.X + x.Y) / s, (z.X + x.Z) / s, (y.Z - z.Y) / s);
        }
        if (y.Y > z.Z)
        {
            double s = Math.Sqrt(1.0 + y.Y - x.X - z.Z) * 2.0;
            return new((y.X + x.Y) / s, 0.25 * s, (z.Y + y.Z) / s, (z.X - x.Z) / s);
        }
        double r = Math.Sqrt(1.0 + z.Z - x.X - y.Y) * 2.0;
        return new((z.X + x.Z) / r, (z.Y + y.Z) / r, 0.25 * r, (x.Y - y.X) / r);
    }
}

/// <summary>One F-16's actuators, on simulated time: where each surface and the gear have got to.</summary>
public sealed class F16Actuators
{
    private readonly Dictionary<string, double> _deg = [];

    /// <summary>0 down and locked, 1 up with the doors shut.</summary>
    public double GearPhase { get; private set; }

    public bool GearUpCommanded { get; private set; }

    public void ToggleGear() => GearUpCommanded = !GearUpCommanded;

    public double Degrees(string key) => _deg.TryGetValue(key, out double d) ? d : 0.0;

    /// <param name="alphaDeg">The wing's angle of attack, which bounds how far the stabilators may turn into it.</param>
    public void Step(double dt, double pitch, double roll, double yaw, double alphaDeg = 0.0)
    {
        if (!(dt > 0.0)) return;

        double target = GearUpCommanded ? 1.0 : 0.0;
        double gearStep = dt / F16Rig.GearSeconds;
        GearPhase += Math.Clamp(target - GearPhase, -gearStep, gearStep);

        double surfaceStep = F16Rig.SurfaceDegPerSecond * dt;
        foreach (HingedSurface s in F16Rig.Surfaces)
        {
            double want = Math.Clamp(F16Rig.Deflection(s.Key, pitch, roll, yaw, 1.0 - GearPhase), s.MinDeg, s.MaxDeg);
            if (s.Key is "StabL" or "StabR") want = F16Rig.HoldStabShortOfItsStall(want, alphaDeg);
            double now = Degrees(s.Key);
            _deg[s.Key] = now + Math.Clamp(want - now, -surfaceStep, surfaceStep);
        }
    }
}
