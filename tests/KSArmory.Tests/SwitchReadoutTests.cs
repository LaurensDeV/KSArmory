using Xunit;

namespace KSArmory.Tests;

public class SwitchReadoutTests
{
    private static F35BActuators Jet(bool hovering, double? airspeed)
    {
        F35BActuators jet = new() { Airspeed = airspeed };
        if (hovering) jet.StartHovering();
        jet.HoverCommanded = !hovering;
        return jet;
    }

    private static void Run(F35BActuators jet, double seconds)
    {
        for (double t = 0.0; t < seconds; t += 0.02) jet.Step(0.02, 0.0, 0.0, 0.0);
    }

    [Fact]
    public void ItSaysNothingWithNothingUnderWay()
    {
        F35BActuators jet = new() { Airspeed = 200.0 };
        Assert.Null(SwitchReadout.For(jet));
        jet.StartHovering();
        Assert.Null(SwitchReadout.For(jet));
    }

    [Fact]
    public void HeldPartWayItSaysWhatSpeedItIsWaitingFor()
    {
        F35BActuators jet = Jet(hovering: true, airspeed: 40.0);
        Run(jet, 60.0);

        SwitchReadout shown = SwitchReadout.For(jet)!;
        Assert.InRange(shown.Share, 0.2, 0.6);
        Assert.Contains("40 of 115 m/s", shown.Line);
        Assert.Null(shown.Wants);

        jet.Airspeed = F35BRig.WingBorneSpeed;
        Run(jet, 10.0);
        Assert.Null(SwitchReadout.For(jet));
    }

    [Fact]
    public void TooFastToHoverItSaysSo()
    {
        F35BActuators jet = Jet(hovering: false, airspeed: 180.0);
        Run(jet, 20.0);
        Assert.Contains("180", SwitchReadout.For(jet)!.Wants);
        Assert.Contains("130", SwitchReadout.For(jet)!.Wants);

        jet.Airspeed = 100.0;
        Assert.Null(SwitchReadout.For(jet)!.Wants);
        Run(jet, 10.0);
        Assert.Null(SwitchReadout.For(jet));
    }

    [Fact]
    public void VSaysWhatItWouldTurnBackTo()
    {
        Assert.Contains("hover", SwitchReadout.For(Jet(hovering: true, 40.0))!.Key);
        Assert.Contains("forward", SwitchReadout.For(Jet(hovering: false, 40.0))!.Key);
    }
}
