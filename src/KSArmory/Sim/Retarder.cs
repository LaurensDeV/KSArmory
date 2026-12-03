using Brutal.Numerics;

namespace KSArmory;

/// <summary>Where one drawn body of a round sits, in the round's mesh frame with the nose along +X.</summary>
public readonly record struct FittingPose(double3 Position, doubleQuat Rotation, double3 Scale);

/// <summary>
/// A tail that opens into an airbrake, as a Snakeye's does: blades hinged at their aft ends swing their
/// forward ends out, each held by a strut to a collar that slides aft along the tail tube and squeezes a
/// spring against the hub. <b>Drawn only</b>: what slows the store is <see cref="MunitionProfile.ChuteSinkMetresPerSecond"/>,
/// and both are driven by <see cref="MunitionProfile.ChuteOpenFraction"/>, so the blades are out while the drag is on.
///
/// <para>Every body is modelled at roll zero with the tail closed. A blade's mesh origin sits on the axis at
/// the hinge station, so it is turned about a hinge <see cref="HingeRadius"/> off its own origin; a strut's is
/// its foot pin, lying along +X; the collar's is its centre; the spring's is its forward end, running aft.</para>
/// </summary>
public sealed class Retarder
{
    public required string BladeMarker { get; init; }
    public string? StrutMarker { get; init; }
    public string? CollarMarker { get; init; }
    public string? SpringMarker { get; init; }

    public int Blades { get; init; } = 4;

    /// <summary>The hinge's station along the body from its centre (m), where every blade mesh's origin is.</summary>
    public required double HingeStation { get; init; }

    /// <summary>How far the hinge axis sits off the body axis (m), toward the blade.</summary>
    public required double HingeRadius { get; init; }

    public required double OpenDeg { get; init; }

    /// <summary>Where the strut pins to the blade, measured along the closed blade from its hinge (m).</summary>
    public double StrutAnchor { get; init; }

    public double StrutLength { get; init; }

    /// <summary>How far the strut's foot pin sits off the axis (m), on the collar and on the blade alike.</summary>
    public double FootRadius { get; init; }

    /// <summary>Half the collar's length (m): the spring bears on its aft face.</summary>
    public double CollarHalfLength { get; init; }

    /// <summary>The station the spring's aft end bears on (m), which does not move.</summary>
    public double SpringStop { get; init; }

    public bool HasLinkage => StrutLength > 0.0;

    /// <summary>The angle the blades stand at, at a fraction of fully open, eased so they snap rather than drift.</summary>
    public double BladeAngleRad(double open)
    {
        double t = Math.Clamp(open, 0.0, 1.0);
        return double.DegreesToRadians(OpenDeg) * (1.0 - ((1.0 - t) * (1.0 - t) * (1.0 - t)));
    }

    /// <summary>Blade <paramref name="index"/>'s roll about the body axis: the first lies along +Y.</summary>
    public double RollRad(int index) => 2.0 * Math.PI * index / Math.Max(1, Blades);

    public FittingPose Blade(int index, double open)
    {
        doubleQuat hinge = About(Z, BladeAngleRad(open));
        double3 pivot = new(HingeStation, HingeRadius, 0.0);
        return Rolled(index, new FittingPose(pivot - (hinge * new double3(0.0, HingeRadius, 0.0)), hinge, double3.One));
    }

    public FittingPose Strut(int index, double open)
    {
        Linkage(open, out double3 foot, out double3 pin);
        double3 d = pin - foot;
        return Rolled(index, new FittingPose(foot, About(Z, Math.Atan2(d.Y, d.X)), double3.One));
    }

    public FittingPose Collar(double open)
    {
        Linkage(open, out double3 foot, out _);
        return new FittingPose(new double3(foot.X, 0.0, 0.0), doubleQuat.Identity, double3.One);
    }

    /// <summary>The spring between the collar's aft face and its stop, scaled along X against its closed length.</summary>
    public FittingPose Spring(double open)
    {
        Linkage(0.0, out double3 closedFoot, out _);
        Linkage(open, out double3 foot, out _);
        double front = foot.X - CollarHalfLength;
        double closedLength = closedFoot.X - CollarHalfLength - SpringStop;
        double squeeze = closedLength > 1e-9 ? (front - SpringStop) / closedLength : 1.0;
        return new FittingPose(new double3(front, 0.0, 0.0), doubleQuat.Identity, new double3(squeeze, 1.0, 1.0));
    }

    /// <summary>
    /// The strut's two pins at roll zero: the one on the blade turns with it about the hinge, and the foot keeps
    /// the strut's length by sliding forward of it along the tube.
    /// </summary>
    public void Linkage(double open, out double3 foot, out double3 pin)
    {
        doubleQuat hinge = About(Z, BladeAngleRad(open));
        double3 pivot = new(HingeStation, HingeRadius, 0.0);
        pin = pivot + (hinge * new double3(StrutAnchor, FootRadius - HingeRadius, 0.0));
        double dy = pin.Y - FootRadius;
        foot = new double3(pin.X + Math.Sqrt(Math.Max((StrutLength * StrutLength) - (dy * dy), 0.0)), FootRadius, 0.0);
    }

    private FittingPose Rolled(int index, FittingPose atZero)
    {
        doubleQuat roll = About(X, RollRad(index));
        return new FittingPose(roll * atZero.Position, roll * atZero.Rotation, atZero.Scale);
    }

    private static readonly double3 X = new(1, 0, 0), Z = new(0, 0, 1);

    private static doubleQuat About(double3 axis, double rad) => doubleQuat.CreateFromAxisAngle(axis, rad);
}

/// <summary>
/// A fuze's arming vane: a small propeller on the nose that the airflow turns once the store is let go.
/// <b>Drawn only.</b> Its mesh is in the round's own frame, so the spin is about the body axis through the origin.
/// </summary>
public sealed class ArmingVane
{
    public required string Marker { get; init; }

    public required double RevsPerSecond { get; init; }

    /// <summary>Turns at full rate from release; on the rack it stands still.</summary>
    public FittingPose At(double sinceRelease)
    {
        double turned = sinceRelease > 0.0 && double.IsFinite(sinceRelease) ? sinceRelease * RevsPerSecond * 2.0 * Math.PI : 0.0;
        return new FittingPose(Vec.Zero, doubleQuat.CreateFromAxisAngle(new double3(1, 0, 0), turned % (2.0 * Math.PI)),
                               double3.One);
    }
}
