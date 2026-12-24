using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// The turret's traverse and elevation drives: where it is pointing, where it has been told to point, and how
/// fast it is allowed to get there.
///
/// <para>Angles are radians about the part's X axis, which is the vehicle's up. Zero points
/// along +Y, the direction the vehicle drives and the way the tracking array faces at rest.</para>
/// </summary>
public sealed class Turret
{
    /// <summary>Where the turret is actually pointing. Wrapped to (-pi, pi].</summary>
    public double BearingRad { get; private set; }

    /// <summary>Where it has been told to point, or null if it has no order.</summary>
    public double? CommandRad { get; private set; }

    /// <summary>How far above the horizon the pods are pitched.</summary>
    public double ElevationRad { get; private set; } = DefaultRestElevation;

    /// <summary>Elevation it has been told to hold, or null if it has no order.</summary>
    public double? CommandElevationRad { get; private set; }

    /// <summary>
    /// Elevation this launcher sits at with nothing to look at — its own modelled pose, so a
    /// refused elevation write leaves the vehicle looking right. Set from the profile.
    /// </summary>
    public double RestElevationRad { get; set; } = DefaultRestElevation;

    /// <summary>Rest pose of a launcher that has not been configured from a profile.</summary>
    public const double DefaultRestElevation = 0.9599; // 55 degrees

    /// <summary>
    /// Travel limits on the elevation drive, set from the profile. The default floor is level: a
    /// launcher that defends the sky above itself does not depress past horizontal, and a mount
    /// that does says so in its profile.
    /// </summary>
    public double MinElevationRad { get; set; }
    public double MaxElevationRad { get; set; } = double.DegreesToRadians(82);

    /// <summary>
    /// Depression limit over the vehicle's own bodywork, and how wide that arc is. Not a flat limit:
    /// off the beam the pods may come down to level, the shot against a horizon skimmer.
    /// </summary>
    public double ForwardMinElevationRad { get; set; } = double.DegreesToRadians(15);
    public double ForwardArcRad { get; set; } = double.DegreesToRadians(80);

    /// <summary>
    /// How far off the bow the floor stays at full height before easing away. The bodywork does
    /// not taper, so the ease belongs outside it, not across it.
    /// </summary>
    public double ForwardPlateauRad { get; set; } = double.DegreesToRadians(62);

    /// <summary>How far either side of forward the traverse may go; pi or more is unlimited.</summary>
    public double TraverseLimitRad { get; set; } = Math.PI;

    /// <summary>
    /// Where the craft this mount is on leaves its gun room to point. Once set, it replaces
    /// <see cref="TraverseLimitRad"/> and narrows the elevation at each bearing.
    /// </summary>
    public TravelMap? Map { get; set; }

    /// <summary>The arc the traverse may cover, <c>Lo &lt;= 0 &lt;= Hi</c>, or null for a whole turn.</summary>
    public (double Lo, double Hi)? Arc
        => Map is { } map ? map.Arc
         : TraverseLimitRad < Math.PI ? (-TraverseLimitRad, TraverseLimitRad)
         : null;

    // A bearing in the arc's own unwrapped coordinate, [Lo, Lo + 2pi): past Hi is the gap.
    private static double Unwrapped(double bearingRad, double lo) => lo + TravelMap.Mod(bearingRad - lo, Math.Tau);

    private double ClampBearing(double bearingRad)
    {
        if (Arc is not (double lo, double hi)) return bearingRad;

        double u = Unwrapped(bearingRad, lo);
        if (u <= hi) return WrapPi(u);
        return WrapPi(u - hi < lo + Math.Tau - u ? hi : lo);
    }

    /// <summary>Lowest elevation the pods may take at a given bearing: flat across the sector the
    /// bodywork occupies, then easing so traversing out of it lowers them rather than dropping
    /// them.</summary>
    public double DepressionFloorAt(double bearingRad)
    {
        double offAxis = Math.Abs(WrapPi(bearingRad));
        if (offAxis >= ForwardArcRad || ForwardArcRad <= 0.0) return MinElevationRad;
        if (offAxis <= ForwardPlateauRad) return Math.Max(MinElevationRad, ForwardMinElevationRad);

        // Between this launcher's two floors, not toward level: for a mount that depresses below
        // level, easing toward zero steps the floor back down at the arc edge, unrate-limited.
        double t = (offAxis - ForwardPlateauRad) / (ForwardArcRad - ForwardPlateauRad);
        double eased = MinElevationRad + (ForwardMinElevationRad - MinElevationRad) * (1.0 - t * t);

        return Math.Max(MinElevationRad, eased);
    }

    /// <summary>Angle still to cover in traverse, signed. Zero when there is no command.</summary>
    public double ErrorRad => CommandRad is { } command ? WrapPi(command - BearingRad) : 0.0;

    /// <summary>Angle still to cover in elevation, signed.</summary>
    public double ElevationErrorRad
        => CommandElevationRad is { } command ? command - ElevationRad : 0.0;

    /// <summary>How far either axis may be from its order and still count as on target (rad).</summary>
    public const double OnTargetToleranceRad = 0.05;

    /// <summary>True once *both* axes are within a few degrees of their order.</summary>
    public bool OnTarget => CommandRad is not null
                            && Math.Abs(ErrorRad) < OnTargetToleranceRad
                            && Math.Abs(ElevationErrorRad) < OnTargetToleranceRad;

    /// <summary>
    /// Unbroken seconds spent on target. Fire control waits on this rather than on
    /// <see cref="OnTarget"/> alone, so a round is never released during the instant the
    /// launcher happens to sweep across the aim point on its way somewhere else.
    /// </summary>
    public double SecondsOnTarget { get; private set; }

    /// <summary>True once the launcher has been steady on the aim point for long enough.</summary>
    public bool IsLaid(double settleSeconds) => OnTarget && SecondsOnTarget >= settleSeconds;

    /// <summary>
    /// Bearing that points the turret along <paramref name="directionPartFrame"/>.
    ///
    /// Rotating by <c>a</c> about +X carries +Y to <c>(0, cos a, sin a)</c>, so the bearing of a
    /// direction is just the angle of its (Y, Z) components. The X component — how far above or
    /// below the horizon the target sits — is deliberately dropped: that is
    /// <see cref="ElevationTo"/>'s.
    /// </summary>
    public static double BearingTo(double3 directionPartFrame)
        => Math.Atan2(directionPartFrame.Z, directionPartFrame.Y);

    /// <summary>
    /// Elevation that points the pods at a direction: its angle above the plane the turret
    /// traverses in. X is up, so that is X against the length of the (Y, Z) part.
    /// </summary>
    public static double ElevationTo(double3 directionPartFrame)
        => Math.Atan2(directionPartFrame.X,
                      Math.Sqrt(directionPartFrame.Y * directionPartFrame.Y
                                + directionPartFrame.Z * directionPartFrame.Z));

    /// <summary>Orders the launcher onto a direction given in the part's own frame.</summary>
    public void Track(double3 directionPartFrame)
    {
        if (!Vec.IsFinite(directionPartFrame)) return;
        if (Vec.Len2(directionPartFrame) < 1e-12) return;

        double bearing = BearingTo(directionPartFrame);
        double elevation = ElevationTo(directionPartFrame);
        CommandRad = ClampBearing(bearing);
        CommandElevationRad = ClampElevation(elevation, CommandRad.Value);

        // A command the travel cannot meet is held at the edge without a word: this is the word.
        CommandClamped = Math.Abs(WrapPi(bearing - CommandRad.Value)) > OnTargetToleranceRad
                         || Math.Abs(elevation - CommandElevationRad.Value) > OnTargetToleranceRad;
    }

    /// <summary>Whether the last <see cref="Track"/> asked for a direction outside the travel.</summary>
    public bool CommandClamped { get; private set; }

    /// <summary>Orders both axes directly, bypassing the radar: the manual and spin modes.</summary>
    public void Point(double bearingRad, double? elevationRad = null)
    {
        CommandClamped = false;
        if (double.IsFinite(bearingRad)) CommandRad = ClampBearing(WrapPi(bearingRad));
        if (elevationRad is { } elevation && double.IsFinite(elevation))
        {
            CommandElevationRad = ClampElevation(elevation, CommandRad ?? BearingRad);
        }
    }

    /// <summary>Sends the launcher back to rest: facing forward, pods at their modelled pose.</summary>
    public void Stow() => Stow(RestElevationRad);

    /// <summary>
    /// Puts the elevation at <paramref name="restElevationRad"/> the first time a launcher is
    /// configured onto this drive, and never after.
    ///
    /// <para>The first frame writes wherever the drive thinks it is, so a drive left at
    /// <see cref="DefaultRestElevation"/> jumps a barrel modelled level up to 55° and slews it home.
    /// Only once, because a drive that has moved is somewhere real.</para>
    /// </summary>
    public void SeatElevation(double restElevationRad)
    {
        if (_seated || !double.IsFinite(restElevationRad)) return;

        ElevationRad = restElevationRad;
        _seated = true;
    }

    private bool _seated;

    /// <summary>Stows to a given elevation rather than this launcher's own rest pose.</summary>
    public void Stow(double restElevationRad)
    {
        CommandClamped = false;
        CommandRad = 0.0;
        CommandElevationRad = ClampElevation(restElevationRad, 0.0);
    }

    /// <summary>
    /// Faces forward and level for the road, asked again every frame it is wanted. Under the forward floor,
    /// which over the bow is margin for firing and not the bodywork.
    /// </summary>
    public void StowForTravel()
    {
        CommandClamped = false;
        CommandRad = 0.0;
        CommandElevationRad = BareFloorAt(0.0);
        _travelling = true;
    }

    private bool _travelling, _underForwardFloor;

    private double BareFloorAt(double bearingRad) =>
        Map is { } map ? Math.Max(MinElevationRad, map.BandAt(bearingRad).Floor) : MinElevationRad;

    /// <summary>Drops the order and leaves the launcher where it is.</summary>
    public void Hold()
    {
        CommandClamped = false;
        CommandRad = null;
        CommandElevationRad = null;
    }

    private double ClampElevation(double elevation, double atBearingRad)
    {
        if (!double.IsFinite(elevation)) return ElevationRad;
        (double floor, double ceiling) = ElevationBandAt(atBearingRad);
        return Math.Clamp(elevation, floor, ceiling);
    }

    /// <summary>The elevation the drive may take at a bearing: the profile's travel and the map's.</summary>
    public (double Floor, double Ceiling) ElevationBandAt(double bearingRad)
    {
        double floor = DepressionFloorAt(bearingRad), ceiling = MaxElevationRad;
        if (Map is { } map)
        {
            (double mapFloor, double mapCeiling) = map.BandAt(bearingRad);
            floor = Math.Max(floor, mapFloor);
            ceiling = Math.Min(ceiling, mapCeiling);
        }
        return (floor, Math.Max(floor, ceiling));
    }

    /// <summary>
    /// Advances the drive, the short way round unless the arc forbids it, and never faster than
    /// <paramref name="slewRateRadPerSec"/>.
    /// </summary>
    public void Update(double dt, double slewRateRadPerSec, double elevationRateRadPerSec)
    {
        if (!(dt > 0.0)) return;

        if (CommandRad is { } command && slewRateRadPerSec > 0.0)
        {
            // A limited traverse steps without wrapping, so it never takes the short way through
            // the arc behind it.
            double step = slewRateRadPerSec * dt;
            BearingRad = Arc is (double lo, double hi)
                ? StepWithinArc(BearingRad, ClampBearing(command), step, lo, hi)
                : StepToward(BearingRad, command, step);
        }

        if (CommandElevationRad is { } elevation && elevationRateRadPerSec > 0.0)
        {
            // Not wrapped: elevation is an arc, and wrapping takes the "short way" through the deck.
            double step = elevationRateRadPerSec * dt;
            double error = elevation - ElevationRad;
            ElevationRad += Math.Abs(error) <= step ? error : Math.Sign(error) * step;
        }

        // Against where the turret is, not where it was told to go, so traversing into the forward
        // arc lifts the pods on the way round rather than on arrival.
        (double floorNow, double ceilingNow) = ElevationBandAt(BearingRad);

        // Off the road it rises through the floor at the drive's own rate, not in one frame.
        if (_travelling) _underForwardFloor = true;
        else if (ElevationRad >= floorNow) _underForwardFloor = false;
        if (_underForwardFloor) floorNow = BareFloorAt(BearingRad);
        _travelling = false;

        ElevationRad = Math.Clamp(ElevationRad, floorNow, ceilingNow);

        SecondsOnTarget = OnTarget ? SecondsOnTarget + dt : 0.0;
    }

    // Inside the arc a plain clamped move. A mount the arc arrived around while it stood in the gap
    // leaves by the nearer end, rather than jumping to it.
    private static double StepWithinArc(double from, double to, double maxStep, double lo, double hi)
    {
        double u = Unwrapped(from, lo);
        if (u > hi) return StepToward(from, WrapPi(u - hi < lo + Math.Tau - u ? hi : lo), maxStep);

        double target = Unwrapped(to, lo);
        return WrapPi(u + Math.Clamp(target - u, -maxStep, maxStep));
    }

    /// <summary>Moves <paramref name="from"/> toward <paramref name="to"/> the short way, by at
    /// most <paramref name="maxStep"/>.</summary>
    public static double StepToward(double from, double to, double maxStep)
    {
        double error = WrapPi(to - from);
        if (Math.Abs(error) <= maxStep) return WrapPi(to);
        return WrapPi(from + Math.Sign(error) * maxStep);
    }

    /// <summary>A search array turned on by at most <paramref name="step"/>, stopping with a face forward.</summary>
    public static double TurnOnToAFace(double spinRad, int faces, double step)
    {
        double between = Math.Tau / Math.Max(faces, 1);
        double left = between - TravelMap.Mod(spinRad, between);
        return left > between - 1e-9 ? spinRad : WrapPi(spinRad + Math.Min(left, step));
    }

    /// <summary>Folds an angle into (-pi, pi].</summary>
    public static double WrapPi(double angle)
    {
        if (!double.IsFinite(angle)) return 0.0;

        angle %= Math.Tau;
        if (angle > Math.PI) angle -= Math.Tau;
        else if (angle <= -Math.PI) angle += Math.Tau;
        return angle;
    }

    /// <summary>
    /// Restarts the settle for a new order. A gun within <see cref="OnTargetToleranceRad"/> of the old
    /// one is not laid on the new: 2.9 degrees is a bolt fired level, a kilometre short of 3 km.
    /// </summary>
    public void Reorder() => SecondsOnTarget = 0.0;

    /// <summary>Forgets everything.</summary>
    public void Reset()
    {
        BearingRad = 0.0;
        ElevationRad = RestElevationRad;
        Map = null;
        CommandRad = null;
        CommandElevationRad = null;
        CommandClamped = false;
        SecondsOnTarget = 0.0;
        _travelling = _underForwardFloor = false;
    }
}
