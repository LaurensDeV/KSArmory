using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// Two F-16s spawned in the air and flown against each other by <see cref="DogfightPilot"/> under paintball: the
/// pilot aims the M61, and a rail missile goes when its ladder is clear and <see cref="MissileShot"/> says it hits
/// however the other jet flies on, and is loaded again after it. What each
/// jet marks on the other is counted by <see cref="PaintTally"/>. Started from the bridge; it runs until its time is
/// up, a jet is lost or both belts are empty, and logs the score.
/// </summary>
internal sealed class Dogfight
{
    public static Dogfight? Current { get; private set; }

    /// <summary>The last fight's closing line, kept after it ends so a status call can read it.</summary>
    public static string? LastResult { get; private set; }

    /// <param name="Kind">merge (head-on, offset), offensive (Blue 800 m behind Red), or abreast (side by side, 2 km apart).</param>
    public sealed record Setup(string Kind, double Seconds, double AltitudeMetres, double SpeedMs,
                               double LatitudeDeg, double LongitudeDeg, string Craft);

    private sealed class Side(string name)
    {
        public readonly string Name = name;
        public Vehicle? Craft;
        public bool Started, WarnedGunless, Designated, ReportedAim;
        public double3 LastAirVelocity;
        public double3 Acceleration;
        public bool HaveLast;
        public PilotCommand Command;
        public WeaponSystem? Gun;
        public WeaponSystem[] Missiles = [];
        public double[] EmptyFor = [];
        public bool MissilesDesignated;
        public double SinceLaunch = double.PositiveInfinity;
        public int Launched;
        public double SinceJudged = double.PositiveInfinity;
        public string? Escape;
        public DogfightPilot? Pilot;
        public string? Lost;
    }

    // Engines lit and gear up before the pilots take the stick.
    private const double SettleSeconds = 2.0;

    // The target's acceleration is differenced off frames whose length jitters, so it is smoothed this long.
    private const double AccelerationSeconds = 0.2;
    private const double ReportSeconds = 5.0;
    private const int SquirtRounds = 3;

    // Long enough for the first missile to have met or missed before the second goes the same way.
    private const double LaunchGapSeconds = 8.0;

    // A verdict flies three rounds to the end of their flight, up to 2 ms; the geometry moves little in this long.
    private const double JudgeSeconds = 0.5;

    // Paintball spends nothing, so an empty rail is loaded again once its round has had time to arrive.
    private const double RailReloadSeconds = 15.0;

    private readonly Setup _setup;
    private readonly Config _config;
    private readonly Func<IEnumerable<WeaponSystems.Entry>> _systems;
    private readonly Side _blue, _red;
    private readonly bool _paintballWas;
    private double _clock, _sinceReport;

    private readonly MunitionProfile _shell = Catalogue.MunitionNamed("20MM");

    private Dogfight(Setup setup, Config config, Func<IEnumerable<WeaponSystems.Entry>> systems)
    {
        _setup = setup;
        _config = config;
        _systems = systems;
        _blue = new Side("Blue");
        _red = new Side("Red");
        _paintballWas = config.Paintball;
    }

    public static bool TryStart(Setup setup, Config config, Func<IEnumerable<WeaponSystems.Entry>> systems, out string trouble)
    {
        trouble = string.Empty;
        Current?.Stop("replaced by a new fight");

        if (KsaWorld.ControlledVehicle is not { } flown || Detonation.BodyFor(flown) is not { } body)
        {
            trouble = "no craft is being flown, or no body under it";
            return false;
        }

        if (!double.IsFinite(setup.LatitudeDeg) || !double.IsFinite(setup.LongitudeDeg))
        {
            if (!TryUnderTheSun(body, out double lat, out double lon))
            {
                trouble = "no place given, and no sun to place the fight under";
                return false;
            }
            setup = setup with { LatitudeDeg = lat, LongitudeDeg = lon };
        }

        var fight = new Dogfight(setup, config, systems);

        (double blueEast, double blueNorth, double blueHeading, double blueUp, double blueFaster,
         double redEast, double redNorth, double redHeading, double redUp) = setup.Kind switch
        {
            "offensive" => (-800.0, 0.0, 90.0, 0.0, 20.0, 0.0, 0.0, 90.0, 0.0),
            "abreast" => (0.0, 0.0, 0.0, 0.0, 0.0, 2000.0, 0.0, 0.0, 0.0),
            _ => (0.0, 0.0, 90.0, 0.0, 0.0, 6000.0, 600.0, 270.0, 300.0),
        };

        fight._blue.Craft = Spawn(flown, body, setup, "Blue", blueEast, blueNorth, blueUp, blueHeading, setup.SpeedMs + blueFaster);
        fight._red.Craft = Spawn(flown, body, setup, "Red", redEast, redNorth, redUp, redHeading, setup.SpeedMs);
        if (fight._blue.Craft is null || fight._red.Craft is null)
        {
            trouble = $"could not spawn two '{setup.Craft}' craft";
            return false;
        }

        PaintTally.Session.Clear();
        config.Paintball = true;
        Current = fight;
        LastResult = null;
        Log.Info($"dogfight: {setup.Kind} at {setup.LatitudeDeg:F2}, {setup.LongitudeDeg:F2}, {setup.AltitudeMetres:F0} m and {setup.SpeedMs:F0} m/s for {setup.Seconds:F0} s, paintball on");
        return true;
    }

    // Where the sun stands high but not overhead, so the jets are lit and throw a shadow: west of the point
    // under it, in the late morning.
    private const double SunWestDeg = 30.0;

    private static bool TryUnderTheSun(Celestial body, out double lat, out double lon)
    {
        lat = lon = double.NaN;
        if (!KsaWorld.TryStarPositionEcl(out double3 star)) return false;
        double3 toSun = Vec.Unit(star - body.GetPositionEcl()) * body.MeanRadius;
        lat = body.GetLatitudeFromCce(toSun);
        lon = body.GetLongitudeFromCce(toSun) - SunWestDeg;
        if (lon < -180.0) lon += 360.0;
        return double.IsFinite(lat) && double.IsFinite(lon);
    }

    private static Vehicle? Spawn(Vehicle flown, Celestial body, Setup setup, string name, double east, double north,
                                  double up, double heading, double speed)
    {
        double radius = body.MeanRadius;
        double lat = setup.LatitudeDeg + double.RadiansToDegrees(north / radius);
        double lon = setup.LongitudeDeg
                     + double.RadiansToDegrees(east / (radius * Math.Cos(double.DegreesToRadians(setup.LatitudeDeg))));
        return TestTarget.SpawnFlying(flown, setup.Craft, name, body, lat, lon, setup.AltitudeMetres + up, speed, heading);
    }

    public void Stop(string why)
    {
        foreach (Side side in new[] { _blue, _red })
        {
            if (KsaWorld.IsAlive(side.Craft)) Airframes.Drive(side.Craft!, null);
        }
        _config.Paintball = _paintballWas;
        LastResult = $"{Score()} after {_clock:F0} s: {why}";
        Log.Info($"dogfight: over, {LastResult}");
        if (ReferenceEquals(Current, this)) Current = null;
    }

    /// <summary>Each frame before the airframes step, so the stick it holds is the one they fly.</summary>
    public void Update(double dt)
    {
        if (!(dt > 0.0)) return;
        _clock += dt;

        foreach (Side side in new[] { _blue, _red })
        {
            if (side.Lost is null && !KsaWorld.IsAlive(side.Craft)) side.Lost = "destroyed";
        }
        if (_blue.Lost is not null || _red.Lost is not null)
        {
            Stop($"{(_blue.Lost is not null ? "Blue" : "Red")} was {(_blue.Lost ?? _red.Lost)}");
            return;
        }

        Fly(_blue, _red, dt);
        Fly(_red, _blue, dt);

        _sinceReport += dt;
        if (_sinceReport >= ReportSeconds)
        {
            _sinceReport = 0.0;
            Log.Info($"dogfight {_clock,5:F0} s: {Score()} | {Line(_blue)} | {Line(_red)}");
        }

        if (_clock >= _setup.Seconds) Stop("time");
        else if (Spent(_blue) && Spent(_red)) Stop("both belts empty");
    }

    private void Fly(Side me, Side foe, double dt)
    {
        Vehicle craft = me.Craft!;
        if (!Airframes.IsAircraft(craft) || !TryState(craft, out JetState own, out double3 gravity, out double height)) return;

        if (!me.Started)
        {
            VehicleCommand.SetEnginesActive(craft, true);
            VehicleCommand.SetEngine(craft, running: true);
            Airframes.SetGear(craft, up: true);
            me.Started = true;
        }

        // The roster crews a craft a frame or two after it appears.
        me.Gun ??= _systems().FirstOrDefault(e => ReferenceEquals(e.Craft, craft) && e.Weapon.Profile.HasCannon)?.Weapon;
        if (me.Missiles.Length == 0)
            me.Missiles = _systems().Where(e => ReferenceEquals(e.Craft, craft) && !e.Weapon.Profile.HasCannon
                                                && e.Weapon.Profile.TubeCount > 0)
                                    .Select(e => e.Weapon).ToArray();
        if (me.EmptyFor.Length != me.Missiles.Length) me.EmptyFor = new double[me.Missiles.Length];
        if (me.Gun is null && _clock > SettleSeconds && !me.WarnedGunless)
        {
            me.WarnedGunless = true;
            Log.Warn($"dogfight: {me.Name} has no gun system; it flies without shooting");
        }

        if (me.HaveLast)
        {
            double share = Math.Min(dt / AccelerationSeconds, 1.0);
            me.Acceleration += ((own.Velocity - me.LastAirVelocity) / dt - me.Acceleration) * share;
        }
        me.LastAirVelocity = own.Velocity;
        me.HaveLast = true;

        SetThrottle(craft, 1.0);
        if (_clock < SettleSeconds)
        {
            Airframes.Drive(craft, (0.0, 0.0, 0.0));
            return;
        }

        if (!KsaWorld.IsAlive(foe.Craft) || !TryState(foe.Craft!, out JetState other, out _, out _)) return;

        // The other jet named as the gun's target, so every shell carries it and its fuze judges against it.
        if (me.Gun is { } designating && !me.Designated)
        {
            designating.Designate(Aimpoint.OnVehicle(foe.Craft!, KsaWorld.PositionEcl(foe.Craft!),
                                                     KsaWorld.VelocityEcl(foe.Craft!), KsaWorld.MeanRadius(foe.Craft!)),
                                  foe.Name);
            me.Designated = true;
        }
        if (me.Missiles.Length > 0 && !me.MissilesDesignated)
        {
            foreach (WeaponSystem missile in me.Missiles)
                missile.Designate(Aimpoint.OnVehicle(foe.Craft!, KsaWorld.PositionEcl(foe.Craft!),
                                                     KsaWorld.VelocityEcl(foe.Craft!), KsaWorld.MeanRadius(foe.Craft!)),
                                  foe.Name);
            me.MissilesDesignated = true;
        }

        me.Pilot ??= new DogfightPilot(new GunSight(_shell.LaunchSpeed, _shell.AppliedDragK, FireRange: 1200.0, HitRadius: 5.0));
        me.Pilot.AirDensityRatio = KsaWorld.AirDensityRatioAt(craft, own.Position);
        me.Command = me.Pilot.Fly(own, other, foe.Acceleration, gravity, height);
        Airframes.Drive(craft, (me.Command.Pitch, me.Command.Roll, me.Command.Yaw));
        SetThrottle(craft, me.Command.Throttle);

        me.SinceLaunch += dt;
        Rearm(me, dt);
        me.SinceJudged += dt;
        if (me.SinceLaunch >= LaunchGapSeconds && me.SinceJudged >= JudgeSeconds && !me.Command.Fire)
        {
            me.SinceJudged = 0.0;
            TryLaunch(me, foe, own, other, gravity);
        }

        // A few rounds a frame for as long as the solution holds: a whole burst sweeps the nose 8 degrees in a 9 g turn.
        if (me.Gun is { } gun && me.Command.Fire)
        {
            if (!me.ReportedAim) ReportAim(me, gun, own, other);
            gun.FireBurst(SquirtRounds);
        }
    }

    private static void Rearm(Side me, double dt)
    {
        for (int i = 0; i < me.Missiles.Length; i++)
        {
            if (me.Missiles[i].Ammo > 0) { me.EmptyFor[i] = 0.0; continue; }
            me.EmptyFor[i] += dt;
            if (me.EmptyFor[i] < RailReloadSeconds) continue;
            me.EmptyFor[i] = 0.0;
            me.Missiles[i].Reload();
        }
    }

    // A missile goes with nothing on its ladder, and only if the round flown from here hits however the foe flies on.
    private void TryLaunch(Side me, Side foe, in JetState own, in JetState other, double3 gravity)
    {
        var shot = new MissileShot.Geometry(Vec.Zero, own.Velocity, own.Forward,
                                            other.Position - own.Position, other.Velocity, foe.Acceleration,
                                            TargetRadius: 5.0, TargetMaxAcceleration: DogfightPilot.MaxG * 9.81,
                                            gravity, me.Pilot?.AirDensityRatio ?? 1.0);
        foreach (WeaponSystem missile in me.Missiles)
        {
            if (missile.Ammo == 0 || missile.TriggerHold is not null) continue;
            MissileShot.Verdict verdict = MissileShot.Judge(missile.Munition, shot);
            if (!verdict.Good)
            {
                me.Escape = $"{missile.Munition.DisplayName}: escapes by {verdict.Escape}";
                continue;
            }
            if (!missile.FireAtLock()) continue;
            me.Escape = null;
            me.SinceLaunch = 0.0;
            me.Launched++;
            Log.Info($"dogfight: {me.Name} fires {missile.Munition.DisplayName} at {foe.Name}, "
                     + $"{Vec.Len(other.Position - own.Position):F0} m, "
                     + $"{double.RadiansToDegrees(Vec.AngleBetween(own.Forward, other.Position - own.Position)):F0} deg off the nose, "
                     + $"{verdict.Seconds:F1} s to arrive at the latest");
            return;
        }
    }

    // The first shot's geometry: whether the gun fire control will use points where the pilot is pointing.
    private static void ReportAim(Side me, WeaponSystem gun, in JetState own, in JetState other)
    {
        me.ReportedAim = true;
        Vehicle craft = me.Craft!;
        if (gun.Launcher is not { } launcher || gun.GunsPart is not { } guns
            || !LauncherPart.TryGetGunMuzzleEcl(craft, launcher, guns, gun.Profile, 0, KsaWorld.PositionEcl(craft),
                                                out double3 muzzle, out double3 axis))
        {
            Log.Info($"dogfight: {me.Name} first shot, gun axis unreadable");
            return;
        }
        double toFoe = double.RadiansToDegrees(Vec.AngleBetween(own.Forward, other.Position - own.Position));
        Log.Info($"dogfight: {me.Name} first shot: gun axis {double.RadiansToDegrees(Vec.AngleBetween(axis, own.Forward)):F2} deg "
                 + $"off the nose, muzzle {Vec.Len(muzzle - own.Position):F1} m from the centre of mass, nose {toFoe:F2} deg off "
                 + $"the line to the foe at {Vec.Len(other.Position - own.Position):F0} m, "
                 + $"lead off the nose {me.Command.OffDeg:F2} deg, air speed {Vec.Len(own.Velocity):F0} m/s, "
                 + $"inertial {Vec.Len(KsaWorld.VelocityEcl(craft)):F0} m/s");
    }

    private static void SetThrottle(Vehicle craft, double wanted)
    {
        if (KsaWorld.TryReadThrottle(craft, out double now) && Math.Abs(wanted - now) > 0.01)
            KsaWorld.TryNudgeThrottle(craft, wanted - now);
    }

    // Velocities through the air: the pilot works its own lift out from them, and the planet's motion is not air.
    private static bool TryState(Vehicle craft, out JetState state, out double3 gravity, out double height)
    {
        state = default;
        gravity = Vec.Zero;
        height = double.NaN;
        if (Detonation.BodyFor(craft) is not { } body) return false;

        double3 position = KsaWorld.PositionEcl(craft);
        double3 air = KsaWorld.VelocityEcl(craft) - KsaWorld.GroundVelocityAt(craft, position);
        ReadOnlySpan<Part> parts = craft.Parts.Parts;
        Part? jet = null;
        for (int i = 0; i < parts.Length && jet is null; i++)
        {
            if (parts[i]?.Id == F16Rig.PartId) jet = parts[i];
        }
        if (jet is null) return false;

        doubleQuat part2World = craft.Asmb2Ego * jet.Asmb2VehicleAsmb;
        state = new JetState(position, air, Vec.Unit(part2World * new double3(0, 1, 0)), Vec.Unit(part2World * new double3(1, 0, 0)));
        gravity = KsaWorld.GravityAt(craft, position);
        // Over the sea the ground is the seabed, so the height that matters is the lower of the two.
        if (!DropScenario.TryLocalFrame(craft, body, out _, out _, out _, out height)) height = double.PositiveInfinity;
        if (KsaWorld.TrySeaLevel(body, out double sea))
            height = Math.Min(height, Vec.Len(position - body.GetPositionEcl()) - body.MeanRadius - sea);
        if (!double.IsFinite(height)) height = 5000.0;
        return Vec.IsFinite(state.Position) && Vec.IsFinite(state.Velocity);
    }

    private static bool Spent(Side s) => s.Gun is { GunAmmo: 0 };

    private int Hits(Side by, Side on)
        => KsaWorld.IsAlive(by.Craft) && KsaWorld.IsAlive(on.Craft)
            ? PaintTally.Session.Hits(KsaWorld.DisplayName(by.Craft!), KsaWorld.DisplayName(on.Craft!))
            : PaintTally.Session.Hits(by.Name, on.Name);

    private string Score()
        => $"Blue {Hits(_blue, _red)} hits of {_blue.Gun?.GunShotsFired ?? 0} fired and {_blue.Launched} missile(s), "
           + $"Red {Hits(_red, _blue)} hits of {_red.Gun?.GunShotsFired ?? 0} fired and {_red.Launched} missile(s)";

    private static string Line(Side s)
    {
        Airframes.FlightState? f = KsaWorld.IsAlive(s.Craft) ? Airframes.StateOf(s.Craft!) : null;
        double alt = KsaWorld.IsAlive(s.Craft) && TryState(s.Craft!, out _, out _, out double h) ? h : double.NaN;
        return $"{s.Name} {s.Command.Mode} h {alt:F0} rng {s.Command.RangeMetres:F0} off {s.Command.OffDeg:F1} "
               + $"v {f?.Speed ?? 0:F0} g {f?.LoadG ?? 0:F1}/{s.Command.WantedG:F1} alpha {f?.AlphaDeg ?? 0:F0}";
    }

    public Dictionary<string, object?> Status()
    {
        Dictionary<string, object?> Of(Side s, Side foe)
        {
            Airframes.FlightState? f = KsaWorld.IsAlive(s.Craft) ? Airframes.StateOf(s.Craft!) : null;
            return new()
            {
                ["hits"] = Hits(s, foe),
                ["fired"] = s.Gun?.GunShotsFired ?? 0,
                ["ammo"] = s.Gun?.GunAmmo,
                ["missiles_fired"] = s.Launched,
                ["missiles_left"] = s.Missiles.Sum(m => m.Ammo),
                ["missile_holds"] = s.Missiles.Select(m => $"{m.Munition.DisplayName}: {m.TriggerHold?.Reason ?? "clear"}").ToArray(),
                ["missile_escape"] = s.Escape,
                ["mode"] = s.Command.Mode,
                ["range_m"] = Math.Round(s.Command.RangeMetres),
                ["off_deg"] = Math.Round(s.Command.OffDeg, 1),
                ["speed_ms"] = f is null ? null : Math.Round(f.Speed),
                ["load_g"] = f is null ? null : Math.Round(f.LoadG, 1),
                ["alpha_deg"] = f is null ? null : Math.Round(f.AlphaDeg, 1),
            };
        }

        return new()
        {
            ["setup"] = _setup.Kind,
            ["clock_s"] = Math.Round(_clock, 1),
            ["blue"] = Of(_blue, _red),
            ["red"] = Of(_red, _blue),
        };
    }
}
