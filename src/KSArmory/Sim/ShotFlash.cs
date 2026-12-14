namespace KSArmory;

/// <summary>
/// Whether a gun's muzzle flash is lit — **held across a burst only where the rounds come faster than
/// one flash lasts**, because a slow gun held lit through a burst reads as a muzzle burning for seconds.
/// </summary>
public static class ShotFlash
{
    /// <summary>How long one round's flash lasts, in simulated seconds.</summary>
    public const double Seconds = 0.12;

    public static bool Lit(bool burstUnderway, double secondsSinceShot, double roundIntervalSeconds)
        => secondsSinceShot < Seconds || (burstUnderway && roundIntervalSeconds <= Seconds);
}
