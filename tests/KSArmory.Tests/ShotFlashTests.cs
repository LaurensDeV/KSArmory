using Xunit;

namespace KSArmory.Tests;

public class ShotFlashTests
{
    [Fact]
    public void ASlowGunIsDarkBetweenRoundsOfOneBurst()
        => Assert.False(ShotFlash.Lit(burstUnderway: true, secondsSinceShot: 0.3, roundIntervalSeconds: 60.0 / 90.0));

    [Fact]
    public void ASlowGunFlashesForEachRound()
        => Assert.True(ShotFlash.Lit(burstUnderway: true, secondsSinceShot: 0.05, roundIntervalSeconds: 60.0 / 40.0));

    [Fact]
    public void ARotaryCannonStaysLitThroughItsBurst()
        => Assert.True(ShotFlash.Lit(burstUnderway: true, secondsSinceShot: 0.5, roundIntervalSeconds: 60.0 / 4500.0));

    [Fact]
    public void AnyGunGoesDarkOnceTheBurstAndTheLastFlashAreOver()
        => Assert.False(ShotFlash.Lit(burstUnderway: false, secondsSinceShot: 0.5, roundIntervalSeconds: 60.0 / 4500.0));
}
