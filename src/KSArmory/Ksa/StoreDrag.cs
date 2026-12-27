using KSA;

namespace KSArmory;

/// <summary>
/// The drag of what a launcher has let go of. KSA's aerodynamics are built from a part's colliders, so a store with one of
/// its own has it shrunk into the rack it hung from once it has left, and back at its size when the rack is loaded again.
/// </summary>
internal static class StoreDrag
{
    private const string RoundSuffix = "RoundCollider";

    // Small enough to be inside the rack wherever along it the store hung.
    private static readonly ScaleFactors Gone = new(0.02), Hung = new(1.0);

    private static bool _complained;

    /// <summary>Called each frame for every launcher; writes only when a store has left or come back.</summary>
    public static void Want(Vehicle craft, Part part, bool loaded)
    {
        try
        {
            ScaleFactors size = loaded ? Hung : Gone;
            bool changed = false;
            foreach (ColliderModule collider in part.SubtreeModules.Get<ColliderModule>())
            {
                if (collider.TemplateId?.EndsWith(RoundSuffix, StringComparison.Ordinal) != true) continue;

                bool there = collider.Scale > Gone.Scale;
                if (there == loaded) continue;

                collider.SetScale(in size);
                changed = true;
            }
            if (!changed) return;

            craft.Parts.MarkDerivedDirty(DerivedData.AeroMesh);
            Log.Info($"store drag: {part.Id} on {KsaWorld.DisplayName(craft)} {(loaded ? "carries its store" : "has let its store go")}");
        }
        catch (Exception e)
        {
            if (!_complained) Log.Warn($"store drag: {e.GetType().Name}: {e.Message}");
            _complained = true;
        }
    }
}
