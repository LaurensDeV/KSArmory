using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// The muzzle covers launches have blown off: flown by <see cref="ThrownCover"/> over the ground they left, and
/// drawn as instances of the launcher's own cover, so they outlive it and lie where they fell.
/// </summary>
internal static class MuzzleCovers
{
    // The most kept in the world; the oldest go first.
    private const int MaxCovers = 60;

    // One still up by now is in orbit, or on a body so small that nobody waits for it.
    private const double FliesForSeconds = 600.0;

    // Past this a cover is a tenth of a pixel in the main view, and a few in a sight at full zoom.
    private const double DrawnWithinMetres = 3000.0;

    // Under this height the ground's own tilt is read, two more lookups a frame.
    private const double TiltReadUnderMetres = 2.0;
    private const double TiltStepMetres = 0.25;

    // The round is held only while it is what the cover has to keep clear of.
    private sealed class Entry(Celestial body, PartModel model, ThrownCover cover, IProjectile round)
    {
        public readonly Celestial Body = body;
        public readonly PartModel Model = model;
        public readonly ThrownCover Cover = cover;
        public IProjectile? Round = round;
    }

    private static readonly List<Entry> _all = [];

    public static void Clear() => _all.Clear();

    /// <summary>Throws the cover drawn as <paramref name="seated"/> off its tube, as <paramref name="round"/> leaves it.</summary>
    public static void Blow(Vehicle platform, Part launcher, Part seated, MuzzleCover cover, IProjectile round)
    {
        try
        {
            if (platform.Parent is not Celestial body || LauncherPart.ModelOf(seated) is not { } model) return;

            // Read live with the body, as an effect on a round is placed, so the planet's motion cancels.
            double3 platformEcl = KsaWorld.PositionEcl(platform);
            if (!LauncherPart.TryPartPointEcl(platform, launcher, seated.PositionParentAsmb, platformEcl, out double3 ecl)) return;

            doubleQuat ecl2Ground = doubleQuat.Conjugate(body.GetBodyFixed2Ecl());
            double3 position = ecl2Ground * (ecl - body.GetPositionEcl());
            double3 carried = ecl2Ground * (KsaWorld.VelocityEcl(platform) - KsaWorld.GroundVelocityAt(body, platformEcl));
            doubleQuat attitude = ecl2Ground * platform.Asmb2Ego * launcher.Asmb2VehicleAsmb * seated.Asmb2ParentAsmb;
            if (!Vec.IsFinite(position) || !Vec.IsFinite(carried)) return;

            if (_all.Count >= MaxCovers) _all.RemoveAt(0);
            _all.Add(new Entry(body, model, new ThrownCover(cover, position, attitude, carried, Vec.Unit(position), Random.Shared), round));
        }
        catch (Exception e)
        {
            Log.Debug(() => $"muzzle cover not thrown: {e.Message}");
        }
    }

    public static void Update(double dt)
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            Entry entry = _all[i];
            if (entry.Cover.AtRest) continue;

            try
            {
                // On its round's clock while they are close, or whichever stepped first would run into the other.
                double step = dt;
                if (entry.Round is { State: RoundState.Flying } round && entry.Cover.Age < 1.0) step = round.Age - entry.Cover.Age;
                else entry.Round = null;

                Step(entry, step);
                if (entry.Cover.Age > FliesForSeconds && !entry.Cover.AtRest) _all.RemoveAt(i);
            }
            catch (Exception e)
            {
                Log.Debug(() => $"muzzle cover dropped: {e.Message}");
                _all.RemoveAt(i);
            }
        }
    }

    private static void Step(Entry entry, double dt)
    {
        Celestial body = entry.Body;
        doubleQuat ground2Ecl = body.GetBodyFixed2Ecl();
        double3 ecl = body.GetPositionEcl() + (ground2Ecl * entry.Cover.Position);
        double3 gravity = doubleQuat.Conjugate(ground2Ecl) * KsaWorld.GravityAt(body, ecl);
        double density = KsaWorld.MediumDensityRatioAt(body, ecl) * Medium.ReferenceDensityKgPerM3;

        entry.Cover.Step(dt, gravity, density, (double3 at, out double height, out double3 normal) => TryGround(body, at, out height, out normal));

        if (!entry.Cover.AtRest) return;
        double3 lies = Vec.Unit(entry.Cover.Position);
        Log.Debug(() => $"muzzle cover at rest after {entry.Cover.Age:F1} s, at {double.RadiansToDegrees(Math.Asin(lies.Z)):F6}, "
                        + $"{double.RadiansToDegrees(Math.Atan2(lies.Y, lies.X)):F6}");
    }

    private static bool TryGround(Celestial body, double3 at, out double height, out double3 normal)
    {
        normal = Vec.Unit(at);
        if (!TryHeight(body, at, out height)) return false;
        if (height > TiltReadUnderMetres) return true;

        double3 up = normal;
        double3 east = Vec.Unit(Vec.AnyPerpendicular(up)) * TiltStepMetres;
        double3 north = Vec.Cross(up, east);
        if (!TryHeight(body, at + east, out double atEast) || !TryHeight(body, at + north, out double atNorth)) return true;

        // A step up, a kerb or a pad's edge, is not a slope.
        double3 tilt = (east * (atEast - height)) + (north * (atNorth - height));
        double3 leaning = Vec.Unit(up + (tilt / (TiltStepMetres * TiltStepMetres)));
        if (Vec.Dot(leaning, up) < 0.7) return true;

        normal = leaning;
        height *= Vec.Dot(leaning, up);
        return true;
    }

    // Over the terrain, or a launch pad standing on it.
    private static bool TryHeight(Celestial body, double3 at, out double height)
    {
        height = 0.0;
        double radius = Vec.Len(at);
        if (!(radius > 0.0) || !new TerrainHeights(body, accurate: true).TryHeight(body.GetCcf2Cce() * (at / radius), out double terrain)) return false;

        height = radius - (body.MeanRadius + terrain);
        if (LaunchPads.On(body).TryHeightOver(at, out double overPad)) height = Math.Min(height, overPad);
        return true;
    }

    /// <summary>Off the camera's view of the body, as a loose round is.</summary>
    public static void Draw(IViewport viewport, int frameIndex)
    {
        if (_all.Count == 0 || viewport.GetCamera() is not { } camera) return;

        foreach (Entry entry in _all)
        {
            doubleQuat ground2Ecl = entry.Body.GetBodyFixed2Ecl();
            double3 ego = camera.GetPositionEgo(entry.Body) + (ground2Ecl * entry.Cover.Position);
            if (!Vec.IsFinite(ego) || Vec.Len(ego) > DrawnWithinMetres) continue;

            WeaponSystem.AddInstance(entry.Model, double3.One, ground2Ecl * entry.Cover.Attitude, ego, viewport, frameIndex);
        }
    }
}
