namespace KSArmory;

/// <summary>
/// What a burst went off on or in, which decides what it leaves behind.
///
/// <para>Over land it lifts dirt into a brown column and burns the ground. On the sea it lifts
/// water — a white column, and nothing burned, because there is no ground to stain. Under the water
/// it raises no mushroom at all but a column or a dome of spray: <see cref="SeaBurst"/>.</para>
/// </summary>
public enum BurstSetting
{
    Land,
    WaterSurface,
    Underwater,
}

public static class BurstSettings
{
    /// <summary>
    /// How high a burst stood over whatever it was over, the ground or the sea on top of it (m),
    /// from heights against the mean sphere. Never below zero: a burst in the ground or the water is
    /// on it. An unreadable height field reads as the mean sphere.
    /// </summary>
    public static double HeightOver(double burstHeight, double terrainHeight, double seaLevel, bool hasSea)
    {
        if (!double.IsFinite(burstHeight)) return 0.0;

        double surface = double.IsFinite(terrainHeight) ? terrainHeight : 0.0;
        if (hasSea && double.IsFinite(seaLevel)) surface = Math.Max(surface, seaLevel);

        return Math.Max(burstHeight - surface, 0.0);
    }

    /// <summary>
    /// Which of the three, from heights against the mean sphere.
    ///
    /// <para><b>Anything unreadable is land</b>: a
    /// height field that will not answer should not be what turns a column white or makes it
    /// vanish.</para>
    ///
    /// <para>Underwater is past <paramref name="leastDepth"/> rather than any depth at all: a store
    /// stopped at the waterline sits exactly on it, and a ball just under breaks through at once.</para>
    /// </summary>
    public static BurstSetting Classify(double burstHeight, double terrainHeight, double seaLevel,
                                        bool hasSea, double leastDepth)
    {
        if (!hasSea || !double.IsFinite(terrainHeight) || !double.IsFinite(seaLevel)) return BurstSetting.Land;
        if (terrainHeight >= seaLevel) return BurstSetting.Land;
        if (!double.IsFinite(burstHeight)) return BurstSetting.Land;

        return burstHeight < seaLevel - Math.Max(leastDepth, 0.0)
                   ? BurstSetting.Underwater
                   : BurstSetting.WaterSurface;
    }
}
