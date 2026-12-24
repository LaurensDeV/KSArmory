using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// One cannon on a launcher: what it fires, from which muzzles and how fast. A launcher's own Gun*
/// fields are its first cannon, and each <c>&lt;Gun&gt;</c> it declares is another riding the same
/// elevating mount.
/// </summary>
public interface IGunSpec
{
    string Label { get; }

    string? Munition { get; }

    /// <summary>Each barrel's muzzle in the cannon subpart's own frame, at its modelled pose.</summary>
    double3[] Muzzles { get; }

    int Ammo { get; }

    float RoundMassKg { get; }

    /// <summary>What it can be fed from, its own <see cref="Munition"/> first. The operator picks which.</summary>
    GunBelt[] Belts { get; }

    /// <summary>
    /// The half-angle eight rounds in ten stay inside (deg). The lead and the lay aim down the middle of it.
    /// </summary>
    float DispersionDeg { get; }

    /// <summary>
    /// How long the barrels take to reach speed before the first round may leave (s), and to run down. Zero fires
    /// at once.
    /// </summary>
    float SpinUpSeconds { get; }

    float SpinDownSeconds { get; }

    /// <summary>
    /// Heat each round adds, what is lost a second and the heat it stops at, all in the definition's own unit. A
    /// <see cref="MaxHeat"/> of zero never overheats.
    /// </summary>
    float HeatPerShot { get; }

    float HeatLossPerSecond { get; }

    float MaxHeat { get; }

    float RoundsPerMinute { get; }

    int BurstRounds { get; }

    float BurstGapSeconds { get; }

    float ReloadSeconds { get; }

    string? SoundId { get; }

    string? GunshotSoundId { get; }

    string? MuzzleFlashEffect { get; }

    double RoundInterval { get; }
}

/// <summary>One kind of round a cannon can be fed, and how many of them it carries.</summary>
public sealed record GunBelt(string Munition, int Rounds, float RoundMassKg);

/// <summary>A cannon after a launcher's first, declared as a <c>&lt;Gun&gt;</c>.</summary>
public sealed class GunProfile : IGunSpec
{
    public required string Label { get; init; }

    public required string? Munition { get; init; }

    public double3[] Muzzles { get; init; } = [];

    public int Ammo { get; set; } = 480;

    public float RoundMassKg { get; set; }

    /// <summary>The belts after its own.</summary>
    public GunBelt[] ExtraBelts { get; init; } = [];

    public GunBelt[] Belts => _belts ??= Munition is null ? [] : [new(Munition, Ammo, RoundMassKg), .. ExtraBelts];

    private GunBelt[]? _belts;

    public float DispersionDeg { get; set; }

    public float SpinUpSeconds { get; set; }

    public float SpinDownSeconds { get; set; } = 1f;

    public float HeatPerShot { get; set; }

    public float HeatLossPerSecond { get; set; }

    public float MaxHeat { get; set; }

    public float RoundsPerMinute { get; set; } = 2500f;

    public int BurstRounds { get; set; } = 12;

    public float BurstGapSeconds { get; set; } = 0.55f;

    public float ReloadSeconds { get; set; }

    public string? SoundId { get; init; }

    public string? GunshotSoundId { get; init; }

    public string? MuzzleFlashEffect { get; init; }

    public double RoundInterval => RoundsPerMinute > 0f ? 60.0 / RoundsPerMinute : 0.0;
}
