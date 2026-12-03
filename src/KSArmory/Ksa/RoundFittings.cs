using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// The bodies that ride a round besides its fins: a <see cref="Retarder"/>'s blades, struts, collar and spring,
/// and an <see cref="ArmingVane"/>. One set per tube, found by marker like the round bodies, and posed in the
/// round's frame so they follow it wherever it is drawn.
/// </summary>
internal sealed class RoundFittings
{
    private readonly List<Part> _blades = [], _struts = [], _collars = [], _springs = [], _vanes = [];

    /// <summary>The meshes one tube's fittings are drawn with once their subparts are gone.</summary>
    public sealed record Models(PartModel?[] Blades, PartModel?[] Struts, PartModel? Collar, PartModel? Spring,
                                PartModel? Vane);

    public bool Any => _blades.Count + _struts.Count + _collars.Count + _springs.Count + _vanes.Count > 0;

    public void Find(Part launcher, MunitionProfile munition)
    {
        Retarder? tail = munition.Retarder;
        LauncherPart.FindAllMarked(launcher, tail?.BladeMarker, _blades);
        LauncherPart.FindAllMarked(launcher, tail?.StrutMarker, _struts);
        LauncherPart.FindAllMarked(launcher, tail?.CollarMarker, _collars);
        LauncherPart.FindAllMarked(launcher, tail?.SpringMarker, _springs);
        LauncherPart.FindAllMarked(launcher, munition.ArmingVane?.Marker, _vanes);
    }

    public string Describe() =>
        $"fittings: {_blades.Count} blades, {_struts.Count} struts, {_collars.Count} collars, {_springs.Count} springs, {_vanes.Count} vanes";

    public void Clear()
    {
        _blades.Clear();
        _struts.Clear();
        _collars.Clear();
        _springs.Clear();
        _vanes.Clear();
    }

    /// <summary>One tube's fittings on its round, the tail <paramref name="open"/> of the way out.</summary>
    public void Place(int tube, MunitionProfile munition, double3 bodyPos, doubleQuat bodyRot, double open,
                      double sinceRelease)
    {
        if (munition.Retarder is { } tail)
        {
            for (int k = 0; k < tail.Blades; k++)
            {
                if (At(_blades, (tube * tail.Blades) + k) is { } blade)
                    LauncherPart.TryPlaceFitting(blade, bodyPos, bodyRot, tail.Blade(k, open));
                if (At(_struts, (tube * tail.Blades) + k) is { } strut)
                    LauncherPart.TryPlaceFitting(strut, bodyPos, bodyRot, tail.Strut(k, open));
            }
            if (At(_collars, tube) is { } collar) LauncherPart.TryPlaceFitting(collar, bodyPos, bodyRot, tail.Collar(open));
            if (At(_springs, tube) is { } spring) LauncherPart.TryPlaceFitting(spring, bodyPos, bodyRot, tail.Spring(open));
        }

        if (munition.ArmingVane is { } vane && At(_vanes, tube) is { } part)
            LauncherPart.TryPlaceFitting(part, bodyPos, bodyRot, vane.At(sinceRelease));
    }

    public void Hide(int tube, MunitionProfile munition)
    {
        int per = Math.Max(1, munition.Retarder?.Blades ?? 1);
        for (int k = 0; k < per; k++)
        {
            Hide(At(_blades, (tube * per) + k));
            Hide(At(_struts, (tube * per) + k));
        }
        Hide(At(_collars, tube));
        Hide(At(_springs, tube));
        Hide(At(_vanes, tube));
    }

    public void HideAll()
    {
        foreach (List<Part> kind in (List<Part>[])[_blades, _struts, _collars, _springs, _vanes])
        {
            for (int i = 0; i < kind.Count; i++) LauncherPart.HideMissile(kind[i]);
        }
    }

    public Models? ModelsOf(int tube, MunitionProfile munition)
    {
        if (!Any) return null;

        int per = Math.Max(0, munition.Retarder?.Blades ?? 0);
        var blades = new PartModel?[per];
        var struts = new PartModel?[per];
        for (int k = 0; k < per; k++)
        {
            blades[k] = LauncherPart.ModelOf(At(_blades, (tube * per) + k));
            struts[k] = LauncherPart.ModelOf(At(_struts, (tube * per) + k));
        }
        return new Models(blades, struts, LauncherPart.ModelOf(At(_collars, tube)),
                          LauncherPart.ModelOf(At(_springs, tube)), LauncherPart.ModelOf(At(_vanes, tube)));
    }

    private static Part? At(List<Part> parts, int index) => index >= 0 && index < parts.Count ? parts[index] : null;

    private static void Hide(Part? part)
    {
        if (part is not null) LauncherPart.HideMissile(part);
    }
}
