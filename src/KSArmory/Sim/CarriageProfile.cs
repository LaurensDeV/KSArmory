namespace KSArmory;

/// <summary>
/// A part a store hangs from, whose own rack or rail is hidden while something is on its station, because the
/// store brings the same one and mates at the same origin. Not a weapon, so it makes no component row.
/// </summary>
public sealed class CarriageProfile
{
    public required string PartId { get; init; }

    /// <summary>The Id of the part's <c>Connector</c> a store mates to.</summary>
    public required string StoreConnector { get; init; }

    /// <summary>Every subpart whose Id contains this is the carriage, shown only while the station is empty.</summary>
    public required string CarriageMarker { get; init; }
}
