using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class MultiGunTests
{
    private static PackContents Read(string body)
        => PackReader.Read($"<WeaponPack Schema=\"1\">{body}</WeaponPack>", "TestPack",
                           Catalogue.Munitions, Catalogue.Sensors);

    private const string Rounds =
        """
        <Munition Name="Bolt" DisplayName="Bolt" Guidance="None" MaxRange="1500"
                  TracerEvery="1" TracerColour="1, 0.1, 0.05" TracerWidthMetres="0.3" TracerLengthMetres="5" />
        <Munition Name="Lance" DisplayName="Lance" Guidance="None" MinRange="400" MaxRange="6000" />
        <Sensor Name="Eye" DisplayName="Eye" Range="12000" />
        """;

    private static string Mount(string guns, string own = "GunMunition=\"Bolt\"", string ownMuzzles =
                                    "<Muzzle At=\"0, 1, 0.5\" /><Muzzle At=\"0, 1, -0.5\" />")
        => $"""
            <Launcher PartId="TestPack_Head" DisplayName="Head" Munition="Bolt" Sensor="Eye" {own} GunRoundsPerMinute="300">
              {ownMuzzles}
              {guns}
            </Launcher>
            """;

    private const string ALance =
        """
        <Gun Label="Heavy cannon" Munition="Lance" Ammo="40" RoundsPerMinute="30" BurstRounds="2"
             ReloadSeconds="20" MuzzleFlashEffect="RedFlash">
          <Muzzle At="0.5, 1, 0.2" />
          <Muzzle At="0.5, 1, -0.2" />
        </Gun>
        """;

    [Fact]
    public void AGunElementIsASecondCannonAfterTheLaunchersOwn()
    {
        PackContents pack = Read(Rounds + Mount(ALance));

        Assert.Empty(pack.Faults.Select(f => f.Reason));
        LauncherProfile head = Assert.Single(pack.Launchers);
        Assert.Equal(2, head.Guns.Count);
        Assert.Equal("TestPack:Bolt", head.Guns[0].Munition);

        IGunSpec lance = head.Guns[1];
        Assert.Equal("Heavy cannon", lance.Label);
        Assert.Equal("TestPack:Lance", lance.Munition);
        Assert.Equal(40, lance.Ammo);
        Assert.Equal(2, lance.BurstRounds);
        Assert.Equal(20f, lance.ReloadSeconds);
        Assert.Equal("RedFlash", lance.MuzzleFlashEffect);
        Assert.Equal(2.0, lance.RoundInterval, 9);
    }

    [Fact]
    public void BarrelsAreNumberedAcrossEveryCannonInDeclarationOrder()
    {
        LauncherProfile head = Read(Rounds + Mount(ALance)).Launchers[0];

        Assert.Equal(4, head.AllGunMuzzles.Length);
        Assert.Equal(0, head.FirstBarrelOf(0));
        Assert.Equal(2, head.FirstBarrelOf(1));
        Assert.Equal(new[] { 0, 0, 1, 1, -1 }, new[]
        {
            head.GunOfBarrel(0), head.GunOfBarrel(1), head.GunOfBarrel(2), head.GunOfBarrel(3), head.GunOfBarrel(4),
        });
        Assert.Equal(new double3(0.5, 1, 0.2), head.AllGunMuzzles[2]);
    }

    [Fact]
    public void EachCannonIsItsOwnRowInTheSwitcherAndTheComponentList()
    {
        PackContents pack = Read(Rounds + Mount(ALance));
        LauncherProfile head = pack.Launchers[0];

        Armament[] belts = WeaponFit.Of(head, pack.Sensors[0]).Armaments
                                    .Where(a => a.Kind == ArmamentKind.Belt).ToArray();
        Assert.Equal(new[] { 0, 1 }, belts.Select(b => b.Gun));
        Assert.Equal("Heavy cannon", belts[1].Label);
        Assert.Equal(40, belts[1].Capacity);

        Assert.Equal(2, pack.Components.Single().Provides.Count(p => p.Role == WeaponRole.Gun));
    }

    [Fact]
    public void AGunWithoutTheLaunchersOwnCannonIsAFault()
    {
        PackContents pack = Read(Rounds + Mount(ALance, own: "", ownMuzzles: ""));

        Assert.Contains(pack.Faults, f => f.Reason.Contains("<Gun>"));
        Assert.Empty(pack.Launchers);
    }

    [Theory]
    [InlineData("<Gun Label=\"x\"><Muzzle At=\"0, 1, 0\" /></Gun>", "Munition")]
    [InlineData("<Gun Label=\"x\" Munition=\"Lance\" />", "Muzzle")]
    [InlineData("<Gun Label=\"x\" Munition=\"Lance\" Calibre=\"3\"><Muzzle At=\"0, 1, 0\" /></Gun>", "Calibre")]
    public void AGunMissingWhatItNeedsOrCarryingWhatNothingReadsIsAFault(string gun, string named)
    {
        PackContents pack = Read(Rounds + Mount(gun));

        Assert.Contains(pack.Faults, f => f.Reason.Contains(named));
        Assert.Empty(pack.Launchers);
    }

    [Fact]
    public void ARoundsTracerLookIsReadAndAnUnsetOneIsTheDefault()
    {
        PackContents pack = Read(Rounds + Mount(""));

        MunitionProfile bolt = pack.Munitions.Single(m => m.DisplayName == "Bolt");
        Assert.Equal(new double3(1, 0.1, 0.05), bolt.TracerColour);
        Assert.Equal(0.3f, bolt.TracerWidthMetres);
        Assert.Equal(5f, bolt.TracerLengthMetres);

        MunitionProfile lance = pack.Munitions.Single(m => m.DisplayName == "Lance");
        Assert.Null(lance.TracerColour);
        Assert.Equal((float)TracerLook.GlowWidthMetres, lance.TracerWidthMetres);
        Assert.Equal(0f, lance.TracerLengthMetres);
    }

    [Theory]
    [InlineData("1, 0")]
    [InlineData("red")]
    [InlineData("1, -1, 0")]
    public void ATracerColourThatIsNotThreeNonNegativeNumbersIsAFault(string colour)
    {
        PackContents pack = Read($"<Munition Name=\"Bolt\" DisplayName=\"Bolt\" TracerColour=\"{colour}\" />");

        Assert.Contains(pack.Faults, f => f.Reason.Contains("TracerColour"));
    }

    [Fact]
    public void AFixedTracerLengthIgnoresTheExposureButNotHowFarTheRoundHasFlown()
    {
        Assert.Equal(5.0, TracerLook.LengthMetres(450.0, 1.0, 1000.0, 5.0));
        Assert.Equal(5.0, TracerLook.LengthMetres(450.0, 0.0, 1000.0, 5.0));
        Assert.Equal(2.0, TracerLook.LengthMetres(450.0, 1.0, 2.0, 5.0));
        Assert.Equal(18.0, TracerLook.LengthMetres(450.0, 1.0, 1000.0), 9);
    }

    [Fact]
    public void AWiderTracerFillsMorePixelsAtTheSameRange()
    {
        Assert.Equal(TracerLook.Core(100.0), TracerLook.Core(100.0, TracerLook.GlowWidthMetres));
        Assert.Equal(30.0, TracerLook.Core(100.0, 0.3).WidthPixels, 9);
    }

    [Fact]
    public void AutoEngageTakesTheFirstCannonWithRoundsWhoseRangeHoldsTheTarget()
    {
        (bool, double, double)[] guns = [(true, 0, 1500), (true, 400, 6000)];

        Assert.Equal(0, FireGate.ChooseGun(0, 800, guns));
        Assert.Equal(1, FireGate.ChooseGun(0, 3000, guns));
        Assert.Equal(1, FireGate.ChooseGun(1, 9000, guns));

        guns[0] = (false, 0, 1500);
        Assert.Equal(1, FireGate.ChooseGun(0, 800, guns));

        guns[1] = (false, 400, 6000);
        Assert.Equal(0, FireGate.ChooseGun(0, 800, guns));
    }
}
