using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>A canister's cover blown off by its round's own gas: clear of the round, and lying on the ground after.</summary>
public class MuzzleCoverTests
{
    private const double SeaLevel = Medium.ReferenceDensityKgPerM3;

    private static readonly double3 Up = new(1, 0, 0);
    private static readonly double3 Gravity = Up * -9.81;

    private static readonly LauncherProfile Pantsir = Catalogue.Launchers.Single(l => l.MuzzleCover is not null);
    private static readonly MuzzleCover Cover = Pantsir.MuzzleCover!;
    private static readonly MunitionProfile Round = Catalogue.Munitions.Single(m => m.Name == Pantsir.Munition);

    // Station from the round's middle and how far out it reaches there, off the mesh with the fins folded.
    private static readonly (double Station, double Radius)[] Body =
        [(1.58, 0.0), (1.55, 0.017), (1.49, 0.031), (1.40, 0.042), (1.345, 0.082), (0.235, 0.090), (-1.42, 0.099), (-1.58, 0.099)];

    // The moulding's own dome, from its centre out to its rim: how far ahead of its middle, and how far out.
    private static readonly (double Ahead, double Across)[] Dome =
        [(0.0152, 0.0), (0.0092, 0.030), (-0.0108, 0.058), (-0.0128, 0.074), (-0.0028, 0.0925)];

    private static ThrownCover Blown(int seed, double elevationDeg, double height, out double3 axis, double3 carried = default)
    {
        double pitch = double.DegreesToRadians(elevationDeg);
        axis = new double3(Math.Sin(pitch), Math.Cos(pitch), 0.0);
        return new ThrownCover(Cover, Up * height, FireGeometry.RotationFromNose(axis), carried, Up, new Random(seed));
    }

    private static bool Flat(double3 at, out double height, out double3 normal)
    {
        height = at.X;
        normal = Up;
        return true;
    }

    private static double Skin(double station, double travelled)
    {
        // Every fin counted as wide open the moment its tube lets go of it.
        if (station is < 0.23 and > -0.10 && travelled > Round.FoldingFins[0].FreeAfterMetres(Round.BodyLength)) return 0.195;
        if (station is < -1.41 and > -1.578 && travelled > Round.FoldingFins[1].FreeAfterMetres(Round.BodyLength)) return 0.22;

        for (int i = 1; i < Body.Length; i++)
        {
            (double ahead, double radius) = Body[i - 1];
            (double behind, double then) = Body[i];
            if (station <= ahead && station >= behind) return double.Lerp(then, radius, (station - behind) / (ahead - behind));
        }

        return 0.0;
    }

    // The nearest the domed cover comes to the round's skin, m, the round's nose that far out of the tube.
    private static double Clearance(ThrownCover cover, double3 mouth, double3 axis, double travelled)
    {
        double nearest = double.MaxValue;
        foreach ((double ahead, double across) in Dome)
        {
            for (int k = 0; k < 24; k++)
            {
                double turn = 2.0 * Math.PI * k / 24;
                double3 off = cover.Position - mouth
                              + (cover.Attitude * new double3(ahead, across * Math.Cos(turn), across * Math.Sin(turn)));
                double along = Vec.Dot(off, axis), aside = Vec.Len(off - (axis * along));

                double past = along - travelled;
                if (past < -Round.BodyLength) continue;
                nearest = Math.Min(nearest, past > 0.0 ? double.Hypot(past, aside)
                                                       : aside - Skin(past + (0.5 * Round.BodyLength), travelled));
            }
        }

        return nearest;
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.0)]
    public void TheRoundPassesItsCoverWithoutTouchingIt(double air)
    {
        for (int seed = 0; seed < 50; seed++)
        {
            foreach (double elevation in new[] { 0.0, 30.0, 55.0, 82.0 })
            {
                ThrownCover cover = Blown(seed, elevation, 3.0, out double3 axis);
                double3 mouth = cover.Position + (axis * Cover.Inset);
                for (double t = 0.0; t < 0.2; t += 0.001)
                {
                    double nose = (Round.LaunchSpeed * t) + (0.5 * Round.BoostAccel * t * t);
                    double clear = Clearance(cover, mouth, axis, nose);
                    Assert.True(clear > 0.0, $"seed {seed}, {elevation} deg up: {clear * 1000:F0} mm at {t * 1000:F0} ms");
                    cover.Step(0.001, Gravity, SeaLevel * air, Flat);
                }
            }
        }
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(20.0, 1.0)]
    [InlineData(0.0, 0.0)]
    public void ItComesToRestLyingFlatOnTheGroundAndNeverUnderIt(double slopeDeg, double air)
    {
        double slope = double.DegreesToRadians(slopeDeg);
        var normal = new double3(Math.Cos(slope), Math.Sin(slope), 0.0);
        bool Ground(double3 at, out double height, out double3 up)
        {
            height = Vec.Dot(at, normal);
            up = normal;
            return true;
        }

        for (int seed = 0; seed < 50; seed++)
        {
            ThrownCover cover = Blown(seed, 40.0, 3.0, out _);
            for (int frame = 0; frame < 60 * 60 && !cover.AtRest; frame++)
            {
                cover.Step(1.0 / 60.0, Gravity, SeaLevel * air, Ground);
                double3 face = cover.Attitude * new double3(1, 0, 0);
                double edge = Vec.Dot(cover.Position, normal) - (Cover.Radius * Vec.Len(Vec.RejectFrom(normal, face)));
                Assert.True(edge > -1e-6, $"seed {seed}: its edge is {-edge * 1000:F1} mm under the ground");
            }

            Assert.True(cover.AtRest);
            Assert.Equal(1.0, Math.Abs(Vec.Dot(cover.Attitude * new double3(1, 0, 0), normal)), 5);
            Assert.InRange(Vec.Dot(cover.Position, normal), 0.0, 0.02);
        }
    }

    [Fact]
    public void ItFliesTheSameAtAnyFrameRate()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            double3[] at = [.. new[] { 1.0 / 25.0, 1.0 / 60.0, 1.0 / 144.0, 0.01 / 60.0 }.Select(dt =>
            {
                ThrownCover cover = Blown(seed, 40.0, 3.0, out _);
                for (int i = 0; i < (int)Math.Round(1.0 / dt); i++) cover.Step(dt, Gravity, SeaLevel, Flat);
                return cover.Position;
            })];
            Assert.All(at, p => Assert.True(Vec.Len(p - at[0]) < 0.15, $"seed {seed}: {Vec.Len(p - at[0]):F3} m apart after a second"));
        }
    }

    [Fact]
    public void ItTakesTheLaunchersOwnMotionWithIt()
    {
        var carried = new double3(0.0, 0.0, 200.0);
        ThrownCover parked = Blown(3, 40.0, 1000.0, out _), moving = Blown(3, 40.0, 1000.0, out _, carried);
        for (int i = 0; i < 60; i++)
        {
            parked.Step(1.0 / 60.0, Gravity, 0.0, Flat);
            moving.Step(1.0 / 60.0, Gravity, 0.0, Flat);
        }

        Assert.True(Vec.Len(moving.Position - parked.Position - carried) < 1e-6);
    }

    [Fact]
    public void APauseHoldsItAndALongWarpedStepStillSetsItDown()
    {
        ThrownCover cover = Blown(5, 40.0, 3.0, out _);
        double3 before = cover.Position;
        cover.Step(0.0, Gravity, SeaLevel, Flat);
        Assert.Equal(before, cover.Position);
        Assert.Equal(0.0, cover.Age);

        for (int i = 0; i < 10; i++) cover.Step(20.0, Gravity, SeaLevel, Flat);
        Assert.True(cover.AtRest);
        Assert.InRange(cover.Position.X, 0.0, 0.02);
    }

    [Fact]
    public void ASeatedCoverShutsItsOwnTubeJustInsideTheMouth()
    {
        for (int i = 0; i < Pantsir.TubeCount; i++)
        {
            DrivePose seat = Cover.Seat(Pantsir, i);
            double3 axis = TubeGeometry.TubeAxisPodFrame(Pantsir, i);
            Assert.True(Vec.Len(seat.Position + (axis * Cover.Inset) - Pantsir.Tubes[i].Position) < 1e-12);
            Assert.True(Vec.AngleBetween(seat.Rotation * new double3(1, 0, 0), axis) < 1e-9);
        }
    }
}
