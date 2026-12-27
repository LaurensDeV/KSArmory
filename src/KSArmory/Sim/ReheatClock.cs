namespace KSArmory;

/// <summary>
/// How long the real F-35B may stay supersonic in afterburner: 80 seconds in all at Mach 1.2 or 40 at Mach 1.3, and none
/// again until three minutes without it. A pilot's limit, so it only says when it is past.
/// </summary>
public sealed class ReheatClock
{
    private const double From = 1.2, Twice = 1.3, Seconds = 80.0, Rest = 180.0;

    private double _used, _rested;
    private bool _told;

    /// <summary>True once, as the time runs out.</summary>
    public bool RunsOut(double mach, bool reheat, double dt)
    {
        if (!reheat || mach < From)
        {
            _rested = reheat ? 0.0 : _rested + dt;
            if (_rested >= Rest) (_used, _told) = (0.0, false);
            return false;
        }

        _rested = 0.0;
        _used += dt * (mach >= Twice ? 2.0 : 1.0);
        if (_told || _used < Seconds) return false;
        return _told = true;
    }
}
