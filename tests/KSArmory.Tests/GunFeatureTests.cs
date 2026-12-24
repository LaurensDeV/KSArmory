using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class GunFeatureTests
{
    private const double Frame = 1.0 / 60.0;

    private static GunProfile Gun(float spinUp = 0f, float perShot = 0f, float loss = 0f, float max = 0f,
                                  float reload = 0f, params GunBelt[] extra) => new()
    {
        Label = "test",
        Munition = "HE",
        Muzzles = [new(1, 0, 0)],
        Ammo = 600,
        RoundsPerMinute = 1200f,
        BurstRounds = 20,
        BurstGapSeconds = 0.5f,
        SpinUpSeconds = spinUp,
        HeatPerShot = perShot,
        HeatLossPerSecond = loss,
        MaxHeat = max,
        ReloadSeconds = reload,
        ExtraBelts = extra,
    };

    private static GunChannel Loaded(GunProfile gun)
    {
        GunChannel channel = new();
        channel.Fill(gun);
        return channel;
    }

    // Seconds of trigger until a round leaves.
    private static double UntilTheFirstRound(GunChannel channel, GunProfile gun, bool held = true, double dt = Frame)
    {
        for (int i = 0; i < 1000; i++)
        {
            if (channel.Step(dt, held || i == 0, gun) > 0) return (i + 1) * dt;
        }
        return double.NaN;
    }

    [Theory]
    [InlineData(1.0 / 60.0)]
    [InlineData(1.0 / 15.0)]
    [InlineData(0.004)]
    public void TheFirstRoundWaitsForTheBarrels(double dt)
    {
        GunProfile gun = Gun(spinUp: 0.8f);

        Assert.InRange(UntilTheFirstRound(Loaded(gun), gun, dt: dt), 0.8, 0.8 + 2.0 * dt + 1e-6);
        Assert.Equal(dt, UntilTheFirstRound(Loaded(Gun()), Gun(), dt: dt), 9);
    }

    /// <summary>One press of the trigger lasts a frame, so the burst has to outlive it while the barrels come up.</summary>
    [Fact]
    public void OnePressFiresTheWholeBurstOnceTheBarrelsAreUp()
    {
        GunProfile gun = Gun(spinUp: 0.8f);
        GunChannel channel = Loaded(gun);

        int fired = channel.Step(Frame, wantToFire: true, gun);
        Assert.True(channel.SpinningUp);
        Assert.False(channel.Firing);

        for (int i = 0; i < 300; i++) fired += channel.Step(Frame, wantToFire: false, gun);
        Assert.Equal(20, fired);
        Assert.Equal(0.0, channel.Spin);
    }

    [Fact]
    public void BarrelsStillTurningStartTheNextBurstSooner()
    {
        GunProfile gun = Gun(spinUp: 0.8f);
        GunChannel channel = Loaded(gun);

        UntilTheFirstRound(channel, gun);
        for (int i = 0; i < 40 || channel.BurstRemaining > 0; i++) channel.Step(Frame, wantToFire: false, gun);
        double again = UntilTheFirstRound(channel, gun);

        Assert.InRange(again, 0.05, 0.75);
    }

    [Fact]
    public void SpinningUpBanksNoRounds()
    {
        GunProfile gun = Gun(spinUp: 1f);
        GunChannel channel = Loaded(gun);

        int most = 0;
        for (int i = 0; i < 90; i++) most = Math.Max(most, channel.Step(Frame, wantToFire: true, gun));
        Assert.Equal(1, most);
    }

    [Fact]
    public void AGunStopsOnItsHeatAndWaitsUntilItHasCooledWellBelow()
    {
        // 20 rounds a second at 10 each against 30 lost: a net 170 a second, so 600 is reached in 3.5 s of fire.
        GunProfile gun = Gun(perShot: 10f, loss: 30f, max: 600f);
        gun.BurstRounds = 200;
        GunChannel channel = Loaded(gun);

        int fired = 0;
        double firing = 0.0;
        while (!channel.Overheated && firing < 20.0)
        {
            fired += channel.Step(Frame, wantToFire: true, gun);
            firing += Frame;
        }
        Assert.InRange(firing, 3.2, 3.9);
        Assert.InRange(fired, 65, 75);
        Assert.Equal(0, channel.BurstRemaining);

        double cooling = 0.0;
        while (channel.Step(Frame, wantToFire: true, gun) == 0 && cooling < 60.0) cooling += Frame;
        Assert.InRange(cooling, 13.0, 14.0);   // 600 down to 200 at 30 a second
    }

    [Fact]
    public void AGunWithNoHeatLimitFiresItsBeltOut()
    {
        GunProfile gun = Gun(perShot: 1000f);
        gun.BurstRounds = 600;
        GunChannel channel = Loaded(gun);

        int fired = 0;
        for (int i = 0; i < 60 * 31; i++) fired += channel.Step(Frame, wantToFire: true, gun);
        Assert.Equal(600, fired);
    }

    [Fact]
    public void EachBeltIsSpentAndReplacedOnItsOwn()
    {
        GunProfile gun = Gun(reload: 2f, extra: new GunBelt("AP", 5, 0f));
        GunChannel channel = Loaded(gun);

        channel.Feed(1, gun);
        int fired = 0;
        for (int i = 0; i < 60; i++) fired += channel.Step(Frame, wantToFire: true, gun);
        Assert.Equal(5, fired);
        Assert.True(channel.IsEmpty);
        Assert.Equal(600, channel.AmmoOf(0));

        channel.Feed(0, gun);
        Assert.False(channel.IsEmpty);

        // The dry one refills while the other feeds.
        int replaced = -1;
        for (int i = 0; i < 125; i++) replaced = Math.Max(replaced, channel.Reload(Frame, gun));
        Assert.Equal(1, replaced);
        Assert.Equal(5, channel.AmmoOf(1));
    }

    [Fact]
    public void ChangingBeltsEndsTheBurst()
    {
        GunProfile gun = Gun(extra: new GunBelt("AP", 50, 0f));
        GunChannel channel = Loaded(gun);

        channel.Step(0.1, wantToFire: true, gun);
        Assert.True(channel.BurstRemaining > 0);

        channel.Feed(1, gun);
        Assert.Equal(0, channel.BurstRemaining);
        Assert.Equal(0, channel.Step(Frame, wantToFire: true, gun));

        channel.Feed(7, gun);
        Assert.Equal(1, channel.Belt);
    }

    [Fact]
    public void EightRoundsInTenLandInsideTheStatedCone()
    {
        const double cone = 0.004;
        double3 axis = Vec.Unit(new double3(0.3, -0.8, 0.5));

        int inside = 0;
        double3 sum = Vec.Zero;
        for (int i = 0; i < 20000; i++)
        {
            double3 away = GunDispersion.Scatter(axis, cone, gun: 3, round: i);
            Assert.Equal(1.0, Vec.Len(away), 9);
            if (Vec.AngleBetween(away, axis) <= cone) inside++;
            sum += away;
        }

        Assert.InRange(inside / 20000.0, 0.79, 0.81);
        Assert.InRange(Vec.AngleBetween(sum, axis), 0.0, cone * 0.02);
    }

    [Fact]
    public void ARoundIsScatteredTheSameWayEachTimeAndNotTheWayAnotherIs()
    {
        double3 axis = new(0, 1, 0);

        Assert.Equal(GunDispersion.Scatter(axis, 0.01, 1, 7), GunDispersion.Scatter(axis, 0.01, 1, 7));
        Assert.NotEqual(GunDispersion.Scatter(axis, 0.01, 1, 7), GunDispersion.Scatter(axis, 0.01, 1, 8));
        Assert.NotEqual(GunDispersion.Scatter(axis, 0.01, 1, 7), GunDispersion.Scatter(axis, 0.01, 2, 7));
        Assert.Equal(axis, GunDispersion.Scatter(axis, 0.0, 1, 7));
    }

    private const string Mount =
        """
        <WeaponPack Schema="1">
          <Munition Name="HE" DisplayName="HE" Guidance="None" MaxRange="1500" />
          <Munition Name="AP" DisplayName="AP" Guidance="None" MaxRange="1800" />
          <Sensor Name="Eye" DisplayName="Eye" Range="12000" />
          <Launcher PartId="Pack_Gun" DisplayName="Gun" Munition="HE" Sensor="Eye" GunMunition="HE" GunAmmo="300"
                    GunRoundMassKg="0.5" GunDispersionDeg="0.2" GunSpinUpSeconds="0.4" GunHeatPerShot="8"
                    GunHeatLossPerSecond="100" GunMaxHeat="900">
            <Muzzle At="0, 1, 0" />
            <Belt Munition="AP" Ammo="120" RoundMassKg="0.7" />
            <Gun Label="Coax" Munition="AP" DispersionDeg="0.5" SpinUpSeconds="0.1" MaxHeat="50" HeatPerShot="1" COOLING>
              <Muzzle At="0, 1, 0.3" />
              <Belt Munition="HE" />
            </Gun>
          </Launcher>
        </WeaponPack>
        """;

    private static PackContents Read(string cooling)
        => PackReader.Read(Mount.Replace("COOLING", cooling), "Pack", Catalogue.Munitions, Catalogue.Sensors);

    [Fact]
    public void ADefinitionStatesItAll()
    {
        PackContents pack = Read("HeatLossPerSecond=\"5\"");
        Assert.Empty(pack.Faults.Select(f => f.ToString()));

        LauncherProfile launcher = Assert.Single(pack.Launchers);
        IGunSpec gun = launcher.Guns[0];
        Assert.Equal([new GunBelt("Pack:HE", 300, 0.5f), new GunBelt("Pack:AP", 120, 0.7f)], gun.Belts);
        Assert.Equal((0.2f, 0.4f, 8f, 100f, 900f),
                     (gun.DispersionDeg, gun.SpinUpSeconds, gun.HeatPerShot, gun.HeatLossPerSecond, gun.MaxHeat));

        IGunSpec coax = launcher.Guns[1];
        Assert.Equal(["Pack:AP", "Pack:HE"], coax.Belts.Select(b => b.Munition));
        Assert.Equal((0.5f, 0.1f, 1f, 5f, 50f),
                     (coax.DispersionDeg, coax.SpinUpSeconds, coax.HeatPerShot, coax.HeatLossPerSecond, coax.MaxHeat));
    }

    [Fact]
    public void AGunThatWouldNeverCoolIsRefused()
        => Assert.Contains(Read("").Faults, f => f.Reason.Contains("never fire again"));

    [Fact]
    public void TheOldGunsAreUntouched()
    {
        foreach (IGunSpec gun in Catalogue.Launchers.SelectMany(l => l.Guns))
        {
            Assert.Single(gun.Belts);
            Assert.Equal((0f, 0f, 0f), (gun.DispersionDeg, gun.SpinUpSeconds, gun.MaxHeat));
        }
    }

    [Fact]
    public void TheChosenBeltComesBackWithTheSettings()
    {
        SystemConfig config = new();
        config.FeedGun(1, 2);
        Assert.Equal((0, 2, 0), (config.BeltOf(0), config.BeltOf(1), config.BeltOf(5)));

        SystemSettings saved = SystemSettings.From(config);
        Assert.True(saved.Differs(new SystemSettings()));

        SystemConfig loaded = new();
        saved.ApplyTo(loaded);
        Assert.Equal(2, loaded.BeltOf(1));
        Assert.False(saved.Differs(SystemSettings.From(loaded)));
    }
}
