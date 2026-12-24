using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// The Pantsir's truck: where its eight wheels and four levelling legs stand, how it rides and drives, and
/// how each is posed. Part frame, metres: +X up, +Y the way it drives, +Z its left. The positions repeat the
/// part XML's, which <c>PantsirRigTests</c> holds them to.
/// </summary>
public static class PantsirRig
{
    public const string PartId = "KSArmory_Prefab_Launcher6";
    public const string WheelKeyPrefix = "KSArmory_Launcher_Wheel";
    public const string LegKeyPrefix = "KSArmory_Launcher_Leg";

    /// <summary>How far a leg's foot rises, which tucks it under its sleeve.</summary>
    public const double LegLift = 0.48;

    /// <summary>Ground to stowed; a guess at the hydraulics.</summary>
    public const double LegSeconds = 4.0;

    private const double HubHeight = 0.66, HalfTrack = 1.035, TyreRadius = 0.672;

    private static readonly double[] Axles = [3.40, 1.30, -2.30, -3.74];

    /// <summary>
    /// The KAMAZ-6560's 400 hp and 90 km/h on eight driven wheels. The bump travel is what the third
    /// axle has under its mudguard, swept in Blender.
    /// </summary>
    public static readonly LandingGearProfile Wheels = new(
        [.. from y in Axles
            from z in new[] { HalfTrack, -HalfTrack }
            select new GearWheel(new double3(HubHeight, y, z), TyreRadius, Steers: y > 0.0, Brakes: true, Driven: true)])
    {
        SpringHz = 2.0,
        DampingRatio = 0.5,
        DroopTravel = 0.12,
        BumpTravel = 0.06,
        Grip = 0.65,
        BrakeG = 0.5,
        MaxSteerDeg = 25.0,
        SteerRateDegPerSec = 30.0,
        SteerOverGrip = 0.55,
        DriveG = 0.45,
        PowerW = 294_000.0,
        TopSpeed = 25.0,
        ReverseTopSpeed = 4.0,
        Parks = true,
        WeightHeight = 1.4,
    };

    /// <summary>Under each leg's sleeve, on the ground, in the part's order.</summary>
    public static readonly double3[] Legs =
        [new(0.0, 0.30, 1.13), new(0.0, 0.30, -1.13), new(0.0, -4.72, 1.13), new(0.0, -4.72, -1.13)];

    /// <summary>A wheel's place and rotation: its travel, then rolled, steered, and turned to face out on the left.</summary>
    public static (double3 Position, doubleQuat Rotation) WheelPose(LandingGear gear, int wheel)
    {
        GearWheel w = gear.Profile.Wheels[wheel];
        doubleQuat steer = doubleQuat.CreateFromAxisAngle(new double3(1, 0, 0), gear.SteerAngleOf(wheel));
        doubleQuat roll = doubleQuat.CreateFromAxisAngle(new double3(0, 0, 1), gear.Spin[wheel]);
        // The mesh's outer face is on its -Z.
        doubleQuat side = w.Hub.Z > 0.0 ? doubleQuat.CreateFromAxisAngle(new double3(1, 0, 0), Math.PI) : doubleQuat.Identity;
        return (w.Hub + new double3(gear.Travel[wheel], 0.0, 0.0), steer * roll * side);
    }

    public static double3 LegPosition(int leg, double phase) => Legs[leg] + new double3(LegLift * phase, 0.0, 0.0);
}

/// <summary>The four levelling legs, which move together, on simulated time.</summary>
public sealed class LevellingLegs
{
    // Slower than this it is standing, m/s.
    private const double Standing = 0.15;

    /// <summary>0 on the ground, 1 stowed.</summary>
    public double Phase { get; private set; }

    public bool UpCommanded { get; private set; }

    /// <summary>On the ground and holding the truck, which then neither rolls nor steers.</summary>
    public bool Planted => !UpCommanded && Phase <= 0.0;

    /// <summary>Up and staying up, which is what it drives on; told to come down on the move, it brakes first.</summary>
    public bool Stowed => UpCommanded && Phase >= 1.0;

    public void Toggle() => UpCommanded = !UpCommanded;

    /// <param name="speed">Along the ground, m/s: a leg is not put down on ground going past.</param>
    public void Step(double dt, double speed)
    {
        if (!(dt > 0.0) || (!UpCommanded && Math.Abs(speed) > Standing)) return;
        Phase = Math.Clamp(Phase + (dt / PantsirRig.LegSeconds * (UpCommanded ? 1.0 : -1.0)), 0.0, 1.0);
    }
}
