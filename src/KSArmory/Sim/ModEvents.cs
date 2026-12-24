namespace KSArmory;

/// <summary>How a round stopped flying.</summary>
public enum RoundEnd
{
    /// <summary>Its warhead went off, or it struck something with none to go off.</summary>
    Burst,

    /// <summary>It struck something before its fuse armed.</summary>
    Dud,

    /// <summary>It ran out its flight time with nothing met.</summary>
    Expired,

    /// <summary>Another weapon destroyed it in the air.</summary>
    ShotDown,
}

/// <summary>A round left a weapon.</summary>
/// <param name="Round">Numbers this round for the session, and is the same in its <see cref="RoundOver"/>.</param>
/// <param name="Craft">The KSA Id of the craft that fired.</param>
/// <param name="Weapon">The part Id of the launcher.</param>
/// <param name="Munition">The round's registered name, <c>pack:name</c> for a pack's.</param>
public readonly record struct ShotFired(long Round, string Craft, string Weapon, string Munition);

/// <summary>A round stopped flying.</summary>
/// <param name="Struck">The craft it ran into, or empty for the ground, the air or a round.</param>
public readonly record struct RoundOver(long Round, string Craft, string Weapon, string Munition, RoundEnd How,
                                        string Struck, double AgeSeconds);

/// <summary>A round did damage to a craft: once for each craft one burst reached.</summary>
/// <param name="Struck">The KSA Id of the craft that was hit.</param>
/// <param name="Craft">The KSA Id of the craft that fired.</param>
/// <param name="PartsDamaged">Parts it cost something, broken ones included.</param>
/// <param name="PartsBroken">Parts it broke off.</param>
/// <param name="Destroyed">The whole craft is gone, and the two counts say nothing.</param>
public readonly record struct CraftHit(string Struck, string Craft, string Weapon, string Munition, int PartsDamaged,
                                       int PartsBroken, bool Destroyed);

/// <summary>One weapon on a craft, however many stations of it are fitted.</summary>
/// <param name="Weapon">The part Id of the launcher, which is what <see cref="Armoury.Fire"/> takes.</param>
/// <param name="Rounds">What is left for its trigger across every station, or seconds of lasing.</param>
/// <param name="Holding">Why its trigger would be refused now, or empty when it would fire.</param>
public readonly record struct FittedWeapon(string Weapon, string DisplayName, int Stations, int Rounds, string Holding);
