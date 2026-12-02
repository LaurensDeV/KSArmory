using Brutal.Numerics;

namespace KSArmory;

/// <summary>
/// One lifting surface of an aircraft, flown by the mod rather than by KSA's collider aerodynamics.
/// </summary>
/// <param name="Centre">Its aerodynamic centre, the quarter chord of its mean chord, part frame.</param>
/// <param name="Chord">Unit, along the chord towards the leading edge, part frame.</param>
/// <param name="Normal">Unit, out of the side positive lift pushes towards, part frame.</param>
/// <param name="AspectRatio">Of the pair it is half of: span squared over the pair's area.</param>
/// <param name="AlphaShare">The share of the craft's angle of attack it sees: under one behind a wing's downwash.</param>
/// <param name="Surface">The control surface whose deflection changes its lift, or null.</param>
/// <param name="SurfaceEffect">Radians of angle of attack per radian of that surface, signed: one for an all-moving surface.</param>
public readonly record struct LiftingPanel(string Key, double3 Centre, double3 Chord, double3 Normal, double AreaM2,
                                           double AspectRatio, double SweepRad, double MaxLift, double AlphaShare,
                                           string? Surface, double SurfaceEffect);

/// <summary>
/// A subsonic wing's lift and drag and a body's drag, after Rhen's Procedural Aeronautics: the finite wing's lift slope
/// (Helmbold, swept, Prandtl-Glauert to Mach 0.85 and held there), a stall that eases over 8° into a flat
/// plate's lift, induced drag, and a body's drag rising through the speed of sound. The air each panel meets includes the craft's own turning, which is
/// all the damping an aircraft has. Not modelled: supersonic lift, vortex lift, hinge moments.
/// </summary>
public static class FixedWing
{
    public const double SpanEfficiency = 0.8;
    public const double ProfileDrag = 0.008;
    private const double StallEaseRad = 8.0 * Math.PI / 180.0;
    private const double SlopeMachCap = 0.85;

    public static double Slope(in LiftingPanel p, double mach)
    {
        double m = Math.Clamp(mach, 0.0, SlopeMachCap);
        double tan = Math.Tan(p.SweepRad), ar = p.AspectRatio;
        return 2.0 * Math.PI * ar / (2.0 + Math.Sqrt(4.0 + ar * ar * (1.0 - m * m + tan * tan)));
    }

    /// <returns>Lift and drag coefficients on the panel's area.</returns>
    public static (double Lift, double Drag) Coefficients(in LiftingPanel p, double alphaRad, double deflectionRad, double mach)
    {
        double a = Slope(p, mach);
        double effective = p.AlphaShare * alphaRad + p.SurfaceEffect * deflectionRad;
        double stallAt = p.MaxLift / a;
        double lift, attached;
        if (Math.Abs(effective) <= stallAt)
        {
            lift = a * effective;
            attached = 1.0;
        }
        else
        {
            double past = Math.Clamp((Math.Abs(effective) - stallAt) / StallEaseRad, 0.0, 1.0);
            // The plate is at the surface's own angle, which on an all-moving tail is the deflection's too.
            double plate = 0.9 * Math.Sin(2.0 * effective);
            lift = (1.0 - past) * Math.Sign(effective) * p.MaxLift + past * plate;
            attached = 1.0 - past;
        }
        double sin = Math.Sin(effective);
        double drag = ProfileDrag + attached * InducedDragRise(mach) * lift * lift / (Math.PI * SpanEfficiency * p.AspectRatio)
                      + (1.0 - attached) * 2.0 * sin * sin;
        return (lift, drag);
    }

    // A clean fighter's zero-lift drag against Mach over its subsonic value, about 0.0175 to 0.046 at Mach 1.2:
    // a typical published shape, not a measured F-16 curve. Held past the table's ends.
    private static readonly (double Mach, double Factor)[] WaveDrag =
        [(0.80, 1.00), (0.90, 1.14), (1.00, 2.00), (1.10, 2.57), (1.20, 2.63), (1.50, 2.46), (2.00, 2.17)];

    /// <summary>
    /// How many times its subsonic drag-due-to-lift a wing pays at this Mach: past the speed of sound lift
    /// tilts back with the angle of attack rather than being turned by the span, about twice as dear by Mach 1.3.
    /// </summary>
    public static double InducedDragRise(double mach) => 1.0 + Math.Clamp((mach - 0.9) / 0.4, 0.0, 1.0);

    /// <summary>How many times its subsonic drag a body's nose-on drag is at this Mach, as the shock waves build.</summary>
    public static double WaveDragFactor(double mach)
    {
        if (!(mach > WaveDrag[0].Mach)) return WaveDrag[0].Factor;
        for (int i = 1; i < WaveDrag.Length; i++)
        {
            if (mach > WaveDrag[i].Mach) continue;
            (double m0, double f0) = WaveDrag[i - 1];
            (double m1, double f1) = WaveDrag[i];
            return f0 + (f1 - f0) * (mach - m0) / (m1 - m0);
        }
        return WaveDrag[^1].Factor;
    }

    /// <summary>
    /// A body's own drag, at the centre of mass: each axis's flow charged against that axis's drag area, so a
    /// fuselage is slender along its nose and a barn door broadside, which is what damps a departure. The
    /// nose-on area rises through the speed of sound by <see cref="WaveDragFactor"/>.
    /// </summary>
    /// <param name="dragArea">Cd times area along the nose, through the top and through the side, m2.</param>
    public static double3 BodyForce(double3 forward, double3 up, double3 velocity, double density, double soundSpeed,
                                    double3 dragArea)
    {
        double speed = Vec.Len(velocity);
        if (!(speed > 0.0) || !(density > 0.0)) return Vec.Zero;

        double nose = dragArea.X * (soundSpeed > 1.0 ? WaveDragFactor(speed / soundSpeed) : 1.0);
        double3 side = Vec.Cross(forward, up);
        double3 resisted = forward * (nose * Vec.Dot(velocity, forward)) + up * (dragArea.Y * Vec.Dot(velocity, up))
                           + side * (dragArea.Z * Vec.Dot(velocity, side));
        return resisted * (-0.5 * density * speed);
    }

    /// <param name="panelVelocity">The panel's own velocity through the air, the craft's plus its turning there, part frame.</param>
    /// <returns>The force on the panel, part frame, acting at its centre.</returns>
    public static double3 Force(in LiftingPanel p, double3 panelVelocity, double deflectionRad, double density, double soundSpeed)
    {
        // Only the flow in the section's own plane lifts; the flow along the span does not.
        double along = Vec.Dot(panelVelocity, p.Chord), up = Vec.Dot(panelVelocity, p.Normal);
        double speed2 = along * along + up * up;
        if (!(speed2 > 1.0) || !(density > 0.0)) return Vec.Zero;

        double speed = Math.Sqrt(speed2);
        double alpha = Math.Atan2(-up, along);
        double mach = soundSpeed > 1.0 ? speed / soundSpeed : 0.0;
        (double cl, double cd) = Coefficients(p, alpha, deflectionRad, mach);
        double q = 0.5 * density * speed2 * p.AreaM2;
        double3 flow = (p.Chord * along + p.Normal * up) / speed;
        double3 liftDir = p.Normal * (along / speed) - p.Chord * (up / speed);
        return (liftDir * cl - flow * cd) * q;
    }
}
