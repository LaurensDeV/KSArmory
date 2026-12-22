using Brutal.ImGuiApi;
using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// Every Pantsir's truck: its levelling legs on G, its wheels driving it on the pitch and yaw keys with the
/// brakes on B, and the wheels and legs posed. With the legs down it stands on them and does not roll.
/// </summary>
internal static class Trucks
{
    private sealed class Rig
    {
        public required Part Part;
        public readonly LevellingLegs Legs = new();
        public readonly LandingGear Gear = new(PantsirRig.Wheels);
        public readonly Part?[] Wheels = new Part?[PantsirRig.Wheels.Wheels.Length];
        public readonly Part?[] Feet = new Part?[PantsirRig.Legs.Length];
        public double Throttle, Steer, Brake, Speed, StillFor, LowestHub = double.NaN;
        public bool FeetOut = true;
        public readonly Dictionary<ColliderModule, double3> FeetAt = [];
    }

    /// <summary>What the panel and a test drive read: m/s along the ground, legs 0 down to 1 stowed.</summary>
    public sealed record State(double Speed, double ForwardSpeed, double LegPhase, bool LegsUpCommanded, bool Planted,
                               bool Stowed, double SteerDeg, IReadOnlyList<double> Travel, int WheelsDown,
                               bool Parked, double LowestHub);

    private const string FootCollider = "KSArmory_PantsirFootCollider";

    // Clear of the ground and inside the hull box.
    private const double FootStowedHeight = 1.0;

    private const double NoticeSeconds = 4.0;

    // Slower than this over the ground, m/s and rad/s, for this long, it is parked. KSA's own test asks for
    // 0.07 m/s of a reading that never falls under half a step of gravity, 0.08 at 60 fps.
    private const double StillMs = 0.03, StillRadS = 0.02, ParkSeconds = 1.0;

    // Keyed on the part, which a split or a dock moves whole, so the legs keep their state.
    private static readonly Dictionary<Part, Rig> Rigs = [];
    private static readonly Dictionary<Vehicle, Rig> ByCraft = [];
    private static readonly HashSet<Part> Seen = [];
    private static double _sinceNotice = NoticeSeconds;
    private static bool _complained, _physicsComplained;

    // Held inputs a test drive sets through the bridge in place of the keys.
    private static readonly Dictionary<Vehicle, (double Throttle, double Steer, double Brake)> Driven = [];

    public static State? StateOf(Vehicle craft)
    {
        if (!ByCraft.TryGetValue(craft, out Rig? rig)) return null;
        return new State(rig.Speed, rig.Speed > 0.0 ? rig.Gear.ForwardSpeed : 0.0, rig.Legs.Phase, rig.Legs.UpCommanded,
                         rig.Legs.Planted, rig.Legs.Stowed, rig.Gear.SteerAngle * 180.0 / Math.PI, [.. rig.Gear.Travel],
                         rig.Gear.Grounded.Count(g => g), craft.Situation.IsOnRails(), rig.LowestHub);
    }

    /// <summary>Whether a launcher rides a truck that is off its legs, with its turret locked for the road.</summary>
    public static bool Travelling(Part launcher) => Rigs.TryGetValue(launcher, out Rig? rig) && !rig.Legs.Planted;

    /// <summary>Holds a truck's controls where a test drive puts them, or hands them back to the keys with null.</summary>
    public static void Drive(Vehicle craft, (double Throttle, double Steer, double Brake)? held)
    {
        if (held is { } controls) Driven[craft] = controls;
        else Driven.Remove(craft);
    }

    public static bool SetLegs(Vehicle craft, bool up)
    {
        if (!ByCraft.TryGetValue(craft, out Rig? rig)) return false;
        if (rig.Legs.UpCommanded != up) Toggle(craft, rig);
        return true;
    }

    public static void Clear()
    {
        Rigs.Clear();
        ByCraft.Clear();
        Driven.Clear();
    }

    /// <summary>The frame's half: keys, legs and every body posed. Simulated time, so a pause holds them.</summary>
    public static void Step(double dtSim)
    {
        try
        {
            Seen.Clear();
            ByCraft.Clear();
            _sinceNotice += dtSim;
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
                    if (parts[i] is not { } part || part.Id != PantsirRig.PartId) continue;

                    Rig rig = RigFor(part);
                    Seen.Add(part);
                    ByCraft.TryAdd(craft, rig);
                    bool flying = ReferenceEquals(craft, flown);
                    if (flying && toggle) Toggle(craft, rig);

                    (double throttle, double steer, double held) = Driven.TryGetValue(craft, out var driven) ? driven
                        : flying ? Keys(craft, brake) : (0.0, 0.0, 0.0);
                    if (throttle != 0.0 && !rig.Legs.Stowed) SayWhyNot(craft, rig);
                    rig.Throttle = rig.Legs.Stowed ? throttle : 0.0;
                    rig.Steer = rig.Legs.Planted ? 0.0 : steer;
                    rig.Brake = rig.Legs.Stowed ? held : 1.0;

                    // In the air there is no ground going past to put a leg down on.
                    rig.Legs.Step(dtSim, rig.Gear.Grounded.Any(g => g) ? rig.Speed : 0.0);
                    if (rig.Legs.Planted != rig.FeetOut) MoveFeet(craft, rig, rig.Legs.Planted);
                    Pose(rig);
                }
            }

            if (Rigs.Count > Seen.Count)
            {
                foreach (Part gone in Rigs.Keys.Where(p => !Seen.Contains(p)).ToList()) Rigs.Remove(gone);
            }
        }
        catch (Exception e)
        {
            if (!_complained) Log.Warn($"Pantsir truck: {e.GetType().Name}: {e.Message}");
            _complained = true;
        }
    }

    /// <summary>
    /// The physics half: the wheels' push from the ground, from <see cref="AttitudeHook"/>'s window. Under warp
    /// they are left out and the truck rests on the pads under its tyres.
    /// </summary>
    public static void Physics(Vehicle craft, double dt)
    {
        if (ByCraft.Count == 0 || !ByCraft.TryGetValue(craft, out Rig? rig)) return;

        try
        {
            // KSA rails a landed craft that has stood still, which is parked until something is asked of it.
            bool railed = craft.Situation.IsOnRails();
            rig.Speed = railed ? 0.0 : WheelGround.SpeedOverGround(craft);
            if (!(dt > 0.0) || dt > 0.1) return;
            if (rig.Legs.Planted)
            {
                Array.Fill(rig.Gear.Grounded, false);
                return;
            }
            if (!craft.HasPhysicsBubble || craft.Parent is not Celestial body) return;

            bool asked = rig.Throttle != 0.0 || rig.Steer != 0.0;
            if (railed && (!asked || !craft.Situation.HasAnyContact())) return;

            WheelGround.Reading ground = WheelGround.Push(craft, body, rig.Part, rig.Gear, rig.Steer, rig.Brake, rig.Throttle, dt);
            rig.LowestHub = ground.LowestHub;
            if (railed) craft.TakeOffRails();

            bool still = !asked && ground.Moving < StillMs && ground.Turning < StillRadS && rig.Gear.Grounded.All(g => g);
            rig.StillFor = still ? rig.StillFor + dt : 0.0;
            if (rig.StillFor >= ParkSeconds) WheelGround.Park(craft);
        }
        catch (Exception e)
        {
            if (_physicsComplained) return;
            _physicsComplained = true;
            Log.Warn($"Pantsir wheels: {e.GetType().Name}: {e.Message}; it rests on its pads");
        }
    }

    private static void Toggle(Vehicle craft, Rig rig)
    {
        rig.Legs.Toggle();
        Log.Info($"Pantsir on {craft.Id}: legs {(rig.Legs.UpCommanded ? "up" : "down")}");
    }

    // Only for a truck that is its own craft and on the ground: on a rocket the same keys pitch the rocket.
    private static void SayWhyNot(Vehicle craft, Rig rig)
    {
        if (_sinceNotice < NoticeSeconds || !ReferenceEquals(craft.Parts.Root, rig.Part) || !KsaWorld.RestsOnSurface(craft)) return;
        _sinceNotice = 0.0;
        TimedAlert.Create(rig.Legs.UpCommanded ? "Levelling legs coming up" : "Levelling legs are down: press G to raise them and drive",
                          Color.Yellow, 3.0);
    }

    private static Rig RigFor(Part part)
    {
        if (Rigs.TryGetValue(part, out Rig? rig)) return rig;

        rig = new Rig { Part = part };
        ReadOnlySpan<Part> subParts = part.SubParts;
        for (int i = 0; i < subParts.Length; i++)
        {
            if (subParts[i] is not { Id: { } id } sub) continue;
            Keep(rig.Wheels, id, PantsirRig.WheelKeyPrefix, sub);
            Keep(rig.Feet, id, PantsirRig.LegKeyPrefix, sub);
        }
        Rigs[part] = rig;
        Log.Info($"Pantsir truck: {rig.Wheels.Count(w => w is not null)} wheels and {rig.Feet.Count(f => f is not null)} legs found");
        return rig;
    }

    // The part numbers them from one.
    private static void Keep(Part?[] bodies, string id, string prefix, Part sub)
    {
        if (id.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(id.AsSpan(prefix.Length), out int n)
            && n >= 1 && n <= bodies.Length)
        {
            bodies[n - 1] = sub;
        }
    }

    // The craft's own held keys, so the player's bindings carry over: nose down is forward, as in KSACars.
    private static (double Throttle, double Steer, double Brake) Keys(Vehicle craft, bool brake)
    {
        ThrusterMapFlags f = craft.GetThrusterFlags();
        static double Axis(ThrusterMapFlags flags, ThrusterMapFlags plus, ThrusterMapFlags minus)
            => (flags.HasFlag(plus) ? 1.0 : 0.0) - (flags.HasFlag(minus) ? 1.0 : 0.0);
        return (Axis(f, ThrusterMapFlags.PitchDown, ThrusterMapFlags.PitchUp),
                Axis(f, ThrusterMapFlags.YawLeft, ThrusterMapFlags.YawRight), brake ? 1.0 : 0.0);
    }

    private static void Pose(Rig rig)
    {
        for (int i = 0; i < rig.Wheels.Length; i++)
        {
            if (rig.Wheels[i] is not { } wheel) continue;
            (double3 position, doubleQuat rotation) = PantsirRig.WheelPose(rig.Gear, i);
            Place(wheel, position, rotation);
        }
        for (int i = 0; i < rig.Feet.Length; i++)
        {
            if (rig.Feet[i] is { } foot) Place(foot, PantsirRig.LegPosition(i, rig.Legs.Phase), doubleQuat.Identity);
        }
    }

    private static void Place(Part body, double3 position, doubleQuat rotation)
    {
        body.PositionParentAsmb = position;
        body.PositionParentAsmbSafe = position;
        body.Asmb2ParentAsmb = rotation;
        body.Asmb2ParentAsmbSafe = rotation;
        body.ResetCachedPosMatrixValues();
    }

    private static void MoveFeet(Vehicle craft, Rig rig, bool outside)
    {
        foreach (ColliderModule collider in rig.Part.SubtreeModules.Get<ColliderModule>())
        {
            if (collider.TemplateId != FootCollider) continue;
            if (!rig.FeetAt.TryGetValue(collider, out double3 at)) rig.FeetAt[collider] = at = collider.PositionPartAsmb;
            collider.PositionPartAsmb = outside ? at : new double3(FootStowedHeight, at.Y, at.Z);
            collider.NeedsColliderUpdate = true;
        }
        rig.FeetOut = outside;
        Log.Info($"Pantsir on {craft.Id}: {(outside ? "standing on its legs" : "on its wheels")}");
    }
}
