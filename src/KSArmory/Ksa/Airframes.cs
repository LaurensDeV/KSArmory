using BepuUtilities;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// Every F-16 in the world: its control surfaces following the pilot's keys, its gear on G, its
/// wheels rolling it on the ground with the nose wheel steering and the brakes on B, and the control
/// point KSA steers it from turned to its nose. Its wings, tail and fin are flown by the mod
/// (<see cref="WingLoadsHook"/>) through a fly-by-wire on the keys, and so is its body's drag. Its rocket
/// burns as a turbofan (<see cref="JetEngineHook"/>).
/// </summary>
internal static class Airframes
{
    private sealed class Rig
    {
        public required Part Part;
        public readonly F16Actuators Actuators = new();
        public readonly LandingGear Gear = new(F16Rig.Wheels);
        public readonly FlyByWire Wire = new(F16Rig.Law);
        public (double Pitch, double Roll, double Yaw) Keys;
        public FlightState? State;
        public readonly Dictionary<string, Part> Bodies = [];
        public Part? Helm;
        public double Steer, Brake, SinceTrace, LowestHub = double.NaN;
        public bool PadsOut = true;
        public readonly Dictionary<ColliderModule, double3> PadsAt = [];
    }

    // The tyre pads: what the craft rests on when the wheels are not stepped. Inside the fuselage with the
    // gear up, so a belly landing comes down on the belly.
    private static readonly HashSet<string> Pads =
        ["KSArmory_F16NoseTyreCollider", "KSArmory_F16MainTyreLCollider", "KSArmory_F16MainTyreRCollider"];

    private const double PadStowedHeight = 1.5;

    // Keyed on the part, which a split or a dock moves whole, so the gear keeps its state.
    private static readonly Dictionary<Part, Rig> Rigs = [];
    private static readonly Dictionary<Vehicle, Rig> ByCraft = [];
    private static readonly HashSet<Part> Seen = [];
    private static bool _complained, _physicsComplained;

    // Held inputs a test flight sets through the bridge in place of the keys.
    private static readonly Dictionary<Vehicle, (double Pitch, double Roll, double Yaw)> Driven = [];

    /// <summary>What a test flight reads back: attitude against the local horizon, degrees and m/s.</summary>
    public sealed record FlightState(double Speed, double AlphaDeg, double BetaDeg, double PitchDeg, double BankDeg,
                                     double PitchRate, double RollRate, double YawRate, double Gear, bool OnGround,
                                     bool WireEngaged, double WirePitch, double WireRoll, double WireYaw, double LoadG,
                                     double CommandedLoadG);

    public static FlightState? StateOf(Vehicle craft) => ByCraft.TryGetValue(craft, out Rig? rig) ? rig.State : null;

    public static bool IsAircraft(Vehicle craft) => ByCraft.ContainsKey(craft);

    public static bool TryJet(Vehicle craft, out double thrustN)
    {
        thrustN = 0.0;
        if (!ByCraft.TryGetValue(craft, out Rig? rig) || !JetEngineHook.TryLast(rig.Part, out var jet)) return false;
        thrustN = jet.ThrustN;
        return true;
    }

    /// <summary>Holds a craft's stick where a test flight puts it, or hands it back to the keys with null.</summary>
    public static void Drive(Vehicle craft, (double Pitch, double Roll, double Yaw)? stick)
    {
        if (stick is { } held) Driven[craft] = held;
        else Driven.Remove(craft);
    }

    public static bool SetGear(Vehicle craft, bool up)
    {
        if (!ByCraft.TryGetValue(craft, out Rig? rig)) return false;
        if (rig.Actuators.GearUpCommanded != up) rig.Actuators.ToggleGear();
        return true;
    }

    public static void Clear()
    {
        Rigs.Clear();
        ByCraft.Clear();
        Driven.Clear();
        WingLoadsHook.ForgetAll();
        JetEngineHook.ForgetAll();
    }

    /// <summary>The frame's half: keys, actuators and every body posed. Simulated time, so a pause holds them.</summary>
    public static void Step(double dtSim)
    {
        try
        {
            Seen.Clear();
            ByCraft.Clear();
            Vehicle? flown = KsaWorld.ControlledVehicle;
            bool keys = flown is not null && !ImGui.GetIO().WantTextInput;
            bool toggle = keys && ImGui.IsKeyPressed(ImGuiKey.G, false);
            bool brake = keys && ImGui.IsKeyDown(ImGuiKey.B);

            IReadOnlyList<Vehicle> vehicles = KsaWorld.Vehicles;
            for (int v = 0; v < vehicles.Count; v++)
            {
                Vehicle craft = vehicles[v];
                if (craft.IsDisposed) continue;

                ReadOnlySpan<Part> parts = craft.Parts.Parts;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i] is not { } part || part.Id != F16Rig.PartId) continue;

                    Rig rig = RigFor(part);
                    Seen.Add(part);
                    ByCraft.TryAdd(craft, rig);
                    bool flying = ReferenceEquals(craft, flown);
                    if (flying && toggle)
                    {
                        rig.Actuators.ToggleGear();
                        Log.Info($"F-16 on {craft.Id}: gear {(rig.Actuators.GearUpCommanded ? "up" : "down")}");
                    }

                    rig.Keys = Driven.TryGetValue(craft, out var held) ? held : flying ? Stick(craft) : (0.0, 0.0, 0.0);
                    rig.Steer = -rig.Keys.Yaw;
                    rig.Brake = flying && brake ? 1.0 : 0.0;
                    rig.Actuators.Step(dtSim, rig.Wire.Pitch, rig.Wire.Roll, rig.Wire.Yaw, rig.State?.AlphaDeg ?? 0.0);
                    bool padsOut = !rig.Actuators.GearUpCommanded && rig.Actuators.GearPhase <= F16Rig.GearLocked;
                    if (padsOut != rig.PadsOut) MovePads(craft, rig, padsOut);
                    Pose(rig);
                    TakeTheHelm(craft, rig);
                }
            }

            if (Rigs.Count > Seen.Count)
            {
                foreach (Part gone in Rigs.Keys.Where(p => !Seen.Contains(p)).ToList())
                {
                    Rigs.Remove(gone);
                    JetEngineHook.Forget(gone);
                }
            }
            foreach (PartTree tree in WingLoadsHook.Trees)
            {
                if (!ByCraft.Keys.Any(c => ReferenceEquals(c.Parts, tree))) WingLoadsHook.Forget(tree);
            }
        }
        catch (Exception e)
        {
            if (!_complained) Log.Warn($"F-16: {e.GetType().Name}: {e.Message}");
            _complained = true;
        }
    }

    /// <summary>
    /// The physics half: the control law and the wings handed to the workers, and the wheels' push from the ground, written into the craft's state from
    /// <see cref="AttitudeHook"/>'s window, the only one whose writes the worker does not overwrite.
    /// Under warp the wheels are left out and the craft rests on the pads under its tyres.
    /// </summary>
    public static void Physics(Vehicle craft, double dt)
    {
        if (ByCraft.Count == 0 || !ByCraft.TryGetValue(craft, out Rig? rig)) return;

        try
        {
            if (!(dt > 0.0) || dt > 0.1) return;
            bool gearDown = rig.Actuators.GearPhase <= F16Rig.GearLocked;
            if (!gearDown) Array.Fill(rig.Gear.Grounded, false);
            if (!craft.HasPhysicsBubble || craft.Parent is not Celestial body) return;

            Fly(craft, rig, dt);

            // KSA rails a landed craft that has stood still: one nobody is asking anything of is parked.
            bool railed = craft.Situation.IsOnRails();
            bool asked = rig.Steer != 0.0 || rig.Brake != 0.0
                         || (KsaWorld.TryReadThrottle(craft, out double throttle) && throttle > 0.0);
            if (railed && (!gearDown || !asked || !craft.Situation.HasAnyContact())) return;

            PhysicsStates states = craft.GetPhysicsStatesMutable();
            PhysicsStates.GetStatesCcf(in states.Origin, in states.Kinematic,
                                       out double3 positionCcf, out double3 velocityCcf, out doubleQuat body2Ccf);
            doubleQuat ccf2Body = body2Ccf.Inverse();
            doubleQuat body2Phys = states.Kinematic.Body2Phys;
            double3 spinBody = states.Kinematic.AngularVelocityPhys.Transform(body2Phys.Inverse());
            double3 velocityBody = velocityCcf.Transform(ccf2Body);

            double3 com = craft.CenterOfMassAsmb;
            doubleQuat part2Asmb = rig.Part.Asmb2VehicleAsmb;
            double3 partOrigin = rig.Part.PositionVehicleAsmb;
            double3 up = part2Asmb * new double3(1, 0, 0);
            double3 forward = part2Asmb * new double3(0, 1, 0);

            if (!gearDown) return;
            double mass = craft.TotalMass;
            Symmetric3x3 inverse = Symmetric3x3.Invert(craft.TotalMassPropsBody.Inertia);
            (double3 X, double3 Y, double3 Z) rows = (new double3(inverse.XX, inverse.YX, inverse.ZX),
                                                      new double3(inverse.YX, inverse.YY, inverse.ZY),
                                                      new double3(inverse.ZX, inverse.ZY, inverse.ZZ));

            doubleQuat ccf2Cce = body.GetCcf2Cce();
            TerrainHeights ground = new(body, accurate: true);
            LaunchPads pads = LaunchPads.On(body);

            GearWheel[] wheels = F16Rig.Wheels.Wheels;
            Span<WheelContact> contacts = stackalloc WheelContact[wheels.Length];
            Span<double3> hubs = stackalloc double3[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                hubs[i] = partOrigin + (part2Asmb * wheels[i].Hub) - com;
                double3 atCcf = positionCcf + (body2Ccf * hubs[i]);
                double radius = Vec.Len(atCcf);
                if (!(radius > 0.0)) continue;
                double3 dirCcf = atCcf / radius;
                if (!ground.TryHeight(dirCcf.Transform(ccf2Cce), out double height)) continue;

                double hubHeight = radius - (body.MeanRadius + height);
                if (pads.TryHeightOver(atCcf, out double overPad)) hubHeight = Math.Min(hubHeight, overPad);
                contacts[i] = new WheelContact(true, hubHeight, ccf2Body * dirCcf, velocityBody + Vec.Cross(spinBody, hubs[i]));
                rig.LowestHub = i == 0 ? hubHeight : Math.Min(rig.LowestHub, hubHeight);
            }
            LandingGear.Tilt(contacts, hubs);

            double gravity = Vec.Len(KsaWorld.GravityAt(craft, KsaWorld.PositionEcl(craft)));

            GearImpulse impulse = rig.Gear.Step(rig.Steer, rig.Brake, contacts, hubs, up, forward, mass, gravity, dt, rows);
            double3 dv = impulse.Linear / mass;
            double3 l = impulse.Angular;
            double3 dw = new(Vec.Dot(rows.X, l), Vec.Dot(rows.Y, l), Vec.Dot(rows.Z, l));
            if (!Vec.IsFinite(dv) || !Vec.IsFinite(dw)) return;

            states.Kinematic.VelocityPhys += dv.Transform(body2Phys);
            states.Kinematic.AngularVelocityPhys += dw.Transform(body2Phys);

            // Woken as KSA wakes a landed craft something has bumped: held to the ground, not rebuilt
            // from an orbit, which leaves it standing still in space while the planet turns away.
            if (railed) craft.TakeOffRails();
        }
        catch (Exception e)
        {
            if (_physicsComplained) return;
            _physicsComplained = true;
            Log.Warn($"F-16 wheels: {e.GetType().Name}: {e.Message}; it rests on its pads");
        }
    }

    // The control law on the step's own rates, and the panels handed to the workers in the craft's frame.
    private static void Fly(Vehicle craft, Rig rig, double dt)
    {
        PhysicsStates states = craft.GetPhysicsStatesMutable();
        PhysicsStates.GetStatesCcf(in states.Origin, in states.Kinematic,
                                   out double3 positionCcf, out double3 velocityCcf, out doubleQuat body2Ccf);
        doubleQuat part2Asmb = rig.Part.Asmb2VehicleAsmb;
        doubleQuat asmb2Part = part2Asmb.Inverse();
        double3 air = asmb2Part * velocityCcf.Transform(body2Ccf.Inverse());
        double3 up = asmb2Part * Vec.Unit(positionCcf).Transform(body2Ccf.Inverse());
        double3 spin = asmb2Part * states.Kinematic.AngularVelocityPhys.Transform(states.Kinematic.Body2Phys.Inverse());

        double speed = Vec.Len(air);
        double density = states.Environment.AtmosphericDensity, sound = states.Environment.SpeedOfSound;
        JetEngineHook.Publish(rig.Part, new JetEngineHook.Air(density, sound > 1.0 ? speed / sound : 0.0));
        bool onGround = craft.Situation.HasAnyContact() || rig.Gear.Grounded.Any(g => g);
        rig.Wire.Step(dt, rig.Keys.Pitch, rig.Keys.Roll, rig.Keys.Yaw,
                      new FlightSample(-spin.Z, spin.Y, -spin.X, Math.Atan2(-air.X, air.Y), Math.Atan2(-air.Z, air.Y), speed,
                                       0.5 * density * speed * speed, NormalLoadG(craft, part2Asmb), up.X, onGround,
                                       GearDown: !rig.Actuators.GearUpCommanded));

        LiftingPanel[] panels = F16Rig.Panels;
        var placed = new LiftingPanel[panels.Length];
        var deflections = new double[panels.Length];
        double3 origin = rig.Part.PositionVehicleAsmb;
        for (int i = 0; i < panels.Length; i++)
        {
            LiftingPanel p = panels[i];
            placed[i] = p with { Centre = origin + part2Asmb * p.Centre, Chord = part2Asmb * p.Chord, Normal = part2Asmb * p.Normal };
            deflections[i] = p.Surface is { } key ? rig.Actuators.Degrees(key) * Math.PI / 180.0 : 0.0;
        }
        double3 drag = F16Rig.BodyDragArea + new double3(F16Rig.GearDragArea * (1.0 - rig.Actuators.GearPhase), 0.0, 0.0);
        WingLoadsHook.Publish(craft.Parts, new WingLoadsHook.Wings(placed, deflections, part2Asmb * new double3(0, 1, 0),
                                                                   part2Asmb * new double3(1, 0, 0), drag));

        const double Deg = 180.0 / Math.PI;
        rig.State = new FlightState(speed, Math.Atan2(-air.X, air.Y) * Deg, Math.Atan2(-air.Z, air.Y) * Deg,
                                    Math.Asin(Math.Clamp(up.Y, -1.0, 1.0)) * Deg, Math.Atan2(up.Z, up.X) * Deg,
                                    -spin.Z * Deg, spin.Y * Deg, -spin.X * Deg, rig.Actuators.GearPhase, onGround,
                                    rig.Wire.Engaged, rig.Wire.Pitch, rig.Wire.Roll, rig.Wire.Yaw,
                                    NormalLoadG(craft, part2Asmb), rig.Wire.CommandedLoadG);

        rig.SinceTrace += dt;
        if (rig.SinceTrace < 0.25 || !ReferenceEquals(craft, KsaWorld.ControlledVehicle)) return;
        rig.SinceTrace = 0.0;
        Log.Debug($"F-16 flight [{craft.Situation}{(craft.HasPhysicsBubble ? "" : ", no bubble")}, in physics {states.Environment.InPhysicsRadius}]: {speed:F0} m/s pitch {rig.State.PitchDeg:F1} bank {rig.State.BankDeg:F1} alpha {Math.Atan2(-air.X, air.Y) * Deg:F1} beta {Math.Atan2(-air.Z, air.Y) * Deg:F1} "
                 + $"rates p {spin.Y * Deg:F1} q {-spin.Z * Deg:F1} r {-spin.X * Deg:F1} deg/s, "
                 + $"keys {rig.Keys.Pitch:F0}/{rig.Keys.Roll:F0}/{rig.Keys.Yaw:F0}, ground {onGround}, lowest hub {rig.LowestHub:F1} m, "
                 + $"load {NormalLoadG(craft, part2Asmb):F1} g of {rig.Wire.CommandedLoadG:F1}, "
                 + $"wire {(rig.Wire.Engaged ? "on" : "off")} {rig.Wire.Pitch:F2}/{rig.Wire.Roll:F2}/{rig.Wire.Yaw:F2}, "
                 + $"stabs {rig.Actuators.Degrees("StabL"):F1}/{rig.Actuators.Degrees("StabR"):F1} "
                 + $"flaperons {rig.Actuators.Degrees("FlaperonL"):F1}/{rig.Actuators.Degrees("FlaperonR"):F1} "
                 + $"rudder {rig.Actuators.Degrees("Rudder"):F1}, gear {rig.Actuators.GearPhase:F2}{Forces(craft, asmb2Part)}"
                 + (JetEngineHook.TryLast(rig.Part, out var jet) ? $", jet at {jet.Throttle:F2}: {jet.ThrustN / 1000:F1} kN, {jet.FuelKgPerS:F2} kg/s" : ", jet silent"));
    }

    // Moved as KSACars moves its scoop. They are not in the aero mesh, so nothing has to be rebuilt.
    private static void MovePads(Vehicle craft, Rig rig, bool outside)
    {
        foreach (ColliderModule collider in rig.Part.SubtreeModules.Get<ColliderModule>())
        {
            if (!Pads.Contains(collider.TemplateId)) continue;
            if (!rig.PadsAt.TryGetValue(collider, out double3 at)) rig.PadsAt[collider] = at = collider.PositionPartAsmb;
            collider.PositionPartAsmb = outside ? at : new double3(PadStowedHeight, at.Y, at.Z * 0.3);
            collider.NeedsColliderUpdate = true;
        }
        rig.PadsOut = outside;
        Log.Info($"F-16 on {craft.Id}: tyre pads {(outside ? "out" : "stowed")}");
    }

    // Through the craft's top, in g, from the forces the last derivative held: the air's, the engine's and the wings'.
    private static double NormalLoadG(Vehicle craft, doubleQuat part2Asmb)
    {
        if (!WingLoadsHook.TryLastForces(craft.Parts, out double3 engine, out double3 wings)) return 1.0;
        double load = Vec.Dot(engine + wings, part2Asmb * new double3(1, 0, 0)) / (craft.TotalMass * 9.81);
        return double.IsFinite(load) ? load : 1.0;
    }

    // Along the nose, up and to the left, kN: KSA's own (thrust and what aero it still flies) and the mod's.
    private static string Forces(Vehicle craft, doubleQuat asmb2Part)
    {
        if (!WingLoadsHook.TryLastForces(craft.Parts, out double3 engine, out double3 wings)) return "";
        double3 e = asmb2Part * engine / 1000.0, w = asmb2Part * wings / 1000.0;
        string forces = $", engine fwd {e.Y:F1} up {e.X:F1} side {e.Z:F1} kN, mod fwd {w.Y:F1} up {w.X:F1} side {w.Z:F1} kN";
        if (!WingLoadsHook.TryLastTorques(craft.Parts, out double3 et, out double3 wt)) return forces;
        // Nose up is -Z, right roll +Y, right yaw -X.
        double3 a = asmb2Part * et / 1000.0, b = asmb2Part * wt / 1000.0;
        return forces + $", moments kNm pitch/roll/yaw engine {-a.Z:F0}/{a.Y:F0}/{-a.X:F0} mod {-b.Z:F0}/{b.Y:F0}/{-b.X:F0}";
    }

    private static Rig RigFor(Part part)
    {
        if (Rigs.TryGetValue(part, out Rig? rig)) return rig;

        rig = new Rig { Part = part };
        ReadOnlySpan<Part> subParts = part.SubParts;
        for (int i = 0; i < subParts.Length; i++)
        {
            if (subParts[i] is { Id: { } id } sub && id.StartsWith(F16Rig.KeyPrefix, StringComparison.Ordinal))
            {
                rig.Bodies[id[F16Rig.KeyPrefix.Length..]] = sub;
            }
        }
        rig.Bodies.TryGetValue(F16Rig.HelmKey, out rig.Helm);
        Rigs[part] = rig;
        Log.Info($"F-16: {rig.Bodies.Count} bodies found{(rig.Helm is null ? ", no helm" : "")}");
        return rig;
    }

    // The craft's own held keys, so the player's bindings carry over.
    private static (double Pitch, double Roll, double Yaw) Stick(Vehicle craft)
    {
        ThrusterMapFlags f = craft.GetThrusterFlags();
        static double Axis(ThrusterMapFlags flags, ThrusterMapFlags plus, ThrusterMapFlags minus)
            => (flags.HasFlag(plus) ? 1.0 : 0.0) - (flags.HasFlag(minus) ? 1.0 : 0.0);
        return (Axis(f, ThrusterMapFlags.PitchUp, ThrusterMapFlags.PitchDown),
                Axis(f, ThrusterMapFlags.RollRight, ThrusterMapFlags.RollLeft),
                Axis(f, ThrusterMapFlags.YawRight, ThrusterMapFlags.YawLeft));
    }

    private static void Pose(Rig rig)
    {
        foreach (HingedSurface s in F16Rig.Surfaces)
        {
            if (rig.Bodies.TryGetValue(s.Key, out Part? body))
            {
                Place(body, s.Hinge, s.Rotation(rig.Actuators.Degrees(s.Key)));
            }
        }

        bool down = rig.Actuators.GearPhase <= F16Rig.GearLocked;
        foreach (GearTrack track in F16Rig.Gear)
        {
            if (!rig.Bodies.TryGetValue(track.Key, out Part? body)) continue;

            (double3 position, doubleQuat rotation) = track.At(rig.Actuators.GearPhase);
            if (down) rotation = rotation * Rolled(rig, track.Key);
            Place(body, position, rotation);
        }
    }

    // A wheel rolls about its axle, the part's Z at rest, and the nose wheel and its fork steer about the part's up.
    private static doubleQuat Rolled(Rig rig, string key)
    {
        doubleQuat steer = doubleQuat.CreateFromAxisAngle(new double3(1, 0, 0), rig.Gear.SteerAngle);
        if (key == "NoseGearFork") return steer;

        int wheel = Array.IndexOf(F16Rig.WheelKeys, key);
        if (wheel < 0) return doubleQuat.Identity;

        doubleQuat roll = doubleQuat.CreateFromAxisAngle(new double3(0, 0, 1), rig.Gear.Spin[wheel]);
        return F16Rig.Wheels.Wheels[wheel].Steers ? steer * roll : roll;
    }

    private static void Place(Part body, double3 position, doubleQuat rotation)
    {
        body.PositionParentAsmb = position;
        body.PositionParentAsmbSafe = position;
        body.Asmb2ParentAsmb = rotation;
        body.Asmb2ParentAsmbSafe = rotation;
        body.ResetCachedPosMatrixValues();
    }

    // Left alone where the player chose a docking port to fly from.
    private static void TakeTheHelm(Vehicle craft, Rig rig)
    {
        if (rig.Helm is not { } helm) return;

        Place(helm, helm.PositionParentAsmb, F16Rig.HelmRotation);
        if (craft.ControlConnector is not null || ReferenceEquals(craft.ControlPart, helm)) return;
        if (craft.ControlPart is not null && !ReferenceEquals(craft.ControlPart, rig.Part)) return;

        craft.SetControlPart(helm);
        if (ReferenceEquals(craft.ControlPart, helm)) Log.Info($"F-16 on {craft.Id}: flying from the cockpit, nose forward");
        else if (!_complained)
        {
            Log.Warn($"F-16 on {craft.Id}: KSA would not take the cockpit as the control point; it steers as if up were forward");
            _complained = true;
        }
    }
}
