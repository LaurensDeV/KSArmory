using System.Reflection;
using HarmonyLib;
using KSA;

namespace KSArmory;

/// <summary>
/// Draws what has to stay on screen with the UI hidden: a postfix on <c>Program.DrawFps</c>, which
/// <c>Program.OnFrame</c> calls outside its <c>if (DrawUI)</c> but inside the ImGui frame, so it runs every
/// frame with F2 on or off. The F-16's HUD is drawn from here, because a HUD is part of the jet rather than
/// the game's interface. <c>ScreenshotCapture</c> clears <c>DrawUI</c> too, so it lands in screenshots.
///
/// <para>The method is private, so there is no signature to pin: if KSA renames it the patch does not apply,
/// this says so once, and the HUD is drawn only while the UI is up.</para>
///
/// <para><b>Nothing here may throw.</b> It runs inside the engine's frame loop.</para>
/// </summary>
internal static class AlwaysDrawnHook
{
    private const string HarmonyId = "com.kesslersystems.ksarmory.alwaysdrawn";

    private static Action? _draw;
    private static Harmony? _harmony;
    private static bool _complained;

    public static bool Installed { get; private set; }

    public static void Install(Action draw)
    {
        _draw = draw;
        if (Installed) return;

        try
        {
            MethodInfo? target = AccessTools.Method(typeof(Program), "DrawFps", Type.EmptyTypes);
            if (target is null)
            {
                Log.Warn("KSA has no Program.DrawFps to hook; the F-16's HUD is drawn only while the UI is up");
                return;
            }

            _harmony = new Harmony(HarmonyId);
            _harmony.Patch(target, postfix: new HarmonyMethod(typeof(AlwaysDrawnHook).GetMethod(nameof(After),
                                                                                                BindingFlags.NonPublic | BindingFlags.Static)!));
            Installed = true;
            Log.Info("HUD drawn with the UI hidden too, via Program.DrawFps");
        }
        catch (Exception e)
        {
            Log.Warn($"could not hook Program.DrawFps; the F-16's HUD is drawn only while the UI is up ({e.Message})");
        }
    }

    public static void Remove()
    {
        try
        {
            _harmony?.UnpatchAll(HarmonyId);
        }
        catch (Exception e)
        {
            Log.Warn($"could not remove the always-drawn hook: {e.Message}");
        }

        _harmony = null;
        _draw = null;
        Installed = false;
    }

    private static void After()
    {
        try
        {
            _draw?.Invoke();
        }
        catch (Exception e)
        {
            if (_complained) return;
            _complained = true;
            Log.Warn($"always-drawn overlay failed: {e.GetType().Name}: {e.Message}");
        }
    }
}
