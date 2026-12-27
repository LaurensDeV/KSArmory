using System.Runtime.CompilerServices;
using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// Every F-35B's moving parts: its gear on G, its conversion to hover and back on V, its weapon bays and its control
/// surfaces. KSA flies it, on two groups of rockets this keeps one of lit, with the lift shared out as the nozzle turns.
/// </summary>
internal static class F35B
{
    private sealed class Rig
    {
        public required Part Part;
        public required Vehicle Craft;
        public readonly F35BActuators Moves = new();
        public Part? Helm, LiftNozzle;
        public readonly Part?[] Surfaces = new Part?[F35BRig.Surfaces.Length];
        public readonly Part?[] Doors = new Part?[F35BRig.Doors.Length];
        public readonly Part?[] Gear = new Part?[F35BRig.Gear.Length];
        public readonly Part?[] Nozzle = new Part?[F35BRig.Nozzle.Length];
        public readonly Part?[] Rotors = new Part?[RotorKeys.Length];
        public readonly double3[] RotorsAt = new double3[RotorKeys.Length];
        public readonly Dictionary<ColliderModule, double3> PadsAt = new(ReferenceEqualityComparer.Instance);
        public bool PadsOut = true, Introduced, ToldLimit, ToldThin, ToldLow, ToldDry, ToldShotOut, ToldHeavy, ToldStick;
        public bool HoldsPath, HoldsHover = true, Holding, Yielded, WasLifting, PitchSpent, Dry;
        public bool? Reheat, Burns;
        public readonly PathHold Path = new();
        public readonly HeightHold Height = new();
        public readonly StationHold Station = new();
        public readonly ReheatClock Dash = new();
        public Throttling Throttle;
        public int HiddenThrottle;
        public Tank? Fuel;
        public double SinceNote, Sinking;
        public (double Pitch, double Roll, double Yaw) Eased;
        public double3 NoseCci = Vec.Zero, RoofCci = Vec.Zero, HeadingCci = Vec.Zero;
        public ThrusterMapFlags HiddenKeys;
        public FlightComputerRollMode PlayersRoll;
        public double FanShare = 1.0, LiftAir = 1.0, Health = 1.0, Lapse = 1.0, CruiseAir = 1.0, CruiseHealth = 1.0;
    }

    // What the mod does with the throttle after V, until the player touches it.
    private enum Throttling { Players, Slowing, HandingOver }

    public sealed record State(double GearDown, double Hover, bool LiftLit, bool Burning, double FanShare, double BayLeft, double BayRight, string Hold, double Load, double FuelKg, double Lapse);

    // Contra-rotating.
    private static readonly string[] RotorKeys = ["LiftFanRotor1", "LiftFanRotor2"];
    private static readonly string[] Pads = ["KSArmory_F35BNosePad", "KSArmory_F35BMainPadL", "KSArmory_F35BMainPadR"];

    private static readonly (ThrusterMapFlags Flag, InputAction Key)[] StickKeys =
    [
        (ThrusterMapFlags.PitchUp, InputAction.Backward), (ThrusterMapFlags.PitchDown, InputAction.Forward),
        (ThrusterMapFlags.RollRight, InputAction.RollRight), (ThrusterMapFlags.RollLeft, InputAction.RollLeft),
        (ThrusterMapFlags.YawRight, InputAction.Right), (ThrusterMapFlags.YawLeft, InputAction.Left),
    ];

    // Seconds. KSA leaves a craft as far off its attitude as ten seconds of its jets' smallest pulse turn it, and loads
    // no pulse under a millisecond, which on jets this strong was 5.8 degrees of roll and 2.9 of pitch.
    private const float FinestPulse = 0.0002f;

    // The least a chamber is run at, since one with no pressure has no flow.
    private const double LeastChamber = 0.02;

    private const double ThrottleFallsPerSecond = 0.25;

    // Metres a second: KSA calls it touching from metres up, so faster than this it is flying past.
    private const double TouchesBelow = 20.0;

    // Inside the fuselage hulls, clear of the ground however it comes down.
    private const double PadStowedHeight = 1.6;

    // The door each surface also is, or -1: a flaperon droops with the gear and still answers the stick.
    private static readonly int[] DoorOf =
        [.. F35BRig.Surfaces.Select(s => Array.FindIndex(F35BRig.Doors, d => d.Key == s.Key))];

    private static readonly Dictionary<Part, Rig> Rigs = new(ReferenceEqualityComparer.Instance);
    private static readonly HashSet<Part> Seen = new(ReferenceEqualityComparer.Instance);
    private static readonly ConditionalWeakTable<Part, object> Opened = new();
    private static bool _complained, _engineComplained;

    /// <summary>Holds Shift for a test, whose keys go straight to the craft.</summary>
    public static bool HardPullForTest;

    public static void Clear() => Rigs.Clear();

    public static State? StateOf(Vehicle craft)
        => On(craft) is { Moves: { } m } rig ? new(m.GearDown, m.Hover, m.LiftLit,
                                                        Lit(craft, rig.Part, F35BRig.LiftEngine) || Lit(craft, rig.Part, F35BRig.CruiseEngine), rig.FanShare, m.Bay(left: true), m.Bay(left: false), HoldOf(rig), rig.Path.Load,
                                                        FuelKg(rig), m.LiftLit ? rig.LiftAir : rig.Lapse) : null;

    /// <summary>The frame's half: keys, sequences and every body posed. Simulated time, so a pause holds them.</summary>
    public static void Step(double dtSim)
    {
        try
        {
            Seen.Clear();
            Vehicle? flown = KsaWorld.ControlledVehicle;
            bool keys = flown is not null && !ImGui.GetIO().WantTextInput;
            bool gear = keys && ImGui.IsKeyPressed(ImGuiKey.G, false);
            bool hover = keys && ImGui.IsKeyPressed(ImGuiKey.V, false);

            IReadOnlyList<Vehicle> vehicles = KsaWorld.Vehicles;
            for (int v = 0; v < vehicles.Count; v++)
            {
                Vehicle craft = vehicles[v];
                if (craft.IsDisposed) continue;

                ReadOnlySpan<Part> parts = craft.Parts.Parts;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i] is not { } part || part.Template?.Id != F35BRig.PartId) continue;

                    Rig rig = RigFor(part, craft);
                    rig.Craft = craft;
                    Seen.Add(part);

                    (double Pitch, double Roll, double Yaw) stick = default;
                    if (ReferenceEquals(craft, flown))
                    {
                        Introduce(rig);
                        if (gear) SetGear(rig, !rig.Moves.GearDownCommanded);
                        Warn(rig, dtSim);
                        if (hover) SetHover(rig, !rig.Moves.HoverCommanded);
                        stick = Stick(craft);
                    }

                    double3 through = KsaWorld.VelocityEcl(craft) - KsaWorld.GroundVelocityAt(craft, KsaWorld.PositionEcl(craft));
                    rig.Moves.Airspeed = KsaWorld.RestsOnSurface(craft) && Vec.Len(through) < TouchesBelow ? null : Vec.Len(through);
                    rig.Moves.Climb = Vec.Dot(through, KsaWorld.LocalUp(craft));
                    bool switching = rig.Moves.Switching;
                    rig.Moves.Step(dtSim, stick.Pitch, stick.Roll, stick.Yaw);
                    if (switching && !rig.Moves.Switching && ReferenceEquals(craft, flown))
                        TimedAlert.Create(rig.Moves.HoverCommanded ? $"Hovering. {HoverKeys()}" : "In forward flight", Color.White, rig.Moves.HoverCommanded ? 8.0 : 3.0);
                    bool standing = rig.Moves.GearDown >= 1.0;
                    if (standing != rig.PadsOut) MovePads(rig, standing);
                    TakeTheHelm(rig);
                    Pose(rig);
                    Flame(rig);
                    if (Build.Developer && ReferenceEquals(craft, flown)) Note(rig, dtSim, stick);
                }
            }

            if (Rigs.Count > Seen.Count)
            {
                foreach (Part gone in Rigs.Keys.Where(p => !Seen.Contains(p)).ToList()) Rigs.Remove(gone);
            }
        }
        catch (Exception e)
        {
            if (!_complained) Log.Warn($"F-35B: {e.GetType().Name}: {e.Message}");
            _complained = true;
        }
    }

    private static string HoldOf(Rig rig)
        => rig.Yielded ? "KSA's" : !rig.Holding ? "none" : rig.Moves.LiftLit ? rig.HoldsHover ? "hover" : "hover, by hand"
           : !rig.Path.Flying ? "nose, too slow for its wing" : rig.HoldsPath ? "path" : "off";

    // How it flew, for when somebody says it flew badly.
    private static void Note(Rig rig, double dtSim, (double Pitch, double Roll, double Yaw) keys)
    {
        rig.SinceNote += dtSim;
        if (rig.SinceNote < 1.0 || rig.Moves.Airspeed is not { } speed) return;

        rig.SinceNote = 0.0;
        Vehicle craft = rig.Craft;
        double kgPerM3 = KsaWorld.AirDensityRatioAt(craft, KsaWorld.PositionEcl(craft)) * Medium.ReferenceDensityKgPerM3;
        double3 nose = KsaWorld.VehicleAsmbDirectionToEcl(craft, new double3(0, 1, 0)), roof = KsaWorld.VehicleAsmbDirectionToEcl(craft, new double3(1, 0, 0));
        double3 through = KsaWorld.VelocityEcl(craft) - KsaWorld.GroundVelocityAt(craft, KsaWorld.PositionEcl(craft));
        (double incidence, double slip) = FlightHold.To(nose, roof, through);
        KsaWorld.TryReadThrottle(craft, out double throttle);
        Log.Info($"F-35B flying: {speed:0} m/s, climb {rig.Moves.Climb:0.0}, bank {PathHold.BankOf(roof, nose, KsaWorld.LocalUp(craft)):0}, "
                 + $"incidence {incidence:0.0}, slip {slip:0.0}, {rig.Path.Load:0.0} g, air {kgPerM3:0.00} kg/m3, {craft.TotalMass / 1000.0:0.0} t, throttle {throttle:0.00} of {(rig.Moves.LiftLit ? rig.LiftAir : rig.Lapse):0.00}, fuel {FuelKg(rig):0}, hover {rig.Moves.Hover:0.00}, hold {HoldOf(rig)}, "
                 + $"keys {keys.Pitch:0} {keys.Roll:0} {keys.Yaw:0}");
    }

    // A flame's throttle curves are read out of its XML and never used by KSA, so the afterburner is a second flame on the
    // nozzle, and the one marked default is the one drawn. Put on as PartTree.RefreshNozzlePlumeFx does.
    private static void Flame(Rig rig)
    {
        if (!KsaWorld.TryReadThrottle(rig.Craft, out double throttle)) return;

        bool reheat = !rig.Moves.LiftLit && F35BRig.Reheat(throttle, rig.Reheat ?? false);
        if (reheat == rig.Reheat) return;

        rig.Reheat = reheat;
        foreach (var nozzle in rig.Craft.Parts.RocketNozzles.ModulesAndAllStates)
        {
            RocketNozzle module = nozzle.Module;
            if (module.Parent?.Id != F35BRig.KeyPrefix + "EngineCruise" || !ReferenceEquals(module.Parent.FullPart, rig.Part.FullPart)) continue;

            RocketNozzle.ReactionPlume[] flames = module.ReactionPlumes;
            for (int i = 0; i < flames.Length; i++) flames[i].IsDefault = flames[i].VolumetricExhaust?.Id == F35BRig.ReheatFlame == reheat;
            if (module.EffectiveVolumetricExhaust is not { } flame) continue;

            VolumetricExhaustInstance drawn = new(flame);
            nozzle.FxState.VolumetricExhaust = drawn;
            module.RecomputeVolumetricExhaustLimits(in drawn);
        }
    }

    /// <summary>
    /// The engines: the group the conversion calls for lit and the other dark, and the fan and roll posts at their
    /// share, and the attitude held. Only from <see cref="AttitudeHook"/>'s prefix, where the worker does not copy over it.
    /// </summary>
    public static void Physics(Vehicle craft, double dt)
    {
        if (Rigs.Count == 0) return;

        try
        {
            foreach (Rig rig in Rigs.Values)
            {
                if (!ReferenceEquals(rig.Craft, craft)) continue;

                rig.Dry = FuelKg(rig) <= F35BRig.ReserveKg;
                bool shotOut = DamagedEngines.ShareOf(rig.Part) <= 0.0;
                foreach (EngineController engine in craft.Parts.Modules.Get<EngineController>())
                {
                    if (!ReferenceEquals(engine.Parent?.FullPart, rig.Part.FullPart)) continue;

                    bool lift = engine.TemplateId == F35BRig.LiftEngine;
                    if (!lift && engine.TemplateId != F35BRig.CruiseEngine) continue;

                    // KSA lights an engine no stage names with the first, so both would burn from the start.
                    bool lit = lift == rig.Moves.LiftLit && !rig.Dry && !shotOut;
                    if (engine.IsActive != lit) engine.SetIsActive(craft, lit);
                    if (lift) ShareLift(rig, engine);
                    else Breathe(rig, engine);
                }
                HoldAttitude(rig, dt);
            }
        }
        catch (Exception e)
        {
            if (!_engineComplained) Log.Warn($"F-35B engines: {e.GetType().Name}: {e.Message}");
            _engineComplained = true;
        }
    }

    // On KSA's own flight computer and jets, whenever it flies: a jet let go of entirely is past its stall and spinning
    // within seconds of a key. T, KSA's stability key, chooses what it keeps, and any other hold the player picks is theirs.
    private static void HoldAttitude(Rig rig, double dt)
    {
        Vehicle craft = rig.Craft;
        FlightComputer computer = craft.FlightComputer;
        bool ours = VehicleCommand.HoldsOurAim(craft);
        if (!IsFlying(rig))
        {
            if (rig.Holding)
            {
                computer.RollMode = rig.PlayersRoll;
                if (ours) craft.SetStabilization(active: false);
            }
            (rig.Holding, rig.Yielded, rig.HoldsPath, rig.HoldsHover) = (false, false, false, true);
            rig.Height.Reset(rests: rig.Moves.Airspeed is null);
            // KSA's own answer to the stick is jets strong enough to tip it over its gear.
            if (rig.Moves.Airspeed is null && ReferenceEquals(craft.ControlPart, rig.Helm)) HideStick(rig);
            return;
        }

        bool letGo = computer.AttitudeMode == FlightComputerAttitudeMode.Manual
                     || computer.AttitudeTrackTarget == FlightComputerAttitudeTrackTarget.None;
        if (rig.Holding && !ours)
        {
            if (letGo) SwitchHold(rig);
            else
            {
                (rig.Holding, rig.Yielded) = (false, true);
                computer.RollMode = rig.PlayersRoll;
            }
        }
        else if (rig.Yielded && letGo)
        {
            rig.Yielded = false;
            SayHold(rig);
        }
        if (rig.Yielded) return;

        if (!rig.Holding)
        {
            rig.NoseCci = rig.HeadingCci = Vec.Zero;
            rig.Eased = default;
            rig.Path.Reset();
        }
        Aim(rig, dt);
    }

    private static void SwitchHold(Rig rig)
    {
        if (rig.Moves.LiftLit) rig.HoldsHover = !rig.HoldsHover;
        else rig.HoldsPath = !rig.HoldsPath;
        SayHold(rig);
    }

    private static void SayHold(Rig rig)
    {
        string said = rig.Moves.LiftLit
            ? rig.HoldsHover ? $"Hover hold on. {HoverKeys()}" : "Hover hold off: the throttle is yours, and it drifts"
            : rig.HoldsPath ? "Flight path hold on: it keeps its climb and its bank" : "Flight path hold off: in a turn it drops unless you pull";
        Say(rig, said);
        Log.Info($"F-35B on {rig.Craft.Id}: hold {HoldOf(rig)}");
    }

    private static void Say(Rig rig, string what, bool warns = false, double seconds = 5.0)
    {
        if (!ReferenceEquals(rig.Craft, KsaWorld.ControlledVehicle)) return;
        if (warns) TimedAlert.CreateWarning(what, seconds);
        else TimedAlert.Create(what, Color.White, seconds);
    }

    // An engine burning in the air, the lift engines anywhere, and from its own cockpit with neither: let go of, it tumbles.
    private static bool IsFlying(Rig rig)
        => !rig.Dry && rig.Craft.IsSet(VehicleEngine.MainIgnite, clicked: false) ? rig.Moves.LiftLit || rig.Moves.Airspeed is not null
           : rig.Moves.Airspeed is not null && ReferenceEquals(rig.Craft.ControlPart, rig.Helm);

    private static void Aim(Rig rig, double dt)
    {
        Vehicle craft = rig.Craft;
        if (KsaWorld.ParentBody(craft) is not { } parent) return;
        (double Pitch, double Roll, double Yaw) keys = Stick(craft);
        int throttleKey = KsaWorld.HeldThrottleKey(craft);

        // Up and down in the hover are pull and push in forward flight: a key held through the change would dive it.
        if (rig.Moves.LiftLit != rig.WasLifting) (rig.WasLifting, rig.PitchSpent, rig.Eased.Pitch) = (rig.Moves.LiftLit, true, 0.0);
        rig.PitchSpent &= keys.Pitch != 0.0;
        if (rig.PitchSpent) keys.Pitch = 0.0;

        rig.Eased = (FlightHold.Eased(rig.Eased.Pitch, keys.Pitch, dt), FlightHold.Eased(rig.Eased.Roll, keys.Roll, dt),
                     FlightHold.Eased(rig.Eased.Yaw, keys.Yaw, dt));
        (double Pitch, double Roll, double Yaw) stick = (FlightHold.Asked(rig.Eased.Pitch), FlightHold.Asked(rig.Eased.Roll), FlightHold.Asked(rig.Eased.Yaw));

        doubleQuat cce2Cci = parent.GetCce2Cci();
        double3 velocity = KsaWorld.VelocityEcl(craft).Transform(cce2Cci);
        double3 air = KsaWorld.GroundVelocityAt(craft, KsaWorld.PositionEcl(craft)).Transform(cce2Cci);
        double3 flownNose = KsaWorld.VehicleAsmbDirectionToEcl(craft, new double3(0, 1, 0)).Transform(cce2Cci);
        double3 flownRoof = KsaWorld.VehicleAsmbDirectionToEcl(craft, new double3(1, 0, 0)).Transform(cce2Cci);
        if (rig.NoseCci.Equals(Vec.Zero)) (rig.NoseCci, rig.RoofCci) = (flownNose, flownRoof);

        double3 nose, roof, up = KsaWorld.LocalUp(craft).Transform(cce2Cci);
        double kgPerM3 = KsaWorld.AirDensityRatioAt(craft, KsaWorld.PositionEcl(craft)) * Medium.ReferenceDensityKgPerM3;
        if (rig.Moves.LiftLit)
        {
            rig.Path.Reset();
            double turn = stick.Yaw * HoverHold.TurnDegPerSecond * dt * Math.PI / 180.0;
            bool auto = rig.HoldsHover, hovering = rig.Moves.HoverCommanded;
            double3 toward = rig.HeadingCci.Equals(Vec.Zero) ? rig.NoseCci : rig.HeadingCci;
            if (!HoverHold.TryHeading(up, toward, turn, out double3 heading)) return;

            // Hovering, the throttle keys lean it and the stick climbs; on the way out of one the stick trims its nose.
            double lean = !auto ? stick.Pitch : hovering ? -throttleKey : TrimShare * stick.Pitch;
            double3 drift = velocity - air;
            drift -= up * Vec.Dot(drift, up);
            rig.Station.Step(drift, !auto || !hovering || throttleKey != 0 || stick.Roll != 0.0 || rig.Moves.Airspeed is null, dt);
            (rig.HeadingCci, nose, roof) = HoverHold.Step(up, heading, velocity, air, lean, stick.Roll, stick.Yaw,
                                                          brake: hovering && auto, rig.Station.Off,
                                                          FlightHold.LiftPerG(craft.TotalMass, kgPerM3, Vec.Len(velocity - air)));
            // Held level on sloping ground its jets would burn against its own gear.
            if (auto && rig.Height.Rests) (rig.HeadingCci, nose, roof) = (Vec.Zero, flownNose, flownRoof);
            if (auto) Lift(rig, parent, up.Transform(cce2Cci.Inverse()), Vec.Dot(velocity - air, up), stick.Pitch, throttleKey, dt);
            else rig.Height.Reset();
        }
        else
        {
            rig.HeadingCci = Vec.Zero;
            rig.Height.Reset();
            HandOver(rig, throttleKey, dt);
            double gravity = Vec.Len(KsaWorld.GravityAt(craft, KsaWorld.PositionEcl(craft)));
            double full = F35BRig.CruiseNewtons * rig.CruiseHealth;
            double pushed = !rig.Dry && craft.IsSet(VehicleEngine.MainIgnite, clicked: false) && KsaWorld.TryReadThrottle(craft, out double throttle)
                ? full * F35BRig.ThrustShare(throttle, rig.Lapse, rig.CruiseAir) : 0.0;
            double most = full * Breath(rig, reheat: true);
            bool hard = ReferenceEquals(craft, KsaWorld.ControlledVehicle) && (HardPullForTest || ImGui.GetIO().KeyShift);
            if (!rig.Path.TryStep(up, flownNose, flownRoof, velocity, air, kgPerM3, craft.TotalMass, gravity, most, pushed,
                                  stick.Pitch, stick.Roll, stick.Yaw, hard, rig.HoldsPath || rig.Moves.HoverCommanded, dt, out nose, out roof))
            {
                (nose, roof) = FlightHold.Step(rig.NoseCci, rig.RoofCci, flownNose, flownRoof, velocity, air, kgPerM3, craft.TotalMass,
                                               stick.Pitch, stick.Roll, stick.Yaw, dt);
            }
        }
        if (!VehicleCommand.TryAim(craft, nose, -roof)) return;

        // Aiming puts KSA's own 30 degrees a second back.
        if (!rig.Moves.LiftLit) craft.FlightComputer.RateLimit = (float)(FlightHold.CatchUpDegPerSecond * Math.PI / 180.0);

        // KSA leaves the roll out of a hold unless told which way is up.
        if (!rig.Holding) rig.PlayersRoll = craft.FlightComputer.RollMode;
        craft.FlightComputer.RollMode = FlightComputerRollMode.Up;
        (rig.NoseCci, rig.RoofCci) = (nose, roof);
        rig.Holding = true;
        HideStick(rig);
        if (rig.Moves.LiftLit && rig.HoldsHover)
        {
            rig.HiddenThrottle = throttleKey;
            PressThrottle(craft, throttleKey, GlfwKeyAction.Release);
        }
    }

    private static void HideStick(Rig rig)
    {
        rig.HiddenKeys = rig.Craft.GetThrusterFlags();
        PressStick(rig.Craft, rig.HiddenKeys, GlfwKeyAction.Release);
    }

    // Of the stick's ten degrees of lean, on the way out of the hover.
    private const double TrimShare = 0.5;

    // The hover's throttle: the push that climbs it as the stick asks, over what the nozzles have of theirs pointing up.
    private static void Lift(Rig rig, Celestial parent, double3 upEcl, double climb, double stick, int throttleKey, double dt)
    {
        Vehicle craft = rig.Craft;
        bool touching = rig.Moves.Airspeed is null;
        if (rig.Height.Rests && throttleKey != 0 && !rig.ToldStick)
        {
            rig.ToldStick = true;
            Say(rig, $"The hover works its own throttle: {Named(InputAction.Backward)} lifts it off");
        }
        if (!craft.IsSet(VehicleEngine.MainIgnite, clicked: false) || !(dt > 0.0) || !KsaWorld.TryReadThrottle(craft, out double throttle))
        {
            rig.Height.Reset(rests: touching);
            return;
        }
        if (!rig.Moves.HoverCommanded)
        {
            rig.Height.Reset();
            KsaWorld.TryNudgeThrottle(craft, 1.0 - throttle);
            return;
        }

        double3 at = KsaWorld.PositionEcl(craft);
        double full = Vec.Dot(KsaWorld.VehicleAsmbDirectionToEcl(craft, F35BRig.LiftPush(rig.Moves.Hover)), upEcl) * rig.Health;
        double most = Math.Max(full, 0.05 * F35BRig.NozzleNewtons), pushed = full * F35BRig.ThrustShare(throttle, rig.LiftAir, rig.LiftAir);
        double wanted = rig.Height.Step(Vec.Len(at - parent.GetPositionEcl()), craft.GetRadarAltitude(), touching, climb, stick, craft.TotalMass,
                                        Vec.Len(KsaWorld.GravityAt(craft, at)), pushed, dt);
        KsaWorld.TryNudgeThrottle(craft, F35BRig.ThrottleFor(wanted, most, rig.LiftAir, rig.LiftAir) - throttle);
        rig.Sinking = rig.Moves.Hover >= 1.0 && wanted > most * rig.LiftAir && climb < -1.0 ? rig.Sinking + dt : 0.0;
    }

    // To idle while it is too fast for V, and to dry thrust once its wing has it, about what the lift nozzle pushed it
    // along with; the player's own hand ends either.
    private static void HandOver(Rig rig, int throttleKey, double dt)
    {
        if (throttleKey != 0) rig.Throttle = Throttling.Players;
        if (rig.Throttle == Throttling.Players || !KsaWorld.TryReadThrottle(rig.Craft, out double throttle)) return;

        if (rig.Throttle == Throttling.Slowing) KsaWorld.TryNudgeThrottle(rig.Craft, -Math.Min(throttle, ThrottleFallsPerSecond * dt));
        else
        {
            if (rig.Moves.Airspeed is not null) KsaWorld.TryNudgeThrottle(rig.Craft, F35BRig.DryThrottle - throttle);
            rig.Throttle = Throttling.Players;
        }
    }

    /// <summary>
    /// Puts back the stick keys the hold hid from KSA's flight computer, which turns a craft for as long as one is
    /// held whatever attitude it is holding. After the worker's copy is taken.
    /// </summary>
    public static void AfterPhysics(Vehicle craft)
    {
        if (Rigs.Count == 0 || On(craft) is not { } rig || (rig.HiddenKeys == ThrusterMapFlags.None && rig.HiddenThrottle == 0)) return;

        if (!KsaWorld.DiscardsHeldControls(craft, out _))
        {
            PressStick(craft, rig.HiddenKeys, GlfwKeyAction.Press);
            PressThrottle(craft, rig.HiddenThrottle, GlfwKeyAction.Press);
        }
        (rig.HiddenKeys, rig.HiddenThrottle) = (ThrusterMapFlags.None, 0);
    }

    private static void PressThrottle(Vehicle craft, int way, GlfwKeyAction action)
    {
        if (way != 0) craft.ProcessInput(way > 0 ? InputAction.MainEngineThrottleUp : InputAction.MainEngineThrottleDown, action, default);
    }

    private static void PressStick(Vehicle craft, ThrusterMapFlags held, GlfwKeyAction action)
    {
        foreach ((ThrusterMapFlags flag, InputAction key) in StickKeys)
        {
            if (held.HasFlag(flag)) craft.ProcessInput(key, action, default);
        }
    }

    // In steps of a fiftieth: each write has KSA work the whole craft's performance out again.
    private static double Stepped(double share) => Math.Round(share * 50.0) / 50.0;

    private static double AirOf(Vehicle craft)
        => F35BRig.AirShare(craft.PhysicsEnvironment.SpeedOfSound, craft.PhysicsEnvironment.AtmosphericDensity);

    private static double AirspeedOf(Vehicle craft)
        => Vec.Len(KsaWorld.VelocityEcl(craft) - KsaWorld.GroundVelocityAt(craft, KsaWorld.PositionEcl(craft)));

    // The share of its sea-level thrust the engine has at this height and speed, its speed limits among the reasons.
    private static double Breath(Rig rig, bool reheat)
    {
        PhysicsEnvironment air = rig.Craft.PhysicsEnvironment;
        double airspeed = AirspeedOf(rig.Craft);
        return F35BRig.Lapse(airspeed, air.SpeedOfSound, air.AtmosphericDensity, reheat) * F35BRig.SpeedShare(airspeed, air.SpeedOfSound, air.AtmosphericDensity);
    }

    private static void ShareLift(Rig rig, EngineController lift)
    {
        double share = Stepped(F35BRig.FanShare(rig.Moves.Hover)), air = Math.Clamp(Stepped(AirOf(rig.Craft)), LeastChamber, 1.0);
        double health = DamagedEngines.ShareOf(rig.Part);
        if (share == rig.FanShare && air == rig.LiftAir && health == rig.Health) return;

        foreach (Rocket rocket in lift.Rockets)
        {
            foreach (RocketCore core in rocket.Cores)
            {
                bool nozzle = core.Parent is { Id: F35BRig.KeyPrefix + F35BRig.LiftNozzleKey };
                DamagedEngines.Throttle(core, health * air * (nozzle ? 1.0 : F35BRig.ChamberShare(share)));
            }
        }
        DamagedEngines.Refresh(rig.Craft);
        (rig.FanShare, rig.LiftAir, rig.Health) = (share, air, health);
    }

    private static void Breathe(Rig rig, EngineController cruise)
    {
        bool reheat = rig.Reheat ?? false;
        double lapse = Stepped(Breath(rig, reheat)), air = Stepped(AirOf(rig.Craft)), health = DamagedEngines.ShareOf(rig.Part);
        if (lapse == rig.Lapse && air == rig.CruiseAir && health == rig.CruiseHealth && reheat == rig.Burns) return;

        foreach (Rocket rocket in cruise.Rockets)
        {
            foreach (RocketCore core in rocket.Cores)
            {
                if (reheat != rig.Burns) Burn(core, reheat ? F35BRig.ReheatBurn : F35BRig.DryBurn);
                DamagedEngines.Throttle(core, Math.Max(LeastChamber, health * F35BRig.ChamberShare(lapse, air)));
            }
        }
        DamagedEngines.Refresh(rig.Craft);
        (rig.Lapse, rig.CruiseAir, rig.CruiseHealth, rig.Burns) = (lapse, air, health, reheat);
    }

    // KSA works a rocket's flow out from its gas, so the afterburner's appetite is another gas from the same fuel.
    private static void Burn(RocketCore core, string reaction)
    {
        if (core is not Combustor combustor) return;
        if (SubstanceLibrary.TryGetReaction(KeyHash.Make(reaction.AsSpan())) is not FixedReaction burnt)
        {
            throw new InvalidOperationException($"no reaction called {reaction}");
        }
        combustor.Reaction = burnt;
        combustor.Config.Lut = burnt.Lut;
    }

    private static double FuelKg(Rig rig)
    {
        if (rig.Fuel is null)
        {
            foreach (Tank tank in rig.Part.SubtreeModules.Get<Tank>())
            {
                if (tank.TemplateId == F35BRig.FuelTank) rig.Fuel = tank;
            }
        }
        return rig.Fuel is { } fuel ? fuel.ComputeSubstanceMass(rig.Craft.Parts.Moles.States) : double.PositiveInfinity;
    }

    // What the pilot of a real one is told, or would know. Each once.
    private static void Warn(Rig rig, double dt)
    {
        Vehicle craft = rig.Craft;
        if (rig.Moves.Airspeed is not { } speed || !(dt > 0.0)) return;

        double fuel = FuelKg(rig), sound = craft.PhysicsEnvironment.SpeedOfSound, health = DamagedEngines.ShareOf(rig.Part);
        bool burning = craft.IsSet(VehicleEngine.MainIgnite, clicked: false), wingBorne = burning && !rig.Moves.LiftLit;
        Once(ref rig.ToldDry, fuel <= F35BRig.ReserveKg, "Out of fuel: the engine is out. It still steers, so glide it down");
        Once(ref rig.ToldShotOut, health <= 0.0, "The engine is shot out. It still steers, so glide it down");
        Once(ref rig.ToldLow, fuel < F35BRig.LowFuelKg, $"Fuel low: {fuel:0} kg left");
        Once(ref rig.ToldThin, wingBorne && rig.CruiseAir < F35BRig.CeilingAir, "The air is too thin for the engine up here: the jet's ceiling is 15 km");
        Once(ref rig.ToldHeavy, rig.Sinking > 2.0 && health > 0.0, health < 1.0
                 ? $"The engine is hurt and down to {health:P0}: it cannot hold the jet up"
                 : "Too heavy to hover here: fly lower, burn fuel or drop something");
        Once(ref rig.ToldLimit, wingBorne && F35BRig.SpeedShare(speed, sound, craft.PhysicsEnvironment.AtmosphericDensity) < 0.95,
             $"Speed limit: Mach {F35BRig.MostMach:0.0} or {F35BRig.MostKnots:0} knots, so the engine eases off", warns: false);
        if (sound > 1.0 && rig.Dash.RunsOut(speed / sound, wingBorne && rig.Reheat == true, dt))
            Say(rig, "The real jet slows down now: this long in afterburner past Mach 1.2 overheats its tail", warns: true);

        void Once(ref bool told, bool now, string what, bool warns = true)
        {
            if (now && !told) Say(rig, what, warns);
            told |= now;
        }
    }

    /// <summary>
    /// Whether a store may leave: always, but from a bay, whose doors this opens if they are shut and keeps open
    /// while it is asked.
    /// </summary>
    public static bool ClearToRelease(Part store)
    {
        if (!TryStation(store, out string station, out Part? host)
            || !station.StartsWith(F35BRig.BayPrefix, StringComparison.Ordinal)
            || !Rigs.TryGetValue(host, out Rig? rig)) return true;

        bool left = station.EndsWith('L');
        rig.Moves.AskBay(left);
        return rig.Moves.BayOpen(left);
    }

    /// <summary>Whether a store hangs on a station with a rack of the airframe's own.</summary>
    public static bool OnItsRack(Part store) => TryStation(store, out _, out _);

    private static bool TryStation(Part store, out string station, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Part? host)
    {
        foreach (Part.Connector connector in store.Connectors)
        {
            if (connector.Connection?.OtherConnector(connector) is Part.Connector { Id: { } id } other
                && id.StartsWith(F35BRig.StationPrefix, StringComparison.Ordinal))
            {
                station = id;
                host = other.ConnectionPart.FullPart;
                return true;
            }
        }

        station = "";
        host = null;
        return false;
    }

    /// <summary>In the editor the bays stand open, or the stations inside them cannot be reached.</summary>
    public static void OpenInEditor(Part part)
    {
        if (Opened.TryGetValue(part, out _)) return;

        Opened.Add(part, part);
        foreach (Part sub in part.SubParts)
        {
            foreach (Door door in F35BRig.Doors)
            {
                if (door.Bay.Length == 0 || sub.Id != F35BRig.KeyPrefix + door.Key) continue;
                Place(sub, door.Hinge, Turned(door.Axis, door.Degrees(1.0, 0.0, 1.0)));
            }
        }
        part.UpdateBounds();
    }

    /// <summary>What a test asks for; null leaves a thing alone. False where the craft has no F-35B.</summary>
    public static bool Command(Vehicle craft, bool? gearDown, bool? hover, bool openBays, bool throttled)
    {
        if (On(craft) is not { } rig) return false;
        if (throttled) rig.Throttle = Throttling.Players;
        if (gearDown is { } down) SetGear(rig, down);
        if (hover is { } up) SetHover(rig, up);
        if (openBays)
        {
            rig.Moves.AskBay(left: true);
            rig.Moves.AskBay(left: false);
        }
        return true;
    }

    private static Rig? On(Vehicle craft)
    {
        foreach (Rig rig in Rigs.Values)
        {
            if (ReferenceEquals(rig.Craft, craft)) return rig;
        }
        return null;
    }

    /// <summary>What V has under way on the craft being flown, or null.</summary>
    public static SwitchReadout? Switching(Vehicle craft)
        => On(craft) is { } rig ? SwitchReadout.For(rig.Moves) : null;

    private static void Introduce(Rig rig)
    {
        if (rig.Introduced) return;
        rig.Introduced = true;
        string flying = $"F-35B: {Named(InputAction.Left)} and {Named(InputAction.Right)} turn it, {Named(InputAction.RollLeft)} and {Named(InputAction.RollRight)} bank it, "
                        + $"{Named(InputAction.Backward)} pulls up and Shift with it pulls hardest";
        string switches = $"{Named(InputAction.MainEngineStartup)} starts the engine and {Named(InputAction.MainEngineShutdown)} stops it, "
                          + $"V switches between hover and forward flight, G works the gear, {Named(InputAction.ToggleStabilization)} its flight path hold";
        TimedAlert.Create(flying, Color.White, 9.0);
        TimedAlert.Create(switches, Color.White, 9.0);
        if (rig.Moves.HoverCommanded) TimedAlert.Create($"In the hover: {HoverKeys()}", Color.White, 9.0);
        Log.Info($"{flying}. {switches}. In the hover: {HoverKeys()}");
    }

    private static string HoverKeys()
        => $"{Named(InputAction.Backward)} climbs and {Named(InputAction.Forward)} sinks, {Named(InputAction.MainEngineThrottleUp)} and "
           + $"{Named(InputAction.MainEngineThrottleDown)} lean it forward and back, and let go it stays where it is";

    // What the player's keyboard prints on the key. KSA binds keys by where they sit and names them as on a US one.
    private static string Named(InputAction action)
    {
        BindingValue bound = Input.ValueOf(action);
        string? printed = bound.Kind == BindingValueKind.Key ? Glfw.GetKeyName(bound.Key.Key, 0) : null;
        return string.IsNullOrEmpty(printed) ? Input.GetAssignmentString(action) : printed.ToUpperInvariant();
    }

    private static void SetGear(Rig rig, bool down)
    {
        if (rig.Moves.GearDownCommanded == down) return;
        if (!down && KsaWorld.RestsOnSurface(rig.Craft))
        {
            Say(rig, "The gear stays down while the jet stands on it", warns: true, 3.0);
            return;
        }
        rig.Moves.GearDownCommanded = down;
        Log.Info($"F-35B on {rig.Craft.Id}: gear {(down ? "down" : "up")}");
    }

    private static void SetHover(Rig rig, bool hover)
    {
        if (rig.Moves.HoverCommanded == hover) return;
        rig.Moves.HoverCommanded = hover;
        rig.Throttle = hover ? Throttling.Slowing : Throttling.HandingOver;
        Log.Info($"F-35B on {rig.Craft.Id}: converting to {(hover ? "hover" : "forward flight")}");
    }

    private static Rig RigFor(Part part, Vehicle craft)
    {
        if (Rigs.TryGetValue(part, out Rig? rig)) return rig;

        rig = new Rig { Part = part, Craft = craft };
        Dictionary<string, Part> bodies = [];
        foreach (Part sub in part.SubParts)
        {
            if (sub.Id is { } id && id.StartsWith(F35BRig.KeyPrefix, StringComparison.Ordinal)) bodies[id[F35BRig.KeyPrefix.Length..]] = sub;
        }

        for (int i = 0; i < rig.Surfaces.Length; i++) rig.Surfaces[i] = bodies.GetValueOrDefault(F35BRig.Surfaces[i].Key);
        for (int i = 0; i < rig.Doors.Length; i++) rig.Doors[i] = bodies.GetValueOrDefault(F35BRig.Doors[i].Key);
        for (int i = 0; i < rig.Gear.Length; i++) rig.Gear[i] = bodies.GetValueOrDefault(F35BRig.Gear[i].Key);
        for (int i = 0; i < rig.Nozzle.Length; i++) rig.Nozzle[i] = bodies.GetValueOrDefault(F35BRig.Nozzle[i].Key);
        for (int i = 0; i < RotorKeys.Length; i++)
        {
            rig.Rotors[i] = bodies.GetValueOrDefault(RotorKeys[i]);
            rig.RotorsAt[i] = rig.Rotors[i]?.PositionParentAsmb ?? Vec.Zero;
        }
        rig.Helm = bodies.GetValueOrDefault(F35BRig.HelmKey);
        rig.LiftNozzle = bodies.GetValueOrDefault(F35BRig.LiftNozzleKey);

        // A save keeps which engines were lit and nothing else of this.
        if (Lit(craft, part, F35BRig.LiftEngine) && !Lit(craft, part, F35BRig.CruiseEngine)) rig.Moves.StartHovering();

        SteadyTheJets(craft, part);
        Rigs[part] = rig;
        Log.Info($"F-35B on {craft.Id}: {bodies.Count} bodies found{(rig.Helm is null ? ", no helm" : "")}"
                 + $"{(rig.LiftNozzle is null ? ", no lift nozzle" : "")}{(rig.Moves.HoverCommanded ? ", loaded hovering" : "")}");
        return rig;
    }

    private static void SteadyTheJets(Vehicle craft, Part part)
    {
        foreach (ThrusterController jet in craft.Parts.Modules.Get<ThrusterController>())
        {
            if (!ReferenceEquals(jet.Parent?.FullPart, part.FullPart)) continue;

            foreach (Rocket rocket in jet.Rockets) rocket.MinimumPulseTime = FinestPulse;
            jet.MinimumPulseTime = FinestPulse;
        }
    }

    private static bool Lit(Vehicle craft, Part part, string group)
    {
        foreach (EngineController engine in craft.Parts.Modules.Get<EngineController>())
        {
            if (engine.IsActive && engine.TemplateId == group && ReferenceEquals(engine.Parent?.FullPart, part.FullPart)) return true;
        }
        return false;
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
        F35BActuators m = rig.Moves;

        for (int i = 0; i < rig.Doors.Length; i++)
        {
            if (rig.Doors[i] is { } body) Place(body, F35BRig.Doors[i].Hinge, DoorTurn(m, i));
        }
        for (int i = 0; i < rig.Surfaces.Length; i++)
        {
            if (rig.Surfaces[i] is not { } body) continue;
            HingedSurface s = F35BRig.Surfaces[i];
            doubleQuat turn = s.Rotation(m.SurfaceDegrees(i));
            Place(body, s.Hinge, DoorOf[i] >= 0 ? turn * DoorTurn(m, DoorOf[i]) : turn);
        }
        for (int i = 0; i < rig.Gear.Length; i++)
        {
            if (rig.Gear[i] is { } body) Place(body, F35BRig.Gear[i].At(F35BRig.GearLegs(m.GearDown)));
        }
        for (int i = 0; i < rig.Nozzle.Length; i++)
        {
            if (rig.Nozzle[i] is { } body) Place(body, F35BRig.Nozzle[i].At(m.Hover));
        }
        for (int i = 0; i < rig.Rotors.Length; i++)
        {
            if (rig.Rotors[i] is { } body)
                Place(body, rig.RotorsAt[i], doubleQuat.CreateFromAxisAngle(new double3(1, 0, 0), i == 0 ? m.FanTurnRadians : -m.FanTurnRadians));
        }

        // KSA reads an engine's push off the subpart it is on, so the thrust turns with the drawn nozzle.
        if (rig.LiftNozzle is { } thrust) Place(thrust, F35BRig.LiftNozzleAt(m.Hover));
    }

    private static doubleQuat DoorTurn(F35BActuators m, int door)
    {
        Door d = F35BRig.Doors[door];
        return Turned(d.Axis, d.Degrees(m.GearDown, m.Hover, m.Bay(d.Left)));
    }

    private static doubleQuat Turned(double3 axis, double degrees) => doubleQuat.CreateFromAxisAngle(axis, degrees * Math.PI / 180.0);

    private static void Place(Part body, (double3 Position, doubleQuat Rotation) at) => Place(body, at.Position, at.Rotation);

    private static void Place(Part body, double3 position, doubleQuat rotation)
    {
        body.PositionParentAsmb = position;
        body.PositionParentAsmbSafe = position;
        body.Asmb2ParentAsmb = rotation;
        body.Asmb2ParentAsmbSafe = rotation;
        body.ResetCachedPosMatrixValues();
    }

    private static void MovePads(Rig rig, bool outside)
    {
        foreach (ColliderModule collider in rig.Part.SubtreeModules.Get<ColliderModule>())
        {
            if (!Pads.Contains(collider.TemplateId)) continue;
            if (!rig.PadsAt.TryGetValue(collider, out double3 at)) rig.PadsAt[collider] = at = collider.PositionPartAsmb;
            collider.PositionPartAsmb = outside ? at : new double3(PadStowedHeight, at.Y, at.Z * 0.3);
            collider.NeedsColliderUpdate = true;
        }
        // KSA's aerodynamics keep the pads where they were until asked: 1 m2 of drag with the gear up.
        rig.Craft.Parts.MarkDerivedDirty(DerivedData.AeroMesh);
        rig.PadsOut = outside;
        Log.Info($"F-35B on {rig.Craft.Id}: tyre pads {(outside ? "out" : "stowed")}");
    }

    // KSA steers along the control part's +X, which on the airframe is up. Left alone where the player chose a
    // docking port, or another part, to fly from.
    private static void TakeTheHelm(Rig rig)
    {
        if (rig.Helm is not { } helm) return;

        Vehicle craft = rig.Craft;
        Place(helm, helm.PositionParentAsmb, F35BRig.HelmRotation);
        if (craft.ControlConnector is not null || ReferenceEquals(craft.ControlPart, helm)) return;
        if (craft.ControlPart is not null && !ReferenceEquals(craft.ControlPart, rig.Part)) return;

        craft.SetControlPart(helm);
        if (ReferenceEquals(craft.ControlPart, helm)) Log.Info($"F-35B on {craft.Id}: flying from the cockpit, nose forward");
        else if (!_complained)
        {
            Log.Warn($"F-35B on {craft.Id}: KSA would not take the cockpit as the control point; it steers as if up were forward");
            _complained = true;
        }
    }
}
