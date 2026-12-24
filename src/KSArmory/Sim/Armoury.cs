namespace KSArmory;

/// <summary>
/// What a mod depending on KSArmory calls to add its weapons, to be told what weapons do, and to use them.
///
/// <para><b>This is the whole code surface</b>, and it is deliberately narrow. It is
/// for the mod that ships an assembly: a pack with no code needs none of it, because
/// <c>InstalledPacks</c> reads a <c>KSArmory/</c> folder in every installed mod and registers what
/// it finds through the same <see cref="Register"/>. A pack with code is an ordinary StarMap mod
/// that declares <c>ModDependencies = [ { ModId = "KSArmory" } ]</c> and calls this from its own
/// <c>[StarMapBeforeMain]</c>. StarMap holds it back until this mod is up and shares this assembly
/// with it, both by default.</para>
///
/// <para><b>Text and numbers, not profiles or craft.</b> Constructing a <see cref="LauncherProfile"/> means referencing
/// <c>Brutal.Numerics</c> for <c>double3</c>, which is RocketWerkz's to distribute and not
/// ours — so a pack that builds one inherits this repository's whole assembly problem. A pack that
/// passes a string needs <c>KSArmory.dll</c> and <c>StarMap.API.dll</c> and nothing else, and the
/// loader ships the second. Keep it that way.</para>
/// </summary>
public static class Armoury
{
    /// <summary>The definition schema this build reads. A pack states it in its file.</summary>
    public static int Schema => PackReader.Schema;

    /// <summary>
    /// Whether there is still time to register. Open from load until the roster is built; a pack
    /// calling from <c>[StarMapBeforeMain]</c> or <c>[StarMapImmediateLoad]</c> is always in time.
    /// </summary>
    public static bool IsOpen => Catalogue.IsOpen;

    /// <summary>
    /// Read a pack's definitions and register what survives.
    /// </summary>
    /// <param name="definitions">The contents of a weapon-definition file.</param>
    /// <param name="source">What the pack calls itself. It supplies this; nothing looks it up,
    /// and it is what keeps two packs' identically named rounds apart.</param>
    public static PackResult Register(string definitions, string source)
        => Catalogue.Register(
            PackReader.Read(definitions, source, Catalogue.Munitions, Catalogue.Sensors, Catalogue.Decoys,
                            Catalogue.ArmourMaterials, Catalogue.Written));

    /// <summary>
    /// Several definition texts read as one unit, as a pack's folder is: a launcher may name a round
    /// or a sensor declared in another of them, whatever order they come in. One result per text.
    /// </summary>
    /// <param name="definitions">Each text, under a name the log can report it by, such as its file name.</param>
    /// <param name="source">What the pack calls itself: its mod Id, so the folder scan knows it has registered.</param>
    public static IReadOnlyList<PackResult> Register(IEnumerable<(string Name, string Definitions)> definitions,
                                                     string source)
        => [.. PackFiles.Register(definitions, source).Select(r => r.Result)];

    /// <summary>A round left a weapon. A laser throws none, so it raises nothing here.</summary>
    public static event Action<ShotFired>? Fired
    {
        add => ModFeed.Fired.Add(value);
        remove => ModFeed.Fired.Remove(value);
    }

    /// <summary>A round damaged a craft. Fire, leaks and a laser's burn are not reported.</summary>
    public static event Action<CraftHit>? Hit
    {
        add => ModFeed.Hit.Add(value);
        remove => ModFeed.Hit.Remove(value);
    }

    /// <summary>A round stopped flying.</summary>
    public static event Action<RoundOver>? Over
    {
        add => ModFeed.Over.Add(value);
        remove => ModFeed.Over.Remove(value);
    }

    /// <summary>The weapons fitted to a craft, by its KSA Id. Empty outside flight or for no such craft.</summary>
    public static IReadOnlyList<FittedWeapon> WeaponsOn(string craft) => ModFeed.WeaponsOn?.Invoke(craft) ?? [];

    /// <summary>
    /// Presses a weapon's trigger, as its FIRE button does and refused for the same reasons. Pressed after
    /// the next step; <paramref name="answer"/> is then given why not, or empty when it fired.
    /// </summary>
    public static void Fire(string craft, string weapon, Action<string>? answer = null)
        => ModFeed.Ask(new WeaponRequest(craft, weapon, null, answer));

    /// <summary>
    /// Points a weapon at a craft, as a shift-click does; an empty <paramref name="target"/> lets go. Answered
    /// as <see cref="Fire"/> is.
    /// </summary>
    public static void Aim(string craft, string weapon, string target, Action<string>? answer = null)
        => ModFeed.Ask(new WeaponRequest(craft, weapon, target, answer));
}
