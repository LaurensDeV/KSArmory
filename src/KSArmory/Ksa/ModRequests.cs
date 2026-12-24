using System.Runtime.InteropServices;
using KSA;

namespace KSArmory;

/// <summary>What code mods ask of the weapons in the world, served by the roster.</summary>
internal sealed class ModRequests(WeaponSystems roster)
{
    private readonly List<WeaponSystems.Entry> _stations = [];
    private readonly List<int> _ammo = [];

    public string Serve(WeaponRequest request)
    {
        if (!KsaWorld.InFlightScene) return "not in flight";
        if (!Gather(request.Craft, request.Weapon)) return $"no {request.Weapon} on {request.Craft}";

        return request.Target is { } target ? Point(target) : Fire();
    }

    public IReadOnlyList<FittedWeapon> WeaponsOn(string craft)
    {
        if (!KsaWorld.InFlightScene) return [];

        List<FittedWeapon> fitted = [];
        foreach (WeaponSystems.Entry e in roster.All)
        {
            string part = e.Weapon.Profile.PartId;
            if (KsaWorld.DisplayName(e.Craft) != craft || fitted.Any(f => f.Weapon == part)) continue;
            if (!Gather(craft, part)) continue;

            WeaponSystem next = _stations[Math.Max(NextStation(), 0)].Weapon;
            fitted.Add(new FittedWeapon(part, e.DisplayName, _stations.Count, _ammo.Sum(),
                                        next.TriggerHold is { BindsTrigger: true } hold ? hold.Reason : ""));
        }

        return fitted;
    }

    private string Fire()
    {
        // Every station dry: the first is fired anyway, so the refusal is fire control's own.
        WeaponSystem weapon = _stations[Math.Max(NextStation(), 0)].Weapon;
        if (weapon.FireAtLock()) return "";

        return weapon.Events.Count > 0 ? weapon.Events[^1].Message : "refused";
    }

    private string Point(string target)
    {
        if (target.Length == 0)
        {
            roster.ClearWeaponDesignation(_stations[0]);
            return "";
        }

        Vehicle? craft = KsaWorld.Vehicles.FirstOrDefault(v => KsaWorld.IsAlive(v) && KsaWorld.DisplayName(v) == target);
        if (craft is null) return $"no craft called {target}";
        if (ReferenceEquals(craft, _stations[0].Craft)) return "a weapon is never pointed at its own craft";

        roster.DesignateWeapon(_stations[0], Aimpoint.OnVehicle(craft, KsaWorld.PositionEcl(craft),
                                                                KsaWorld.VelocityEcl(craft), KsaWorld.MeanRadius(craft)),
                               target);
        return "";
    }

    private bool Gather(string craft, string part)
    {
        _stations.Clear();
        foreach (WeaponSystems.Entry e in roster.All)
        {
            if (e.Weapon.Profile.PartId != part || KsaWorld.DisplayName(e.Craft) != craft) continue;

            roster.StationsOf(e, _stations);
            return _stations.Count > 0;
        }

        return false;
    }

    // The station after the one that released last, as the panel's trigger steps.
    private int NextStation()
    {
        _ammo.Clear();
        int last = -1;
        for (int i = 0; i < _stations.Count; i++)
        {
            WeaponSystem s = _stations[i].Weapon;
            _ammo.Add(s.TriggerRemaining);
            if (s.ReleasedAt > 0 && (last < 0 || s.ReleasedAt > _stations[last].Weapon.ReleasedAt)) last = i;
        }

        return WeaponSelection.NextStation(CollectionsMarshal.AsSpan(_ammo), last);
    }
}
