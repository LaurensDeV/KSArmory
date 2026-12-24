using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// Where one round of a cannon's spread goes: a turn off the barrel, normally distributed about it. Picked by the
/// round's number, so the same burst lands the same way twice.
/// </summary>
public static class GunDispersion
{
    // How many standard deviations hold eight rounds in ten: 1 - exp(-r²/2) = 0.8.
    private const double SigmasInTheCone = 1.7941225779941015;

    /// <summary>
    /// The direction round <paramref name="round"/> leaves in. <paramref name="coneRad"/> is the half-angle eight
    /// rounds in ten stay inside, as a gun's dispersion is published; zero leaves <paramref name="axis"/> alone.
    /// </summary>
    public static double3 Scatter(double3 axis, double coneRad, ulong gun, long round)
    {
        if (!(coneRad > 0.0) || !Vec.IsFinite(axis) || Vec.Len2(axis) <= 0.0) return axis;

        ulong first = Mix(Mix(gun) ^ (ulong)round);
        double off = coneRad / SigmasInTheCone * Math.Sqrt(-2.0 * Math.Log(1.0 - Uniform(first)));
        double about = Math.Tau * Uniform(Mix(first));

        double3 along = Vec.Unit(axis);
        double3 aside = Vec.AnyPerpendicular(along);
        double3 across = Vec.Cross(along, aside);
        return along * Math.Cos(off) + (aside * Math.Cos(about) + across * Math.Sin(about)) * Math.Sin(off);
    }

    private static double Uniform(ulong bits) => (bits >> 11) * (1.0 / (1UL << 53));

    // SplitMix64: neighbouring rounds have to come out unrelated.
    private static ulong Mix(ulong z)
    {
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
