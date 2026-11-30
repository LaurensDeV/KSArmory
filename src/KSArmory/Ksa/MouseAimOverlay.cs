using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// Mouse aim's marks on the main view, in place of the pointer: an open ring on the cursor, a cross
/// where the gun points, and with a target a diamond on the lead. The cross on the diamond is the shot.
/// <para>The cursor's ring goes once the gun is laid inside it, so one mark means on and two mean still
/// slewing. The cross is dim while the drives settle and a red X where the gun cannot follow.</para>
/// </summary>
internal static class MouseAimOverlay
{
    private static readonly ImColor8 Cursor = new(235, 235, 235, 210);
    private static readonly ImColor8 Gun = new(255, 200, 60, 240);
    private static readonly ImColor8 GunSettling = new(255, 200, 60, 110);
    private static readonly ImColor8 Blocked = new(255, 70, 60, 240);
    private static readonly ImColor8 Lead = new(255, 120, 80, 235);
    private static readonly ImColor8 OnLead = new(90, 255, 120, 245);
    private static readonly ImColor8 Outline = new(0, 0, 0, 150);

    // The cursor ring's ink for the ring pass, with the brightness it keeps over the darkest sky.
    private static readonly float4 CursorInk = new(0.92f, 0.92f, 0.92f, 0.25f);

    private const float CursorRadius = 18f;
    private const int CursorGaps = 4;
    private const float CursorHalfWidth = 1.25f;

    private const float CrossGap = 4f;
    private const float CrossArm = 7f;
    private const float DiamondHalf = 7f;
    private const float RangeArcRadius = 13f;
    private const float FireCueMinPx = 10f;

    public static void Draw(WeaponSystem system, SystemConfig policy)
    {
        if (!policy.MouseAim && !policy.MouseFire) return;
        if (system.Platform is not { } platform) return;

        bool overWorld = !ImGui.GetIO().WantCaptureMouse;
        bool hasSight = system.TryMouseAimSight(out MouseAimSight sight);
        if (!overWorld && !hasSight) return;

        if (!ScreenOverlay.Begin("##KSArmoryMouseAim", out ImGuiViewportPtr viewport))
        {
            ImGui.End();
            return;
        }

        ImDrawListPtr draw = ImGui.GetWindowDrawList();

        // The ring stands in for the pointer over the world; over the panel the pointer is needed.
        if (overWorld) ImGui.SetMouseCursor(ImGuiMouseCursor.None);

        float2 mouse = ImGui.GetMousePos();
        float2? gunAt = hasSight ? DrawGun(draw, system, platform, sight, viewport) : null;

        // Laid off the cursor over ground, which the shell's drop asks for, the cursor keeps its ring.
        bool gunOn = gunAt is { } gun && !sight.Settling && !sight.CannotReach
                     && Vec2Len(gun - mouse) <= CursorRadius;
        if (overWorld && !gunOn) DrawCursor(draw, mouse);

        ImGui.End();
    }

    private static void DrawCursor(ImDrawListPtr draw, float2 at)
    {
        float2 origin = KSA.Program.MainViewport is { } view ? new float2(view.Position.X, view.Position.Y) : default;
        ScreenRings.Add(at - origin, CursorRadius, CursorHalfWidth, CursorInk, gaps: CursorGaps);
        if (ScreenRings.Painting) return;

        // As the shader breaks it: a gap of a quarter of each arc's span, centred on the screen's axes.
        const float span = MathF.Tau / CursorGaps;
        const float gapHalf = span * 0.12f;
        for (int i = 0; i < CursorGaps; i++)
        {
            float a0 = (i * span) + gapHalf, a1 = ((i + 1) * span) - gapHalf;
            Arc(draw, at, CursorRadius, a0, a1, Outline, 3.5f);
            Arc(draw, at, CursorRadius, a0, a1, Cursor, 2f);
        }
    }

    // Where the gun's cross landed on the screen, or null where it is not in view.
    private static float2? DrawGun(ImDrawListPtr draw, WeaponSystem system, KSA.Vehicle platform,
                                   MouseAimSight sight, ImGuiViewportPtr viewport)
    {
        int main = KsaWorld.MainViewportIndex;

        // With a target, both carried onto its drawn position as separations, as the sight's pipper is:
        // the solve is from the analytic one. Without, the gun's off the craft's own draw anchor.
        double3 gunEgo, leadEgo = default, targetEgo = default;
        if (sight.Target is { } target)
        {
            if (!target.Contact.TryDrawEgo(out targetEgo)) return null;
            leadEgo = targetEgo + (sight.LeadEcl - target.PositionEcl);
            gunEgo = leadEgo + (sight.BoreEcl - sight.LeadEcl);
        }
        else if (!KsaWorld.BeginDraw(platform, system.PlatformEcl)
                 || !KsaWorld.TryAnchoredEgo(sight.BoreEcl, out gunEgo))
        {
            return null;
        }

        bool gunShown = KsaWorld.TryProjectEgoOrClamp(main, gunEgo, out float2 gunAt, out bool gunInView)
                        && gunInView;

        if (sight.Target is { } held
            && KsaWorld.TryProjectEgoOrClamp(main, leadEgo, out float2 leadAt, out bool leadInView) && leadInView)
        {
            // What one shell covers at that range is how close counts as on.
            MunitionProfile shell = Catalogue.MunitionNamed(system.Profile.GunMunition ?? system.Munition.Name);
            float tolerance = Math.Max(FireCueMinPx,
                SightZoom.ApparentPixels(Warhead.LethalRadius(shell.ChargeKg), held.Range,
                                         double.RadiansToDegrees(KsaWorld.ViewportFovRad(main)), viewport.Size.Y));

            bool cue = gunShown && !sight.Settling && !sight.CannotReach
                       && Vec2Len(gunAt - leadAt) <= tolerance;
            ImColor8 colour = cue ? OnLead : Lead;

            // Target to lead: the line is the lead being taken.
            if (KsaWorld.TryProjectEgoOrClamp(main, targetEgo, out float2 targetAt, out bool targetInView)
                && targetInView)
            {
                draw.AddLine(targetAt, leadAt, Outline, 2.5f);
                draw.AddLine(targetAt, leadAt, colour, 1f);
            }

            Diamond(draw, leadAt, colour, filled: cue);

            // Full at the shell's longest reach, unwinding as the target closes.
            float share = (float)Math.Clamp(sight.RangeFraction, 0.0, 1.0);
            if (share > 0f)
            {
                const float top = -MathF.PI / 2f;
                Arc(draw, leadAt, RangeArcRadius, top, top + (share * MathF.Tau), Outline, 4f);
                Arc(draw, leadAt, RangeArcRadius, top, top + (share * MathF.Tau), colour, 2f);
            }
        }

        if (!gunShown) return null;

        if (sight.CannotReach) Cross(draw, gunAt, Blocked, diagonal: true);
        else Cross(draw, gunAt, sight.Settling ? GunSettling : Gun, diagonal: false);
        return gunAt;
    }

    // Four arms round an open middle, so the mark never covers what it is on.
    private static void Cross(ImDrawListPtr draw, float2 at, ImColor8 colour, bool diagonal)
    {
        float s = diagonal ? MathF.Sqrt(0.5f) : 1f;
        Span<float2> dirs = diagonal
            ? [new(s, s), new(-s, s), new(s, -s), new(-s, -s)]
            : [new(1f, 0f), new(-1f, 0f), new(0f, 1f), new(0f, -1f)];

        foreach (float2 d in dirs)
        {
            float2 a = at + (d * CrossGap), b = at + (d * (CrossGap + CrossArm));
            draw.AddLine(a, b, Outline, 4f);
            draw.AddLine(a, b, colour, 2f);
        }

        if (!diagonal) draw.AddCircleFilled(at, 1.5f, colour);
    }

    private static void Diamond(ImDrawListPtr draw, float2 at, ImColor8 colour, bool filled)
    {
        float2 n = at + new float2(0f, -DiamondHalf), e = at + new float2(DiamondHalf, 0f);
        float2 s = at + new float2(0f, DiamondHalf), w = at + new float2(-DiamondHalf, 0f);

        if (filled) draw.AddQuadFilled(n, e, s, w, colour);
        draw.AddQuad(n, e, s, w, Outline, 3.5f);
        draw.AddQuad(n, e, s, w, colour, 1.8f);
    }

    private static void Arc(ImDrawListPtr draw, float2 centre, float radius, float from, float to,
                            ImColor8 colour, float thickness)
    {
        int steps = Math.Max(2, (int)MathF.Ceiling(MathF.Abs(to - from) / MathF.Tau * 64f));
        float2 last = centre + new float2(MathF.Cos(from), MathF.Sin(from)) * radius;
        for (int i = 1; i <= steps; i++)
        {
            float a = from + ((to - from) * i / steps);
            float2 next = centre + new float2(MathF.Cos(a), MathF.Sin(a)) * radius;
            draw.AddLine(last, next, colour, thickness);
            last = next;
        }
    }

    private static float Vec2Len(float2 v) => MathF.Sqrt((v.X * v.X) + (v.Y * v.Y));
}
