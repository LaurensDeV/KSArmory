using Brutal.Numerics;

namespace KSArmory;

/// <summary>How a round is told where to go.</summary>
public enum GuidanceMode
{
    /// <summary>
    /// The round finds the target itself, within a gimbal limit about its own flight path.
    /// Losing the target inside that cone stops it steering.
    /// </summary>
    Seeker,

    /// <summary>
    /// The round homes on a radar emission rather than on the airframe carrying it. Inside its
    /// gimbal limit it steers exactly like a <see cref="Seeker"/> — what differs is what it can
    /// see at all: a contact that is not radiating is not a target, however large or close.
    ///
    /// <para>So the counter is to stop transmitting, and the round answers that the way the real
    /// weapon does: it carries on to where the emission last came from. Shutting a set down
    /// therefore saves it only if it also <em>moves</em>, which is the whole tactical shape of
    /// the thing and the reason this is a guidance mode rather than a filter on target
    /// selection.</para>
    /// </summary>
    AntiRadiation,

    /// <summary>
    /// The round homes on the launcher's own transmission reflected off the target. It carries a
    /// receiver and no transmitter, so it steers only while the set that fired it is illuminating:
    /// transmitting, with the target inside its volume and its track not gone to chaff.
    ///
    /// <para>Losing the illumination stops it steering and leaves the fuse armed, and it steers
    /// again the moment the light comes back — which is what separates this from losing a target.
    /// So the counter is to break the illuminator's track rather than the round's, and a launcher
    /// that shuts down, turns away or dies disarms every round already in the air.</para>
    /// </summary>
    SemiActive,

    /// <summary>
    /// The round homes on a laser spot carrying its own code, made by any craft's designator —
    /// its launcher's, another aircraft's pod, or a mast on the ground. The code is the
    /// installation's (<see cref="SystemConfig.LaserCode"/>), and the spot is looked for every
    /// step, so a mark that moves is followed and one that goes out leaves the round coasting
    /// until it comes back.
    ///
    /// <para>What it needs is therefore nobody in particular: it is the one homing mode whose
    /// launcher can turn away and go silent the moment the round is off the rail, as long as
    /// somebody is still lasing.</para>
    /// </summary>
    LaserHoming,

    /// <summary>
    /// The launcher tracks the target and uplinks steering commands — the round carries no
    /// seeker. It therefore cannot be blinded by a hard-manoeuvring target, and its gimbal
    /// limit is irrelevant; what breaks the engagement is the *launcher* losing the track.
    /// This is how the 57E6 and most short-range point-defence rounds actually work.
    /// </summary>
    CommandLink,

    /// <summary>
    /// The round is told where the point is when it leaves, and flies to it on its own reckoning.
    /// A guided tail kit on a free-fall bomb — the B61-12's is the worked example.
    ///
    /// <para><b>It steers but does not seek.</b> There is no seeker to blind, no emission to shut
    /// down and no uplink to break, so nothing that defeats the other three modes touches it. What
    /// it cannot do is follow anything: it flies at where the point was when it was designated, so
    /// a target that moves is a target it misses. That is the whole trade, and it is why this is a
    /// mode rather than a flag on <see cref="None"/>.</para>
    ///
    /// <para>It carries no motor, so it is a <see cref="Slug"/> like any other falling store and
    /// its authority is whatever <see cref="MunitionProfile.MaxLateralG"/> and the air under
    /// <see cref="MunitionProfile.LateralGPerKpa"/> allow — a few g of fin authority, not a missile's thirty-five. It corrects a ballistic fall; it does not extend
    /// one, and it cannot reach a point the fall was never going to pass near.</para>
    ///
    /// <para><see cref="BombSight"/> deliberately knows nothing about this: it flies an
    /// undesignated round, so the pipper answers "where this lands if you designate nothing"
    /// rather than predicting the guided path.</para>
    /// </summary>
    Inertial,

    /// <summary>
    /// The round does not steer at all — a bomb, or an unguided rocket. It leaves the tube and
    /// follows its ballistics from there, so there is nothing to lose lock on and no gimbal limit
    /// to release it outside of.
    /// </summary>
    None,
}

/// <summary>
/// What a <see cref="GuidanceMode.Seeker"/> round sees its target with, which is what decides the
/// decoy that can take it away: a flare only fools a heat seeker, chaff only a radar.
/// </summary>
public enum SeekerBand
{
    Radar,
    Infrared,

    /// <summary>A seeker no decoy fools — an imaging head, or one steering on a coordinate.</summary>
    None,
}

/// <summary>
/// Everything that makes one round behave differently from another: how it burns, how it
/// steers, how far it can see, and what it does when it gets there.
///
/// <para>A second missile type is a second instance of this — no new class, no branch in
/// <see cref="Interceptor"/>. <see cref="Interceptor"/> is the flight model; this is the round
/// flying it.</para>
///
/// <para>Fields rather than properties, and mutable, because the panel edits them live by
/// reference while an engagement is in progress. That is how the tuning sliders work.</para>
/// </summary>
public sealed class MunitionProfile
{
    /// <summary>
    /// No round at all — what a weapons system holds before it knows what it fires.
    ///
    /// <para>Zero reach and zero charge rather than the first registered round's, so an
    /// unadopted system reads as unarmed instead of as carrying somebody else's missile.</para>
    /// </summary>
    public static readonly MunitionProfile None = new()
    {
        Name = "",
        DisplayName = "no round",
        MaxRange = 0f,
        ChargeKg = 0f,
    };

    /// <summary>Registry key. Referenced by <see cref="LauncherProfile.Munition"/>.</summary>
    public required string Name { get; init; }

    /// <summary>Shown in the panel.</summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// Subpart marker for this round's body mesh, matched against the launcher's subpart Ids.
    /// Null means the round has no model and draws as a streak only.
    /// </summary>
    public string? BodyMarker { get; init; }

    /// <summary>
    /// The <c>&lt;SubPart&gt;</c> template a gun round is drawn as: every shell in the air is an
    /// instance of its model, so the launcher declares no subpart for any of them and there is no
    /// limit on how many are seen. Null draws a gun round as a streak only. Not for a round from a
    /// tube, which is found by <see cref="BodyMarker"/>.
    /// </summary>
    public string? BodyModel { get; init; }

    /// <summary>
    /// The KSA explosion the warhead goes off as, by <c>ModLibrary</c> Id, in place of the one its charge
    /// picks (<see cref="WarheadExplosion.PresetFor"/>). Only the look: the blast, its reach and a nuclear
    /// charge's cloud and flash are the charge's whatever is named here.
    /// </summary>
    public string? BurstEffect { get; init; }

    /// <summary>The particle emitter at the nozzle while the motor burns, by <c>ModLibrary</c> Id. Null is KSArmory's.</summary>
    public string? PlumeEffect { get; init; }

    /// <summary>The motor's sound while it burns, by <c>ModLibrary</c> Id. Null is KSArmory's.</summary>
    public string? MotorSoundId { get; init; }

    /// <summary>How wide the motor's smoke trail is, against KSArmory's own; zero is a smokeless motor.</summary>
    public float MotorSmokeWidth { get; init; } = 1f;

    /// <summary>
    /// Subpart marker for this round's fins, matched the same way as <see cref="BodyMarker"/>: hinged blades where
    /// <see cref="FinsPerRound"/> counts them, otherwise one set, folded where <see cref="FoldingFins"/> is given.
    /// </summary>
    public string? FinMarker { get; init; }

    /// <summary>
    /// Length of the round's body mesh (m). The mesh is modelled about its centre, so a round placed
    /// at a tube mouth sits half out of it. This is what lets the mod seat it properly instead.
    /// </summary>
    public float BodyLength = 3.10f;

    /// <summary>
    /// One gun round in this many carries a tracer, as a belt is loaded; zero for none. The rest are
    /// drawn as a faint grey streak of their own width, with no glow.
    /// </summary>
    public int TracerEvery;

    /// <summary>How long a tracer burns (s). After it the round is drawn like any other.</summary>
    public float TracerBurnSeconds = 3f;

    /// <summary>A tracer's colour, linear RGB; null is the burning compound's orange.</summary>
    public double3? TracerColour { get; init; }

    /// <summary>How wide a tracer burns (m).</summary>
    public float TracerWidthMetres { get; init; } = (float)TracerLook.GlowWidthMetres;

    /// <summary>A tracer's streak (m) whatever the speed and the exposure; zero is the eye's own blend.</summary>
    public float TracerLengthMetres { get; init; }

    /// <summary>
    /// Blade travel at full steering demand, in degrees. Zero — the default — leaves the fins
    /// rigid, so a round that has never been rigged for it is unaffected.
    ///
    /// <para>Deliberately larger than life. A real tail kit deflects a few degrees, which on a
    /// 0.3 m blade is millimetres of tip travel and invisible at any distance anyone watches a
    /// bomb from. This is the number that decides whether the fins read as working, and it drives
    /// nothing but what is drawn.</para>
    /// </summary>
    public float FinDeflectionDeg;

    /// <summary>
    /// Where the blades hinge, as a station along the body from its centre (m). Geometry: the
    /// blade meshes are exported recentred on this, so the two have to agree.
    /// </summary>
    public float FinHingeStation;

    /// <summary>
    /// How many blades one round carries. Zero means the fin subparts are a single set per round.
    /// </summary>
    public int FinsPerRound;

    /// <summary>
    /// Fins that swing open as the round leaves its tube. <see cref="FinMarker"/>'s set is then the same fins
    /// folded, drawn only on a round still in its tube.
    /// </summary>
    public FoldingFin[] FoldingFins { get; init; } = [];

    /// <summary>Speed the round leaves the rail at, relative to the platform (m/s).</summary>
    public float LaunchSpeed = 45f;

    /// <summary>Seconds of powered flight after launch, in the first stage.</summary>
    public float BoostSeconds = 2.4f;

    /// <summary>Axial acceleration during that stage (m/s^2).</summary>
    public float BoostAccel = 520f;

    /// <summary>
    /// Stages after the first, burned in order.
    /// </summary>
    ///
    /// <remarks>
    /// Two powered stages averaged into one get the burnout speed roughly right and the trajectory
    /// wrong. The 57E6's second stage carries no motor, so it is one burn and a coast.
    /// </remarks>
    public BoostStage[] Stages = [];

    /// <summary>Total seconds of powered flight, across every stage.</summary>
    public float TotalBoostSeconds
    {
        get
        {
            float total = BoostSeconds;
            for (int i = 0; i < Stages.Length; i++) total += Stages[i].Seconds;
            return total;
        }
    }

    /// <summary>
    /// Axial acceleration at <paramref name="age"/> seconds after launch, zero once burnt out.
    /// </summary>
    public float BoostAccelAt(double age)
    {
        if (age <= BoostSeconds) return age < 0.0 ? 0f : BoostAccel;

        double from = BoostSeconds;
        for (int i = 0; i < Stages.Length; i++)
        {
            from += Stages[i].Seconds;
            if (age <= from) return Stages[i].Accel;
        }

        return 0f;
    }

    /// <summary>
    /// Round self-destructs this long after launch. For a round the ground stops, only time on a path that is
    /// not certain to end on the ground counts: see <see cref="RoundReach"/>.
    /// </summary>
    public float MaxFlightSeconds = 30f;

    /// <summary>
    /// Longest simulation step this round can be integrated across at full fidelity, in seconds.
    /// </summary>
    ///
    /// <remarks>
    /// Per round, because what a long step drops is the curvature, about half the lateral
    /// acceleration times the step squared: a 35 g round at 0.32 s loses roughly its own fuse radius.
    /// The world is slowed to keep this step, so too small holds timewarp down for a whole flight.
    ///
    /// A ballistic coast is not exempt: gravity is a frame-level argument to <see cref="Slug"/>, so
    /// a coarse frame costs 4.2 m downrange per millisecond on the 3,459 km deorbit
    /// (<c>ProbeGapTests</c>, <c>docs/MIRV-NEXT.md</c> item 2).
    /// </remarks>
    public float MaxFaithfulStepSeconds = (float)Interceptor.MaxFaithfulStep;

    /// <summary>
    /// The step this round would <em>prefer</em> the world ran at, in seconds. Zero takes
    /// <see cref="MaxFaithfulStepSeconds"/>.
    ///
    /// <para><b>Distinct from that field on purpose, because the two do opposite things.</b>
    /// <c>MaxFaithfulStepSeconds</c> bounds an integration clamp that <em>discards</em> time, so
    /// tightening it makes the round fall behind the world — measured at fifty kilometres. This one
    /// reaches <c>WeaponSystems.WarpTargetStep</c> and slows the world instead, which is the only
    /// one of the two that buys accuracy.</para>
    ///
    /// <para>What it buys, for a round that coasts: the gap between a round and the prediction
    /// aiming it grows at about <b>86 m per millisecond of frame</b>, because the samples it is
    /// differenced against carry the planet's own ecliptic motion. A ballistic coast at eight times
    /// runs 194 ms frames; asking for less is asking the world to run slower while the round
    /// falls.</para>
    /// </summary>
    public float PreferredStepSeconds;

    /// <summary>The step this round would rather the world ran at, resolved against the default.</summary>
    public double PreferredStep => PreferredStepSeconds > 0.0f ? PreferredStepSeconds : MaxFaithfulStepSeconds;

    /// <summary>
    /// How finely this round integrates its own flight, in seconds. Zero takes
    /// <see cref="Interceptor.SubStep"/>.
    ///
    /// <para><b>It buys accuracy linearly and costs work linearly</b>, which is why it is per round
    /// rather than one constant. Measured with the first-order step (symplectic Euler), the impact moves
    /// <b>30.6 m per millisecond</b> of step on a shallow arrival — 145.3 / 68.8 / 22.9 / 7.6 m at
    /// 5.00 / 2.50 / 1.00 / 0.50 ms against a quarter-millisecond reference. Nine tenths of that is
    /// a genuinely different trajectory rather than an arrival-time error.</para>
    ///
    /// <para>A warhead is worth spending it on and a cannon shell is not. Six warheads at a
    /// millisecond is about 300 sub-steps a frame; a 150-shell burst at the same step is 7,500, and
    /// that cost has never been measured. So the default stays where the shipped rounds already
    /// fly and only a round that needs the precision asks for more.</para>
    ///
    /// <para><b>The count scales with it so the faithful step does not move</b>
    /// (<see cref="MaxSubSteps"/>): a finer step with the same cap would shorten
    /// <see cref="MaxFaithfulStepSeconds"/> and hold the whole world's timewarp down with it.</para>
    /// </summary>
    public float SubStepSeconds;

    /// <summary>This round's integration step, resolved against the shared default.</summary>
    public double SubStep => SubStepSeconds > 0.0f ? SubStepSeconds : Interceptor.SubStep;

    /// <summary>
    /// This round integrating at a stated sub-step. What <see cref="IcbmConfig.WarheadSubStepMs"/> flies; a copy
    /// rather than an edit, because the registered profile is shared by every rocket in the world.
    /// </summary>
    public MunitionProfile AtSubStep(double seconds)
    {
        MunitionProfile stepped = Copy();
        stepped.SubStepSeconds = (float)seconds;
        return stepped;
    }

    /// <summary>
    /// How many sub-steps one frame may be cut into for this round, chosen so that
    /// <c>SubStep * MaxSubSteps</c> still spans <see cref="MaxFaithfulStepSeconds"/>.
    /// </summary>
    public int MaxSubSteps =>
        Math.Max(Interceptor.MaxSubSteps, (int)Math.Ceiling(MaxFaithfulStepSeconds / SubStep));

    /// <summary>
    /// How far this round can usefully be sent, in metres.
    ///
    /// <para>On the round rather than on the set that finds the target or the launcher that throws
    /// it: reach is a property of what is flying. On <see cref="SensorProfile"/> it would have a
    /// gun-only mount describing its cannon's reach as its radar's, and the CIWS carrying the same
    /// number in two files. Detection range is still the sensor's and is a different question: a
    /// set that sees 36 km feeding a round that flies 20 is the normal case.</para>
    /// </summary>
    public float MinRange;

    /// <inheritdoc cref="MinRange"/>
    public float MaxRange = 20000f;

    /// <summary>Proportional-navigation constant. 3-5 is the classic range.</summary>
    public float NavConstant = 4f;

    /// <summary>Lateral acceleration limit (g): what the airframe stands, whatever the air could give.</summary>
    public float MaxLateralG = 35f;

    /// <summary>
    /// Lateral g the airframe holds per kPa of dynamic pressure: its maximum normal-force coefficient
    /// times its reference area, over its weight. Zero sets no air limit, so only
    /// <see cref="MaxLateralG"/> binds, in vacuum too.
    /// </summary>
    public float LateralGPerKpa;

    /// <summary>
    /// How long the body takes to come to a commanded turn (s), a first-order lag. Zero turns at once,
    /// which leaves proportional navigation perfect against any manoeuvre.
    /// </summary>
    public float AirframeLagSeconds;

    /// <summary>
    /// The angle of attack at which the body reaches what <see cref="LateralGPerKpa"/> gives (deg).
    /// A turn then costs its pull times the tangent of the angle holding it; zero costs nothing.
    /// </summary>
    public float MaxAngleOfAttackDeg;

    /// <summary>
    /// How the round is steered. <see cref="GuidanceMode.CommandLink"/> ignores
    /// <see cref="SeekerFovDeg"/> entirely.
    /// </summary>
    public GuidanceMode Guidance = GuidanceMode.CommandLink;

    /// <summary>
    /// Whether this round is steered <em>by</em> its launcher rather than by anything it carries.
    ///
    /// <para>Which is what decides whether it survives losing that launcher. A seeker head and an
    /// anti-radiation seeker are both aboard the round, so a destroyed shooter costs them nothing —
    /// an anti-radiation round is already built to outlive the emission it was fired at, and the
    /// remembered bearing rides on the round. A command-link round carries no seeker at all, so
    /// there is nothing left to steer it and it coasts.</para>
    ///
    /// <para>An unguided round never steered, and answers false: it is not losing anything.</para>
    /// </summary>
    public bool NeedsUplink => Guidance == GuidanceMode.CommandLink;

    /// <summary>
    /// What this round changes to on the way in, or null for one that flies on <see cref="Guidance"/>
    /// the whole way.
    /// </summary>
    public TerminalPhase? Terminal;

    /// <summary>
    /// Whether a round flying on this mode holds its target on light somebody else makes, and so
    /// stops steering while that light is off.
    ///
    /// <para>Asked by the round and by whatever states the light, so the two cannot disagree about
    /// which modes need one.</para>
    /// </summary>
    public static bool NeedsIllumination(GuidanceMode guidance)
        => guidance is GuidanceMode.SemiActive or GuidanceMode.LaserHoming;

    /// <summary>
    /// What the round is flying on: <see cref="Guidance"/>, or <see cref="Terminal"/>'s mode once it
    /// has handed over. Asked by everything that reads a round <em>in flight</em>, since the shared
    /// profile only ever describes the mode it left the tube on.
    /// </summary>
    public GuidanceMode GuidanceAt(bool terminal)
        => terminal && Terminal is { } phase ? phase.Guidance : Guidance;

    /// <summary>Seeker gimbal limit, half-angle off the round's velocity vector (degrees).</summary>
    public float SeekerFovDeg = 55f;

    /// <summary>
    /// What the seeker sees with. Read for <see cref="GuidanceMode.Seeker"/> and
    /// <see cref="GuidanceMode.SemiActive"/>, which both hold the target on a receiver aboard the
    /// round: a command-link round has no seeker to fool and an anti-radiation one homes on an
    /// emission, which neither decoy makes.
    /// </summary>
    public SeekerBand Band = SeekerBand.Radar;

    /// <summary>
    /// How much of a decoy's chance of taking the seeker this round refuses, 0 to 1. Zero is a seeker
    /// that follows whatever is brightest; one is a seeker no decoy takes.
    /// </summary>
    public float CountermeasureResistance;

    /// <summary>Whether a seeker a decoy took goes back to the target once the decoy is spent, or flies on blind.</summary>
    public bool ReacquiresAfterDecoy = true;

    /// <summary>
    /// How far a return's closing speed may sit from the target's and still be seen, in m/s; zero is no gate.
    ///
    /// <para>A Doppler seeker tracks a closing speed, and chaff stops dead in the air, so chaff only
    /// falls inside the gate when the target is beaming — flying square to the line of sight, where
    /// its own closing speed is the air's too. That is the whole of why chaff against a pulse-Doppler
    /// missile is a manoeuvre and not a button.</para>
    /// </summary>
    public float DopplerGateMps;

    /// <summary>Whether a decoy can take this round's seeker at all.</summary>
    public bool Seducible => SeducibleAs(Guidance);

    /// <summary>
    /// The same question for a round flying on <paramref name="guidance"/>, which is not always the
    /// mode it was fired on: a datalinked round has no seeker to fool until it hands over to one.
    /// </summary>
    public bool SeducibleAs(GuidanceMode guidance)
        => guidance is (GuidanceMode.Seeker or GuidanceMode.SemiActive) && Band != SeekerBand.None;

    /// <summary>
    /// Seconds after launch during which the round does not steer at all.
    ///
    /// <para>Separation. A round that starts guiding on its first sub-step turns immediately, and
    /// for a rail bolted to the side of a craft that means turning into the craft. Coasting clear
    /// first is also what makes the turn onto the target read as an arc rather than a kink at the
    /// muzzle.</para>
    /// </summary>
    public float SeparationSeconds;

    /// <summary>
    /// Fraction of local gravity the autopilot compensates for. Not read by
    /// <see cref="GuidanceMode.Inertial"/>, which steers the fall it predicts — see
    /// <see cref="TailKit"/>.
    /// </summary>
    public float GravityCompensation = 1f;

    /// <summary>
    /// Medium density ratio at which this round is neutrally buoyant, in the same units as
    /// <see cref="DragK"/> is scaled by — multiples of Earth's sea-level air,
    /// <see cref="Medium.ReferenceDensityKgPerM3"/>. Zero disables buoyancy.
    ///
    /// <para>A torpedo sits near 840, the density of water, so it neither sinks nor rises once
    /// submerged while still falling normally through air. Gravity is scaled by
    /// <c>1 - medium / this</c>, so a round denser than its medium still sinks and a lighter one
    /// rises.</para>
    /// </summary>
    public float NeutralDensityRatio;

    /// <summary>
    /// The round's mass in flight (kg): with <see cref="CalibreMm"/> and <see cref="DragCoefficient"/>,
    /// what its drag is computed from.
    ///
    /// <para><b>The rule, wherever a round can follow it.</b> A drag constant typed by hand is a number
    /// nothing checks, and can be forty times out with nothing looking wrong. Mass, calibre and a
    /// coefficient for the shape are facts that can be looked up, and the coefficient of anything shaped
    /// like a shell sits near 0.3. All three or none; with none, <see cref="DragK"/> stands.</para>
    /// </summary>
    public float MassKg;

    /// <summary>Frontal diameter (mm).</summary>
    public float CalibreMm;

    /// <summary>Drag coefficient for the round's shape, against its frontal area: about 0.3 for a supersonic shell.</summary>
    public float DragCoefficient;

    /// <summary>
    /// Quadratic drag by hand, k in <c>a = -k*|v|*v</c> in reference air — for a round no constant
    /// coefficient describes, or whose flown calibration rests on its value. Ignored when
    /// <see cref="MassKg"/>, <see cref="CalibreMm"/> and <see cref="DragCoefficient"/> are all given.
    ///
    /// <para>Scaled at runtime by the density where the round is, so one profile is correct on the
    /// pad, climbing out and in orbit. Zero disables drag outright.</para>
    /// </summary>
    public float DragK = 3.0e-5f;

    /// <summary>Whether the drag comes from mass, calibre and coefficient rather than from <see cref="DragK"/>.</summary>
    public bool DragFromShape => MassKg > 0f && CalibreMm > 0f && DragCoefficient > 0f;

    /// <summary>The drag constant the round is flown with, k in <c>a = -k*|v|*v</c> in reference air.</summary>
    public double AppliedDragK => DragFromShape ? Medium.DragK(MassKg, CalibreMm, DragCoefficient) : DragK;

    /// <summary>The same round as a profile of its own, which edits to this one do not reach.</summary>
    internal MunitionProfile Copy() => (MunitionProfile)MemberwiseClone();

    /// <summary>Proximity fuse trigger radius (m).</summary>
    public float FuseRadius = 15f;

    /// <summary>
    /// Burst at a set time of flight rather than only on proximity — flak.
    ///
    /// <para>The time is not here: it belongs to the shot, not to the munition, because it is the
    /// flight time to where the target is going and that differs every trigger pull. The gun sets
    /// it from the same lead solution it aimed with.</para>
    ///
    /// <para>The proximity fuse still runs. A shell that meets something on the way should not
    /// sail through it waiting for a clock.</para>
    /// </summary>
    public bool TimedFuse;

    /// <summary>
    /// The proximity fuse stays safe for this long after launch. A shell still strikes anything it
    /// touches before then, as it strikes the ground; only the fuse's reach waits.
    /// </summary>
    public float FuseArmSeconds = 0.6f;

    /// <summary>
    /// Explosive charge (kg). <b>This is the warhead</b> — the radii below are read off it.
    ///
    /// <para>One figure rather than three, because three independent radii can describe a warhead
    /// whose lethal radius exceeds its blast radius, and because a round's reach is not a free
    /// choice: it follows from what it carries. <see cref="Warhead"/> has the scaling.</para>
    /// </summary>
    public float ChargeKg = 20f;

    /// <summary>
    /// The largest charge this warhead can be set to (kg), or zero for no limit of its own. A
    /// dial-a-yield bomb has a top setting, and tuning past it makes it a different weapon.
    /// </summary>
    public float MaxChargeKg;

    /// <summary>
    /// How many fragments the warhead throws, zero for one that throws none. Fragments are what kill
    /// past a few metres; the blast alone breaks a part only close in (<see cref="Fragmentation"/>).
    /// </summary>
    public int FragmentCount;

    /// <summary>One fragment's mass (g).</summary>
    public float FragmentMassGrams = 5f;

    /// <summary>How fast a fragment leaves the warhead, in the warhead's own frame (m/s).</summary>
    public float FragmentSpeed = 1800f;

    /// <summary>The middle of the fragment band, in degrees from the nose: 90 is straight out of the side.</summary>
    public float SprayAngleDeg = 90f;

    /// <summary>Half the band's width either side of <see cref="SprayAngleDeg"/> (degrees).</summary>
    public float SprayHalfWidthDeg = 10f;

    /// <summary>
    /// The chance the round itself lights a part holding propellant when it strikes it
    /// (<see cref="PartFire"/>): about 0.35 for an incendiary filling, zero for a dart.
    /// </summary>
    public float IgnitionChance;

    /// <summary>The chance each of its fragments lights such a part: about 0.08 for a warhead's steel.</summary>
    public float FragmentIgnitionChance;

    /// <summary>
    /// Whether the ground stops this round, and so whether it ends by landing
    /// (<see cref="RoundReach"/>). A missile meets the ground through <see cref="Interceptor.Ground"/>
    /// whatever this says.
    ///
    /// <para>It costs a terrain sample per round per frame, which is why it is opt-in: a CIWS burst is
    /// 150 shells in the air, so a 20 mm shell passes through a hill.</para>
    /// </summary>
    public bool HitsTerrain;

    /// <summary>
    /// Height above the ground at which the fuse fires on the way down (m): a radar or barometric
    /// fuse, which is what makes an air burst. Zero bursts on contact. Needs <see cref="HitsTerrain"/>,
    /// since the ground under the round is what it is measured against, and waits for
    /// <see cref="FuseArmSeconds"/>; a store released below it bursts on the ground instead.
    /// </summary>
    public float BurstHeightMetres;

    /// <summary>
    /// How far under water the store sinks before it goes off (m), on the bottom where that comes first:
    /// a hydrostatic fuse, which is what makes a depth bomb. Zero bursts at the waterline, and on land it
    /// changes nothing. Needs <see cref="HitsTerrain"/>.
    /// </summary>
    public float BurstDepthMetres;

    /// <summary>
    /// How fast the store falls under its parachute at sea level once open (m/s), which is the
    /// drag the canopy adds: <c>g / v²</c> per metre. Zero is no chute. A chute is what lets the
    /// aircraft get clear of a large yield -- Tsar Bomba came down on 1,600 m² at about 18 m/s.
    /// </summary>
    public float ChuteSinkMetresPerSecond;

    /// <summary>Seconds after release the parachute opens. It takes <see cref="ChuteInflationSeconds"/> to fill.</summary>
    public float ChuteOpensSeconds = 1.5f;

    /// <summary>How long a canopy takes to fill once it opens, over which its drag comes on.</summary>
    public const double ChuteInflationSeconds = 1.0;

    /// <summary>Whether this store carries a parachute.</summary>
    public bool HasChute => ChuteSinkMetresPerSecond > 0f;

    /// <summary>How far open the chute is, from nothing before it opens to all of it once filled.</summary>
    public double ChuteOpenFraction(double age) =>
        HasChute ? Math.Clamp((age - ChuteOpensSeconds) / ChuteInflationSeconds, 0.0, 1.0) : 0.0;

    /// <summary>A tail that opens as an airbrake, drawn off <see cref="ChuteOpenFraction"/>. Needs a chute.</summary>
    public Retarder? Retarder { get; init; }

    /// <summary>A propeller on the fuze that turns once the store is let go.</summary>
    public ArmingVane? ArmingVane { get; init; }

    /// <summary>Radius inside which a detonation is unconditionally lethal (m).</summary>
    public float LethalRadius => (float)Warhead.LethalRadius(ChargeKg);

    /// <summary>Radius at which blast effect falls to zero (m).</summary>
    public float BlastRadius => (float)Warhead.BlastRadius(ChargeKg);

    /// <summary>Roughly how big the burst should look (m).</summary>
    public float FireballRadius => (float)Warhead.FireballRadius(ChargeKg);

    public float SeekerFovRad => float.DegreesToRadians(SeekerFovDeg);
    public double MaxLateralAccel => MaxLateralG * 9.80665;

    /// <summary>
    /// The hardest turn the round can pull now (m/s²): <see cref="MaxLateralAccel"/>, or less where
    /// the air at <paramref name="airspeed"/> cannot give it, and nothing in vacuum.
    /// </summary>
    /// <param name="airspeed">Speed through the air, the ground's frame.</param>
    /// <param name="densityRatio">Air density against <see cref="Medium.ReferenceDensityKgPerM3"/>.</param>
    public double LateralAccelLimit(double airspeed, double densityRatio)
    {
        if (!(LateralGPerKpa > 0f)) return MaxLateralAccel;

        double kpa = 0.5e-3 * Medium.ReferenceDensityKgPerM3 * densityRatio * airspeed * airspeed;
        if (!double.IsFinite(kpa) || kpa <= 0.0) return 0.0;

        return Math.Min(MaxLateralAccel, LateralGPerKpa * kpa * 9.80665);
    }

    /// <summary>
    /// Whether the round is a missile, launched at a target. False for one that is released and left
    /// to its ballistics — a dumb bomb, one with a guided tail kit, which steers a ballistic path
    /// rather than flying one, and an unguided rocket, whose motor <see cref="Slug"/> burns.
    ///
    /// <para>It picks <see cref="Slug"/> over <see cref="Interceptor"/>, and separately it is why
    /// a rack's sight looks where its store lands instead of down its own tubes. Both ask this
    /// rather than testing the mode themselves, so a fifth mode has one place to declare which
    /// side it is on.</para>
    /// </summary>
    public bool Powered => Guidance is not (GuidanceMode.None or GuidanceMode.Inertial);

    /// <summary>
    /// Whether this round can be steered after it leaves, whatever carries it there.
    ///
    /// <para>Wider than <see cref="Powered"/> on purpose: a guided tail kit steers a fall without
    /// flying one, so it is released like a bomb and still needs something to aim at.</para>
    /// </summary>
    public bool Steers => Guidance != GuidanceMode.None;

    /// <summary>
    /// Whether this round steers the fall it is already on rather than flying a path of its own.
    ///
    /// <para>The tail-kit half of <see cref="Steers"/>, and what everything asking "can this store
    /// still be sent somewhere else" tests — <see cref="Slug"/>, <see cref="TailKitReach"/> and the
    /// retarget in <c>WeaponSystem.Designate</c>. Asked here rather than by comparing the mode in
    /// three places, so a fifth mode declares which side it is on once.</para>
    /// </summary>
    public bool SteersItsFall => Guidance == GuidanceMode.Inertial;

    /// <summary>Blade travel at full demand, in radians.</summary>
    public double FinDeflectionRad => float.DegreesToRadians(FinDeflectionDeg);
}

/// <summary>
/// One burn in a multi-stage round: how long it lasts and how hard it pushes.
///
/// <para>A separate type rather than two parallel arrays, because a stage whose duration and
/// acceleration can be indexed apart is a stage that can be half-edited.</para>
/// </summary>
public readonly record struct BoostStage(float Seconds, float Accel);

/// <summary>
/// The guidance a round changes to on the way in, and when it changes.
///
/// <para>A midcourse mode that needs the launcher and a terminal one that does not is what a
/// two-phase missile is: steered out to the basket on the set's track, flying on its own seeker
/// from there. Either bound alone hands over, so a weapon can be described by whichever of the two
/// its manual states.</para>
///
/// <para>One way only. A seeker that has gone active does not give the engagement back, and a round
/// that handed back would lose it again at the same range and oscillate there.</para>
/// </summary>
/// <param name="Guidance">What it flies on from the handover.</param>
/// <param name="RangeMetres">Range to the target it hands over at; zero never hands over by range.</param>
/// <param name="AfterSeconds">Age it hands over at; zero never hands over by time.</param>
public readonly record struct TerminalPhase(GuidanceMode Guidance, float RangeMetres, float AfterSeconds)
{
    /// <summary>Whether the handover is due for a round of this age at this range.</summary>
    public bool Reached(double ageSeconds, double rangeMetres)
        => (RangeMetres > 0f && rangeMetres <= RangeMetres)
           || (AfterSeconds > 0f && ageSeconds >= AfterSeconds);
}
