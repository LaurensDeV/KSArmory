using Xunit;

namespace KSArmory.Tests;

public class HeightHoldTests
{
    private const double G = 9.81, Kilograms = 19_000.0, Most = 240_000.0;

    // Engines that take a third of a second to answer, and some lift of its wing's own that the hold is not told of.
    private sealed class Jet
    {
        public double Height = 100.0, Climb, Push = Kilograms * G, Lift, CalledTouching = double.NegativeInfinity;
        public readonly HeightHold Hold = new();

        public Jet Fly(double seconds, double stick = 0.0, Action<Jet>? each = null)
        {
            for (double t = 0.0; t < seconds; t += 0.02)
            {
                double wanted = Math.Min(Most, Hold.Step(Height + 6.4e6, Height, Height < CalledTouching, Climb, stick, Kilograms, G, Push, 0.02));
                Push += (wanted - Push) * (0.02 / 0.3);
                Climb += (((Push + Lift) / Kilograms) - G) * 0.02;
                Height += Climb * 0.02;
                if (Height <= 0.0 && CalledTouching > 0.0) (Height, Climb) = (0.0, Math.Max(0.0, Climb));
                each?.Invoke(this);
            }
            return this;
        }
    }

    [Fact]
    public void LetGoItKeepsItsHeight()
    {
        Jet jet = new Jet { Climb = -3.0 }.Fly(6.0);
        double kept = jet.Height;
        Assert.InRange(jet.Fly(60.0).Height, kept - 0.5, kept + 0.5);
        Assert.InRange(jet.Climb, -0.05, 0.05);
    }

    [Theory]
    [InlineData(1.0, HeightHold.MostClimb)]
    [InlineData(-1.0, -HeightHold.MostSink)]
    [InlineData(0.5, HeightHold.MostClimb / 2.0)]
    public void TheStickAsksForAClimbOrADescent(double stick, double climb)
        => Assert.InRange(new Jet { Height = 500.0 }.Fly(8.0, stick).Climb, climb - 0.4, climb + 0.4);

    [Fact]
    public void ComingDownItSlowsForTheGround()
    {
        double touched = 0.0;
        new Jet { Height = 60.0 }.Fly(60.0, -1.0, j => { if (touched == 0.0 && j.Height <= 0.0) touched = j.Climb; });
        Assert.InRange(touched, -1.9, -1.0);
    }

    [Fact]
    public void ItAllowsForLiftItWasNotToldOf()
    {
        Jet jet = new Jet().Fly(3.0);
        double height = jet.Height;
        jet.Lift = 0.4 * Kilograms * G;
        jet.Fly(5.0);
        jet.Lift = 0.0;
        Assert.InRange(jet.Fly(10.0).Height, height - 1.0, height + 1.0);
    }

    // KSA calls it touching from half a metre up and has from four, so cut there it falls the rest of the way.
    [Theory]
    [InlineData(0.5, -1.0)]
    [InlineData(4.0, -1.0)]
    [InlineData(4.0, 0.0)]
    public void CalledTouchingEarlyItIsLetDownAndNotDropped(double from, double stick)
    {
        double hit = 0.0, before = 0.0;
        void Watch(Jet j) => (hit, before) = (hit == 0.0 && j.Height <= 0.0 ? before : hit, j.Climb);
        Jet jet = new Jet { Height = from + 1.0, Climb = -1.5, CalledTouching = from }.Fly(0.8, -1.0, Watch).Fly(12.0, stick, Watch);
        Assert.InRange(hit, -1.8, -0.5);
        Assert.True(jet.Hold.Rests);
        Assert.InRange(jet.Push, 0.0, 0.01 * Kilograms * G);
    }

    [Fact]
    public void OnTheGroundItWaitsForAPull()
    {
        Jet jet = new Jet { Height = 0.0, CalledTouching = 0.5 }.Fly(3.0);
        Assert.True(jet.Hold.Rests);
        Assert.Equal(0.0, jet.Fly(10.0).Height);
        // The word for it comes and goes as the gear settles.
        jet.CalledTouching = 0.0;
        jet.Fly(1.0);
        Assert.True(jet.Hold.Rests);
        jet.CalledTouching = 0.5;
        Assert.InRange(jet.Fly(6.0, 1.0).Climb, HeightHold.MostClimb - 0.5, HeightHold.MostClimb + 0.5);
        Assert.False(jet.Hold.Rests);
        double left = jet.Height;
        Assert.InRange(jet.Fly(10.0).Height, left, left + 15.0);
    }

    [Fact]
    public void ItNeverAsksForAPushDownwards()
        => new Jet { Climb = 30.0 }.Fly(5.0, -1.0, j => Assert.True(j.Push >= 0.0));

    [Fact]
    public void ResetItKeepsNothing()
    {
        Jet jet = new Jet().Fly(2.0);
        Assert.NotNull(jet.Hold.Keeping);
        jet.Hold.Reset();
        Assert.Null(jet.Hold.Keeping);
    }
}
