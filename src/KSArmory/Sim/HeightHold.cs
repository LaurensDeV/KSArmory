namespace KSArmory;

/// <summary>
/// A hovering jet's throttle: the stick asks for a climb or a descent, and let go it keeps the height it has. What the
/// wing carries is felt off how the jet moves, so it goes on through a conversion.
/// </summary>
public sealed class HeightHold
{
    /// <summary>Metres a second at full stick.</summary>
    public const double MostClimb = 8.0, MostSink = 6.0;

    // The least it comes down at, and how much faster for each metre there is under it: gentle enough for the gear.
    private const double TouchdownSink = 1.5, SinkPerMetre = 0.2;

    // Metres a second it may still move at when it takes a height to keep, and the most it goes back to one at.
    private const double SettledBelow = 0.4, MostReturn = 3.0, ReturnPerMetre = 0.5;

    private const double PerSecond = 1.6, MostPull = 4.0;

    // KSA calls it touching from half a metre up and more, so it is let down from there, metres a second, until it has
    // been this still for these seconds.
    private const double LetDown = 1.0, StillBelow = 0.3, StillFor = 0.8;

    // Seconds the lift it did not ask for is felt over, and the most of the jet's weight that is believed to be.
    private const double FeltOver = 0.4, LeastFelt = -0.6, MostFelt = 1.3;

    private double? _height;
    private double _felt, _lastClimb, _lastDt, _lastPush, _still;

    /// <summary>The height it keeps, metres, or null while it has none.</summary>
    public double? Keeping => _height;

    /// <summary>Whether the ground has its weight: from when it has come down and stopped until the stick lifts it off.</summary>
    public bool Rests { get; private set; }

    public void Reset(bool rests = false)
    {
        (_height, _felt, _lastClimb, _lastDt, _lastPush, _still) = (null, 0.0, 0.0, 0.0, 0.0, 0.0);
        Rests = rests;
    }

    /// <summary>
    /// The upward push it needs, newtons. <paramref name="pushed"/> is what its engines gave it since the last call,
    /// <paramref name="height"/> is over anything fixed, and <paramref name="stick"/> is up, -1 to 1.
    /// </summary>
    public double Step(double height, double aboveGround, bool touching, double climb, double stick, double massKg, double gravity,
                       double pushed, double dt)
    {
        bool still = Math.Abs(climb) < StillBelow;
        _still = touching && still && stick <= 0.0 ? _still + dt : 0.0;
        Rests = stick <= 0.0 && (_still >= StillFor || (Rests && (touching || still)));
        if (Rests)
        {
            Reset(rests: true);
            return 0.0;
        }

        double weight = massKg * gravity;
        if (_lastDt > 0.0)
        {
            double other = (massKg * (((climb - _lastClimb) / _lastDt) + gravity)) - _lastPush;
            _felt += (Math.Clamp(other / weight, LeastFelt, MostFelt) - _felt) * Math.Min(1.0, dt / FeltOver);
        }
        (_lastClimb, _lastDt, _lastPush) = (climb, dt, pushed);

        double wanted = 0.0;
        if (touching && stick <= 0.0) (_height, wanted) = (null, -LetDown);
        else if (stick != 0.0)
        {
            _height = null;
            wanted = stick > 0.0 ? stick * MostClimb : stick * Math.Clamp(aboveGround * SinkPerMetre, TouchdownSink, MostSink);
        }
        else if (_height is { } kept) wanted = Math.Clamp((kept - height) * ReturnPerMetre, -MostReturn, MostReturn);
        else if (Math.Abs(climb) < SettledBelow) _height = height;

        double pull = Math.Clamp((wanted - climb) * PerSecond, -MostPull, MostPull);
        return Math.Max(0.0, (massKg * pull) + (weight * (1.0 - _felt)));
    }
}
