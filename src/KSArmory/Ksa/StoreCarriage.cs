using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// The hardware a store hangs by, shown when it means something: a missile's or a pod's own rail or
/// ejector only while it is attached to something, and an empty carriage's (<see cref="CarriageProfile"/>) only
/// while nothing is on its station -- the store brings the same carriage, and mates at the same origin. An F-35B
/// has racks of its own, so there a store hides its carriage, and a wing pylon shows only under a store.
///
/// <para>The mod's one pass in the vehicle editor as well as in flight. A subpart's scale is honoured by
/// the editor's drawing, picking and snapping, and is not saved, so a load shows each part as its template
/// has it, the carriage parked (<see cref="ParkOnTemplates"/>), until the first frame decides.</para>
/// </summary>
internal static class StoreCarriage
{
    private static readonly double3 Shown = new(1.0, 1.0, 1.0);
    private static readonly double3 Hidden = new(1e-3, 1e-3, 1e-3);

    private static bool _warned;

    public static void Update()
    {
        try
        {
            if (Program.Editor is { } editor)
            {
                Visit(editor.EditingSpace.AllParts, inEditor: true);
                foreach (PartTree loose in editor.UnattachedPartTrees) Visit(loose.Parts, inEditor: true);
                TurnHeldStore(editor);
            }
            else if (KsaWorld.InFlightScene)
            {
                foreach (Vehicle vehicle in KsaWorld.Vehicles)
                {
                    if (KsaWorld.IsAlive(vehicle)) Visit(vehicle.Parts.Parts, inEditor: false);
                }
            }
        }
        catch (Exception e)
        {
            if (_warned) return;
            _warned = true;
            Log.Warn($"store carriage: {e.GetType().Name}: {e.Message}");
        }
    }

    private static Part? _turned;
    private static doubleQuat _asPickedUp;

    /// <summary>
    /// Turns a held store over to meet the station it is over, and back as it leaves. The editor rebuilds
    /// a held part from its Safe attitude each frame, so that is the one written.
    /// </summary>
    internal static void TurnHeldStore(VehicleEditor editor)
    {
        Part? held = editor.Highlighted is { Grabbed: true } part && IsStore(part) ? part : null;
        bool over = held is not null && IsOverStation(editor, held, out bool refused) && (refused || ReferenceEquals(held, _turned));

        if (_turned is not null && (!over || !ReferenceEquals(held, _turned)))
        {
            if (ReferenceEquals(held, _turned)) held!.Asmb2ParentAsmbSafe = _asPickedUp;
            _turned = null;
        }

        if (!over || _turned is not null) return;

        _turned = held;
        _asPickedUp = held!.Asmb2ParentAsmbSafe;
        held.Asmb2ParentAsmbSafe = StationFit.Turned(_asPickedUp);
    }

    private static bool IsStore(Part part)
        => part.Template?.Id is { } id && id != F35BRig.PartId
           && (Catalogue.LauncherForPart(id) is not null || Catalogue.OpticForPart(id) is not null);

    private static bool IsStation(Part host, Part.Connector connector)
        => host.Template?.Id is { } id
           && (id == F35BRig.PartId || Catalogue.CarriageForPart(id)?.StoreConnector == connector.Id);

    private static bool IsOverStation(VehicleEditor editor, Part held, out bool refused)
    {
        refused = false;
        if (Program.MainViewport?.GetCamera() is not { } camera) return false;

        double4x4 toEgo = editor.EditingSpace.GetMatrixAsmb2Ego(camera);
        foreach (Part.Connector node in held.Connectors)
        {
            if ((node.Flags & Part.Connector.Flag.ToSurface) != 0 || node.Connection is not null) continue;

            double3 origin = held.PositionVehicleAsmb;
            double3 turned = StationFit.TurnedOffset(node.PositionVehicleAsmb - origin,
                                                     double3.UnitY.Transform(held.Asmb2VehicleAsmb));
            float2 at = camera.EgoToScreen(node.PositionEgo(in toEgo));
            float2 atTurned = camera.EgoToScreen((origin + turned).Transform(toEgo));
            foreach (Part host in editor.EditingSpace.AllParts)
            {
                foreach (Part.Connector station in host.Connectors)
                {
                    if (station.Connection is not null || !IsStation(host, station) || !node.CanConnect(station)) continue;
                    float2 to = camera.EgoToScreen(station.PositionEgo(in toEgo));
                    if (!StationFit.IsOver(Math.Min((to - at).Length(), (to - atTurned).Length()))) continue;

                    refused = StationFit.Refused(double3.UnitX.Transform(node.Asmb2VehicleAsmb),
                                                 double3.UnitX.Transform(station.Asmb2VehicleAsmb));
                    return true;
                }
            }
        }

        return false;
    }

    private static void Visit(ReadOnlySpan<Part> parts, bool inEditor)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            Part part = parts[i];
            if (part?.Template?.Id is not { } id) continue;

            if (id == F35BRig.PartId)
            {
                foreach (Part.Connector connector in part.Connectors)
                {
                    if (F35BRig.PylonFor(connector.Id) is { } pylon)
                    {
                        Show(part, F35BRig.KeyPrefix + pylon, connector.Connection is not null, inEditor);
                    }
                }
                if (inEditor) F35B.OpenInEditor(part);
            }

            if (Catalogue.CarriageForPart(id) is { } mount)
            {
                bool carrying = false;
                foreach (Part.Connector connector in part.Connectors)
                {
                    if (connector.Id == mount.StoreConnector && connector.Connection is not null) carrying = true;
                }

                if (Show(part, mount.CarriageMarker, !carrying, inEditor))
                {
                    Log.Info($"carriage {id} {(carrying ? "hidden under the store on it" : "shown, empty")}"
                             + (inEditor ? " (editor)" : ""));
                }
            }
            else if ((Catalogue.LauncherForPart(id)?.CarriageMarker ?? Catalogue.OpticForPart(id)?.CarriageMarker)
                     is { Length: > 0 } carriage)
            {
                Show(part, carriage, part.TreeParent is not null && !F35B.OnItsRack(part), inEditor);
            }
        }
    }

    /// <summary>
    /// Parks every store's carriage on its part template. The XML declares it at full size so a tool that
    /// reads the part files draws it; the editor's thumbnails and a part's first frame are built from the
    /// template, so they show the store alone, as a carriage declared parked does.
    /// </summary>
    public static void ParkOnTemplates()
    {
        int parked = 0;
        foreach (LauncherProfile launcher in Catalogue.Launchers) parked += Park(launcher.PartId, launcher.CarriageMarker);
        foreach (OpticProfile optic in Catalogue.Optics) parked += Park(optic.PartId, optic.CarriageMarker);
        foreach ((_, string pylon) in F35BRig.Pylons) parked += Park(F35BRig.PartId, F35BRig.KeyPrefix + pylon);
        if (parked > 0) Log.Info($"store carriage: {parked} carriage subpart(s) parked on their templates");
    }

    private static int Park(string partId, string? marker)
    {
        if (string.IsNullOrEmpty(marker)) return 0;
        try
        {
            if (ModLibrary.Get<PartTemplate>(partId) is not { } template) return 0;
            int parked = 0;
            foreach (TransformDataReference<SubPartTemplate> sub in template.SubPartInstances)
            {
                if (!sub.Key.Contains(marker, StringComparison.Ordinal)) continue;
                (sub.Transform ??= new TransformReference()).ScaleValue = Hidden;
                parked++;
            }

            return parked;
        }
        catch
        {
            // A part the library cannot answer for is drawn as its XML says, and Update still decides.
            return 0;
        }
    }

    // Whether anything changed: writes only then, and only then recomputes the bounds the editor caches.
    private static bool Show(Part part, string marker, bool shown, bool inEditor)
    {
        double3 want = shown ? Shown : Hidden;
        bool changed = false;
        foreach (Part sub in part.SubParts)
        {
            if (sub.Id is { } id && id.Contains(marker, StringComparison.Ordinal) && !sub.Scale.Equals(want))
            {
                sub.Scale = want;
                changed = true;
            }
        }

        if (changed && inEditor) part.UpdateBounds();
        return changed;
    }
}
