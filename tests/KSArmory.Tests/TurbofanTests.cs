using Xunit;

namespace KSArmory.Tests;

public class TurbofanTests
{
    private static readonly TurbofanSpec F100 = F16Rig.Engine;

    [Fact]
    public void FullAfterburnerAtSeaLevelIsTheRating()
    {
        (double thrust, double fuel) = Turbofan.At(F100, 1.0, Turbofan.SeaLevelDensity, 0.0);
        Assert.Equal(129_400, thrust, 1);
        Assert.InRange(fuel, 7.0, 7.3);
    }

    [Fact]
    public void AnF16sInternalFuelLastsMinutesInAfterburnerAndOverAnHourAtCruise()
    {
        const double Fuel = 3100;
        double reheat = Fuel / Turbofan.At(F100, 1.0, Turbofan.SeaLevelDensity, 0.0).FuelKgPerS;
        double cruise = Fuel / Turbofan.At(F100, 0.3, 0.41, 0.85).FuelKgPerS;
        Assert.InRange(reheat / 60, 6, 9);
        Assert.InRange(cruise / 3600, 1.5, 4);
    }

    [Fact]
    public void ThereIsNoThrustWithoutAir() => Assert.Equal(0.0, Turbofan.At(F100, 1.0, 0.0, 0.0).ThrustN);

    [Fact]
    public void ThrustFallsWithAltitude()
        => Assert.True(Turbofan.At(F100, 1.0, 0.41, 0.0).ThrustN < Turbofan.At(F100, 1.0, 1.225, 0.0).ThrustN);

    [Fact]
    public void TheAfterburnerCostsMoreFuelPerNewton()
    {
        (double dryT, double dryF) = Turbofan.At(F100, F100.AfterburnerFrom, 1.225, 0.0);
        (double wetT, double wetF) = Turbofan.At(F100, 1.0, 1.225, 0.0);
        Assert.True(wetF / wetT > 2 * dryF / dryT);
    }
}
