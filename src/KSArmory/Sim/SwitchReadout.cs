namespace KSArmory;

/// <summary>
/// What the pilot is shown while an F-35B switches between hover and forward flight: how far it has got, what it is
/// waiting for, and what V would do.
/// </summary>
public sealed record SwitchReadout(string Line, double Share, string? Wants, string Key)
{
    /// <summary>Null with nothing under way.</summary>
    public static SwitchReadout? For(F35BActuators jet)
    {
        if (!jet.Switching) return null;

        if (jet.HoverCommanded)
        {
            string? slow = jet.Waiting ? $"Slowing down to {F35BRig.ConvertBelowSpeed:0} m/s first: you are at {jet.Airspeed:0}" : null;
            return new($"Switching to hover  {jet.Hover:P0}", jet.Hover, slow, "V: back to forward flight");
        }

        string speed = jet.Airspeed is { } now && now < F35BRig.WingBorneSpeed ? $"   {now:0} of {F35BRig.WingBorneSpeed:0} m/s" : "";
        return new($"Switching to forward flight  {1.0 - jet.Hover:P0}{speed}", 1.0 - jet.Hover, null, "V: back to hover");
    }
}
