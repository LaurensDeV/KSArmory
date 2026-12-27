using Xunit;

namespace KSArmory.Tests;

public class ReheatClockTests
{
    private static double? Until(ReheatClock clock, double mach, bool reheat, double seconds)
    {
        double? told = null;
        for (double t = 0.0; t < seconds; t += 0.1)
        {
            if (!clock.RunsOut(mach, reheat, 0.1)) continue;
            Assert.Null(told);
            told = t;
        }
        return told;
    }

    [Fact]
    public void ItRunsOutAtTheSecondsPublishedForEachSpeedAndSaysSoOnce()
    {
        Assert.InRange(Until(new ReheatClock(), 1.22, true, 300.0) ?? 0.0, 79.0, 81.0);
        Assert.InRange(Until(new ReheatClock(), 1.35, true, 300.0) ?? 0.0, 39.0, 41.0);
    }

    [Fact]
    public void SlowerOrWithoutTheAfterburnerItDoesNot()
    {
        Assert.Null(Until(new ReheatClock(), 1.15, true, 300.0));
        Assert.Null(Until(new ReheatClock(), 1.3, false, 300.0));
    }

    [Fact]
    public void AShortRestGivesNothingBackAndALongOneAllOfIt()
    {
        var clock = new ReheatClock();
        Assert.Null(Until(clock, 1.22, true, 60.0));
        Assert.Null(Until(clock, 0.9, false, 100.0));
        Assert.InRange(Until(clock, 1.22, true, 60.0) ?? 0.0, 19.0, 21.0);
        Assert.Null(Until(clock, 0.9, false, 181.0));
        Assert.InRange(Until(clock, 1.22, true, 90.0) ?? 0.0, 79.0, 81.0);
    }
}
