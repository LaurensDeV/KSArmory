using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// Where a burst is drawn from: the round's offset from the platform at the instant it went off.
///
/// <para>A round bursts part-way through a frame, and its offset is still refreshed after the step
/// against the frame-end platform sample. On that one frame the offset carries the platform's motion
/// across the rest of the frame, and a burst drawn from it jumps off the shell along the ecliptic.</para>
/// </summary>
public class BurstOffsetTests
{
    private static readonly double3 PlatformStart = new(1.4959e11, 0, 0);
    private static readonly double3 OrbitalVelocity = new(0, 29_800, 0);

    private static MunitionProfile TimedShell() => new()
    {
        Name = "BurstOffsetShell",
        DisplayName = "burst offset shell",
        LaunchSpeed = 800f,
        DragK = 0f,
        NeutralDensityRatio = 0f,
        MaxFlightSeconds = 30f,
        FuseRadius = 0f,
        FuseArmSeconds = 0f,
        TimedFuse = true,
        ChargeKg = 3.3f,
    };

    [Theory]
    [InlineData(0.1, 0.95)]     // bursts half-way through a frame
    [InlineData(1.0 / 60.0, 2.004)]
    [InlineData(0.05, 1.21)]
    public void TheOffsetAtTheBurstIsTheRoundAgainstThePlatformAtThatInstant(double dt, double fuseSeconds)
    {
        MunitionProfile shell = TimedShell();
        double3 platform = PlatformStart;
        double3 up = new(1, 0, 0);

        var slug = new Slug(platform + up, OrbitalVelocity + (up * shell.LaunchSpeed), null, -1, platform, OrbitalVelocity)
        {
            Munition = shell,
            FuseSeconds = fuseSeconds,
        };

        while (slug.State == RoundState.Flying)
        {
            // The engine's phase: the sample has already advanced by the step this update is given.
            platform += OrbitalVelocity * dt;
            slug.Update(dt, null, Vec.Zero, OrbitalVelocity, platform, shell, 0.0);
        }

        double elapsed = slug.DetonationElapsedInFrame;
        double3 platformAtBurst = platform + (OrbitalVelocity * elapsed);
        double3 truth = slug.PositionEcl - platformAtBurst;

        Assert.Equal(RoundState.Detonated, slug.State);
        Assert.True(elapsed < -1e-4, $"burst {elapsed * 1000.0:F2} ms into the frame; this needs one mid-frame");

        // The round's own offset is off by the platform's travel over the rest of the frame.
        Assert.True(Vec.Len(slug.OffsetFromPlatform - truth) > 100.0,
                    $"the round's offset is only {Vec.Len(slug.OffsetFromPlatform - truth):F1} m out");

        double3 atBurst = DrawAnchor.OffsetAtBurst(slug.OffsetFromPlatform, OrbitalVelocity, elapsed);
        Assert.True(Vec.Len(atBurst - truth) < 0.01, $"drawn {Vec.Len(atBurst - truth):F3} m from the burst");
    }

    private const double PlanetRadius = 6_371_000.0;

    // Square to the orbital motion, so the ground's own turn and the carrier cannot stand in for each other.
    private static readonly double3 Spin = new(0, 7.292e-5, 0);

    private sealed class Ball(Func<double3> centre) : IGroundTest
    {
        public bool TryGround(double3 positionEcl, out double3 centreEcl, out double surfaceRadius)
        {
            centreEcl = centre();
            surfaceRadius = PlanetRadius;
            return true;
        }
    }

    private static MunitionProfile Bomb() => new()
    {
        Name = "BurstOffsetBomb",
        DisplayName = "burst offset bomb",
        Guidance = GuidanceMode.Inertial,
        LaunchSpeed = 0f,
        DragK = 0f,
        NeutralDensityRatio = 0f,
        MaxFlightSeconds = 60f,
        FuseRadius = 0f,
        FuseArmSeconds = 0f,
        HitsTerrain = true,
        ChargeKg = 300_000f,
    };

    // A bomb already over the body, as a loose one is, measured from the body's centre. The step varies
    // each frame the way a changing simulation speed does.
    private static Slug DropOntoTheGround(double3 bodyVelocity, double[] steps, double height, out double3 bodyAtSample)
    {
        MunitionProfile bomb = Bomb();
        double3 centre = PlatformStart;
        double3 at = centre + new double3(0, 0, PlanetRadius + height);
        double3 thrown = bodyVelocity + Vec.Cross(Spin, at - centre) + new double3(60, 0, 0);

        var slug = new Slug(at, thrown, null, 1, centre, bodyVelocity)
        {
            Munition = bomb,
            Ground = new Ball(() => centre),
            GroundCentreDriftAt = intoFrame => bodyVelocity * intoFrame,
        };

        for (int i = 0; slug.State == RoundState.Flying; i++)
        {
            double dt = steps[i % steps.Length];
            centre += bodyVelocity * dt;
            slug.Update(dt, null, new double3(0, 0, -9.8), bodyVelocity, centre, bomb, 0.0);
        }

        bodyAtSample = centre;
        return slug;
    }

    /// <summary>
    /// A round outliving its launcher is drawn bursting on the ground it hit, not where that ground was
    /// part-way through the step.
    /// </summary>
    [Theory]
    [InlineData(1500.0, 1.0 / 120.0, 0.025)]
    [InlineData(1500.0, 0.1, 0.017)]
    [InlineData(420.0, 0.05, 0.3)]
    public void ABurstWithNoCraftLeftIsDrawnOnTheGroundItHit(double height, double first, double second)
    {
        Slug bomb = DropOntoTheGround(OrbitalVelocity, [first, second], height, out double3 bodyAtSample);
        double elapsed = bomb.DetonationElapsedInFrame;

        Assert.True(bomb.HitGround);
        Assert.True(elapsed < -1e-3, $"burst {elapsed * 1000.0:F2} ms before the step's end; this needs one mid-frame");

        double3 groundThen = bomb.PositionEcl - (bodyAtSample + (OrbitalVelocity * elapsed));
        double3 truth = bodyAtSample + groundThen + (Vec.Cross(Spin, groundThen) * -elapsed);
        double3 groundVelocity = OrbitalVelocity + Vec.Cross(Spin, bomb.PositionEcl - bodyAtSample);

        double3 drawn = DrawAnchor.BurstAtSample(null, bomb.PositionEcl, groundVelocity, elapsed);
        Assert.True(Vec.Len(drawn - truth) < 0.01, $"drawn {Vec.Len(drawn - truth):F3} m from the ground it hit");
    }

    /// <summary>The body's own motion moves the burst and its ground alike, so it must not move the answer.</summary>
    [Fact]
    public void WhereItIsDrawnDoesNotDependOnHowFastTheBodyIsMoving()
    {
        double3 OverTheBody(double3 bodyVelocity)
        {
            Slug bomb = DropOntoTheGround(bodyVelocity, [0.1, 0.017], 1500.0, out double3 bodyAtSample);
            double3 ground = bodyVelocity + Vec.Cross(Spin, bomb.PositionEcl - bodyAtSample);
            return DrawAnchor.BurstAtSample(null, bomb.PositionEcl, ground, bomb.DetonationElapsedInFrame) - bodyAtSample;
        }

        double moved = Vec.Len(OverTheBody(OrbitalVelocity) - OverTheBody(Vec.Zero));
        Assert.True(moved < 0.1, $"the burst moved {moved:F2} m over the body");
    }

    [Fact]
    public void ACraftThatCanSayWhereItDrewTheRoundIsBelieved()
    {
        double3 drawn = new(1.0, 2.0, 3.0);
        Assert.Equal(drawn, DrawAnchor.BurstAtSample(drawn, PlatformStart, OrbitalVelocity, -0.016));
    }
}
