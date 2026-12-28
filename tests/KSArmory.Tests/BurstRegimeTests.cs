using Xunit;

namespace KSArmory.Tests;

/// <summary>Each regime reproduces the threshold it replaces on Earth, and moves by what differs elsewhere.</summary>
public class BurstRegimeTests
{
    private static readonly BodyAir Earth = new(101_325, 1.225, 8_000, 167_000, 9.81, 6.371e6, BodyTraits.Default);

    private static readonly double[] Airs = [1.0, 0.13, 0.015, 0.0101, 0.01, 0.0099, 1e-3, 1e-4, 1e-5, 1e-6, 0.0];

    [Fact]
    public void OnEarthTheMushroomStandsWhereItAlwaysDid()
    {
        foreach (double air in Airs)
        {
            Assert.Equal(!MushroomCloud.IsThin(air), BurstRegime.StandsAsMushroom(new AmbientAir(air, air), 8_000));
        }
    }

    // The threshold is now the live one, so these are what the burst actually goes by.
    [Theory]
    [InlineData(8_000.0, 0.01)]
    [InlineData(11_100.0, 0.003744)]
    [InlineData(15_900.0, 0.001274)]
    [InlineData(4_000.0, 0.08)]
    [InlineData(0.0, 0.01)]
    [InlineData(double.NaN, 0.01)]
    public void TheMushroomCeilingFollowsTheBodysScaleHeight(double scaleHeight, double ratio)
        => Assert.Equal(ratio, MushroomCloud.ThinAirRatioFor(scaleHeight), 6);

    // Mars's air is 0.013 of Earth's at the ground and thins over 11.1 km, so a burst 5 km up sits in
    // 0.0076 -- a ball of debris by Earth's threshold and a mushroom by its own, which is what the march
    // drew for the whole of its first life.
    [Fact]
    public void MarsStandsAMushroomInAirEarthsOwnThresholdCallsThin()
    {
        Assert.True(MushroomCloud.IsThin(0.0076));
        Assert.False(MushroomCloud.IsThin(0.0076, 11_100.0));
        Assert.True(MushroomCloud.IsThin(0.0030, 11_100.0));
    }

    // A declared atmosphere height is not air: KSA gives Io, Triton and Pluto one, and a burst there has to
    // be drawn as the airless burst it is.
    [Theory]
    [InlineData(1.225, true)]
    [InlineData(0.02, true)]
    [InlineData(65.0, true)]
    [InlineData(1.0e-4, false)]
    [InlineData(7.9e-5, false)]
    [InlineData(7.3e-9, false)]
    public void AirTooThinToBearABurstIsVacuum(double density, bool bears)
    {
        BodyAir body = Earth with { SeaLevelDensity = density, SeaLevelPascals = density * 82_714.0 };

        Assert.Equal(bears, BurstRegime.AirBears(body));
        Assert.False(BurstRegime.AirBears(BodyAir.Airless(1.62, 1.737e6, BodyTraits.Default)));
    }

    [Fact]
    public void AShortScaleHeightStopsTheMushroomInThickerAir()
    {
        AmbientAir air = new(0.02, 0.02);
        Assert.True(BurstRegime.StandsAsMushroom(air, 8_000));
        Assert.False(BurstRegime.StandsAsMushroom(air, 4_000));
        Assert.True(BurstRegime.StandsAsMushroom(new AmbientAir(0.005, 0.005), 16_000));
    }

    [Fact]
    public void OnEarthXRaysEscapeWhereTheGlowAlwaysLit()
    {
        foreach (double altitude in new[] { 0.0, 50_000.0, 85_000.0, 92_000.0, 93_000.0, 100_000.0, 170_000.0 })
        {
            double air = Earth.AirAt(altitude).DensityRatio;
            Assert.Equal(XRayGlow.Lights(air), BurstRegime.XRaysEscape(Earth, altitude));
        }
    }

    [Fact]
    public void AnOpaqueAirHoldsTheXRaysHigher()
    {
        BodyAir opaque = Earth with { Traits = BodyTraits.Default with { XRayOpacity = 10.0 } };
        Assert.True(BurstRegime.XRaysEscape(Earth, 95_000));
        Assert.False(BurstRegime.XRaysEscape(opaque, 95_000));
        Assert.True(BurstRegime.Blasts(1e9, Earth.AirAt(90_000)));
        Assert.False(BurstRegime.Blasts(1e9, Earth.AirAt(200_000)));
    }

    [Fact]
    public void TheStratosphereIsTooDryToCondense()
    {
        BodyAir wet = Earth with { Wet = true };
        Assert.Equal(0.0, BurstRegime.Dryness(wet, 0.0));
        Assert.Equal(0.0, BurstRegime.Dryness(wet, 10_000.0));
        Assert.Equal(1.0, BurstRegime.Dryness(wet, 21_000.0));
        Assert.InRange(BurstRegime.Dryness(wet, 13_500.0), 0.1, 0.9);

        // A body that raises no condensation is dry at its surface too; its dust is another matter.
        Assert.Equal(1.0, BurstRegime.Dryness(Earth with { Wet = false }, 0.0));
    }
}
