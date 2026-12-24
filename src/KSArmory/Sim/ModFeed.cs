using System.Runtime.CompilerServices;

namespace KSArmory;

/// <summary>
/// What code mods are told and ask for, behind <see cref="Armoury"/>. Both ways are queued: a handler run
/// where the event happens would be inside the walk over the rounds, and a shot asked for from another
/// mod's hook would leave between a craft's sample and its step.
/// </summary>
internal static class ModFeed
{
    public static ModChannel<ShotFired> Fired { get; } = new(nameof(Armoury.Fired));

    public static ModChannel<CraftHit> Hit { get; } = new(nameof(Armoury.Hit));

    public static ModChannel<RoundOver> Over { get; } = new(nameof(Armoury.Over));

    /// <summary>What <see cref="Armoury.WeaponsOn"/> asks; null until the game is running.</summary>
    public static Func<string, IReadOnlyList<FittedWeapon>>? WeaponsOn { get; set; }

    private static readonly List<WeaponRequest> _asked = [];
    private static readonly List<WeaponRequest> _serving = [];
    private static readonly ConditionalWeakTable<object, StrongBox<long>> _numbers = new();
    private static long _lastNumber;

    /// <summary>The number a round is reported under, given out the first time it is asked for.</summary>
    public static long NumberOf(object round)
        => _numbers.GetValue(round, static _ => new StrongBox<long>(++_lastNumber)).Value;

    /// <summary>A shot before what it hit, and both before the round being over.</summary>
    public static void Deliver(Action<string> complain)
    {
        Fired.Deliver(complain);
        Hit.Deliver(complain);
        Over.Deliver(complain);
    }

    public static void Ask(WeaponRequest request) => _asked.Add(request);

    /// <summary>
    /// Answers everything asked since last time. <paramref name="serve"/> returns why not, or empty for done.
    /// One asked from an answer waits for the next call, so a mod that retries cannot hold the frame.
    /// </summary>
    public static void Serve(Func<WeaponRequest, string> serve, Action<string> complain)
    {
        if (_asked.Count == 0) return;

        _serving.AddRange(_asked);
        _asked.Clear();

        try
        {
            foreach (WeaponRequest request in _serving)
            {
                string why = serve(request);
                try { request.Answer?.Invoke(why); }
                catch (Exception e) { complain($"a mod's answer to {request.What} threw: {e}"); }
            }
        }
        finally
        {
            _serving.Clear();
        }
    }
}

/// <param name="Target">The craft to point at, empty to point at nothing, null to fire.</param>
internal readonly record struct WeaponRequest(string Craft, string Weapon, string? Target, Action<string>? Answer)
{
    public string What => Target is null ? $"firing {Weapon} on {Craft}" : $"pointing {Weapon} on {Craft}";
}

/// <summary>One kind of event, kept until the step is over and handed to every mod listening.</summary>
internal sealed class ModChannel<T>(string name)
{
    private readonly List<T> _pending = [];
    private readonly List<T> _delivering = [];
    private Action<T>? _handlers;

    /// <summary>Whether anybody is listening, asked before an event is put together.</summary>
    public bool Wanted => _handlers is not null;

    public void Add(Action<T>? handler) => _handlers += handler;

    public void Remove(Action<T>? handler) => _handlers -= handler;

    public void Raise(T happened)
    {
        if (Wanted) _pending.Add(happened);
    }

    /// <summary>A handler that throws is dropped: called again it would throw for every shell of a burst.</summary>
    public void Deliver(Action<string> complain)
    {
        if (_pending.Count == 0) return;

        _delivering.AddRange(_pending);
        _pending.Clear();

        foreach (T happened in _delivering)
        {
            foreach (Delegate handler in _handlers?.GetInvocationList() ?? [])
            {
                try
                {
                    ((Action<T>)handler)(happened);
                }
                catch (Exception e)
                {
                    Remove((Action<T>)handler);
                    complain($"{handler.Method.DeclaringType?.FullName} threw on Armoury.{name} and will not be told again: {e}");
                }
            }
        }

        _delivering.Clear();
    }
}
