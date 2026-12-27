using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// Brackets around what the chased round is flying at, which is otherwise a pixel until the last frames,
/// or for a falling store the place it lands and the seconds it has: its rings are on the ground.
/// <para>An ImGui overlay, not world-space lines: those shrink with the target, and the gizmo renderer
/// runs only for the main viewport.</para>
/// </summary>
internal static class ChaseHud
{
    private static readonly ReticleStroke[] _strokes = new ReticleStroke[Reticle.MaxStrokes];

    private static readonly ImColor8 Target = new(255, 90, 60, 235);
    private static readonly ImColor8 Landing = new(255, 255, 255, 235);
    private static readonly ImColor8 Missing = new(255, 90, 60, 255);
    private static readonly ImColor8 Shadow = new(0, 0, 0, 170);

    // From the floor at the moment the view is taken to a good part of the screen at impact. The
    // same root curve the camera closes on, so the two move together.
    private static float BracketHalfSize(double closing, int screenHeight)
    {
        float grown = screenHeight * 0.32f;

        if (!double.IsFinite(closing)) return Reticle.MinBoxHalfSize;

        double t = 1.0 - Math.Sqrt(Math.Clamp(closing, 0.0, 1.0));

        return (float)(Reticle.MinBoxHalfSize + ((grown - Reticle.MinBoxHalfSize) * t));
    }

    /// <param name="reach">What has solved the ridden store's fall, or null where nothing has.</param>
    public static void Draw(ChaseCamera chase, StoreReach? reach)
    {
        if (chase.Round is not { } round) return;
        if (FallView.Applies(round.Munition, round.Tube))
        {
            DrawFall(chase, round, reach);
            return;
        }

        // Any aim, a place on the ground included, read off the camera rather than resolved again so
        // the bracket is around the point the camera was aimed at.
        if (chase.Aim is not { } aim) return;

        int viewport = KsaWorld.MainViewportIndex;
        double3 at = aim.PositionEcl;

        if (!KsaWorld.TryProjectIntoViewport(viewport, at, out float2 centre, out _, out int height))
        {
            return;
        }

        double range = Vec.Len(at - round.PositionEcl);

        // Sized by how far through the flight the round is, not by the target's apparent size, so
        // the brackets read as how close it is rather than how big the target is.
        float half = BracketHalfSize(chase.Closing, height);

        // Closed brackets, and no ranging ladder: the range is written beside it in metres, so a
        // scale for judging it by eye is decoration.
        int count = Reticle.Build(centre, half, settled: true, _strokes, ladder: false);
        if (count == 0) return;

        if (ScreenOverlay.Begin("##KSArmoryChaseHud"))
        {
            ImDrawListPtr draw = ImGui.GetWindowDrawList();

            for (int i = 0; i < count; i++)
            {
                // Twice, dark under bright, so it stays readable against sky and terrain alike.
                draw.AddLine(_strokes[i].A + new float2(1f, 1f), _strokes[i].B + new float2(1f, 1f),
                             Shadow, 2.5f);
                draw.AddLine(_strokes[i].A, _strokes[i].B, Target, 1.6f);
            }

            draw.AddText(new float2(centre.X + half + 8f, centre.Y - 6f), Target, $"{range:F0} m");
        }

        ImGui.End();
    }

    /// <summary>
    /// Whether the view is watching a store arrive, or holding on where it went off: nothing is drawn
    /// over that, from here or from any other mark on the ground.
    /// </summary>
    public static bool KeepsClear(ChaseCamera chase, StoreReach? reach)
    {
        if (!chase.HoldsMainView) return false;
        if (chase.Round is not { } round) return true;
        if (!FallView.Applies(round.Munition, round.Tube)) return false;

        return chase.Riding is null || !FallView.Shows(SecondsToGo(chase, round, reach));
    }

    private static double SecondsToGo(ChaseCamera chase, IProjectile round, StoreReach? reach)
        => reach is not null && reach.TryFall(round, out _, out double flown, out _) && double.IsFinite(flown)
               ? flown
               : chase.ArrivesIn;

    private static void DrawFall(ChaseCamera chase, IProjectile round, StoreReach? reach)
    {
        if (KeepsClear(chase, reach)) return;

        bool misses = false;
        double3 at = chase.Aim?.PositionEcl ?? default;
        if (!(reach?.TryFall(round, out at, out _, out misses) ?? false) && chase.Aim is null) return;

        int viewport = KsaWorld.MainViewportIndex;
        if (!KsaWorld.TryProjectIntoViewport(viewport, at, out float2 centre, out _, out int height)) return;

        // The ring's long half on screen lies square to the line of sight, and its short half is that
        // times the slope the ground is seen at.
        double3 sight = Vec.Unit(at - KsaWorld.CameraPositionEcl());
        double3 up = chase.RiddenSystem?.EffectBody is { } body ? Vec.Unit(at - body.GetPositionEcl()) : sight;
        double3 aside = Vec.Unit(Vec.Cross(sight, up));
        double lethal = Warhead.LethalRadius(round.Munition.ChargeKg);
        float ring = KsaWorld.TryProjectUnbounded(viewport, at + (aside * lethal), out float2 rim)
                         ? float2.Distance(centre, rim)
                         : 0f;

        ImColor8 ink = misses ? Missing : Landing;
        bool small = ring < FallView.SmallestRingPixels;
        int count = small ? Reticle.Build(centre, Reticle.MinBoxHalfSize, settled: false, _strokes, ladder: false) : 0;

        string left = FallView.Countdown(SecondsToGo(chase, round, reach));
        if (misses) left = left.Length > 0 ? $"{left}   out of reach" : "out of reach";

        // Over the ring and not under it, which is where the store itself is.
        float over = small ? Reticle.MinBoxHalfSize : ring * (float)Math.Abs(Vec.Dot(sight, up));
        over = Math.Min(over, height * 0.3f) + 8f;

        if (ScreenOverlay.Begin("##KSArmoryChaseHud"))
        {
            ImDrawListPtr draw = ImGui.GetWindowDrawList();

            draw.AddCircleFilled(centre, 3.6f, Shadow, 16);
            draw.AddCircleFilled(centre, 2.4f, ink, 16);

            for (int i = 0; i < count; i++)
            {
                draw.AddLine(_strokes[i].A + new float2(1f, 1f), _strokes[i].B + new float2(1f, 1f), Shadow, 2.5f);
                draw.AddLine(_strokes[i].A, _strokes[i].B, ink, 1.6f);
            }

            if (left.Length > 0)
            {
                float2 size = ImGui.CalcTextSize(left);
                float2 text = new(centre.X - (size.X * 0.5f), centre.Y - over - size.Y);
                draw.AddText(text + new float2(1f, 1f), Shadow, left);
                draw.AddText(text, ink, left);
            }
        }

        ImGui.End();
    }
}
