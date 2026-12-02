using System.Collections.Concurrent;
using System.Reflection;
using HarmonyLib;
using KSA;

namespace KSArmory;

/// <summary>
/// Makes an aircraft's rocket a jet, as Rhen's Procedural Aeronautics does: a prefix on
/// <c>RocketNozzle.UpdateState</c> replaces the mass flow and exhaust velocity in the performance it is
/// handed with <see cref="Turbofan"/>'s thrust and fuel flow, so the force, the tanks draining and the readouts all
/// stay KSA's own. KSA's throttle comes through as the chamber's share of its pressure, so its spool is KSA's.
/// </summary>
internal static class JetEngineHook
{
    private const string HarmonyId = "com.kesslersystems.ksarmory.jetengine";

    /// <summary>The air an engine was last in, read on the main thread before the step.</summary>
    public readonly record struct Air(double DensityKgPerM3, double Mach);

    // Keyed on the aircraft's root part, which the nozzle's subpart reaches through FullPart.
    private static readonly ConcurrentDictionary<Part, Air> Engines = new();

    private static readonly ConcurrentDictionary<Part, (double Throttle, double ThrustN, double FuelKgPerS)> Last = new();

    public static bool TryLast(Part aircraft, out (double Throttle, double ThrustN, double FuelKgPerS) last)
        => Last.TryGetValue(aircraft, out last);

    private static Harmony? _harmony;
    private static bool _complained;

    public static bool Installed { get; private set; }

    public static void Publish(Part aircraft, Air air) => Engines[aircraft] = air;

    public static bool TryAir(Part aircraft, out Air air) => Engines.TryGetValue(aircraft, out air);

    public static void Forget(Part aircraft)
    {
        Engines.TryRemove(aircraft, out _);
        Last.TryRemove(aircraft, out _);
    }

    public static void ForgetAll()
    {
        Engines.Clear();
        Last.Clear();
    }

    public static void Install()
    {
        if (Installed) return;

        try
        {
            MethodInfo? target = AccessTools.Method(typeof(RocketNozzle), nameof(RocketNozzle.UpdateState));
            if (target is null)
            {
                Log.Warn("aircraft: KSA has no RocketNozzle.UpdateState to hook; an F-16's engine burns as a rocket");
                return;
            }

            const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Static;
            _harmony = new Harmony(HarmonyId);
            _harmony.Patch(target, prefix: new HarmonyMethod(typeof(JetEngineHook).GetMethod(nameof(BeforeUpdateState), Private)!));
            Installed = true;
            Log.Info("aircraft: an F-16's engine breathes air, via RocketNozzle.UpdateState");
        }
        catch (Exception e)
        {
            Log.Warn($"aircraft: could not hook KSA's nozzles; an F-16's engine burns as a rocket ({e.Message})");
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
            Log.Warn($"could not remove the jet-engine hook: {e.Message}");
        }

        _harmony = null;
        Installed = false;
        Engines.Clear();
    }

    // Inside the engine's step: nothing here may throw. No pressure thrust: the jet's thrust is all of it.
    private static void BeforeUpdateState(RocketNozzle __instance, ref NozzlePerformance performance, float thrustFraction)
    {
        try
        {
            if (!TryJet(__instance, thrustFraction, out double thrust, out double fuel)) return;

            performance.MassFlowRate = (float)fuel;
            performance.ActualExhaustVelocity = fuel > 1e-9 ? (float)(thrust / fuel) : 0f;
            performance.ExhaustArea = 0f;
        }
        catch (Exception e)
        {
            Complain(e);
        }
    }

    private static bool TryJet(RocketNozzle nozzle, float throttle, out double thrust, out double fuel)
    {
        (thrust, fuel) = (0.0, 0.0);
        if (Engines.IsEmpty || nozzle.Parent is not { } sub || sub.FullPart is not { } aircraft) return false;
        if (sub.Id != F16Rig.EngineKey || !Engines.TryGetValue(aircraft, out Air air)) return false;

        (thrust, fuel) = Turbofan.At(F16Rig.Engine, throttle, air.DensityKgPerM3, air.Mach);
        Last[aircraft] = (throttle, thrust, fuel);
        return true;
    }

    private static void Complain(Exception e)
    {
        if (_complained) return;
        _complained = true;
        Log.Warn($"aircraft: jet engine failed: {e.GetType().Name}: {e.Message}");
    }

    // Never called: puts the patched method in docs/KSA-API-SURFACE.md, so a signature change is a build error.
    private static void PinTheSignature(RocketNozzle nozzle, RocketState rocket, NozzlePerformance performance)
        => nozzle.UpdateState(in rocket, in performance, 0f, default(RocketTickContext));
}
