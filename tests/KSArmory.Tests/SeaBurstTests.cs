using System.Runtime.CompilerServices;
using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>A burst under water against what was measured of the tests that were: Crossroads Baker and Hardtack Wahoo.</summary>
public class SeaBurstTests
{
    private const double G = Medium.StandardGravity;
    private static readonly SeaBurst Baker = new(23.0, 27.0, 60.0, G);
    private static readonly SeaBurst Wahoo = new(9.0, 150.0, 975.0, G);

    private static readonly Lazy<(BurstFilm Film, byte[] Body)> Shallow = new(() => Film("BurstShallow.ksfilm"));
    private static readonly Lazy<(BurstFilm Film, byte[] Body)> Deep = new(() => Film("BurstDeep.ksfilm"));

    private static (BurstFilm, byte[]) Film(string name, [CallerFilePath] string here = "")
        => (BurstFilm.Read(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "KSArmory",
                                                          "Volumes", name)), out byte[] body), body);

    private static BurstFilm FilmOf(in SeaBurst sea) => (sea.Domes ? Deep : Shallow).Value.Film;

    [Fact]
    public void TheHoleIsTheTroughTheFirstCrestCameOutOf()
    {
        // Baker's hole stood about 600 m across and its first wave 28 m high 300 m out. The two are one
        // measurement: the crest is what came out of the hole, so the depth is read off the same law.
        Assert.InRange(Baker.CraterRadius, 250.0, 350.0);
        Assert.InRange(Baker.CraterDepth, 22.0, 35.0);
        Assert.Equal(Baker.WaveHeight(Baker.CraterRadius), Baker.CraterDepth, 6);
    }

    [Fact]
    public void TheHoleOpensAndTheSeaClosesOnIt()
    {
        double period = Baker.WavePeriod;
        Assert.InRange(period, 20.0, 50.0);

        Assert.Equal(0.0, Baker.CraterShows(0.0));
        Assert.Equal(1.0, Baker.CraterShows(0.12 * period), 6);          // deepest
        Assert.True(Baker.CraterShows(0.6 * period) < 0.1,
                    $"the hole was still {Baker.CraterShows(0.6 * period):F2} open after half a period");

        // Deepest, the middle is down by the whole depth and the rim stands proud of the sea.
        double deepest = 0.12 * period;
        Assert.Equal(-Baker.CraterDepth, Baker.CraterDepth * Baker.CraterShows(deepest) * SeaBurst.Bowl(0.0), 6);
        Assert.True(SeaBurst.Bowl(Math.Sqrt(2.0)) > 0.13, "the rim should stand proud of the sea");
        Assert.True(Math.Abs(SeaBurst.Bowl(2.6)) < 0.01, "past its reach the hole should move nothing");
    }

    [Fact]
    public void ThePullSetsTheHolesClockAndTheYieldDoesNot()
    {
        // The hole and the wave fall under the same gravity, so the share of a period it lives for is the
        // same whatever the yield or the body -- which is what KSArmorySea.comp reads its clock off.
        foreach (SeaBurst sea in new[] { Baker, Wahoo, new SeaBurst(1000.0, 60.0, 2700.0, G),
                                         new SeaBurst(23.0, 27.0, 60.0, 1.62) })
        {
            Assert.Equal(1.0, sea.CraterShows(0.12 * sea.WavePeriod), 6);
        }
    }

    [Fact]
    public void TheSeaAtTheMiddleIsDownBeforeTheTrainHasLeft()
    {
        double deepest = 0.12 * Baker.WavePeriod;
        double middle = Baker.SurfaceAt(1.0, deepest);
        Assert.True(middle < -0.5 * Baker.CraterDepth,
                    $"the sea at the middle stood at {middle:F1} m, not in a hole");

        // And long after, it is back at its own level.
        Assert.InRange(Baker.SurfaceAt(1.0, 3.0 * Baker.WavePeriod), -1.0, 1.0);
    }

    [Fact]
    public void TheTrainStretchesWithHowFarItHasRun()
    {
        // A packet that widens as the root of its age holds about one crest however far it goes; the long
        // waves outrunning the short is what puts a train of them on the sea.
        double near = Baker.TrainHalfWidth(20.0);
        double far = Baker.TrainHalfWidth(500.0);
        Assert.True(far > 4.0 * near, $"the train went from {near:F0} m to {far:F0} m half width");

        int crests = (int)(2.0 * far / Baker.WaveLength);
        Assert.True(crests >= 6, $"only {crests} crest(s) in the train 500 s on");
    }

    // How far across the mist is at its foot, over every bearing, from the density's own blocks: eight bytes to
    // sixteen cells, the first the most in them.
    private static double SurgeAcross(in SeaBurst sea, double age)
    {
        (BurstFilm film, byte[] body) = (sea.Domes ? Deep : Shallow).Value;
        BurstFilm.Frame at = film.At(sea, age);
        int across = film.Width / 4;
        int down = film.Height / 4;
        int left = at.To % BurstFilm.Across * across;
        int top = at.To / BurstFilm.Across * down;

        double area = 0.0;
        for (int y = 0; y < down; y++)
        {
            for (int x = 0; x < across; x++)
            {
                bool any = false;
                for (int z = 0; z < film.Depth / 12 && !any; z++)
                {
                    any = body[((((z * down * film.Keys.Length / BurstFilm.Across) + top + y) * across * BurstFilm.Across)
                                + left + x) * 8] > 60;
                }
                if (any) area += Math.Pow(2.0 * at.HalfMetres / across, 2);
            }
        }

        return Math.Sqrt(area * 4.0 / Math.PI);
    }

    // As published: how high Baker's largest wave stood, crest to trough, and when it got there.
    [Theory]
    [InlineData(604, 23, 14.3)]
    [InlineData(1216, 48, 7.3)]
    [InlineData(1829, 74, 4.9)]
    [InlineData(2469, 101, 4.0)]
    [InlineData(3018, 127, 3.35)]
    [InlineData(3658, 154, 2.74)]
    public void BakersWavesStandAndArriveAsMeasured(double range, double seconds, double height)
    {
        Assert.InRange(Baker.WaveHeight(range), height * 0.75, height * 1.25);
        Assert.InRange(Baker.CrestAt(seconds), range * 0.85, range * 1.15);
    }

    [Theory]
    [InlineData(100.0, 914.0, 18.6e6)]
    [InlineData(50.0, 3660.0, 3.2e6)]
    public void TheShockInTheWaterIsThePublishedOne(double kt, double range, double pascals)
    {
        Assert.InRange(SeaBurst.ShockPascals(kt, range), pascals * 0.94, pascals * 1.06);
    }

    [Fact]
    public void AWaveTakesAsMuchFromTheSeaAsItHeapsUp()
    {
        double sum = 0.0;
        double most = double.MinValue;
        double least = double.MaxValue;
        for (int i = 0; i < 1000; i++)
        {
            double at = SeaBurst.Peaked(Math.Tau * i / 1000.0);
            sum += at / 1000.0;
            most = Math.Max(most, at);
            least = Math.Min(least, at);
        }

        Assert.InRange(sum, -0.01, 0.01);
        Assert.InRange(most - least, 1.98, 2.02);
    }

    [Fact]
    public void TheDepthDecidesWhatComesUp()
    {
        Assert.False(Baker.Domes);
        Assert.True(Wahoo.Domes);
        Assert.InRange(Baker.AirShare, 0.3, 0.5);
        Assert.True(new SeaBurst(23.0, 45.7 * Math.Cbrt(23.0), 500.0, G).AirShare < 0.02);

        // Baker's own depth is deep enough to be one, and a bomb stopped at the waterline is not.
        Assert.InRange(SeaBurst.LeastDepth(23.0), 1.0, 27.0);
    }

    [Fact]
    public void BakerAndWahooStandAsHighAsTheyDid()
    {
        Assert.InRange(TallestOf(Baker), 1800.0, 3200.0);
        Assert.InRange(TallestOf(Wahoo), 420.0, 700.0);

        // Baker's surge was 5.6 km across four minutes on, and its first wave was out ahead of it.
        Assert.InRange(SurgeAcross(Baker, 240.0), 4700.0, 6600.0);
        Assert.True(Baker.CrestAt(150.0) > 0.5 * SurgeAcross(Baker, 150.0));

        static double TallestOf(SeaBurst sea)
        {
            double most = 0.0;
            for (double t = 0.5; t < 60.0; t += 0.5) most = Math.Max(most, FilmOf(sea).At(sea, t).TopMetres);
            return most;
        }
    }

    public static TheoryData<double, double, double> Bursts => new()
    {
        { 0.3, 10, 36 }, { 0.3, 60, 200 }, { 23, 27, 60 }, { 23, 200, 1000 }, { 340, 40, 200 }, { 340, 900, 3000 },
    };

    [Theory]
    [MemberData(nameof(Bursts))]
    public void ItSpreadsWithoutAJumpAndThinsAway(double kt, double depth, double water)
    {
        SeaBurst sea = new(kt, depth, water, G);
        BurstFilm film = FilmOf(sea);
        double lasts = BurstFilm.LastsAtSea(sea);

        BurstFilm.Frame was = film.At(sea, 0.5 * sea.Slowness);
        double shows = 1.0;
        for (double age = 0.5 * sea.Slowness; age < lasts; age += 0.04 * sea.Slowness)
        {
            BurstFilm.Frame now = film.At(sea, age);
            Assert.InRange(now.Share, 0.0, 1.0);
            Assert.InRange(now.OutMetres, was.OutMetres * 0.97, was.OutMetres * 1.12);
            Assert.InRange(now.TopMetres, was.TopMetres * 0.95, was.TopMetres * 1.12);
            Assert.True(now.TopMetres <= now.HighMetres * 1.001, $"at {age:F2} s it stands out of its box");
            Assert.True(now.OutMetres <= now.HalfMetres * 1.005, $"at {age:F2} s it is wider than its box");
            double left = BurstFilm.FadeAtSea(sea, age);
            Assert.True(left <= shows);
            shows = left;
            was = now;
        }

        Assert.InRange(shows, 0.0, 0.01);
    }

    // The mist condenses in the thin air behind the front, so none of it can be ahead.
    [Theory]
    [MemberData(nameof(Bursts))]
    public void TheMistNeverOutrunsTheFront(double kt, double depth, double water)
    {
        SeaBurst sea = new(kt, depth, water, G);
        BlastFront front = BlastFront.SeaLevel(kt * 1.0e6 * sea.AirShare);
        for (double age = 0.05; age < sea.MistSeconds; age += 0.05)
        {
            Assert.True(front.ArrivalSeconds(sea.MistMetres(age)) <= age, $"at {age:F2} s");
        }
    }

    [Fact]
    public void UnderAWeakerPullItStandsHigherAndFallsSlower()
    {
        SeaBurst weak = Baker with { Gravity = G / 6.0 };
        Assert.True(weak.TopMetres > Baker.TopMetres);
        Assert.True(weak.Slowness > 2.0 * Baker.Slowness);
        Assert.True(weak.CrestSpeed < Baker.CrestSpeed);
    }
}
