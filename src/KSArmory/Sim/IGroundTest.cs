using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// Where the ground is under a round.
///
/// <para>Answered as a <b>centre and a surface radius</b> rather than as an altitude, and that is
/// the point of the shape: a round samples it once a frame and then knows its own height above the
/// ground at every sub-step for the cost of a subtraction. An altitude would have to be re-read
/// per sub-step to mean anything, and a terrain sample is the expensive call here.</para>
///
/// <para>The approximation it buys is that the surface under the round is treated as a sphere of
/// that radius for the frame. For a bomb falling a few metres of ground track in one frame that is
/// exact except across a cliff edge, and a cliff is where the engine's own height query is
/// discontinuous anyway.</para>
///
/// <para><b>A reentry vehicle is not that round.</b> It covers 40-90 m of ground in each of its last
/// frames, so on a slope the sphere is the height of ground it has already left — and flown, that
/// error times <c>cot(gamma)</c> is the whole of its walk from the release probe
/// (<c>docs/ACCURACY-PLAN.md</c> 3cr). So a released warhead asks again under every sub-step near
/// the surface — <see cref="Slug.ResampleGroundNearImpact"/> — which flown took its walk to 0.30x.</para>
///
/// <para>Unlike <see cref="IHullTest"/> this takes an absolute position — and that does <b>not</b>
/// make it epoch-free. An implementation has to turn the position into a direction against a body,
/// and the body it names is sampled at the frame's end while the round is part-way through the
/// frame. So there are two epochs to mismatch after all, and both of the body's motions leak: its
/// travel, which <see cref="Slug.GroundCentreDriftAt"/> removes, and its <em>spin</em>, which turns
/// the ground under the query and which only <see cref="Slug.GroundQueryAtOwnEpoch"/> removes.</para>
///
/// <para>The correction stays on the asking side for the same reason the others do: this interface
/// has no time argument, and the sight and the camera ask it from places that have no frame phase.
/// </para>
/// </summary>
internal interface IGroundTest
{
    /// <param name="positionEcl">Where the round is now.</param>
    /// <param name="centreEcl">Centre of the body beneath it.</param>
    /// <param name="surfaceRadius">Distance from that centre to the ground under the round.</param>
    bool TryGround(double3 positionEcl, out double3 centreEcl, out double surfaceRadius);

    /// <summary>
    /// The bottom, where the surface <see cref="TryGround"/> answers with is a sea's. False on land, and
    /// from anything that knows of no water: a store fused for a depth then stops at the surface.
    /// </summary>
    bool TrySeabed(double3 positionEcl, out double seabedRadius)
    {
        seabedRadius = double.NaN;
        return false;
    }
}

/// <summary>The surface a falling round actually meets, which over sea is the sea.</summary>
internal static class GroundSurface
{
    /// <summary>
    /// The higher of the terrain and the waterline, both as heights above the body's mean radius.
    ///
    /// <para>A height field answers with terrain and nothing else, so under an ocean it reports the
    /// <em>seabed</em>. A round fused on contact then falls straight through the waterline and
    /// bursts on the bottom — which is a detonation nobody sees, and reads in play as a warhead
    /// that simply failed.</para>
    ///
    /// <para>Over land the terrain is above the waterline and wins, so nothing about dry ground
    /// changes. Bodies with no sea pass <paramref name="hasSea"/> false and are untouched.</para>
    /// </summary>
    public static double Height(double terrainHeight, double seaLevel, bool hasSea)
    {
        if (!double.IsFinite(terrainHeight)) return terrainHeight;
        if (!hasSea || !double.IsFinite(seaLevel)) return terrainHeight;

        return seaLevel > terrainHeight ? seaLevel : terrainHeight;
    }
}
