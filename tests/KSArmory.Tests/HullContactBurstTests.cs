using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// A proximity-fused missile that reaches the skin bursts on it, as a real contact fuze does, and
/// falls back to the nearest point of its pass for everything it does not touch.
///
/// <para>The two are layered rather than exchanged: the proximity fuse needs no geometry, so a hull
/// that cannot answer costs a contact burst and never a burst, which is what lets the contact
/// trigger be added at all.</para>
/// </summary>
[Collection("catalogue")]
public class HullContactBurstTests
{
    // An F-16's own, which contains its mesh: the gate below is this plus the fuse radius, so any
    // hull inside the craft is reached long after the hull test is first asked.
    private const double BodyRadius = 8.0;

    // The planet's motion, oblique to every course flown here.
    private static readonly double3 Carrier = new(29_800 * 0.6, 29_800 * 0.8, 0);

    /// <summary>
    /// A hull of a stated radius about the body's centre, entered as a mesh cast answers: at the
    /// surface, not at the nearest point inside it. Triangles are the real thing; what the seam
    /// carries is a separation, a relative travel and a fraction, and that is what these fly.
    /// </summary>
    private sealed class Hull : IHullTest
    {
        public double RadiusMetres = 2.0;
        public HullVerdict? Answer;
        public object? Only;

        public readonly List<object?> Bodies = [];

        public HullVerdict Judge(object? body, double3 separation, double3 travel, out double fraction)
        {
            Bodies.Add(body);
            fraction = 0.0;

            if (Answer is { } canned) return canned;
            if (Only is not null && !ReferenceEquals(Only, body)) return HullVerdict.Missed;

            return TryEnterSphere(separation, travel, RadiusMetres, out fraction)
                       ? HullVerdict.Struck
                       : HullVerdict.Missed;
        }

        // Smallest root of |travel*f - separation| = radius, clamped to the step, with an origin
        // already inside answering zero as Part.RayCastEgo's negative near hit does.
        private static bool TryEnterSphere(double3 separation, double3 travel, double radius, out double fraction)
        {
            fraction = 0.0;

            double a = Vec.Dot(travel, travel);
            if (!(a > 0.0)) return false;

            double b = -2.0 * Vec.Dot(separation, travel);
            double c = Vec.Dot(separation, separation) - (radius * radius);

            double disc = (b * b) - (4.0 * a * c);
            if (disc < 0.0) return false;

            double root = Math.Sqrt(disc);
            double near = (-b - root) / (2.0 * a);
            double far = (-b + root) / (2.0 * a);

            double hit = near >= 0.0 ? near : far >= 0.0 ? 0.0 : double.MaxValue;
            if (hit > 1.0) return false;

            fraction = hit;
            return true;
        }
    }

    private readonly record struct Burst(RoundState State, double Miss, double Range, double AlongTrack,
                                         object? Struck);

    private static MunitionProfile Unsteered(string name, double armSeconds = 0.0)
    {
        MunitionProfile munition = Catalogue.MunitionNamed(name).Copy();
        munition.NavConstant = 0f;
        munition.GravityCompensation = 0f;
        munition.BoostSeconds = 0f;
        munition.BoostAccel = 0f;
        munition.DragK = 0f;
        munition.FuseArmSeconds = (float)armSeconds;
        return munition;
    }

    /// <summary>
    /// Flies a round at a target 600 m off that passes <paramref name="offset"/> to one side of its
    /// course. <see cref="Burst.Range"/> is the gap to the target's centre at the burst, measured
    /// here off both positions at that instant.
    /// </summary>
    private static Burst Fly(MunitionProfile munition, Hull? hull, double offset = 0.0,
                             double3 carrier = default, double dt = 1.0 / 60.0, double lifetime = 5.0)
    {
        object craft = new();
        double3 targetVelocity = carrier + new double3(200, 0, 0);
        double3 target = new(600, offset, 0);
        double3 platform = Vec.Zero;

        var round = new Interceptor(Vec.Zero, carrier + new double3(800, 0, 0), craft, 1, Vec.Zero, carrier)
        {
            Munition = munition,
            Hull = hull,
        };

        if (hull is { Only: not null }) hull.Only = craft;

        for (double t = 0; t < lifetime && round.State == RoundState.Flying; t += dt)
        {
            // The world has moved on before the round is stepped, as the engine hands it over.
            target += targetVelocity * dt;
            platform += carrier * dt;
            round.Update(dt, new TargetState(target, targetVelocity, BodyRadius, craft), Vec.Zero, carrier, platform,
                         munition);
        }

        double3 atBurst = InFrame.AtBurst(target, targetVelocity, round.DetonationElapsedInFrame);
        double3 toTarget = atBurst - round.PositionEcl;
        double3 closing = Vec.Unit(round.VelocityEcl - targetVelocity);

        Assert.True(hull is null || ReferenceEquals(craft, round.StruckBody) || round.StruckBody is null);

        return new Burst(round.State, round.MissDistance, Vec.Len(toTarget), Vec.Dot(toTarget, closing),
                         round.StruckBody);
    }

    /// <summary>
    /// The one the fix is for: flown straight into a craft, the round reaches the skin before the
    /// centre and goes off there. Without the contact trigger it flies through the hull and bursts
    /// in the middle of it.
    /// </summary>
    [Theory]
    [InlineData("AIM9J")]
    [InlineData("AIM120C")]
    [InlineData("57E6")]
    [InlineData("AGM88")]
    public void OnAHittingCourseItBurstsOnTheSkin(string name)
    {
        Hull hull = new() { RadiusMetres = 2.0 };

        Burst burst = Fly(Unsteered(name), hull);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.NotNull(burst.Struck);
        Assert.InRange(burst.Range, 1.9, 2.1);

        // Zero because the round touched: a contact is on the surface, and what the burst is judged
        // against is the hull it met rather than how far off the middle of the craft was.
        Assert.Equal(0.0, burst.Miss);
    }

    /// <summary>
    /// A hull wider than the fuse radius is still met, because the gate in front of the hull test is
    /// the fuse radius <em>plus the body's own</em> and a craft's radius contains its mesh.
    /// </summary>
    [Fact]
    public void AHullWiderThanTheFuseRadiusIsStillMetAtItsSurface()
    {
        Hull hull = new() { RadiusMetres = 7.0 };

        Burst burst = Fly(Unsteered("AIM9J"), hull);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.NotNull(burst.Struck);
        Assert.InRange(burst.Range, 6.9, 7.1);
    }

    /// <summary>
    /// The proximity fuse is untouched: a round that passes the hull bursts where it passes nearest,
    /// with nothing struck.
    /// </summary>
    [Theory]
    [InlineData(4.0)]
    [InlineData(12.0)]
    public void PassingBesideTheHullItStillBurstsAtTheNearestPoint(double offset)
    {
        Hull hull = new() { RadiusMetres = 2.0 };

        Burst burst = Fly(Unsteered("AIM120C"), hull, offset);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.Null(burst.Struck);
        Assert.InRange(burst.Range, offset - 0.1, offset + 0.1);
        Assert.InRange(burst.AlongTrack, -0.1, 0.1);
    }

    /// <summary>
    /// A hull that cannot be resolved costs the contact burst and nothing else. The round still goes
    /// off at the nearest point of its pass, which is the whole reason this trigger can be layered
    /// on: nothing is made bulletproof, and nothing goes back to bursting at the fuse's edge.
    /// </summary>
    [Fact]
    public void AHullThatCannotBeResolvedLeavesTheProximityFuseToDecide() => NotStruck(HullVerdict.Unknown);

    /// <summary>
    /// And one that answers no. Without this a craft the cast refuses becomes bulletproof, which is
    /// the failure the shell's own <see cref="HullVerdict.Unknown"/> rung exists to avoid.
    /// </summary>
    [Fact]
    public void AHullThatAnswersNoLeavesTheProximityFuseToDecide() => NotStruck(HullVerdict.Missed);

    private static void NotStruck(HullVerdict answer)
    {
        Hull hull = new() { Answer = answer };

        Burst burst = Fly(Unsteered("AIM120C"), hull);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.Null(burst.Struck);
        Assert.True(burst.Range < 0.5, $"burst {burst.Range:F1} m out on a {answer} hull");
    }

    /// <summary>With no hull to ask at all, which is every round in the headless rig.</summary>
    [Fact]
    public void WithNoHullToAskItBurstsAtTheNearestPoint()
    {
        Burst burst = Fly(Unsteered("AIM120C"), hull: null);

        Assert.Equal(RoundState.Detonated, burst.State);
        Assert.Null(burst.Struck);
        Assert.True(burst.Range < 0.5, $"burst {burst.Range:F1} m out with no hull wired");
    }

    /// <summary>
    /// Touching does not wait for the fuze to arm, and before it arms a touch is a dud: the round
    /// cannot pass through what it ran into, and its warhead did not fire.
    /// </summary>
    [Fact]
    public void AContactBeforeTheFuzeArmsIsADudOnTheSkin()
    {
        Hull hull = new() { RadiusMetres = 2.0 };

        Burst burst = Fly(Unsteered("AIM9J", armSeconds: 30.0), hull);

        Assert.Equal(RoundState.Dud, burst.State);
        Assert.NotNull(burst.Struck);
        Assert.InRange(burst.Range, 1.9, 2.1);
    }

    /// <summary>
    /// Cost, not correctness: the hull test walks triangles, so the body's own sphere has to reject
    /// a pass that could never have reached it before anything is asked.
    /// </summary>
    [Fact]
    public void TheSphereRejectsBeforeTheHullIsAsked()
    {
        Hull hull = new() { RadiusMetres = 2.0 };

        Burst burst = Fly(Unsteered("AIM9J"), hull, offset: 100.0);

        Assert.Empty(hull.Bodies);
        Assert.NotEqual(RoundState.Detonated, burst.State);
    }

    /// <summary>
    /// The hull is asked about the round's own target and nothing else. A round names what it
    /// struck, and a missile's contact is its designated target's alone.
    /// </summary>
    [Fact]
    public void TheHullIsAskedAboutTheTargetItWasFlownAt()
    {
        Hull hull = new() { RadiusMetres = 2.0, Only = new object() };

        Burst burst = Fly(Unsteered("AIM9J"), hull);

        Assert.NotEmpty(hull.Bodies);
        Assert.All(hull.Bodies, Assert.NotNull);
        Assert.Same(burst.Struck, hull.Bodies[^1]);
    }

    /// <summary>
    /// The contact is solved inside the sub-step against a target back-dated to the round's own
    /// epoch, so neither the frame rate nor the ~29.8 km/s the planet carries moves where it lands.
    /// </summary>
    [Theory]
    [InlineData(1.0 / 60.0)]
    [InlineData(1.0 / 23.0)]
    [InlineData(1.0 / 144.0)]
    [InlineData(0.3)]
    public void ThePlanetsMotionAndTheFrameRateMoveNothing(double dt)
    {
        MunitionProfile munition = Unsteered("AIM120C");

        Burst carried = Fly(munition, new Hull { RadiusMetres = 2.0 }, carrier: Carrier, dt: dt);

        Assert.Equal(RoundState.Detonated, carried.State);
        Assert.NotNull(carried.Struck);
        Assert.InRange(carried.Range, 1.9, 2.1);
    }
}
