using System.Runtime.CompilerServices;
using Xunit;

namespace KSArmory.Tests;

public class BurstFilmTests
{
    private static readonly Lazy<BurstFilm> Ground = new(() => Load("BurstSurface.ksfilm").Film);
    private static readonly Lazy<BurstFilm> Air = new(() => Load("BurstAir.ksfilm").Film);

    private static (BurstFilm Film, byte[] Body) Load(string name, [CallerFilePath] string here = "")
    {
        string at = Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "KSArmory", "Volumes", name);
        return (BurstFilm.Read(File.ReadAllBytes(at), out byte[] body), body);
    }

    private static BurstFilm Of(bool air) => air ? Air.Value : Ground.Value;

    private const double Earth = Medium.StandardGravity;

    [Theory]
    [InlineData("BurstSurface.ksfilm")]
    [InlineData("BurstAir.ksfilm")]
    [InlineData("BurstShallow.ksfilm", true)]
    [InlineData("BurstDeep.ksfilm", true)]
    public void AShippedFilmHoldsExactlyWhatItsSizeSays(string name, bool water = false)
    {
        (BurstFilm film, byte[] body) = Load(name);

        int cells = film.Width * BurstFilm.Across * (film.Height * film.Keys.Length / BurstFilm.Across) * film.Depth;
        Assert.Equal(0, film.Keys.Length % BurstFilm.Across);
        Assert.Equal((cells / 2) + (water ? 0 : cells / 8) + (cells / 8) + (cells / 16), body.Length);
    }

    // Cloud cut off by the side of its box is drawn with a flat face: a square skirt, from above.
    // The keys are spaced in log time and the column decelerates, so reading straight between a pair gives
    // each segment its own climb rate: measured on this film, the rate stepped down 42.5% in one frame at
    // the 6.7 s key, which is what a column rising in pulses looks like. The crossings are sampled either
    // side rather than on a fixed grid, because a grid steps over most of them.
    [Fact]
    public void AColumnsClimbDoesNotStepWhereTwoKeyframesMeet()
    {
        BurstFilm film = Load("BurstShallow.ksfilm").Film;
        SeaBurst baker = new(23.0, 27.0, 60.0, Earth);

        const double h = 0.01;
        int crossings = 0;
        for (int k = 1; k < film.Keys.Length - 1; k++)
        {
            double t = film.Keys[k].T * baker.Slowness;
            if (t < 0.2) continue;

            double before = (film.At(baker, t - h).TopMetres - film.At(baker, t - (3 * h)).TopMetres) / (2 * h);
            double after = (film.At(baker, t + (3 * h)).TopMetres - film.At(baker, t + h).TopMetres) / (2 * h);
            if (before < 20.0) continue;   // past the climb the rate crosses zero, where a ratio says nothing.

            crossings++;
            Assert.True(Math.Abs(after - before) < before * 0.08,
                        $"the climb stepped from {before:F1} to {after:F1} m/s at the {t:F2} s key");
        }

        Assert.True(crossings >= 10, $"only {crossings} crossing(s) were in the climb");
    }

    [Theory]
    [InlineData("BurstSurface.ksfilm")]
    [InlineData("BurstAir.ksfilm")]
    [InlineData("BurstShallow.ksfilm")]
    [InlineData("BurstDeep.ksfilm")]
    public void NoCloudReachesTheSideOfItsBox(string name)
    {
        (BurstFilm film, byte[] body) = Load(name);
        int across = film.Width / 4;
        int down = film.Height / 4;

        for (int key = 0; key < film.Keys.Length; key++)
        {
            int left = key % BurstFilm.Across * across;
            int top = key / BurstFilm.Across * down;
            int cut = 0;
            for (int z = 0; z < film.Depth; z++)
            {
                for (int i = 0; i < across; i++)
                {
                    if (Thickest(left + i, top, z) || Thickest(left + i, top + down - 1, z)) cut++;
                }
                for (int i = 0; i < down; i++)
                {
                    if (Thickest(left, top + i, z) || Thickest(left + across - 1, top + i, z)) cut++;
                }
            }

            Assert.True(cut <= film.Depth * (across + down) / 200, $"{name}, keyframe {key}: {cut} blocks at the side hold cloud");
        }

        // The density comes first, in BC4 blocks of eight bytes whose first is the most in the block.
        bool Thickest(int x, int y, int z)
        {
            int wide = across * BurstFilm.Across;
            int tall = down * film.Keys.Length / BurstFilm.Across;
            return body[((((z * tall) + y) * wide) + x) * 8] > 25;
        }
    }

    // Vulkan promises no 3D texture larger than this on a side.
    [Fact]
    public void AFilmFitsTheSmallestLimitACardMayHave()
    {
        foreach (bool air in new[] { false, true })
        {
            Assert.True(Of(air).Width * BurstFilm.Across <= 2048);
            Assert.True(Of(air).Height * Of(air).Keys.Length / BurstFilm.Across <= 2048);
        }
    }

    [Fact]
    public void AFileCutShortOrOfAnotherKindIsRefused()
    {
        byte[] film = File.ReadAllBytes(ShippedDetail());
        Assert.Throws<InvalidDataException>(() => BurstFilm.Read(film.AsSpan(0, film.Length / 2), out _));
        Assert.Throws<InvalidDataException>(() => BurstFilm.Read(new byte[64], out _));
        Assert.Throws<InvalidDataException>(() => BurstFilm.Read(default, out _));

        static string ShippedDetail([CallerFilePath] string here = "")
            => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "KSArmory", "Volumes", "BurstDetail.ksfilm");
    }

    public static TheoryData<double, double> Bursts => new()
    {
        { 0.3, 0.0 }, { 0.3, 60.0 }, { 1.0, 0.0 }, { 1.0, 300.0 }, { 20.0, 0.0 }, { 20.0, 580.0 }, { 340.0, 0.0 },
        { 340.0, 2000.0 }, { 1000.0, 0.0 }, { 1000.0, 2500.0 }, { 50000.0, 0.0 }, { 50000.0, 4000.0 },
    };

    [Theory]
    [MemberData(nameof(Bursts))]
    public void ACloudClimbsAndSpreadsWithoutAJump(double kt, double height)
    {
        BurstFilm film = Of(height > MushroomCloud.PeakFireballRadius(kt, height));

        // From when the ball has stopped growing, which it does in a blink.
        double grown = MushroomCloud.GrowthSeconds(kt);
        BurstFilm.Frame was = film.At(kt, grown, height, 1.0, Earth);
        for (double age = grown + 0.05; age < 900.0; age += 0.05)
        {
            BurstFilm.Frame now = film.At(kt, age, height, 1.0, Earth);
            Assert.True(now.HalfMetres > 0.0 && double.IsFinite(now.HalfMetres), $"{kt} kt at {age:F2} s");
            Assert.InRange(now.Share, 0.0, 1.0);
            Assert.InRange(now.TopMetres, was.TopMetres * 0.995, was.TopMetres * 1.12);
            Assert.InRange(now.OutMetres, was.OutMetres * 0.98, was.OutMetres * 1.12);
            Assert.True(now.TopMetres <= now.HighMetres * 1.001, $"{kt} kt at {age:F2} s stands out of its box");
            Assert.True(now.OutMetres <= now.HalfMetres * 1.005, $"{kt} kt at {age:F2} s is wider than its box");
            Assert.InRange(now.Seat, 0.0, 1.0);
            Assert.True(now.SeatMetres >= 0.0);
            was = now;
        }
    }

    [Theory]
    [MemberData(nameof(Bursts))]
    public void ACloudStandsWhereTheLawPutsIt(double kt, double height)
    {
        BurstFilm film = Of(height > MushroomCloud.PeakFireballRadius(kt, height));

        double top = film.At(kt, BurstFilm.StandsSeconds(kt, Earth), height, 1.0, Earth).TopMetres;
        Assert.InRange(top / MushroomCloud.TallestDrawn(kt, height, 1.0), 0.85, 1.25);
    }

    [Fact]
    public void ABallStartsWhereTheBombWentOff()
    {
        foreach ((double kt, double height) in new[] { (1.0, 400.0), (20.0, 900.0), (1000.0, 3000.0) })
        {
            BurstFilm.Frame first = Air.Value.At(kt, 0.4, height, 1.0, Earth);
            double ball = BurstFilm.BallMetres(kt, 0.4, height, 1.0);
            Assert.InRange(first.TopMetres - ball, height * 0.85, height * 1.15);
        }
    }

    // THE KEYFRAMES ARE BAKED AGAINST THIS CLOCK, so a drift in any of its constants plays the cloud at
    // the wrong speed with nothing else failing. Pinned in seconds rather than against the constants: a
    // test written as StandsAt * UnitSeconds moves with the mutation it is meant to catch.
    [Theory]
    [InlineData(0.3, 58.92, 324.05)]
    [InlineData(20.0, 101.71, 559.39)]
    [InlineData(50_000.0, 281.25, 1546.85)]
    public void TheFilmsClockStandsAndEndsWhereItWasBaked(double kt, double stands, double lasts)
    {
        Assert.Equal(stands, BurstFilm.StandsSeconds(kt, Earth), 1);
        Assert.Equal(lasts, BurstFilm.Lasts(kt, Earth), 1);
        Assert.Equal(1.0, Air.Value.TimeAt(kt, BurstFilm.UnitSeconds(kt, Earth), Earth), 9);
    }

    // The film's own clock, not the march's: MushroomCloud.LifeSeconds is a flat 537 s, so a cloud played from
    // the film and reaped on that number stands 3.0 of its climbs at 50 Mt and 9.1 at 0.3 kt -- the same cloud
    // blown away part-grown and left hanging for minutes after it has gone.
    [Fact]
    public void ACloudsLifeIsAFixedNumberOfItsOwnClimbs()
    {
        double[] yields = [0.3, 20.0, 1_000.0, 50_000.0];
        double[] mine = [.. yields.Select(kt => BurstFilm.Lasts(kt, Earth) / BurstFilm.StandsSeconds(kt, Earth))];
        double[] march = [.. yields.Select(kt => MushroomCloud.LifeFor(kt) / BurstFilm.StandsSeconds(kt, Earth))];

        Assert.All(mine, climbs => Assert.Equal(mine[0], climbs, 6));
        Assert.True(march.Max() / march.Min() > 2.5, $"the march's life is {march.Min():F1}-{march.Max():F1} climbs");
    }

    // The wet film has a clock of its own, and nothing held it either.
    [Fact]
    public void TheSeaFilmsClockIsPinnedToo()
    {
        // Baker: 23 kt at 27 m in 60 m of water, which is what the shallow film was baked against.
        SeaBurst baker = new(23.0, 27.0, 60.0, Earth);

        Assert.Equal(300.0 * baker.Slowness, BurstFilm.LastsAtSea(baker), 6);
        Assert.InRange(BurstFilm.LastsAtSea(baker), 250.0, 450.0);
        Assert.Equal(1.0, BurstFilm.FadeAtSea(baker, 0.0), 6);
        Assert.Equal(0.0, BurstFilm.FadeAtSea(baker, BurstFilm.LastsAtSea(baker)), 6);
    }

    [Fact]
    public void AWeakerPullHoldsTheCloudUpLonger()
    {
        // Titan's, where the sea film already read the body's and the dry one read Earth's.
        Assert.Equal(Math.Sqrt(Earth / 1.352), BurstFilm.StandsSeconds(20.0, 1.352) / BurstFilm.StandsSeconds(20.0, Earth), 9);
        Assert.Equal(Math.Sqrt(Earth / 1.352), BurstFilm.Lasts(20.0, 1.352) / BurstFilm.Lasts(20.0, Earth), 9);
        Assert.True(Air.Value.TimeAt(20.0, 60.0, 1.352) < Air.Value.TimeAt(20.0, 60.0, Earth));
    }

    [Fact]
    public void ItThinsAndThenGoes()
    {
        double stands = BurstFilm.StandsSeconds(20.0, Earth);
        double life = BurstFilm.Lasts(20.0, Earth);

        Assert.Equal(1.0, BurstFilm.Fade(20.0, Earth, 0.0), 6);
        Assert.Equal(1.0, BurstFilm.Fade(20.0, Earth, stands), 6);
        Assert.Equal(0.0, BurstFilm.Fade(20.0, Earth, life), 6);
        Assert.InRange(BurstFilm.Fade(20.0, Earth, (stands + life) / 2.0), 0.75, 0.95);

        double was = 1.01;
        for (double age = stands; age <= life; age += 1.0)
        {
            double now = BurstFilm.Fade(20.0, Earth, age);
            Assert.True(now <= was + 1e-9, $"it thickened again at {age:F0} s");
            was = now;
        }
    }

    [Fact]
    public void ItCoolsAndWhitensAsItAges()
    {
        double kelvin = double.PositiveInfinity;
        double white = -1.0;
        double shows = 1.01;
        for (double t = 0.0; t < 110.0; t += 0.5)
        {
            Assert.True(BurstFilm.Kelvin(t) < kelvin);
            Assert.True(BurstFilm.Condensed(t, 0.0) >= white);
            Assert.True(BurstFilm.Condensed(t, 1.0) <= BurstFilm.Condensed(t, 0.0));
            Assert.InRange(BurstFilm.FireShows(t), 0.0, shows);
            shows = BurstFilm.FireShows(t);
            kelvin = BurstFilm.Kelvin(t);
            white = BurstFilm.Condensed(t, 0.0);
        }
    }
}
