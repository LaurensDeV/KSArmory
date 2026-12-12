using System.Collections.Concurrent;
using System.Numerics;
using System.Reflection;
using Brutal.Numerics;
using HarmonyLib;
using KSA;

namespace KSArmory;

/// <summary>
/// An aircraft's wings flown by the mod inside KSA's own integrator, as Rhen's Procedural Aeronautics flies
/// its wings: a postfix on <c>PhysicsStates.ComputeDerivatives</c> adds each panel's lift and drag at every
/// derivative the worker takes, with the body's own drag, and a prefix on <c>AeroShapeSetBuilder.TryAdd</c>
/// keeps the aircraft's colliders out of KSA's aero mesh so nothing is counted twice. Forces in the derivative, not an impulse a frame, because
/// a wing's damping is stiff and a frame is too long a step for it.
/// </summary>
internal static class WingLoadsHook
{
    private const string HarmonyId = "com.kesslersystems.ksarmory.wingloads";

    /// <summary>One craft's panels in its assembly frame, and their deflections, as the next derivatives see them.</summary>
    /// <param name="Forward">The craft's nose, assembly frame.</param>
    /// <param name="Up">Its top, assembly frame.</param>
    public sealed record Wings(LiftingPanel[] Panels, double[] DeflectionRad, double3 Forward, double3 Up, double3 BodyDragArea);

    // The workers are handed the vehicle's own part tree, so it is the key.
    private static readonly ConcurrentDictionary<PartTree, Wings> Published = new();

    // What the engine's own derivative held before the wings were added, and what the wings added, body frame,
    // from the last derivative taken: for the flight trace.
    private static readonly ConcurrentDictionary<PartTree, (double3 Engine, double3 Wings, double3 EngineTorque, double3 WingsTorque)> LastForces = new();

    public static bool TryLastForces(PartTree tree, out double3 engine, out double3 wings)
    {
        bool found = LastForces.TryGetValue(tree, out var f);
        (engine, wings) = (f.Engine, f.Wings);
        return found;
    }

    public static bool TryLastTorques(PartTree tree, out double3 engine, out double3 wings)
    {
        bool found = LastForces.TryGetValue(tree, out var f);
        (engine, wings) = (f.EngineTorque, f.WingsTorque);
        return found;
    }

    private static Harmony? _harmony;
    private static bool _complained;

    public static bool Installed { get; private set; }

    public static void Publish(PartTree tree, Wings wings) => Published[tree] = wings;

    public static void Forget(PartTree tree)
    {
        Published.TryRemove(tree, out _);
        LastForces.TryRemove(tree, out _);
    }

    public static void ForgetAll()
    {
        Published.Clear();
        LastForces.Clear();
    }

    public static IEnumerable<PartTree> Trees => Published.Keys;

    public static void Install()
    {
        if (Installed) return;

        try
        {
            MethodInfo? derivatives = AccessTools.Method(typeof(PhysicsStates), nameof(PhysicsStates.ComputeDerivatives),
                [typeof(BubbleOrigin).MakeByRefType(), typeof(KinematicStates).MakeByRefType(),
                 typeof(VehicleProperties).MakeByRefType(), typeof(PhysicsEnvironment).MakeByRefType(),
                 typeof(double), typeof(double), typeof(double3), typeof(double3),
                 typeof(ReadOnlySpan<ActiveNozzle>), typeof(ReadOnlySpan<ActiveChute>), typeof(PartTree)]);
            MethodInfo? shapes = AccessTools.Method(typeof(KSA.Aero.AeroShapeSetBuilder), nameof(KSA.Aero.AeroShapeSetBuilder.TryAdd));
            if (derivatives is null || shapes is null)
            {
                Log.Warn("aircraft: KSA has no ComputeDerivatives or AeroShapeSetBuilder.TryAdd to hook; an F-16 flies on its hulls alone");
                return;
            }

            const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Static;
            _harmony = new Harmony(HarmonyId);
            _harmony.Patch(shapes, prefix: new HarmonyMethod(typeof(WingLoadsHook).GetMethod(nameof(BeforeShape), Private)!));
            _harmony.Patch(derivatives, postfix: new HarmonyMethod(typeof(WingLoadsHook).GetMethod(nameof(AfterDerivatives), Private)!));
            Installed = true;
            Log.Info("aircraft: wings flown by the mod, via PhysicsStates.ComputeDerivatives");
        }
        catch (Exception e)
        {
            Log.Warn($"aircraft: could not hook KSA's physics; an F-16 flies on its hulls alone ({e.Message})");
        }
    }

    public static void Remove()
    {
        try
        {
            _harmony?.UnpatchAll(HarmonyId);
        }
        catch (Exception e)
        {
            Log.Warn($"could not remove the wing-loads hook: {e.Message}");
        }

        _harmony = null;
        Installed = false;
        Published.Clear();
    }

    // Only while the hook flies them: without it the hulls are all the aerodynamics the craft has.
    // False is TryAdd's "no shape added": the aero voxel gather reads the newest shape on true.
    private static bool BeforeShape(ColliderTemplate template, ref bool __result)
    {
        if (!Installed || !F16Rig.FliesOwnAero(template.Key)) return true;

        __result = false;
        return false;
    }

    // On the workers, every derivative: nothing here may throw.
    private static void AfterDerivatives(ref BubbleOrigin origin, ref KinematicStates kinematic,
                                         ref VehicleProperties props, ref PhysicsEnvironment environment,
                                         double3 positionOriginBub, double3 velocityOriginBub, PartTree? parts,
                                         ref Disturbances __result)
    {
        try
        {
            if (parts is null || !environment.InPhysicsRadius || !(environment.AtmosphericDensity > 0f)) return;
            if (Published.IsEmpty || !Published.TryGetValue(parts, out Wings? wings)) return;

            // The air's velocity as ComputeDerivatives itself derives it.
            doubleQuat phys2Body = kinematic.Body2Phys.Inverse();
            double3 position = positionOriginBub + kinematic.PositionPhys;
            double3 velocity = velocityOriginBub + kinematic.VelocityPhys;
            if (origin.BubFrame.IsCci()) velocity -= double3.Cross(origin.Parent.GetAngularVelocityCci(), position);
            double3 air = velocity.Transform(phys2Body);
            double3 spin = kinematic.AngularVelocityPhys.Transform(phys2Body);
            double3 com = double3.Unpack(props.CenterOfMassAsmb);

            double3 before = __result.ForceBody, beforeTorque = __result.TorqueBody;
            double3 body = FixedWing.BodyForce(wings.Forward, wings.Up, air, environment.AtmosphericDensity,
                                                 environment.SpeedOfSound, wings.BodyDragArea);
            if (Vec.IsFinite(body)) __result.AddForceBody(Vec.Zero, body);

            for (int i = 0; i < wings.Panels.Length; i++)
            {
                ref readonly LiftingPanel p = ref wings.Panels[i];
                double3 arm = p.Centre - com;
                double3 f = FixedWing.Force(p, air + double3.Cross(spin, arm), wings.DeflectionRad[i],
                                            environment.AtmosphericDensity, environment.SpeedOfSound);
                if (Vec.IsFinite(f)) __result.AddForceBody(arm, f);
            }
            LastForces[parts] = (before, __result.ForceBody - before, beforeTorque, __result.TorqueBody - beforeTorque);
        }
        catch (Exception e)
        {
            if (_complained) return;
            _complained = true;
            Log.Warn($"aircraft: wing loads failed: {e.GetType().Name}: {e.Message}");
        }
    }

    // Never called: puts the patched methods in docs/KSA-API-SURFACE.md, so a signature change is a build error.
    private static void PinTheSignature(KSA.Aero.AeroShapeSetBuilder builder, ColliderTemplate template)
    {
        PhysicsStates.ComputeDerivatives(default(BubbleOrigin), default(KinematicStates), default(VehicleProperties),
                                         default(PhysicsEnvironment), 0.0, 0.0, double3.Zero, double3.Zero,
                                         default, default, null);
        builder.TryAdd(template, 1f, Quaternion.Identity, Vector3.Zero, 0);
    }
}
