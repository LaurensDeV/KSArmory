using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace KSArmory;

/// <summary>An F-35B's switch between hover and forward flight, over the view of whoever is flying it.</summary>
internal static class SwitchOverlay
{
    private static readonly ImColor8 Text = new(235, 240, 245, 240);
    private static readonly ImColor8 Wants = new(255, 200, 90, 250);
    private static readonly ImColor8 Quiet = new(180, 190, 200, 200);
    private static readonly ImColor8 Behind = new(10, 14, 18, 150);
    private static readonly ImColor8 Bar = new(110, 200, 255, 230);

    private const float LeastWidth = 420f, BarHeight = 6f, Line = 20f, Margin = 10f;

    // Pixels: KSA's first alert, and room for this many of the lines of it, so neither covers the other.
    private const float Alerts = 150f, AlertLines = 4f;

    public static void Draw()
    {
        if (KsaWorld.ControlledVehicle is not { } craft || F35B.Switching(craft) is not { } switching) return;

        if (ScreenOverlay.Begin("##KSArmoryF35BSwitch", out ImGuiViewportPtr main))
        {
            ImDrawListPtr draw = ImGui.GetWindowDrawList();
            float width = Math.Max(LeastWidth, ImGui.CalcTextSize(switching.Wants ?? "").X + (Margin * 2f));
            float left = main.Pos.X + ((main.Size.X - width) * 0.5f), top = main.Pos.Y + Alerts + (AlertLines * ImGui.GetTextLineHeightWithSpacing() * 1.25f);
            float height = (Margin * 2f) + (Line * (switching.Wants is null ? 2f : 3f)) + BarHeight;
            draw.AddRectFilled(new float2(left, top), new float2(left + width, top + height), Behind);

            float x = left + Margin, y = top + Margin;
            draw.AddText(new float2(x, y), Text, switching.Line);
            y += Line;
            draw.AddRectFilled(new float2(x, y), new float2(x + (width - (Margin * 2f)), y + BarHeight), Behind);
            draw.AddRectFilled(new float2(x, y), new float2(x + ((width - (Margin * 2f)) * (float)switching.Share), y + BarHeight), Bar);
            y += BarHeight + 4f;
            if (switching.Wants is { } wants)
            {
                draw.AddText(new float2(x, y), Wants, wants);
                y += Line;
            }
            draw.AddText(new float2(x, y), Quiet, switching.Key);
        }
        ImGui.End();
    }
}
