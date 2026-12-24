namespace KSArmory.Tests;

internal static class GunFeeds
{
    /// <summary>One belt of that many rounds.</summary>
    public static void Fill(this GunChannel channel, int rounds)
        => channel.Fill(new GunProfile { Label = "test", Munition = "30MM", Ammo = rounds });
}
