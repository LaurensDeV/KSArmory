using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// What is worth drawing over a store the player is riding down: where it lands, how long it has, and
/// nothing at all once it is about to arrive.
/// </summary>
internal static class FallView
{
    /// <summary>The last of the fall, drawn clear so nothing covers the burst.</summary>
    public const double ClearSeconds = 2.0;

    /// <summary>Under this many pixels a ring is a dot, so brackets stand in for it.</summary>
    public const double SmallestRingPixels = 14.0;

    /// <summary>
    /// Whether a round is a store let go to fall. A shell and a rocket land too, but are ridden at
    /// whatever they were fired at.
    /// </summary>
    public static bool Applies(MunitionProfile munition, int tube)
    {
        ArgumentNullException.ThrowIfNull(munition);
        return tube > 0 && munition.HitsTerrain && !munition.Powered && munition.TotalBoostSeconds <= 0f;
    }

    /// <summary>An unknown time shows: the countdown is missing, not the bomb.</summary>
    public static bool Shows(double secondsToGo) => !(secondsToGo <= ClearSeconds);

    /// <summary>
    /// Whether the mark is lost: past the fins' reach by more than the charge makes up. The reach is a
    /// floor and up to a solve old, so a mark on its edge is not called a miss.
    /// </summary>
    public static bool Misses(in TailKitReach reach, double3 aimEcl, double lethalMetres)
        => reach.Known && reach.ShortfallFrom(aimEcl) > Math.Max(lethalMetres, 0.0);

    /// <summary>
    /// Whether two aimpoints name one place, whatever instant each was sampled at. On the ground that is
    /// the anchor, since the ecliptic positions are a frame of the planet's motion apart.
    /// </summary>
    public static bool SamePlace(in Aimpoint a, in Aimpoint b)
        => a.Kind == b.Kind && a.Kind switch
        {
            AimpointKind.None => false,
            AimpointKind.Ground => ReferenceEquals(a.Handle, b.Handle) && Vec.Len(a.Anchor - b.Anchor) < 1.0,
            AimpointKind.Point => Vec.Len(a.PositionEcl - b.PositionEcl) < 1.0,
            _ => ReferenceEquals(a.Handle, b.Handle),
        };

    public static string Countdown(double secondsToGo)
        => !double.IsFinite(secondsToGo) ? string.Empty
         : secondsToGo < 99.5 ? $"{secondsToGo:F0} s"
         : $"{(int)Math.Round(secondsToGo) / 60}:{(int)Math.Round(secondsToGo) % 60:00}";
}
