using Brutal.Numerics;

namespace KSArmory;

/// <summary>Which way a folding fin's hinge pin lies.</summary>
public enum FinHinge
{
    /// <summary>Square to the body, so the blade folds back behind the round.</summary>
    Across,

    /// <summary>Along the body, so the blade folds round the case.</summary>
    Along,
}

/// <summary>
/// One set of fins that ride folded in the tube and swing out on their hinges once it lets go of them.
/// <b>Drawn only</b>, as instances of <see cref="Model"/>, so a launcher needs no subpart per blade.
///
/// <para>Every blade is modelled open, in the round's own frame (nose +X, centred on the body), at roll
/// zero, which is along +Y. <c>tools/model/foldfins.py</c> poses the folded set drawn on a seated round by
/// these same numbers.</para>
/// </summary>
public sealed class FoldingFin
{
    /// <summary>The <c>&lt;SubPart&gt;</c> template each blade is drawn as.</summary>
    public required string Model { get; init; }

    /// <summary>The part of the blade outboard of its crease, for one too wide to lie flat against the case.</summary>
    public string? OuterModel { get; init; }

    public int Count { get; init; } = 4;

    /// <summary>The first blade's roll about the body from +Y (deg).</summary>
    public double RollDeg { get; init; }

    public FinHinge Hinge { get; init; }

    /// <summary>The pin's station along the body from its centre (m). It moves nothing on a pin along the body.</summary>
    public double HingeStation { get; init; }

    /// <summary>How far the pin sits off the body axis (m).</summary>
    public required double HingeRadius { get; init; }

    /// <summary>How far a stowed blade is turned from open (deg): aft across the body, round it along.</summary>
    public required double StowedDeg { get; init; }

    /// <summary>How far off the body axis an open blade's crease lies (m).</summary>
    public double CreaseRadius { get; init; }

    /// <summary>How much further the outer part is turned about the crease while stowed (deg).</summary>
    public double OuterStowedDeg { get; init; }

    /// <summary>The aft end of a stowed blade, along the body from its centre (m): the last of it to leave the tube.</summary>
    public required double AftStation { get; init; }

    public required double OpenSeconds { get; init; }

    /// <summary>How far a round has travelled from its seat when the tube, whose mouth is at its nose, lets go.</summary>
    public double FreeAfterMetres(double bodyLength) => (0.5 * bodyLength) - AftStation;

    /// <summary>
    /// How far open, 0 to 1, this long after the tube let go: a wound spring's quarter swing, which starts from
    /// rest and is fastest into the stop.
    /// </summary>
    public double OpenFraction(double sinceFree)
    {
        if (!(sinceFree > 0.0)) return 0.0;
        return sinceFree >= OpenSeconds ? 1.0 : 1.0 - Math.Cos(0.5 * Math.PI * sinceFree / OpenSeconds);
    }

    public FittingPose Blade(int index, double open) => Rolled(index, Inner(open));

    public FittingPose Outer(int index, double open)
    {
        FittingPose inner = Inner(open);
        FittingPose crease = About(X, Folded(OuterStowedDeg, open), new double3(0.0, CreaseRadius, 0.0));
        return Rolled(index, new FittingPose(inner.Position + (inner.Rotation * crease.Position),
                                             inner.Rotation * crease.Rotation, double3.One));
    }

    private FittingPose Inner(double open)
        => About(Hinge == FinHinge.Across ? Z : X, Folded(StowedDeg, open), new double3(HingeStation, HingeRadius, 0.0));

    private static double Folded(double stowedDeg, double open)
        => double.DegreesToRadians(stowedDeg) * (1.0 - Math.Clamp(open, 0.0, 1.0));

    private static FittingPose About(double3 axis, double rad, double3 pin)
    {
        doubleQuat turn = doubleQuat.CreateFromAxisAngle(axis, rad);
        return new FittingPose(pin - (turn * pin), turn, double3.One);
    }

    private FittingPose Rolled(int index, FittingPose atZero)
    {
        doubleQuat roll = doubleQuat.CreateFromAxisAngle(
            X, double.DegreesToRadians(RollDeg) + (2.0 * Math.PI * index / Math.Max(1, Count)));
        return new FittingPose(roll * atZero.Position, roll * atZero.Rotation, atZero.Scale);
    }

    private static readonly double3 X = new(1, 0, 0), Z = new(0, 0, 1);
}

/// <summary>
/// When the tube let go of each of one round's fin sets, so each opens as its own aft end leaves: the forward
/// set of a long round is out while the after one is still held.
/// </summary>
public sealed class FinRelease(MunitionProfile munition)
{
    private readonly double[] _freeAt = [.. munition.FoldingFins.Select(_ => double.NaN)];
    private double _age, _travel;

    /// <summary>
    /// The round's age and its travel from its seat, once a frame. The instant the tube let go is found between
    /// two frames: at 50 m/s a frame is most of a metre, and a blade opens in two or three of them.
    /// </summary>
    public void Observe(double age, double travel)
    {
        if (!double.IsFinite(age) || !double.IsFinite(travel)) return;

        for (int i = 0; i < _freeAt.Length; i++)
        {
            double at = munition.FoldingFins[i].FreeAfterMetres(munition.BodyLength);
            if (!double.IsNaN(_freeAt[i]) || travel < at) continue;

            double along = travel > _travel ? Math.Clamp((at - _travel) / (travel - _travel), 0.0, 1.0) : 1.0;
            _freeAt[i] = _age + ((age - _age) * along);
        }

        _age = age;
        _travel = travel;
    }

    /// <summary>How far open a set is, 0 to 1, at the age last observed.</summary>
    public double Open(int set)
        => double.IsNaN(_freeAt[set]) ? 0.0 : munition.FoldingFins[set].OpenFraction(_age - _freeAt[set]);
}
