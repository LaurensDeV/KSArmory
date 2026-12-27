using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// How a store held over a station is turned so KSA's editor takes it. The editor joins two nodes only
/// where they face each other, and a store as it is picked up has its node facing down, as a station
/// under a wing does. Which way up it then hangs is the nodes' doing and not this.
/// </summary>
public static class StationFit
{
    /// <summary>The editor's own reach from a node to the one it snaps to, in pixels.</summary>
    public const double ReachPixels = 50.0;

    public static bool IsOver(double pixelsApart) => pixelsApart <= ReachPixels;

    public static bool Refused(double3 nodeFacing, double3 stationFacing) => double3.Dot(nodeFacing, stationFacing) > 0.0;

    /// <summary>
    /// Where a node lies from the store's origin once the store is turned. A node off the nose line moves as
    /// the store turns, so reach is judged from both places, or the store would turn back and forth each frame.
    /// </summary>
    public static double3 TurnedOffset(double3 offset, double3 nose) => nose * (2.0 * double3.Dot(offset, nose)) - offset;

    /// <summary>Half a turn about the store's own nose, +Y in part space.</summary>
    public static doubleQuat Turned(doubleQuat attitude)
        => attitude * doubleQuat.CreateFromAxisAngle(double3.UnitY, Math.PI);
}
