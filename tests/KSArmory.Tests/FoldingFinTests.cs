using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>Fins that ride folded in the tube and swing open behind it: where every blade is, and when it starts.</summary>
public class FoldingFinTests
{
    public static TheoryData<string> Rounds => ["57E6", "ZUNI"];

    private static MunitionProfile Round(string name) => Catalogue.Munitions.Single(m => m.Name == name);

    private static double3 At(FittingPose pose, double3 point) => pose.Position + (pose.Rotation * point);

    [Theory, MemberData(nameof(Rounds))]
    public void AnOpenBladeStandsWhereItWasModelled(string name)
    {
        foreach (FoldingFin set in Round(name).FoldingFins)
        {
            doubleQuat first = doubleQuat.CreateFromAxisAngle(new double3(1, 0, 0), double.DegreesToRadians(set.RollDeg));
            var tip = new double3(set.AftStation, 0.3, 0.0);

            Assert.True(Vec.Len(At(set.Blade(0, 1.0), tip) - (first * tip)) < 1e-12);
            Assert.True(Vec.Len(At(set.Outer(0, 1.0), tip) - (first * tip)) < 1e-12);
        }
    }

    [Theory, MemberData(nameof(Rounds))]
    public void ABladeTurnsAboutItsPinAndIsNeverResized(string name)
    {
        foreach (FoldingFin set in Round(name).FoldingFins)
        {
            var pin = new double3(set.HingeStation, set.HingeRadius, 0.0);
            var crease = new double3(set.HingeStation, set.CreaseRadius, 0.0);
            for (int k = 0; k < set.Count; k++)
            {
                double3 held = At(set.Blade(k, 1.0), pin);
                for (double open = 0.0; open <= 1.0; open += 0.05)
                {
                    FittingPose inner = set.Blade(k, open), outer = set.Outer(k, open);
                    Assert.True(Vec.Len(At(inner, pin) - held) < 1e-12);
                    Assert.True(Vec.Len(At(inner, crease) - At(outer, crease)) < 1e-12);
                    Assert.Equal(double3.One, inner.Scale);
                    Assert.Equal(double3.One, outer.Scale);
                }
            }
        }
    }

    [Theory, MemberData(nameof(Rounds))]
    public void TheBladesAreSpacedEvenlyRoundTheBody(string name)
    {
        foreach (FoldingFin set in Round(name).FoldingFins)
        {
            var tip = new double3(0.0, 0.3, 0.0);
            double3 sum = Vec.Zero;
            for (int k = 0; k < set.Count; k++) sum += At(set.Blade(k, 1.0), tip);
            Assert.True(Vec.Len(sum) < 1e-12);
        }
    }

    [Theory, MemberData(nameof(Rounds))]
    public void ABladeSwingsAllTheWayWithoutAJump(string name)
    {
        foreach (FoldingFin set in Round(name).FoldingFins)
        {
            double last = 0.0;
            for (int i = 0; i <= 100; i++)
            {
                double open = set.OpenFraction(set.OpenSeconds * i / 100.0);
                Assert.InRange(open - last, 0.0, 0.02);
                last = open;
            }
            Assert.Equal(1.0, last);
            Assert.Equal(1.0, set.OpenFraction(60.0));
        }
    }

    [Fact]
    public void AZunisFoldedFinsFitInsideItsDiameter()
    {
        FoldingFin set = Assert.Single(Round("ZUNI").FoldingFins);

        // The open tip's two corners, read off the mesh.
        foreach (double3 corner in (double3[])[new(-1.0355, 0.4083, 0), new(-0.9900, 0.4083, 0)])
        {
            double3 folded = At(set.Blade(0, 0.0), corner);
            Assert.True(Math.Sqrt((folded.Y * folded.Y) + (folded.Z * folded.Z)) < 0.0650, $"folded to {folded}");
            Assert.True(folded.X < set.HingeStation);
        }
    }

    [Theory, MemberData(nameof(Rounds))]
    public void ASetIsHeldFoldedUntilItsAftEndLeavesTheTube(string name)
    {
        MunitionProfile round = Round(name);
        for (int i = 0; i < round.FoldingFins.Length; i++)
        {
            double free = round.FoldingFins[i].FreeAfterMetres(round.BodyLength);
            Assert.InRange(free, 0.5 * round.BodyLength, 1.5 * round.BodyLength);

            var fins = new FinRelease(round);
            fins.Observe(0.0, 0.0);
            fins.Observe(1.0, free - 1e-6);
            Assert.Equal(0.0, fins.Open(i));

            fins.Observe(1.0 + (2.0 * round.FoldingFins[i].OpenSeconds), free + 5.0);
            Assert.InRange(fins.Open(i), 0.99, 1.0);
        }
    }

    [Fact]
    public void TheSustainersPanelsAreOutBeforeTheBoostersAreLetGo()
    {
        MunitionProfile round = Round("57E6");
        FoldingFin panels = round.FoldingFins[0], tail = round.FoldingFins[1];
        Assert.True(panels.AftStation > tail.AftStation);

        var fins = new FinRelease(round);
        double speed = round.LaunchSpeed, age = panels.FreeAfterMetres(round.BodyLength) / speed;
        fins.Observe(0.0, 0.0);
        fins.Observe(age, age * speed);
        fins.Observe(age + 0.02, (age + 0.02) * speed);

        Assert.True(fins.Open(0) > 0.2);
        Assert.Equal(0.0, fins.Open(1));
    }

    // Stepped at 24 fps and at 1000 fps, a set is as far open at one age: the instant it was let go is found
    // between frames, not taken as the frame that noticed.
    [Fact]
    public void TheFrameRateDoesNotMoveTheMomentAFinOpens()
    {
        MunitionProfile round = Round("ZUNI");
        const double speed = 60.0, until = 0.0625;

        double Fly(double step)
        {
            var fins = new FinRelease(round);
            int frames = (int)Math.Round(until / step);
            for (int i = 0; i <= frames; i++) fins.Observe(i * step, i * step * speed);
            return fins.Open(0);
        }

        double fine = Fly(until / 1000.0), coarse = Fly(until / 2.0);
        Assert.InRange(fine, 0.1, 0.9);
        Assert.Equal(fine, coarse, 3);
    }

    // A frame long enough to carry the round out of its tube and past the whole swing leaves it open, not shut.
    [Fact]
    public void OneLongFrameOpensEverything()
    {
        MunitionProfile round = Round("57E6");
        var fins = new FinRelease(round);
        fins.Observe(0.0, 0.0);
        fins.Observe(2.0, 400.0);

        for (int i = 0; i < round.FoldingFins.Length; i++) Assert.Equal(1.0, fins.Open(i));
    }
}
