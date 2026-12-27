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
        BurstFilm.Frame was = film.At(kt, grown, height);
        for (double age = grown + 0.05; age < 900.0; age += 0.05)
        {
            BurstFilm.Frame now = film.At(kt, age, height);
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

        double top = film.At(kt, BurstFilm.StandsAt * BurstFilm.UnitSeconds(kt), height).TopMetres;
        Assert.InRange(top / MushroomCloud.TallestDrawn(kt, height, 1.0), 0.85, 1.25);
    }

    [Fact]
    public void ABallStartsWhereTheBombWentOff()
    {
        foreach ((double kt, double height) in new[] { (1.0, 400.0), (20.0, 900.0), (1000.0, 3000.0) })
        {
            BurstFilm.Frame first = Air.Value.At(kt, 0.4, height);
            double ball = BurstFilm.BallMetres(kt, 0.4, height);
            Assert.InRange(first.TopMetres - ball, height * 0.85, height * 1.15);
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
