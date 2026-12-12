using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// Circles <see cref="CloudPass"/> paints flat on the main view this frame with
/// <c>Shaders/KSArmoryRing.comp</c>, over whatever is there, sky included.
/// <para>In the main viewport's own pixels, worked out in the UI pass, which reads the camera the frame
/// is rendered with; the pass scales them to the scene image. Stale as <see cref="GroundRings"/> is.</para>
/// </summary>
internal static class ScreenRings
{
    public readonly record struct Ring(float2 Centre, float Radius, float HalfWidth, float4 Colour, float Dot, int Gaps);

    private static readonly List<Ring> _rings = [];

    public static int Count => _rings.Count;

    public static Ring At(int index) => _rings[index];

    private const double StaleSeconds = 0.5;
    private static readonly System.Diagnostics.Stopwatch _sinceRenewed = new();
    private static readonly System.Diagnostics.Stopwatch _sincePainted = new();

    public static bool Fresh => _sinceRenewed.IsRunning && _sinceRenewed.Elapsed.TotalSeconds < StaleSeconds;

    /// <summary>Whether the pass painted any lately; a caller with nothing else falls back to ImGui.</summary>
    public static bool Painting => _sincePainted.IsRunning && _sincePainted.Elapsed.TotalSeconds < StaleSeconds;

    public static void BeginFrame()
    {
        _rings.Clear();
        _sinceRenewed.Restart();
    }

    public static void MarkPainted() => _sincePainted.Restart();

    /// <param name="centre">In the main viewport's pixels, from its top-left corner.</param>
    /// <param name="dot">The radius of a filled dot at the centre, or zero for none.</param>
    /// <param name="gaps">How many gaps break the ring, centred on the screen's axes; zero for whole.</param>
    public static void Add(float2 centre, float radius, float halfWidth, float4 colour, float dot = 0f, int gaps = 0)
    {
        if (radius > 0f && float.IsFinite(centre.X) && float.IsFinite(centre.Y))
            _rings.Add(new Ring(centre, radius, halfWidth, colour, dot, gaps));
    }
}
