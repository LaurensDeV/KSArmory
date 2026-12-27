using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>What is drawn over a store the player is riding down.</summary>
[Collection("catalogue")]
public class FallViewTests
{
    private static readonly double3 Landing = new(6_371_000.0, 0, 0);

    private static MunitionProfile Store(GuidanceMode guidance = GuidanceMode.None, bool lands = true, float boost = 0f)
        => new() { Name = "FALLVIEW", DisplayName = "store", Guidance = guidance, HitsTerrain = lands, BoostSeconds = boost };

    private static TailKitReach Reach(double metres) => new(TailKitHold.Known, 20.0, Landing, metres);

    private static double3 Off(double metres) => Landing + new double3(0, metres, 0);

    [Fact]
    public void ItIsForAStoreLetGoToFall()
    {
        Assert.True(FallView.Applies(Store(), tube: 1));
        Assert.True(FallView.Applies(Store(GuidanceMode.Inertial), tube: 1));
    }

    [Fact]
    public void AShellARocketAndAMissileKeepTheirBrackets()
    {
        Assert.False(FallView.Applies(Store(), tube: -1));
        Assert.False(FallView.Applies(Store(boost: 1.1f), tube: 1));
        Assert.False(FallView.Applies(Store(GuidanceMode.Seeker), tube: 1));
        Assert.False(FallView.Applies(Store(lands: false), tube: 1));
    }

    [Fact]
    public void EveryShippedBombIsOne()
    {
        string[] shipped = [.. Catalogue.Munitions.Where(m => FallView.Applies(m, tube: 1)).Select(m => m.Name)];

        foreach (MunitionProfile store in Catalogue.Munitions.Where(m => m.SteersItsFall)) Assert.Contains(store.Name, shipped);
    }

    [Fact]
    public void TheLastOfTheFallIsLeftClear()
    {
        Assert.True(FallView.Shows(18.0));
        Assert.True(FallView.Shows(FallView.ClearSeconds + 0.1));
        Assert.False(FallView.Shows(FallView.ClearSeconds));
        Assert.False(FallView.Shows(-0.3));
    }

    [Fact]
    public void AnUnknownTimeDoesNotHideTheLanding() => Assert.True(FallView.Shows(double.NaN));

    [Fact]
    public void AMarkInsideTheReachIsNotMissed() => Assert.False(FallView.Misses(Reach(500.0), Off(499.0), 40.0));

    [Fact]
    public void NeitherIsOneTheChargeStillReaches()
    {
        Assert.False(FallView.Misses(Reach(500.0), Off(539.0), 40.0));
        Assert.True(FallView.Misses(Reach(500.0), Off(541.0), 40.0));
    }

    [Fact]
    public void AReachNobodyCouldFlyMissesNothing()
        => Assert.False(FallView.Misses(new TailKitReach(TailKitHold.Unreadable, 0.0, Vec.Zero, 0.0), Off(9000.0), 40.0));

    [Fact]
    public void AMarkOnTheGroundIsOnePlaceHoweverFarThePlanetHasMoved()
    {
        object body = new();
        double3 anchor = new(10.0, 20.0, 30.0);
        Aimpoint clicked = Aimpoint.OnGround(body, anchor, Landing, Vec.Zero);
        Aimpoint aFrameOn = Aimpoint.OnGround(body, anchor, Landing + new double3(500.0, 0, 0), Vec.Zero);

        Assert.True(FallView.SamePlace(clicked, aFrameOn));
        Assert.False(FallView.SamePlace(clicked, Aimpoint.OnGround(body, anchor + new double3(5.0, 0, 0), Landing, Vec.Zero)));
        Assert.False(FallView.SamePlace(clicked, Aimpoint.OnGround(new object(), anchor, Landing, Vec.Zero)));
    }

    [Fact]
    public void NoMarkIsNoPlace() => Assert.False(FallView.SamePlace(Aimpoint.Nothing, Aimpoint.Nothing));

    [Theory]
    [InlineData(18.4, "18 s")]
    [InlineData(99.4, "99 s")]
    [InlineData(99.6, "1:40")]
    [InlineData(125.0, "2:05")]
    [InlineData(double.NaN, "")]
    public void TheCountdownReads(double seconds, string said) => Assert.Equal(said, FallView.Countdown(seconds));
}
