using Brutal.Numerics;
using KSArmory;
using Xunit;

namespace KSArmory.Tests;

/// <summary>A store fused for a depth goes through the waterline and off under it, or on the bottom.</summary>
public class DepthFuseTests
{
    private const double SeaRadius = 6_371_000.0;
    private const double WaterRatio = 1025.0 / Medium.ReferenceDensityKgPerM3;

    private sealed class Sea(double depth) : IGroundTest
    {
        public bool TryGround(double3 positionEcl, out double3 centreEcl, out double surfaceRadius)
        {
            centreEcl = Vec.Zero;
            surfaceRadius = SeaRadius;
            return true;
        }

        public bool TrySeabed(double3 positionEcl, out double seabedRadius)
        {
            seabedRadius = SeaRadius - depth;
            return depth > 0.0;
        }
    }

    private static MunitionProfile Store(float depth, float chute = 0f) => new()
    {
        Name = "DEPTH",
        DisplayName = "depth bomb",
        Guidance = GuidanceMode.None,
        MaxFlightSeconds = 900f,
        DragK = 1.25e-4f,
        NeutralDensityRatio = 1090f,
        FuseRadius = 0f,
        FuseArmSeconds = 2f,
        ChargeKg = 1f,
        HitsTerrain = true,
        BurstDepthMetres = depth,
        ChuteSinkMetresPerSecond = chute,
    };

    private static double DensityAt(double3 at) => Vec.Len(at) < SeaRadius ? WaterRatio : 1.0;

    private static Slug Dropped(MunitionProfile munition, double water, double dt = 1.0 / 60.0)
    {
        double3 start = new(SeaRadius + 1500.0, 0, 0);
        Slug store = new(start, new double3(0, 200, 0), null, 1, start, Vec.Zero)
        {
            Munition = munition,
            Ground = new Sea(water),
            AirDensityAt = (at, _) => DensityAt(at),
        };

        for (int i = 0; i < 200_000 && store.State == RoundState.Flying; i++)
        {
            double3 gravity = Vec.Unit(-store.PositionEcl) * Medium.StandardGravity;
            store.Update(dt, null, gravity, Vec.Zero, Vec.Zero, munition);
        }

        return store;
    }

    private static double Depth(Slug store) => SeaRadius - Vec.Len(store.PositionEcl);

    [Theory]
    [InlineData(1.0 / 60.0)]
    [InlineData(0.05)]
    [InlineData(0.32)]
    public void ItSinksToItsDepthAndGoesOffThere(double dt)
    {
        Slug store = Dropped(Store(30f), water: 200.0, dt);

        Assert.Equal(RoundState.Detonated, store.State);
        Assert.Equal(30.0, Depth(store), 1);
        Assert.Equal(30.0, store.DepthMetres, 6);
    }

    [Fact]
    public void TheBottomSetsItOffWhereItComesFirst()
    {
        Slug store = Dropped(Store(30f), water: 12.0);

        Assert.Equal(12.0, Depth(store), 1);
        Assert.Equal(12.0, store.DepthMetres, 6);
    }

    [Fact]
    public void WithNoDepthSetItStopsAtTheWaterline()
    {
        Slug store = Dropped(Store(0f), water: 200.0);

        Assert.Equal(0.0, Depth(store), 1);
        Assert.Equal(0.0, store.DepthMetres);
    }

    [Fact]
    public void OnLandADepthChangesNothing()
    {
        Slug store = Dropped(Store(30f), water: 0.0);

        Assert.True(store.HitGround);
        Assert.Equal(0.0, Depth(store), 1);
        Assert.Equal(0.0, store.DepthMetres);
    }

    [Fact]
    public void ADeepOneSettlesToASinkRateRatherThanDivingOrFloating()
    {
        Slug store = Dropped(Store(300f), water: 1000.0);

        Assert.Equal(300.0, Depth(store), 1);
        Assert.InRange(Vec.Len(store.VelocityEcl), 3.0, 7.0);
    }

    [Fact]
    public void AParachuteDoesNotHoldItAtTheSurface()
    {
        Slug store = Dropped(Store(60f, chute: 18f), water: 200.0);

        Assert.Equal(60.0, Depth(store), 1);
        Assert.InRange(Vec.Len(store.VelocityEcl), 3.0, 7.0);
    }
}
