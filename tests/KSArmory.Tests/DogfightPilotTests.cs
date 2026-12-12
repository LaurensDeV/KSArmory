using Brutal.Numerics;
using Xunit;
using Xunit.Abstractions;
using Flight = KSArmory.Tests.F16FlightTests.Flight;

namespace KSArmory.Tests;

/// <summary>
/// Two F-16s on the flight harness, flown against each other by <see cref="DogfightPilot"/>, with the
/// M61's shells flown through the same air and scored when they pass within a hit radius of the other jet.
/// World frame as the harness's: +X up, gravity along -X.
/// </summary>
public class DogfightPilotTests(ITestOutputHelper output)
{
    private const double Step = 0.005;
    private const double Frame = 1.0 / 60.0;
    private const double MuzzleSpeed = 1100.0;
    private const double ShellLife = 2.5;
    private const double RoundsPerSecond = 100.0;
    private const double HitRadius = 5.0;
    private static readonly double3 Gravity = new(-9.81, 0, 0);

    private static double ShellK => Medium.DragK(0.102, 20, 0.3) * F16FlightTests.Density / Medium.ReferenceDensityKgPerM3;

    private static readonly GunSight Sight = new(MuzzleSpeed, Medium.DragK(0.102, 20, 0.3), 1200.0, HitRadius);

    private sealed class Fighter(string name, Flight flight, DogfightPilot? pilot)
    {
        public readonly string Name = name;
        public readonly Flight Flight = flight;
        public readonly DogfightPilot? Pilot = pilot;
        public PilotCommand Command;
        public double3 LastVelocity = flight.Velocity;
        public double3 Acceleration;
        public double Owed;
        public int Fired, Hits;
        public double LowestMetres = double.PositiveInfinity, MaxAlphaDeg;
        public double Stick = 0.0;

        public JetState State => new(Flight.Position, Flight.Velocity, Flight.Y, Flight.X);
    }

    private sealed class Shell(Fighter from, Fighter at, double3 position, double3 velocity)
    {
        public readonly Fighter From = from, At = at;
        public double3 Position = position, Velocity = velocity;
        public double Age;
        public bool Done;
    }

    private static Flight Jet(double3 position, double3 heading, double speed, double? throttle)
    {
        var f = new Flight(speed) { Position = position, Throttle = throttle };
        double3 y = Vec.Unit(heading), x = new(1, 0, 0);
        f.Y = y;
        f.X = x;
        f.Z = Vec.Unit(Vec.Cross(x, y));
        f.Velocity = y * speed;
        return f;
    }

    private static double _closest, _closestAt;
    private static double TraceEvery = 2.0;
    private static string _closestModes = "";

    private static void Fight(Fighter a, Fighter b, double seconds, Action<double>? trace = null)
    {
        _closest = double.PositiveInfinity;
        double nextTrace = 0;
        var shells = new List<Shell>();
        double sinceFrame = Frame;
        for (double t = 0; t < seconds; t += Step)
        {
            if (trace is not null && t >= nextTrace) { trace(t); nextTrace += TraceEvery; }
            sinceFrame += Step;
            if (sinceFrame >= Frame)
            {
                sinceFrame -= Frame;
                foreach ((Fighter me, Fighter foe) in new[] { (a, b), (b, a) })
                {
                    me.Acceleration = (me.Flight.Velocity - me.LastVelocity) / Frame;
                    me.LastVelocity = me.Flight.Velocity;
                }
                foreach ((Fighter me, Fighter foe) in new[] { (a, b), (b, a) })
                {
                    if (me.Pilot is null) continue;
                    me.Command = me.Pilot.Fly(me.State, foe.State, foe.Acceleration, Gravity, me.Flight.Position.X);
                    me.Flight.Throttle = me.Command.Throttle;
                }
            }

            foreach ((Fighter me, Fighter foe) in new[] { (a, b), (b, a) })
            {
                if (me.Pilot is null) me.Flight.Step(Step, me.Stick, 0, 0);
                else me.Flight.Step(Step, me.Command.Pitch, me.Command.Roll, me.Command.Yaw);
                me.LowestMetres = Math.Min(me.LowestMetres, me.Flight.Position.X);
                me.MaxAlphaDeg = Math.Max(me.MaxAlphaDeg, me.Flight.Alpha * 180 / Math.PI);

                if (me.Pilot is not null && me.Command.Fire)
                {
                    me.Owed += RoundsPerSecond * Step;
                    while (me.Owed >= 1.0)
                    {
                        me.Owed -= 1.0;
                        me.Fired++;
                        shells.Add(new Shell(me, foe, me.Flight.Position + me.Flight.Y * 5.0,
                                             me.Flight.Velocity + me.Flight.Y * MuzzleSpeed));
                    }
                }
            }

            double apart = Vec.Len(a.Flight.Position - b.Flight.Position);
            if (apart < _closest)
            {
                (_closest, _closestAt) = (apart, t);
                _closestModes = $"{a.Command.Mode}/{b.Command.Mode} off {a.Command.OffDeg:F0}/{b.Command.OffDeg:F0} g {a.Command.WantedG:F1}/{b.Command.WantedG:F1}";
            }

            foreach (Shell s in shells)
            {
                if (s.Done) continue;
                double3 before = s.Position;
                double speed = Vec.Len(s.Velocity);
                s.Velocity += (Gravity - s.Velocity * (ShellK * speed)) * Step;
                s.Position += s.Velocity * Step;
                s.Age += Step;

                // Swept against the target over the step, both moving.
                double3 rel0 = before - (s.At.Flight.Position - s.At.Flight.Velocity * Step);
                double3 rel1 = s.Position - s.At.Flight.Position;
                double3 d = rel1 - rel0;
                double u = Vec.Len2(d) > 0 ? Math.Clamp(-Vec.Dot(rel0, d) / Vec.Len2(d), 0, 1) : 0;
                if (Vec.Len(rel0 + d * u) < HitRadius)
                {
                    s.From.Hits++;
                    s.Done = true;
                }
                else if (s.Age > ShellLife) s.Done = true;
            }
            shells.RemoveAll(s => s.Done);
        }
    }

    private void Report(string what, params Fighter[] fighters)
    {
        foreach (Fighter f in fighters)
            output.WriteLine($"{what}: {f.Name} fired {f.Fired}, hits {f.Hits}, lowest {f.LowestMetres:F0} m, "
                             + $"max alpha {f.MaxAlphaDeg:F1}, speed now {Vec.Len(f.Flight.Velocity):F0} m/s");
    }

    [Fact]
    public void BehindAStraightTargetThePilotPutsShellsOnIt()
    {
        var target = new Fighter("target", Jet(new(5000, 700, 40), new(0, 1, 0), 220, null), null);
        var shooter = new Fighter("shooter", Jet(new(5000, 0, 0), new(0, 1, 0), 240, 1.0), new DogfightPilot(Sight) { AirDensityRatio = F16FlightTests.Density / Medium.ReferenceDensityKgPerM3 });
        Fight(shooter, target, 10);
        Report("straight", shooter);
        Assert.True(shooter.Hits >= 30, $"{shooter.Hits} hits of {shooter.Fired}");
    }

    [Fact]
    public void BehindATargetBreakingAtSixGThePilotStillHitsIt()
    {
        var target = new Fighter("target", Jet(new(5000, 600, 0), new(0, 1, 0), 230, null), null) { Stick = 5.0 / 8.0 };
        var shooter = new Fighter("shooter", Jet(new(5000, 0, 0), new(0, 1, 0), 240, 1.0), new DogfightPilot(Sight) { AirDensityRatio = F16FlightTests.Density / Medium.ReferenceDensityKgPerM3 });
        target.Flight.Fly(0.0);
        // Banked 80 degrees right first, so the break is a level turn rather than a loop.
        target.Flight.Fly(0.5, 0, 1);
        Fight(shooter, target, 25);
        Report("break", shooter);
        Assert.True(shooter.Hits > 0, $"{shooter.Hits} hits of {shooter.Fired}");
    }

    [Fact]
    public void JetsMeetingNoseToNoseDoNotCollide()
    {
        var blue = new Fighter("blue", Jet(new(4000, 0, 0), new(0, 1, 0), 250, 1.0), new DogfightPilot(Sight) { AirDensityRatio = F16FlightTests.Density / Medium.ReferenceDensityKgPerM3 });
        var red = new Fighter("red", Jet(new(4000, 6000, 0), new(0, -1, 0), 250, 1.0), new DogfightPilot(Sight) { AirDensityRatio = F16FlightTests.Density / Medium.ReferenceDensityKgPerM3 });
        TraceEvery = 0.25;
        Fight(blue, red, 30, t =>
        {
            if (t < 6 || t > 11) return;
            output.WriteLine($"{t,5:F2} {blue.Command.Mode} rng {blue.Command.RangeMetres:F0} roll {blue.Command.Roll:F2} "
                             + $"pitch {blue.Command.Pitch:F2} g {blue.Command.WantedG:F1} bank {blue.Flight.BankDeg:F0} "
                             + $"Z {blue.Flight.Position.Z:F0}/{red.Flight.Position.Z:F0} X {blue.Flight.Position.X:F0}/{red.Flight.Position.X:F0}");
        });
        Report("nose to nose", blue, red);
        output.WriteLine($"closest pass {_closest:F0} m at {_closestAt:F2} s, {_closestModes}");
        Assert.True(_closest > 50, $"the jets passed {_closest:F0} m apart");
    }

    [Fact]
    public void FromAHeadOnMergeNeitherJetFliesIntoTheGround()
    {
        var blue = new Fighter("blue", Jet(new(5000, 0, 0), new(0, 1, 0), 250, 1.0), new DogfightPilot(Sight) { AirDensityRatio = F16FlightTests.Density / Medium.ReferenceDensityKgPerM3 });
        var red = new Fighter("red", Jet(new(5400, 6000, 600), new(0, -1, 0), 230, 1.0), new DogfightPilot(Sight) { AirDensityRatio = F16FlightTests.Density / Medium.ReferenceDensityKgPerM3 });
        Fight(blue, red, 90, t => output.WriteLine(
            $"{t,4:F0}s " + string.Join(" | ", new[] { blue, red }.Select(f =>
                $"{f.Name} {f.Command.Mode,-7} alt {f.Flight.Position.X,5:F0} v {Vec.Len(f.Flight.Velocity),3:F0} "
                + $"rng {f.Command.RangeMetres,5:F0} off {f.Command.OffDeg,5:F1} g {f.Command.WantedG,4:F1} "
                + $"pitch {f.Flight.PitchDeg,5:F0} bank {f.Flight.BankDeg,5:F0} hits {f.Hits}"))));
        Report("merge", blue, red);
        output.WriteLine($"closest pass {_closest:F0} m at {_closestAt:F2} s, {_closestModes}");
        Assert.True(blue.LowestMetres > 0 && red.LowestMetres > 0);
        Assert.True(_closest > 50, $"the jets passed {_closest:F0} m apart");
        Assert.True(blue.MaxAlphaDeg < 30 && red.MaxAlphaDeg < 30);
    }
}
