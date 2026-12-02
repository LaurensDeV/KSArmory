using Brutal.ImGuiApi;
using Brutal.Numerics;
using KSA;

namespace KSArmory;

/// <summary>
/// The F-16's head-up display, painted on its combiner glass while the view is the cockpit's. Laid out after
/// the Block 40/50 HUD as Falcon BMS and the FlightGear F-16 document it: airspeed left, altitude right,
/// heading along the bottom (the top with the gear down), the gun cross, the flight path marker and a pitch
/// ladder centred on it, and, with a target, the gun's target box, lead pipper, range arc and closure.
/// The world symbols are drawn as directions, so they sit where the world is, as collimated symbols do.
/// </summary>
internal static class F16Hud
{
    private static readonly ImColor8 Green = new(70, 255, 110, 235);

    // The combiner's four corners in the jet's part frame, off the HUD glass mesh: top leaning aft.
    private static readonly double3[] Glass =
        [new(2.66, 4.188, 0.11), new(2.66, 4.188, -0.11), new(2.92, 4.129, -0.11), new(2.92, 4.129, 0.11)];

    private const double FarMetres = 20000.0;
    private const double RungHalfDeg = 3.0;
    private const double RungGapDeg = 1.0;
    private const double GunRangeMetres = 1200.0;
    private const double AccelerationSeconds = 0.2;

    // This frame's text size and stroke scale, from the glass's height on screen.
    private static float _font = 13f, _scale = 1f, _hudWidth = 200f;
    private static float2 _readoutsAt;

    private static Vehicle? _craft;
    private static double _maxG;
    private static Vehicle? _target;
    private static double3 _targetLastVelocity, _targetAcceleration;
    private static double _lastClock;

    private static string? _why;

    public static void Draw(Vehicle? flown, WeaponSystem? gun, double clock)
    {
        try
        {
            if (flown is null || Airframes.StateOf(flown) is not { } flight) { Skip("not flying an F-16"); return; }
            if (Program.MainViewport is not { Mode: CameraMode.IVA }) { Skip($"view is {Program.MainViewport?.Mode}"); return; }
            if (!TryAxes(flown, out Part jet, out double3 forward, out double3 top)) { Skip("no F-16 part"); return; }
            if (!TryGlassRect(flown, jet, out float2 min, out float2 max)) { Skip("the glass does not project"); return; }
            if (Detonation.BodyFor(flown) is not { } body) { Skip("no body"); return; }
            if (!DropScenario.TryLocalFrame(flown, body, out double3 up, out double3 east, out double3 north, out double agl))
            {
                Skip("no local frame");
                return;
            }
            if (_why is not null)
            {
                bool crossShown = KsaWorld.TryProjectEgo(forward * FarMetres, out float2 nose);
                Log.Info($"F-16 HUD: drawing on the glass at {min.X:F0},{min.Y:F0} to {max.X:F0},{max.Y:F0}, "
                         + $"gun cross {(crossShown ? $"{nose.X:F0},{nose.Y:F0}" : "behind")}, "
                         + $"screen {ImGui.GetMainViewport().Pos.X:F0},{ImGui.GetMainViewport().Pos.Y:F0} "
                         + $"{ImGui.GetMainViewport().Size.X:F0}x{ImGui.GetMainViewport().Size.Y:F0}");
            }
            _why = null;

            // The view camera's Ego is centred on that camera, so a direction is drawn from the origin.
            double3 eye = Vec.Zero;

            if (!ReferenceEquals(_craft, flown)) (_craft, _maxG) = (flown, 0.0);
            _maxG = Math.Max(_maxG, flight.LoadG);

            double3 position = KsaWorld.PositionEcl(flown);
            double3 air = KsaWorld.VelocityEcl(flown) - KsaWorld.GroundVelocityAt(flown, position);

            // The background list, under the panels as the sight is; drawn outside any window, F2 or not.
            ImDrawListPtr draw = ImGui.GetBackgroundDrawList();
            draw.PushClipRect(min, max, true);

            bool At(double3 direction, out float2 screen) => KsaWorld.TryProjectEgo(eye + Vec.Unit(direction) * FarMetres, out screen);

            float2 centre = (min + max) * 0.5f;
            float w = max.X - min.X, h = max.Y - min.Y;
            _font = Math.Clamp(h * 0.06f, 8f, 18f);
            _scale = _font / 13f;

            // The gear's phase runs from 0 down to 1 up.
            bool gearDown = flight.Gear < 0.5;

            if (At(forward, out float2 cross)) GunCross(draw, cross);

            bool hasPath = Vec.Len(air) > 20.0;
            double3 path = hasPath ? Vec.Unit(air) : forward;
            if (At(path, out float2 fpm))
            {
                FlightPathMarker(draw, fpm);
                if (gearDown) AoaBracket(draw, forward, top, At);
            }

            double3 levelHeading = path - up * Vec.Dot(path, up);
            if (Vec.Len2(levelHeading) < 1e-6) levelHeading = forward - up * Vec.Dot(forward, up);
            if (Vec.Len2(levelHeading) > 1e-6) Ladder(draw, Vec.Unit(levelHeading), up, At);

            // Fixed to the glass rather than to the world, and sized to it: the glass is what the symbols have to fit.
            double asl = Vec.Len(position - body.GetPositionEcl()) - body.MeanRadius
                         - (KsaWorld.TrySeaLevel(body, out double sea) ? sea : 0.0);
            double knots = HudMath.CalibratedKnots(flight.Speed, KsaWorld.AirDensityRatioAt(flown, position));
            double feet = asl * HudMath.FeetPerMetre;
            float tapeY = centre.Y - h * 0.04f, tapeHalf = h * 0.24f, perMinor = h * 0.045f;
            Tape(draw, new float2(min.X + w * 0.22f, tapeY), tapeHalf, perMinor, w, knots, 10.0, 50.0, 1.0, left: true,
                 $"{knots:F0}");
            Tape(draw, new float2(max.X - w * 0.22f, tapeY), tapeHalf, perMinor, w, feet, 100.0, 500.0, 100.0, left: false,
                 $"{feet:F0}");

            double heading = HudMath.HeadingDeg(forward, north, east);
            if (double.IsFinite(heading))
                HeadingTape(draw, new float2(centre.X, gearDown ? min.Y + h * 0.06f : max.Y - h * 0.06f), w * 0.32f, w / 36f,
                            h, heading, atBottom: !gearDown);

            double mach = JetEngineHook.TryAir(jet, out JetEngineHook.Air a) ? a.Mach : 0.0;
            float left = min.X + w * 0.04f, right = max.X - w * 0.04f, step = _font * 1.05f;
            Text(draw, new float2(left, min.Y + h * (gearDown ? 0.18f : 0.10f)), $"{flight.LoadG:F1}");

            Vehicle? target = TargetOf(gun);
            float y = min.Y + h * 0.64f;
            foreach (string line in new[] { target is null ? "NAV" : "GUN", $"{mach:F2}", $"{_maxG:F1}", gun is null ? "" : $"{gun.GunAmmo}" })
            {
                Text(draw, new float2(left, y), line);
                y += step;
            }
            // Over the sea the height field is the seabed, so the radar altimeter reads the lower of it and the surface.
            double radar = Math.Max(Math.Min(agl, asl), 0.0) * HudMath.FeetPerMetre;
            Text(draw, new float2(right, min.Y + h * 0.64f), $"AR {radar:F0}", align: 1f);
            _readoutsAt = new float2(right, min.Y + h * 0.64f + step);
            _hudWidth = w;

            if (target is not null) GunSight(draw, flown, position, air, target, forward, eye, cross, At, min, max, clock);
            else _target = null;

            draw.PopClipRect();
        }
        catch (Exception e)
        {
            Skip($"{e.GetType().Name}: {e.Message}");
        }
    }

    // Vertically centred on at.Y; align 0 starts the text at at.X, 1 ends it there, 0.5 centres it.
    private static void Text(ImDrawListPtr draw, float2 at, string text, float align = 0f)
    {
        if (text.Length == 0) return;
        draw.AddText(ImGui.GetFont(), _font, new float2(at.X - TextWidth(text) * align, at.Y - _font * 0.5f), Green, text);
    }

    private static float TextWidth(string text) => ImGui.CalcTextSize(text).X * _font / ImGui.GetFontSize();

    // Said once each time the reason changes, so a HUD that does not appear says why.
    private static void Skip(string why)
    {
        if (why == _why) return;
        _why = why;
        Log.Info($"F-16 HUD: not drawn, {why}");
    }

    private static Vehicle? TargetOf(WeaponSystem? gun)
    {
        if (gun is null) return null;
        if (gun.Designation is { Kind: AimpointKind.Vehicle, Handle: Vehicle designated } && KsaWorld.IsAlive(designated))
            return designated;
        return gun.LockedTrack?.Contact.Handle is Vehicle locked && KsaWorld.IsAlive(locked) ? locked : null;
    }

    private static bool TryAxes(Vehicle craft, out Part jet, out double3 forward, out double3 top)
    {
        forward = top = Vec.Zero;
        jet = null!;
        ReadOnlySpan<Part> parts = craft.Parts.Parts;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i]?.Id != F16Rig.PartId) continue;
            jet = parts[i];
            doubleQuat toWorld = craft.Asmb2Ego * jet.Asmb2VehicleAsmb;
            forward = Vec.Unit(toWorld * new double3(0, 1, 0));
            top = Vec.Unit(toWorld * new double3(1, 0, 0));
            return true;
        }
        return false;
    }

    // The glass where the engine drew it: the craft as the camera has it, not its analytic position.
    private static bool TryGlassRect(Vehicle craft, Part jet, out float2 min, out float2 max)
    {
        min = new float2(float.MaxValue, float.MaxValue);
        max = new float2(float.MinValue, float.MinValue);
        if (!KsaWorld.TryVehicleEgoInMainView(craft, out double3 origin)) return false;
        foreach (double3 corner in Glass)
        {
            double3 inVehicle = jet.PositionVehicleAsmb + jet.Asmb2VehicleAsmb * corner - craft.CenterOfMassAsmb;
            if (!KsaWorld.TryProjectEgo(origin + craft.Asmb2Ego * inVehicle, out float2 s)) return false;
            min = new float2(Math.Min(min.X, s.X), Math.Min(min.Y, s.Y));
            max = new float2(Math.Max(max.X, s.X), Math.Max(max.Y, s.Y));
        }
        return max.X - min.X > 20f && max.Y - min.Y > 20f;
    }

    private delegate bool Projector(double3 direction, out float2 screen);

    private static void GunCross(ImDrawListPtr draw, float2 c)
    {
        float a = 3f * _scale, b = 9f * _scale;
        draw.AddLine(c + new float2(-b, 0f), c + new float2(-a, 0f), Green, 1.5f);
        draw.AddLine(c + new float2(a, 0f), c + new float2(b, 0f), Green, 1.5f);
        draw.AddLine(c + new float2(0f, -b), c + new float2(0f, -a), Green, 1.5f);
        draw.AddLine(c + new float2(0f, a), c + new float2(0f, b), Green, 1.5f);
    }

    private static void FlightPathMarker(ImDrawListPtr draw, float2 c)
    {
        float r = 5f * _scale, wing = 14f * _scale, tail = 11f * _scale;
        draw.AddCircle(c, r, Green, 16, 1.5f);
        draw.AddLine(c + new float2(-wing, 0f), c + new float2(-r, 0f), Green, 1.5f);
        draw.AddLine(c + new float2(r, 0f), c + new float2(wing, 0f), Green, 1.5f);
        draw.AddLine(c + new float2(0f, -r), c + new float2(0f, -tail), Green, 1.5f);
    }

    // With the gear down, a bracket beside the flight path marker: its top at 11 degrees of angle of attack, its
    // bottom at 15, so the marker centred in it is 13.
    private static void AoaBracket(ImDrawListPtr draw, double3 forward, double3 top, Projector at)
    {
        double3 Below(double deg) => forward * Math.Cos(double.DegreesToRadians(deg)) - top * Math.Sin(double.DegreesToRadians(deg));
        if (!at(Below(11.0), out float2 high) || !at(Below(15.0), out float2 low)) return;
        float x = high.X - 22f * _scale, foot = 5f * _scale;
        draw.AddLine(new float2(x, high.Y), new float2(x, low.Y), Green, 1.5f);
        draw.AddLine(new float2(x, high.Y), new float2(x + foot, high.Y), Green, 1.5f);
        draw.AddLine(new float2(x, low.Y), new float2(x + foot, low.Y), Green, 1.5f);
    }

    // Every 5 degrees, solid above the horizon and dashed below, numbered at both ends; the horizon runs long.
    private static void Ladder(ImDrawListPtr draw, double3 level, double3 up, Projector at)
    {
        double3 right = Vec.Unit(Vec.Cross(level, up));
        for (int deg = -85; deg <= 85; deg += 5)
        {
            double3 centre = HudMath.Rung(level, up, deg);
            double half = double.DegreesToRadians(deg == 0 ? 12.0 : RungHalfDeg);
            double gap = double.DegreesToRadians(RungGapDeg);
            if (!at(centre + right * Math.Tan(half), out float2 r1) || !at(centre + right * Math.Tan(gap), out float2 r0)
                || !at(centre - right * Math.Tan(half), out float2 l1) || !at(centre - right * Math.Tan(gap), out float2 l0))
            {
                continue;
            }

            if (deg >= 0)
            {
                draw.AddLine(l1, l0, Green, 1.3f);
                draw.AddLine(r0, r1, Green, 1.3f);
            }
            else
            {
                Dashed(draw, l1, l0);
                Dashed(draw, r0, r1);
            }
            if (deg == 0) continue;

            // Tips bent towards the horizon, as the real ladder's are.
            float2 towardHorizon = Normal(l1, r1) * ((deg > 0 ? 6f : -6f) * _scale);
            draw.AddLine(l1, l1 + towardHorizon, Green, 1.3f);
            draw.AddLine(r1, r1 + towardHorizon, Green, 1.3f);
            string label = $"{Math.Abs(deg)}";
            float2 outward = r1 - l1;
            float span = MathF.Sqrt(outward.X * outward.X + outward.Y * outward.Y);
            float2 along = span > 0f ? outward / span * (TextWidth(label) * 0.5f + 3f * _scale) : default;
            Text(draw, l1 - along, label, align: 0.5f);
            Text(draw, r1 + along, label, align: 0.5f);
        }
    }

    // Square to a rung, towards the screen's bottom when the rung is level: down is towards the horizon above it.
    private static float2 Normal(float2 a, float2 b)
    {
        float2 d = b - a;
        float len = MathF.Sqrt(d.X * d.X + d.Y * d.Y);
        return len > 0f ? new float2(-d.Y / len, d.X / len) : new float2(0f, 1f);
    }

    private static void Dashed(ImDrawListPtr draw, float2 a, float2 b)
    {
        const int Dashes = 3;
        for (int i = 0; i < Dashes; i++)
        {
            float t0 = i / (float)Dashes, t1 = (i + 0.6f) / Dashes;
            draw.AddLine(a + (b - a) * t0, a + (b - a) * t1, Green, 1.3f);
        }
    }

    // A vertical scale whose ticks point at the glass's edge and slide past a box holding the value; its numbers are
    // read off every major tick divided by labelDivisor, so altitude is labelled in hundreds of feet.
    private static void Tape(ImDrawListPtr draw, float2 at, float halfHeight, float perMinor, float hudWidth, double value,
                             double minorStep, double majorStep, double labelDivisor, bool left, string readout)
    {
        float outward = left ? -1f : 1f;
        float minorTick = hudWidth * 0.025f, majorTick = hudWidth * 0.045f;
        double first = Math.Floor(value / minorStep) * minorStep;
        int count = (int)(halfHeight / perMinor) + 1;
        for (int i = -count; i <= count + 1; i++)
        {
            double v = first + i * minorStep;
            float yy = at.Y - (float)((v - value) / minorStep) * perMinor;
            if (Math.Abs(yy - at.Y) > halfHeight) continue;
            bool major = Math.Abs(v / majorStep - Math.Round(v / majorStep)) < 1e-6;
            draw.AddLine(new float2(at.X, yy), new float2(at.X + outward * (major ? majorTick : minorTick), yy), Green, 1.2f);
            if (major && Math.Abs(yy - at.Y) > _font)
                Text(draw, new float2(at.X - outward * hudWidth * 0.02f, yy), $"{v / labelDivisor:F0}", align: left ? 0f : 1f);
        }

        // The box sits inside the scale, over where the labels would be, holding the whole value.
        float textWidth = TextWidth(readout), pad = 2f * _scale;
        float boxLeft = left ? at.X + pad : at.X - pad - textWidth - 2f * pad;
        float2 boxMin = new(boxLeft, at.Y - _font * 0.65f), boxMax = new(boxLeft + textWidth + 2f * pad, at.Y + _font * 0.65f);
        draw.AddRectFilled(boxMin, boxMax, new ImColor8(0, 0, 0, 110));
        draw.AddRect(boxMin, boxMax, Green, 0f, ImDrawFlags.None, 1.2f);
        Text(draw, new float2(boxLeft + pad, at.Y), readout);
    }

    // Ticks every 5 degrees and numbers every 10, in tens. At the bottom of the glass the ticks point at its edge
    // and the numbers sit above them; at the top, the other way round.
    private static void HeadingTape(ImDrawListPtr draw, float2 at, float halfWidth, float perDegree, float hudHeight, double heading,
                                    bool atBottom)
    {
        float tick = atBottom ? 1f : -1f;
        for (int deg = (int)Math.Floor(heading) - 40; deg <= (int)Math.Ceiling(heading) + 40; deg++)
        {
            if (deg % 5 != 0) continue;
            float x = at.X + (float)((deg - heading) * perDegree);
            if (Math.Abs(x - at.X) > halfWidth) continue;
            bool labelled = deg % 10 == 0;
            draw.AddLine(new float2(x, at.Y), new float2(x, at.Y + tick * hudHeight * (labelled ? 0.035f : 0.02f)), Green, 1.2f);
            if (labelled)
                Text(draw, new float2(x, at.Y - tick * _font * 0.7f), $"{(((deg % 360) + 360) % 360) / 10:00}", align: 0.5f);
        }
        draw.AddLine(new float2(at.X, at.Y + tick * hudHeight * 0.045f), new float2(at.X, at.Y + tick * hudHeight * 0.07f), Green, 1.6f);
    }

    // The target box on the target, a locator line from the gun cross when it is off the glass, and inside the gun's
    // range the pipper where the lead is, its range arc and its closure caret.
    private static void GunSight(ImDrawListPtr draw, Vehicle flown, double3 position, double3 air, Vehicle target,
                                 double3 forward, double3 eye, float2 cross, Projector at,
                                 float2 min, float2 max, double clock)
    {
        double3 targetPosition = KsaWorld.PositionEcl(target);
        double3 targetAir = KsaWorld.VelocityEcl(target) - KsaWorld.GroundVelocityAt(target, targetPosition);
        double dt = clock - _lastClock;
        _lastClock = clock;
        if (!ReferenceEquals(_target, target)) (_target, _targetAcceleration) = (target, Vec.Zero);
        else if (dt > 1e-4)
            _targetAcceleration += ((targetAir - _targetLastVelocity) / dt - _targetAcceleration) * Math.Min(dt / AccelerationSeconds, 1.0);
        _targetLastVelocity = targetAir;

        double range = Vec.Len(targetPosition - position);
        double closing = HudMath.Closing(position, air, targetPosition, targetAir);

        bool boxed = KsaWorld.TryVehicleEgoInMainView(target, out double3 targetEgo) && KsaWorld.TryProjectEgo(targetEgo, out float2 box)
                     && box.X > min.X && box.X < max.X && box.Y > min.Y && box.Y < max.Y;
        if (boxed)
        {
            KsaWorld.TryProjectEgo(targetEgo, out float2 b);
            float half = _hudWidth * 0.05f;
            draw.AddRect(b - new float2(half, half), b + new float2(half, half), Green, 0f, ImDrawFlags.None, 1.5f);
        }
        else
        {
            double3 d = Vec.Unit(targetPosition - position);
            double off = double.RadiansToDegrees(Vec.AngleBetween(forward, d));
            if (KsaWorld.TryProjectEgo(eye + (forward + d * 0.05) * FarMetres, out float2 nudge))
            {
                float2 dir = nudge - cross;
                float len = MathF.Sqrt(dir.X * dir.X + dir.Y * dir.Y);
                if (len > 0f)
                {
                    float2 tip = cross + dir / len * (_hudWidth * 0.18f);
                    draw.AddLine(cross, tip, Green, 1.5f);
                    Text(draw, tip + dir / len * (_font * 0.9f), $"{off:F0}", align: 0.5f);
                }
            }
        }

        Text(draw, _readoutsAt, $"F {range * HudMath.FeetPerMetre / HudMath.FeetPerNauticalMile:0.0}", align: 1f);
        Text(draw, _readoutsAt + new float2(0f, _font * 1.05f), $"{closing * HudMath.KnotsPerMetrePerSecond:F0}", align: 1f);

        if (range > 2.0 * GunRangeMetres) return;
        var pilot = new DogfightPilot(new GunSight(Catalogue.MunitionNamed("20MM").LaunchSpeed,
                                                   Catalogue.MunitionNamed("20MM").AppliedDragK, GunRangeMetres, 5.0))
        {
            AirDensityRatio = KsaWorld.AirDensityRatioAt(flown, position),
        };
        var own = new JetState(position, air, forward, Vec.Zero);
        var other = new JetState(targetPosition, targetAir, forward, Vec.Zero);
        if (!pilot.TryGunLead(own, other, _targetAcceleration, KsaWorld.GravityAt(flown, position), out double3 lead)) return;

        // The lead is where the gun has to point; the pipper is drawn where a shell fired now will be, which is
        // the nose moved off the lead by as much as the lead is off the target.
        double3 toLead = Vec.Unit(lead - position);
        double3 pipperDir = forward + (Vec.Unit(targetPosition - position) - toLead);
        if (!at(pipperDir, out float2 pipper)) return;

        float R = _hudWidth * 0.09f;
        draw.AddCircleFilled(pipper, 1.8f, Green);
        double arc = HudMath.RangeArcFraction(range);
        const int Segments = 32;
        float2 Rim(double a) => pipper + new float2((float)Math.Sin(a), -(float)Math.Cos(a)) * R;
        for (int i = 0; i < Segments * arc; i++)
        {
            double a0 = 2.0 * Math.PI * i / Segments, a1 = 2.0 * Math.PI * Math.Min(i + 1, Segments * arc) / Segments;
            draw.AddLine(Rim(a0), Rim(a1), Green, 1.8f);
        }
        double caret = HudMath.ClosureCaretRad(closing);
        draw.AddLine(Rim(caret), pipper + (Rim(caret) - pipper) * 1.35f, Green, 1.8f);

        if (range < GunRangeMetres) Text(draw, pipper + new float2(0f, R + _font), "SHOOT", align: 0.5f);
    }
}
