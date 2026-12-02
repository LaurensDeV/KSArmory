using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// A control surface turning about its hinge line. A positive angle puts the far edge down, or for
/// an upright surface to the left (+Z); the mesh is exported recentred on <see cref="Hinge"/>.
/// </summary>
public readonly record struct HingedSurface(string Key, double3 Hinge, double3 Axis, double MinDeg, double MaxDeg)
{
    public doubleQuat Rotation(double deg)
        => doubleQuat.CreateFromAxisAngle(Axis, Math.Clamp(deg, MinDeg, MaxDeg) * Math.PI / 180.0);
}

/// <summary>Where a body's pivot is and how it has turned from its rest pose, in part space.</summary>
public readonly record struct GearPose(double X, double Y, double Z, double W, double Qx, double Qy, double Qz)
{
    public double3 Position => new(X, Y, Z);

    public doubleQuat Rotation => new(Qx, Qy, Qz, W);
}

/// <summary>One body's travel through the gear's sequence, sampled evenly from down to up.</summary>
public sealed record GearTrack(string Key, GearPose[] Poses)
{
    /// <summary>The pose at <paramref name="phase"/>: 0 down and locked, 1 up with the doors shut.</summary>
    public (double3 Position, doubleQuat Rotation) At(double phase)
    {
        double f = Math.Clamp(phase, 0.0, 1.0) * (Poses.Length - 1);
        int i = Math.Min((int)f, Poses.Length - 2);
        double t = f - i;
        GearPose a = Poses[i], b = Poses[i + 1];
        double3 position = a.Position + (b.Position - a.Position) * t;
        return (position, doubleQuat.Slerp(a.Rotation, b.Rotation, t));
    }
}
