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

    float RoundsPerMinute { get; }

    int BurstRounds { get; }

    float BurstGapSeconds { get; }

    float ReloadSeconds { get; }

    string? SoundId { get; }

    string? GunshotSoundId { get; }

    string? MuzzleFlashEffect { get; }

    double RoundInterval { get; }
}

/// <summary>A cannon after a launcher's first, declared as a <c>&lt;Gun&gt;</c>.</summary>
public sealed class GunProfile : IGunSpec
{
    public required string Label { get; init; }

    public required string? Munition { get; init; }

    public double3[] Muzzles { get; init; } = [];

    public int Ammo { get; set; } = 480;

    public float RoundMassKg { get; set; }

    public float RoundsPerMinute { get; set; } = 2500f;

    public int BurstRounds { get; set; } = 12;

    public float BurstGapSeconds { get; set; } = 0.55f;

    public float ReloadSeconds { get; set; }

    public string? SoundId { get; init; }

    public string? GunshotSoundId { get; init; }

    public string? MuzzleFlashEffect { get; init; }

    public double RoundInterval => RoundsPerMinute > 0f ? 60.0 / RoundsPerMinute : 0.0;
}
