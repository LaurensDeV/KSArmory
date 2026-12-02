namespace KSArmory;

/// <summary>
/// Paintball's score: how many rounds each craft has marked each other craft with, by name. A round counts
/// once per craft it marks, however many splats it leaves on it.
/// </summary>
public sealed class PaintTally
{
    public static PaintTally Session { get; } = new();

    private readonly Dictionary<(string Shooter, string Target), int> _hits = [];

    public void Record(string shooter, string target)
    {
        if (shooter == target) return;
        _hits[(shooter, target)] = Hits(shooter, target) + 1;
    }

    public int Hits(string shooter, string target) => _hits.TryGetValue((shooter, target), out int n) ? n : 0;

    public int HitsBy(string shooter) => _hits.Where(h => h.Key.Shooter == shooter).Sum(h => h.Value);

    public void Clear() => _hits.Clear();
}
