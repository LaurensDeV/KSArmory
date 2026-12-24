namespace KSArmory;

/// <summary>
/// A cyclic gun's firing state: how much of each belt is left, where it is in a burst, how fast its barrels
/// turn, how hot they are, and when the next round is due.
///
/// <para>Not a <see cref="Magazine"/>: a gun cycles its barrels against a belt, so what matters is a
/// rate, a burst length and a pause between bursts.</para>
/// </summary>
internal sealed class GunChannel
{
    /// <summary>An overheated gun fires again once it has cooled to this share of the heat it stopped at.</summary>
    public const double CooledShare = 1.0 / 3.0;

    private int[] _belts = [0];

    // One clock a belt: a dry one refills whichever is being fired.
    private double[] _dryFor = [0.0];

    /// <summary>The belt feeding the gun, in <see cref="IGunSpec.Belts"/> order.</summary>
    public int Belt { get; private set; }

    /// <summary>Rounds left in the belt feeding it.</summary>
    public int Ammo => _belts[Belt];

    /// <summary>Rounds still owed on the burst in progress. Zero between bursts.</summary>
    public int BurstRemaining { get; private set; }

    /// <summary>
    /// How many rounds the next burst fires in place of the profile's, once; zero for the profile's.
    /// </summary>
    public int NextBurstRounds { get; set; }

    /// <summary>Seconds until the next round may leave.</summary>
    public double Cooldown { get; private set; }

    /// <summary>How near firing speed the barrels are, 0 to 1.</summary>
    public double Spin { get; private set; }

    /// <summary>In the definition's own unit; see <see cref="IGunSpec.MaxHeat"/>.</summary>
    public double Heat { get; private set; }

    /// <summary>It stopped on its heat and has not cooled enough to fire again.</summary>
    public bool Overheated { get; private set; }

    /// <summary>A burst is owed and the barrels are not yet up to speed.</summary>
    public bool SpinningUp { get; private set; }

    /// <summary>True while a burst is leaving the barrels, so the panel can show it.</summary>
    public bool Firing => BurstRemaining > 0 && !SpinningUp;

    public bool IsEmpty => Ammo <= 0;

    public int AmmoOf(int belt) => belt >= 0 && belt < _belts.Length ? _belts[belt] : 0;

    /// <summary>Every belt full, whichever is feeding.</summary>
    public void Fill(IGunSpec gun)
    {
        _belts = gun.Belts.Length > 0 ? [.. gun.Belts.Select(b => Math.Max(0, b.Rounds))] : [0];
        _dryFor = new double[_belts.Length];
        Belt = Math.Min(Belt, _belts.Length - 1);
    }

    /// <summary>
    /// Feeds the gun from another belt, which ends the burst in progress. A belt it does not have changes nothing.
    /// </summary>
    public void Feed(int belt, IGunSpec gun)
    {
        if (belt == Belt || belt < 0 || belt >= _belts.Length) return;

        Belt = belt;
        if (BurstRemaining > 0) EndBurst(gun);
    }

    public void Reset()
    {
        BurstRemaining = 0;
        Cooldown = 0.0;
        Spin = 0.0;
        SpinningUp = false;
        Heat = 0.0;
        Overheated = false;
    }

    /// <summary>
    /// Runs the clock on every dry belt, and answers the one replaced this step or -1.
    /// </summary>
    public int Reload(double dt, IGunSpec gun)
    {
        int replaced = -1;
        for (int i = 0; i < _belts.Length && i < gun.Belts.Length; i++)
        {
            if (_belts[i] > 0 || !(gun.ReloadSeconds > 0f))
            {
                _dryFor[i] = 0.0;
                continue;
            }

            _dryFor[i] += dt;
            if (_dryFor[i] < gun.ReloadSeconds) continue;

            _dryFor[i] = 0.0;
            _belts[i] = Math.Max(0, gun.Belts[i].Rounds);
            replaced = i;
        }
        return replaced;
    }

    /// <summary>
    /// Advances the gun and reports how many rounds left the barrels this step.
    ///
    /// <para>A count, because at 2500 rounds/minute a 100 ms frame owes four rounds; one per step caps
    /// the gun at the frame rate.</para>
    ///
    /// <para><paramref name="wantToFire"/> only starts bursts, so a flickering track does not stutter the
    /// gun; <paramref name="mayContinue"/> false ends a burst and starts the gap.</para>
    /// </summary>
    public int Step(double dt, bool wantToFire, IGunSpec gun, bool mayContinue = true)
    {
        if (!(dt > 0.0) || !double.IsFinite(dt)) return 0;

        // Negative is time the gun owes, which lets one step deliver several rounds.
        Cooldown -= dt;
        Cool(dt, gun);

        if (BurstRemaining > 0 && !mayContinue)
        {
            EndBurst(gun);
            TurnBarrels(dt, wantToFire, gun);
            return 0;
        }

        if (BurstRemaining <= 0)
        {
            if (!wantToFire || Ammo <= 0 || Overheated || Cooldown > 0.0)
            {
                // Idling banks no credit, or a gun that waited empties its belt into one frame.
                if (Cooldown < 0.0) Cooldown = 0.0;
                TurnBarrels(dt, wantToFire && Ammo > 0 && !Overheated, gun);
                return 0;
            }
            BurstRemaining = Math.Max(1, NextBurstRounds > 0 ? NextBurstRounds : gun.BurstRounds);
            NextBurstRounds = 0;
        }

        // Up to speed part-way through the step, so only what is left of it fires.
        double spare = TurnBarrels(dt, true, gun);
        SpinningUp = Spin < 1.0;
        Cooldown = SpinningUp ? Math.Max(Cooldown, 0.0) : Math.Max(Cooldown, -spare);

        double interval = gun.RoundInterval;
        if (SpinningUp || !(interval > 0.0)) return 0;

        int fired = 0;
        // A round due exactly at the step's end belongs to the next; the tolerance absorbs the residue
        // (-0.1 plus four 0.025 steps is -1.4e-17), which would otherwise run the gun 25% fast.
        while (Cooldown < -1e-9 && BurstRemaining > 0 && Ammo > 0 && !Overheated)
        {
            fired++;
            _belts[Belt]--;
            BurstRemaining--;
            Cooldown += interval;
            Warm(gun);
        }

        // A burst cannot outlive the belt or the heat, or Firing stays true for the session with nothing fired.
        if (Ammo <= 0 || Overheated) BurstRemaining = 0;

        if (BurstRemaining <= 0 && fired > 0)
        {
            Cooldown = Math.Max(Cooldown, gun.BurstGapSeconds);
        }

        return fired;
    }

    private void EndBurst(IGunSpec gun)
    {
        BurstRemaining = 0;
        SpinningUp = false;
        Cooldown = Math.Max(Cooldown, gun.BurstGapSeconds);
    }

    // How much of the step was left once they reached speed.
    private double TurnBarrels(double dt, bool up, IGunSpec gun)
    {
        if (!up)
        {
            SpinningUp = false;
            Spin = gun.SpinUpSeconds > 0f && gun.SpinDownSeconds > 0f
                       ? Math.Max(0.0, Spin - dt / gun.SpinDownSeconds) : 0.0;
            return 0.0;
        }

        double needs = Math.Max(0.0, (1.0 - Spin) * gun.SpinUpSeconds);
        if (needs > dt)
        {
            Spin += dt / gun.SpinUpSeconds;
            return 0.0;
        }

        Spin = 1.0;
        return needs > 0.0 ? dt - needs : double.PositiveInfinity;
    }

    private void Cool(double dt, IGunSpec gun)
    {
        if (!(gun.MaxHeat > 0f))
        {
            Heat = 0.0;
            Overheated = false;
            return;
        }

        Heat = Math.Max(0.0, Heat - gun.HeatLossPerSecond * dt);
        if (Heat <= gun.MaxHeat * CooledShare) Overheated = false;
    }

    private void Warm(IGunSpec gun)
    {
        if (!(gun.MaxHeat > 0f)) return;

        Heat += gun.HeatPerShot;
        if (Heat >= gun.MaxHeat) Overheated = true;
    }
}
