using Brutal.Numerics;
using KSA;
using KSA.Rendering.Particles;

namespace KSArmory;

/// <summary>
/// A flare's white-hot core and smoke trail, and chaff's grey puff where it stopped in the air.
/// <para>A flare holds a pooled emitter while it burns and hands it back the frame it is spent
/// (<see cref="MotorPlume"/> has why); past <see cref="MaxLit"/> a flare still lays its smoke.</para>
/// </summary>
internal sealed class DecoyEffects
{
    private const string FlareId = "KSArmoryFlare";
    private const string ChaffId = "KSArmoryChaffPuff";

    /// <summary>Flare cores lit at once. A 30-cartridge dump is the case that would otherwise drain the pool.</summary>
    public const int MaxLit = 12;

    // The flare emitter's declared size is what it has at its peak; it burns down to this share of it.
    private const double SpentShare = 0.3125;

    // Seconds after ejection a chaff puff appears: it has stopped in the air by then.
    private const double ChaffShowsAfter = 0.08;

    private sealed class Lit
    {
        public required Celestial Body;
        public required List<ParticleEmitter<ParticleUpdateData, ParticleRenderData>.Handle> Handles;
        public required float2[] Sizes;
    }

    private readonly Dictionary<Decoy, Lit> _lit = [];
    private readonly Dictionary<Decoy, PlumeSmoke.Strand> _smoking = [];
    private readonly HashSet<Decoy> _puffed = [];
    private readonly HashSet<Decoy> _live = [];
    private readonly List<Decoy> _gone = [];
    private readonly Config _config;

    private static bool _warned;

    public DecoyEffects(Config config) => _config = config;

    /// <summary>Moves every flare's light and smoke to where it now is, and puffs any fresh chaff.</summary>
    public void Update(IReadOnlyList<Decoy> decoys)
    {
        _live.Clear();
        for (int i = 0; i < decoys.Count; i++)
        {
            Decoy d = decoys[i];
            if (d.Spent || d.Body is not Celestial body) continue;
            _live.Add(d);

            double3 positionCcf = (d.PositionEcl - body.GetPositionEcl()).Transform(body.GetCce2Ccf());
            if (!Vec.IsFinite(positionCcf)) continue;

            if (d.Profile.Kind == DecoyKind.Flare) Burn(d, body, positionCcf);
            else if (d.Age >= ChaffShowsAfter && _puffed.Add(d)) Puff(body, positionCcf, d.Profile.Effect);
        }

        _gone.Clear();
        foreach (Decoy d in _lit.Keys) if (!_live.Contains(d)) _gone.Add(d);
        foreach (Decoy d in _smoking.Keys) if (!_live.Contains(d)) _gone.Add(d);
        foreach (Decoy d in _gone)
        {
            Release(d);
            _smoking.Remove(d);
        }

        _puffed.RemoveWhere(d => !_live.Contains(d));
    }

    /// <summary>Hands every emitter back. Safe at any time.</summary>
    public void ReleaseAll()
    {
        _gone.Clear();
        _gone.AddRange(_lit.Keys);
        foreach (Decoy d in _gone) Release(d);
        _smoking.Clear();
        _puffed.Clear();
    }

    private void Burn(Decoy d, Celestial body, double3 positionCcf)
    {
        double share = d.Profile.PeakSignature > 0f ? d.Signature / d.Profile.PeakSignature : 0.0;

        if (Detonation.ParticlesEnabled && (_lit.ContainsKey(d) || _lit.Count < MaxLit))
        {
            if (!_lit.TryGetValue(d, out Lit? lit) && Acquire(body, d.Profile.Effect) is { } fresh) _lit[d] = lit = fresh;

            if (lit is not null)
            {
                var origin = EmitterPool.At(body, positionCcf, double3.Zero);

                // Shrinks as it burns down rather than winking out at the end.
                float left = (float)(SpentShare + ((1.0 - SpentShare) * share));
                for (int i = 0; i < lit.Handles.Count; i++)
                {
                    if (lit.Handles[i].TryGet() is not { } emitter) continue;
                    emitter.Origin = origin;
                    emitter.ParticleInfo.Size = lit.Sizes[i] * left;
                }
            }
        }

        // The magnesium oxide it throws off, which lingers long after the flare is out.
        if (!_config.MotorSmoke || !PlumeSmoke.Available || !(d.Profile.SmokeWidth > 0f)) return;

        if (!_smoking.TryGetValue(d, out PlumeSmoke.Strand? strand)) _smoking[d] = strand = new PlumeSmoke.Strand();
        double3 behind = (KsaWorld.GroundVelocityAt(body, d.PositionEcl) - d.VelocityEcl).Transform(body.GetCce2Ccf());
        PlumeSmoke.Lay(strand, body, positionCcf, behind, 0.3f * d.Profile.SmokeWidth,
                       (float)(1.5 + (2.5 * _config.MotorSmokeWidth)) * d.Profile.SmokeWidth);
    }

    private static void Puff(Celestial body, double3 positionCcf, string? effect)
    {
        if (!Detonation.ParticlesEnabled) return;

        string id = EmitterPool.Chosen(effect, ChaffId);

        try
        {
            int fired = EmitterPool.Fire(id, body, EmitterPool.At(body, positionCcf, double3.Zero));
            if (fired == 0)
            {
                Warn($"no free emitters for '{id}'; chaff will bloom unseen");
                return;
            }

            Log.Debug(() => $"  chaff puff drawn from {fired} emitter(s)");
        }
        catch (Exception e)
        {
            Warn($"chaff could not be drawn: {e.Message}");
        }
    }

    private static Lit? Acquire(Celestial body, string? effect)
    {
        string id = EmitterPool.Chosen(effect, FlareId);
        try
        {
            if (EmitterPool.Take(id, body) is not { } handles)
            {
                Warn($"no free emitters for '{id}'; flares will burn unseen");
                return null;
            }

            return new Lit
            {
                Body = body,
                Handles = handles,
                Sizes = [.. handles.Select(h => h.TryGet() is { } e ? e.ParticleInfo.Size : new float2(0f, 0f))],
            };
        }
        catch (Exception e)
        {
            Warn($"a flare could not be lit: {e.Message}");
            return null;
        }
    }

    private void Release(Decoy d)
    {
        if (_lit.Remove(d, out Lit? lit)) EmitterPool.Give(lit.Body, lit.Handles);
    }

    private static void Warn(string message)
    {
        if (_warned) return;

        _warned = true;
        Log.Warn(message);
    }
}
