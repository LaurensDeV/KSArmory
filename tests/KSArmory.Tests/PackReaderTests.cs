using System.Globalization;
using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// Mostly what the reader refuses: every refusal it declines to make is a weapon that loads wrong
/// and flies with nothing on screen to show for it.
/// </summary>
public class PackReaderTests
{
    private static readonly MunitionProfile[] NoRounds = [];
    private static readonly SensorProfile[] NoSets = [];

    private static PackContents Read(string xml, string source = "TestPack")
        => PackReader.Read(xml, source, Catalogue.Munitions, Catalogue.Sensors);

    private static string Wrap(string body) => $"<WeaponPack Schema=\"1\">{body}</WeaponPack>";

    private const string ARound =
        """<Munition Name="Dart" DisplayName="Dart" Guidance="Seeker" MaxRange="9000" />""";

    private const string ASet =
        """<Sensor Name="Eye" DisplayName="Eye" Range="12000" />""";

    private const string ARail =
        """
        <Launcher PartId="TestPack_Prefab_Rail" DisplayName="Test rail"
                  Munition="Dart" Sensor="Eye">
          <Tube Position="0, 0, 0.9" Direction="1, 0, 0" />
        </Launcher>
        """;

    [Fact]
    public void ABeltsTracersAreReadOffTheRound()
    {
        PackContents pack = Read(Wrap(
            """<Munition Name="Shell" DisplayName="Shell" Guidance="None" TracerEvery="5" TracerBurnSeconds="2.5" />"""));

        MunitionProfile round = Assert.Single(pack.Munitions);
        Assert.Equal(5, round.TracerEvery);
        Assert.Equal(2.5f, round.TracerBurnSeconds);
    }

    // An unguided round flies whatever motor it declares, so one that declares none must not get a missile's.
    [Theory]
    [InlineData("None")]
    [InlineData("Inertial")]
    public void AReleasedRoundThatNamesNoMotorHasNone(string guidance)
    {
        MunitionProfile round = Assert.Single(Read(Wrap(
            $"""<Munition Name="Shell" DisplayName="Shell" Guidance="{guidance}" />""")).Munitions);

        Assert.Equal((0f, 0f), (round.BoostSeconds, round.BoostAccel));
    }

    [Fact]
    public void AMissileThatNamesNoMotorHasTheDefaultOne()
    {
        MunitionProfile round = Assert.Single(Read(Wrap(ARound)).Munitions);

        Assert.Equal((2.4f, 520f), (round.BoostSeconds, round.BoostAccel));
    }

    [Fact]
    public void ARoundAndALauncherNameTheirOwnEffectsAndNamingNoneLeavesKSArmorys()
    {
        PackContents pack = Read(Wrap(
            """<Munition Name="Fancy" DisplayName="Fancy" BurstEffect="MyBurst" PlumeEffect="MyPlume" />"""
            + ARound + ASet
            + AChinGun.Replace("GunSoundId=", "MuzzleFlashEffect=\"MyFlash\" GunSoundId=")));

        Assert.Empty(pack.Faults);
        MunitionProfile fancy = pack.Munitions.Single(m => m.DisplayName == "Fancy");
        Assert.Equal(("MyBurst", "MyPlume"), (fancy.BurstEffect, fancy.PlumeEffect));
        Assert.Equal("MyFlash", Assert.Single(pack.Launchers).MuzzleFlashEffect);

        MunitionProfile plain = pack.Munitions.Single(m => m.DisplayName == "Dart");
        Assert.Equal((null, null), (plain.BurstEffect, plain.PlumeEffect));
    }

    [Fact]
    public void AWholePackComesThroughWithItsNumbers()
    {
        PackContents pack = Read(Wrap(ARound + ASet + ARail));

        Assert.Empty(pack.Faults);
        Assert.Equal(3, pack.Accepted);

        MunitionProfile round = Assert.Single(pack.Munitions);
        Assert.Equal(GuidanceMode.Seeker, round.Guidance);
        Assert.Equal(9000f, round.MaxRange);

        // Untouched fields keep the profile's own default rather than zero, which is what lets a
        // pack state only what differs and what makes a field added later invisible to it.
        Assert.Equal(new MunitionProfile { Name = "x", DisplayName = "x" }.DragK, round.DragK);

        LauncherProfile rail = Assert.Single(pack.Launchers);
        Assert.Equal(1, rail.TubeCount);
        Assert.True(rail.Tubes[0].HasOwnDirection);
        Assert.Equal(0.9, rail.Tubes[0].Position.Z, 9);
    }

    [Fact]
    public void APacksOwnNamesCarryThePackAndItsReferencesFindThem()
    {
        PackContents pack = Read(Wrap(ARound + ASet + ARail));

        Assert.Equal("TestPack:Dart", pack.Munitions[0].Name);
        Assert.Equal("TestPack:Eye", pack.Sensors[0].Name);
        Assert.Equal("TestPack:Dart", pack.Launchers[0].Munition);
        Assert.Equal("TestPack:Eye", pack.Launchers[0].Sensor);
    }

    /// <summary>
    /// Two packs shipping a round of the same name are two rounds. Without the qualifier the
    /// second registers under a name the first already holds and one of them silently wins.
    /// </summary>
    [Fact]
    public void TwoPacksNamingARoundAlikeProduceTwoDifferentRounds()
    {
        MunitionProfile mine = Read(Wrap(ARound), "PackA").Munitions[0];
        MunitionProfile theirs = Read(Wrap(ARound), "PackB").Munitions[0];

        Assert.NotEqual(mine.Name, theirs.Name);
    }

    [Fact]
    public void APackCanFireOneOfTheBuiltInRounds()
    {
        PackContents pack = Read(Wrap(
            ASet + """
            <Launcher PartId="TestPack_Prefab_Gun" DisplayName="Test mount"
                      Munition="KSArmory:20MM" Sensor="Eye" GunMunition="KSArmory:20MM">
              <Muzzle At="0, 0.1, 1.2" />
            </Launcher>
            """));

        Assert.Empty(pack.Faults);

        // The built-ins keep bare keys, so the prefix is stripped: kept, the launcher would hold a
        // name the catalogue cannot answer.

        Assert.Equal("20MM", pack.Launchers[0].Munition);
        Assert.True(pack.Launchers[0].HasCannon);
    }

    [Fact]
    public void ALauncherBringsTheComponentRowThatMakesItVisible()
    {
        PackContents pack = Read(Wrap(ARound + ASet + ARail));

        ComponentProfile component = Assert.Single(pack.Components);
        Assert.Equal(pack.Launchers[0].PartId, component.PartId);
        Assert.Equal(WeaponRole.Launcher, component.Role);
        Assert.Contains(component.Provides, p => p.Role == WeaponRole.FireControl);
        Assert.Contains(component.Provides, p => p.Role == WeaponRole.Sensor && p.DisplayName == "Eye");
    }

    [Fact]
    public void AFireControlLabelNamesTheRowAndAbsentItFollowsTheDisplayName()
    {
        string labelled = ARail.Replace("<Launcher ", "<Launcher FireControlLabel=\"Rail fire control\" ");

        ComponentProfile named = Assert.Single(Read(Wrap(ARound + ASet + labelled)).Components);
        ComponentProfile plain = Assert.Single(Read(Wrap(ARound + ASet + ARail)).Components);

        Assert.Equal("Rail fire control", Assert.Single(named.Provides, p => p.Role == WeaponRole.FireControl).DisplayName);
        Assert.Equal($"{Read(Wrap(ARound + ASet + ARail)).Launchers[0].DisplayName} fire control",
                     Assert.Single(plain.Provides, p => p.Role == WeaponRole.FireControl).DisplayName);
    }

    private const string AChinGun =
        """
        <Launcher PartId="TestPack_Prefab_Chin" DisplayName="Chin gun" Munition="Dart" Sensor="Eye"
                  TurretMarker="Yoke" GunsMarker="Gun" GunPivotFromTurret="0.3, -0.1, 0"
                  GunMunition="Dart" GunBarrelMarker="Barrel"
                  GunCylinderMarker="Cyl" GunCylinderPinFromTurret="0.03, 0.37, 0"
                  GunRodMarker="Rod" GunRodPinFromTurret="0.33, 0.37, 0"
                  GunFeedMarker="Belt" GunFeedPivotFromTurret="0.06, -0.1, 0" GunFeedRatio="0.2"
                  GunRotorMarker="Barrels" GunRotorPivotFromTurret="0.5, 0.7, 0"
                  GunRotorSpinUpSeconds="0.3" GunRotorSpinDownSeconds="1.5"
                  GunRecoilMetres="0.3" GunRecoilSeconds="0.1" GunReturnSeconds="0.5"
                  TraverseLimitDeg="110" GunSoundId="Loop" GunshotSoundId="Bang">
          <Muzzle At="0, 2.6, 0" />
        </Launcher>
        """;

    [Fact]
    public void AGunsArticulationAndSoundsAreReadAsDeclared()
    {
        PackContents pack = Read(Wrap(ARound + ASet + AChinGun));
        Assert.Empty(pack.Faults);
        LauncherProfile gun = Assert.Single(pack.Launchers);

        Assert.Equal(("Barrel", "Cyl", "Rod", "Belt", "Barrels"),
                     (gun.GunBarrelMarker, gun.GunCylinderMarker, gun.GunRodMarker, gun.GunFeedMarker, gun.GunRotorMarker));
        Assert.Equal(0.37, gun.GunCylinderPinFromTurret.Y, 9);
        Assert.Equal(0.33, gun.GunRodPinFromTurret.X, 9);
        Assert.Equal(0.06, gun.GunFeedPivotFromTurret.X, 9);
        Assert.Equal(0.2, gun.GunFeedRatio, 9);
        Assert.Equal(0.7, gun.GunRotorPivotFromTurret.Y, 9);
        Assert.Equal((0.3f, 1.5f), (gun.GunRotorSpinUpSeconds, gun.GunRotorSpinDownSeconds));
        Assert.Equal((0.3f, 0.1f, 0.5f), (gun.GunRecoilMetres, gun.GunRecoilSeconds, gun.GunReturnSeconds));
        Assert.Equal(110f, gun.TraverseLimitDeg);
        Assert.Equal(("Loop", "Bang"), (gun.GunSoundId, gun.GunshotSoundId));
    }

    [Theory]
    [InlineData("GunCylinderPinFromTurret")]
    [InlineData("GunRodPinFromTurret")]
    [InlineData("GunFeedPivotFromTurret")]
    [InlineData("GunRotorPivotFromTurret")]
    public void ALinkageMarkerWithNoPinIsRefused(string pin)
    {
        string unpinned = System.Text.RegularExpressions.Regex.Replace(AChinGun, $"{pin}=\"[^\"]*\"", "");

        PackContents pack = Read(Wrap(ARound + ASet + unpinned));

        Assert.Empty(pack.Launchers);
        Assert.Contains(pack.Faults, f => f.Reason.Contains(pin));
    }

    [Fact]
    public void ADirectorsAndAnInfraredSetsSensorFieldsAreRead()
    {
        PackContents pack = Read(Wrap(
            """
            <Sensor Name="Eye" DisplayName="Eye" CuedOnly="true" />
            <Sensor Name="Heat" DisplayName="Heat" Infrared="true" IrThresholdWPerM2="1e-6" LookDownPenalty="10" />
            """));

        Assert.Empty(pack.Faults);
        Assert.True(pack.Sensors[0].CuedOnly);
        Assert.False(pack.Sensors[1].CuedOnly);
        Assert.True(pack.Sensors[1].Infrared);
        Assert.Equal((1e-6f, 10f), (pack.Sensors[1].IrThresholdWPerM2, pack.Sensors[1].LookDownPenalty));
    }

    private const string AMast =
        """
        <Optic PartId="TestPack_Prefab_Mast" DisplayName="Mast sight" Sensor="Eye"
               BaseMarker="Base" HeadMarker="Head" HeadPivot="0.6, 0, 0" />
        """;

    [Fact]
    public void ADirectorStandingAloneBringsItsOwnCameraRow()
    {
        PackContents pack = Read(Wrap(ASet + AMast));

        ComponentProfile row = Assert.Single(pack.Components);
        Assert.Equal(("TestPack_Prefab_Mast", WeaponRole.Camera, "Mast sight"), (row.PartId, row.Role, row.DisplayName));
    }

    // A director on a launcher's own part is that launcher's to declare, with <Provides>.
    [Fact]
    public void ADirectorOnALaunchersPartBringsNoSecondRow()
    {
        string onTheRail = AMast.Replace("TestPack_Prefab_Mast", "TestPack_Prefab_Rail");

        PackContents pack = Read(Wrap(ARound + ASet + ARail + onTheRail));

        Assert.Equal(WeaponRole.Launcher, Assert.Single(pack.Components).Role);
    }

    [Fact]
    public void ASearchSetIsReadWithItsSensorRowNamedByPanelName()
    {
        PackContents pack = Read(Wrap(ASet +
            """
            <SearchSet PartId="TestPack_Prefab_Irst" DisplayName="IRST" Sensor="Eye"
                       PanelName="Infrared search" HeadMarker="Head" HeadPivot="0.1, 0.2, 0"
                       HeadTravelDeg="50" ScanPeriodSeconds="4" />
            """));

        Assert.Empty(pack.Faults);
        SearchSetProfile set = Assert.Single(pack.SearchSets);
        Assert.Equal(("Head", 50f, 4f), (set.HeadMarker, set.HeadTravelDeg, set.ScanPeriodSeconds));
        Assert.Equal("TestPack:Eye", set.Sensor);

        ComponentProfile row = Assert.Single(pack.Components);
        Assert.Equal((WeaponRole.Sensor, "Infrared search"), (row.Role, row.DisplayName));
    }

    private const string AFlare =
        """<Decoy Name="Spark" DisplayName="Spark" Kind="Flare" MassKg="0.4" PeakSignature="25" LifeSeconds="4.5" DragPerMetre="0.004" />""";

    [Fact]
    public void ADispenserTakesItsKindFromItsDecoyAndBringsACountermeasuresRow()
    {
        PackContents pack = Read(Wrap(AFlare +
            """<Dispenser PartId="TestPack_Prefab_Pod" DisplayName="Flare pod" Decoy="Spark" Count="15" EjectSpeed="20" />"""));

        Assert.Empty(pack.Faults);
        DecoyProfile decoy = Assert.Single(pack.Decoys);
        Assert.Equal(("TestPack:Spark", DecoyKind.Flare, 25f, 4.5f), (decoy.Name, decoy.Kind, decoy.PeakSignature, decoy.LifeSeconds));

        DispenserProfile pod = Assert.Single(pack.Dispensers);
        Assert.Equal((DecoyKind.Flare, "TestPack:Spark", 15, 20f), (pod.Kind, pod.Decoy, pod.Count, pod.EjectSpeed));

        ComponentProfile row = Assert.Single(pack.Components);
        Assert.Equal((WeaponRole.Countermeasures, "Flare pod"), (row.Role, row.DisplayName));
    }

    [Fact]
    public void ADispenserStatingAKindItsDecoyIsNotIsRefused()
    {
        PackContents pack = Read(Wrap(AFlare +
            """<Dispenser PartId="TestPack_Prefab_Pod" DisplayName="Pod" Decoy="Spark" Kind="Chaff" />"""));

        Assert.Empty(pack.Dispensers);
        Assert.Contains(pack.Faults, f => f.Element == "Dispenser" && f.Reason.Contains("Flare"));
    }

    [Fact]
    public void ADispenserNamingNoDecoyAnywhereIsRefused()
    {
        PackContents pack = Read(Wrap("""<Dispenser PartId="TestPack_Prefab_Pod" DisplayName="Pod" Decoy="Nothing" />"""));

        Assert.Empty(pack.Dispensers);
        Assert.Contains(pack.Faults, f => f.Element == "Dispenser");
    }

    [Fact]
    public void ADecoyWithNoKindIsRefused()
    {
        PackContents pack = Read(Wrap("""<Decoy Name="Spark" DisplayName="Spark" />"""));

        Assert.Empty(pack.Decoys);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("Kind"));
    }

    private const string ALaserHead =
        """
        <Optic PartId="TestPack_Prefab_Laser" DisplayName="Laser head" Sensor="Eye"
               BaseMarker="Base" HeadMarker="Head" HeadPivot="0, 2.5, 0">
          <Beam PowerWatts="2e6" ApertureMetres="1.2" ShotSeconds="3" />
        </Optic>
        """;

    private const string ALaser =
        """
        <Launcher PartId="TestPack_Prefab_Laser" DisplayName="Laser" Sensor="Eye"
                  FiresBeam="true" BeamArmamentLabel="Beam" MintRows="false">
          <Provides Role="Camera" DisplayName="Laser head" />
          <Provides Role="FireControl" DisplayName="Laser fire control" />
        </Launcher>
        """;

    [Fact]
    public void ABeamWeaponNeedsNoRoundAndFiresItsHeadsBeam()
    {
        PackContents pack = Read(Wrap(ASet + ALaserHead + ALaser));

        Assert.Empty(pack.Faults);
        LauncherProfile laser = Assert.Single(pack.Launchers);
        Assert.True(laser.FiresBeam);
        Assert.Equal(("", "Beam"), (laser.Munition, laser.BeamArmamentLabel));

        BeamProfile beam = Assert.Single(pack.Optics).Beam!;
        Assert.Equal((2e6f, 1.2f, 3f), (beam.PowerWatts, beam.ApertureMetres, beam.ShotSeconds));
        Assert.Equal(new BeamProfile().ChemicalSeconds, beam.ChemicalSeconds);
    }

    [Fact]
    public void MintRowsFalseListsExactlyTheDeclaredRows()
    {
        ComponentProfile row = Assert.Single(Read(Wrap(ASet + ALaserHead + ALaser)).Components);

        Assert.Equal([(WeaponRole.Camera, "Laser head"), (WeaponRole.FireControl, "Laser fire control")],
                     row.Provides.Select(p => (p.Role, p.DisplayName)));
    }

    [Fact]
    public void ABeamWeaponWhoseHeadCarriesNoBeamIsRefused()
    {
        string noBeam = ALaserHead.Replace("<Beam PowerWatts=\"2e6\" ApertureMetres=\"1.2\" ShotSeconds=\"3\" />", "");

        PackContents pack = Read(Wrap(ASet + noBeam + ALaser));

        Assert.Empty(pack.Launchers);
        Assert.DoesNotContain(pack.Components, c => c.Role == WeaponRole.Launcher);
        Assert.Contains(pack.Faults, f => f.Element == "Launcher" && f.Reason.Contains("<Beam>"));
    }

    [Fact]
    public void AHeadCarriesOneBeam()
    {
        string twoBeams = ALaserHead.Replace("<Beam ", "<Beam /><Beam ");

        Assert.Contains(Read(Wrap(ASet + twoBeams)).Faults, f => f.Reason.Contains("one beam"));
    }

    [Fact]
    public void ARoundsStepsAndYieldCeilingAreRead()
    {
        PackContents pack = Read(Wrap(
            """<Munition Name="Rv" DisplayName="Rv" SubStepSeconds="0.001" PreferredStepSeconds="0.18" MaxChargeKg="3e8" />"""));

        Assert.Empty(pack.Faults);
        MunitionProfile rv = Assert.Single(pack.Munitions);
        Assert.Equal((0.001f, 0.18f, 3e8f), (rv.SubStepSeconds, rv.PreferredStepSeconds, rv.MaxChargeKg));
    }

    private const string ABus =
        """
        <Launcher PartId="TestPack_Prefab_Bus" DisplayName="Bus" Munition="Dart" Sensor="Eye"
                  TrimAccelerationMetresPerSecond2="0.4" TrimWorstAxisExhaustVelocity="2059.4"
                  HopEngineThrustNewtons="6800" HopEngineExhaustVelocity="2996"
                  HopEngineAccelerationMetresPerSecond2="1.7">
          <Tube Position="3, 0.8, 0" Direction="1, 0, 0" />
          <ReleaseSpin RateDegPerSecond="-180" SpinUpSeconds="0.6" IgnitionSeconds="2">
            <Nozzle Mouth="-0.9, 0.1, 0.1" Exhaust="-0.7, -0.5, 0.5" />
            <Nozzle Mouth="-0.9, -0.1, -0.1" Exhaust="-0.7, 0.5, -0.5" />
          </ReleaseSpin>
        </Launcher>
        """;

    [Fact]
    public void ABussTrimHopAndReleaseSpinAreRead()
    {
        PackContents pack = Read(Wrap(ARound + ASet + ABus));

        Assert.Empty(pack.Faults);
        LauncherProfile bus = Assert.Single(pack.Launchers);
        Assert.Equal((0.4, 2059.4), (bus.TrimAccelerationMetresPerSecond2, bus.TrimWorstAxisExhaustVelocity));
        Assert.Equal((6800.0, 2996.0, 1.7),
                     (bus.HopEngineThrustNewtons, bus.HopEngineExhaustVelocity, bus.HopEngineAccelerationMetresPerSecond2));

        RoundSpin spin = bus.ReleaseSpin!;
        Assert.Equal((-180.0, 0.6, 2.0), (spin.RateDegPerSecond, spin.SpinUpSeconds, spin.IgnitionSeconds));
        Assert.Equal(2, spin.Nozzles.Length);
        Assert.Equal(-0.5, spin.Nozzles[0].ExhaustBody.Y, 9);
    }

    [Fact]
    public void ALauncherWithoutTheBusFieldsHasNoneOfThem()
    {
        LauncherProfile rail = Assert.Single(Read(Wrap(ARound + ASet + ARail)).Launchers);

        Assert.True(double.IsNaN(rail.TrimAccelerationMetresPerSecond2));
        Assert.True(double.IsNaN(rail.HopEngineThrustNewtons));
        Assert.Null(rail.ReleaseSpin);
    }

    [Fact]
    public void AReleaseSpinWithNoRateIsRefused()
    {
        string noRate = ABus.Replace("RateDegPerSecond=\"-180\" ", "");

        PackContents pack = Read(Wrap(ARound + ASet + noRate));

        Assert.Empty(pack.Launchers);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("RateDegPerSecond"));
    }

    [Fact]
    public void AMidcourseAndATerminalModeAreRead()
    {
        PackContents pack = Read(Wrap(
            """
            <Munition Name="Slammer" DisplayName="Slammer" Guidance="CommandLink" SeekerBand="Radar">
              <Terminal Guidance="Seeker" RangeMetres="16000" AfterSeconds="30" />
            </Munition>
            """));

        Assert.Empty(pack.Faults);
        TerminalPhase phase = Assert.Single(pack.Munitions).Terminal!.Value;
        Assert.Equal((GuidanceMode.Seeker, 16_000f, 30f), (phase.Guidance, phase.RangeMetres, phase.AfterSeconds));
    }

    [Theory]
    [InlineData("""<Terminal Guidance="Seeker" />""", "RangeMetres")]
    [InlineData("""<Terminal RangeMetres="16000" />""", "Guidance")]
    [InlineData("""<Terminal Guidance="CommandLink" RangeMetres="16000" />""", "already flies")]
    [InlineData("""<Terminal Guidance="Seeker" RangeMetres="16000" /><Terminal Guidance="Inertial" AfterSeconds="4" />""",
                "hands over once")]
    public void AHandoverThatChangesNothingIsRefused(string terminal, string reason)
    {
        PackContents pack = Read(Wrap(
            $"""<Munition Name="Slammer" DisplayName="Slammer" Guidance="CommandLink">{terminal}</Munition>"""));

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains(reason, StringComparison.Ordinal));
    }

    private const string ASnakeye =
        """
        <Munition Name="Snake" DisplayName="Snake" Guidance="None" HitsTerrain="true" FuseRadius="0"
                  ChuteSinkMetresPerSecond="85" ChuteOpensSeconds="0.4">
          <Retarder BladeMarker="SnakeBlade" StrutMarker="SnakeStrut" CollarMarker="SnakeCollar" SpringMarker="SnakeSpring"
                    HingeStation="-1.045" HingeRadius="0.058" OpenDeg="85" StrutAnchor="0.2" StrutLength="0.225"
                    FootRadius="0.055" CollarHalfLength="0.02" SpringStop="-1.015" />
          <ArmingVane Marker="SnakeVane" RevsPerSecond="12" />
        </Munition>
        """;

    [Fact]
    public void ARetardingTailAndAnArmingVaneAreRead()
    {
        PackContents pack = Read(Wrap(ASnakeye));

        Assert.Empty(pack.Faults);
        MunitionProfile round = Assert.Single(pack.Munitions);
        Retarder tail = round.Retarder!;
        Assert.Equal(("SnakeBlade", "SnakeStrut", "SnakeCollar", "SnakeSpring"),
                     (tail.BladeMarker, tail.StrutMarker, tail.CollarMarker, tail.SpringMarker));
        Assert.Equal((4, -1.045, 0.058, 85.0), (tail.Blades, tail.HingeStation, tail.HingeRadius, tail.OpenDeg));
        Assert.Equal((0.2, 0.225, 0.055, 0.02, -1.015),
                     (tail.StrutAnchor, tail.StrutLength, tail.FootRadius, tail.CollarHalfLength, tail.SpringStop));
        Assert.Equal(("SnakeVane", 12.0), (round.ArmingVane!.Marker, round.ArmingVane.RevsPerSecond));
    }

    private const string AFoldingRound =
        """
        <Munition Name="Folder" DisplayName="Folder" Guidance="None" FinMarker="FoldedFins">
          <FoldingFin Model="TestPack_Fin" Count="3" RollDeg="30" Hinge="Across" HingeStation="-0.87"
                      HingeRadius="0.04" StowedDeg="70" AftStation="-1.25" OpenSeconds="0.05" />
          <FoldingFin Model="TestPack_Wrap" OuterModel="TestPack_WrapTip" Hinge="Along" HingeRadius="0.09"
                      StowedDeg="88" CreaseRadius="0.12" OuterStowedDeg="50" AftStation="-1.5" />
        </Munition>
        """;

    [Fact]
    public void FoldingFinsAreReadInOrder()
    {
        PackContents pack = Read(Wrap(AFoldingRound));

        Assert.Empty(pack.Faults);
        FoldingFin[] sets = Assert.Single(pack.Munitions).FoldingFins;
        Assert.Equal(2, sets.Length);
        Assert.Equal(("TestPack_Fin", null, 3, 30.0, FinHinge.Across),
                     (sets[0].Model, sets[0].OuterModel, sets[0].Count, sets[0].RollDeg, sets[0].Hinge));
        Assert.Equal((-0.87, 0.04, 70.0, -1.25, 0.05),
                     (sets[0].HingeStation, sets[0].HingeRadius, sets[0].StowedDeg, sets[0].AftStation, sets[0].OpenSeconds));
        Assert.Equal(("TestPack_Wrap", "TestPack_WrapTip", 4, FinHinge.Along),
                     (sets[1].Model, sets[1].OuterModel, sets[1].Count, sets[1].Hinge));
        Assert.Equal((0.12, 50.0, 0.04), (sets[1].CreaseRadius, sets[1].OuterStowedDeg, sets[1].OpenSeconds));
    }

    [Theory]
    [InlineData("HingeRadius=\"0.04\" ", "", "HingeRadius")]
    [InlineData("HingeStation=\"-0.87\"", "", "HingeStation")]
    [InlineData("StowedDeg=\"70\" ", "", "StowedDeg")]
    [InlineData("AftStation=\"-1.25\" ", "", "AftStation")]
    [InlineData("Count=\"3\"", "Count=\"0\"", "blade")]
    [InlineData("OpenSeconds=\"0.05\"", "OpenSeconds=\"0\"", "OpenSeconds")]
    [InlineData("CreaseRadius=\"0.12\" ", "", "CreaseRadius")]
    [InlineData("FinMarker=\"FoldedFins\"", "FinMarker=\"FoldedFins\" FinsPerRound=\"4\"", "not both")]
    public void AFoldingFinThatCouldNotBeDrawnIsRefused(string was, string now, string reason)
    {
        Assert.Contains(was, AFoldingRound);

        PackContents pack = Read(Wrap(AFoldingRound.Replace(was, now)));

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains(reason));
    }

    private const string ACoveredLauncher =
        """
        <Munition Name="Shot" DisplayName="Shot" />
        <Sensor Name="Eye" DisplayName="Eye" />
        <Launcher PartId="TestPack_Box" DisplayName="Box" Munition="Shot" Sensor="Eye">
          <Tube Position="1, 2, 3" />
          <MuzzleCover Marker="Lid" Radius="0.1" Inset="0.02" MassKg="0.2" Speed="50" />
        </Launcher>
        """;

    [Fact]
    public void AMuzzleCoverIsRead()
    {
        PackContents pack = Read(Wrap(ACoveredLauncher));

        Assert.Empty(pack.Faults);
        MuzzleCover cover = Assert.Single(pack.Launchers).MuzzleCover!;
        Assert.Equal(("Lid", 0.1, 0.02, 0.2, 50.0), (cover.Marker, cover.Radius, cover.Inset, cover.MassKg, cover.Speed));
    }

    [Theory]
    [InlineData("Marker=\"Lid\" ", "", "Marker")]
    [InlineData("Radius=\"0.1\" ", "", "Radius")]
    [InlineData("MassKg=\"0.2\" ", "", "MassKg")]
    [InlineData("Speed=\"50\"", "Speed=\"0\"", "Speed")]
    [InlineData("<Tube Position=\"1, 2, 3\" />", "", "Tube")]
    [InlineData("</Launcher>", "<MuzzleCover Marker=\"B\" Radius=\"1\" MassKg=\"1\" /></Launcher>", "one kind")]
    public void AMuzzleCoverThatCouldNotBeThrownIsRefused(string was, string now, string reason)
    {
        Assert.Contains(was, ACoveredLauncher);

        PackContents pack = Read(Wrap(ACoveredLauncher.Replace(was, now)));

        Assert.Empty(pack.Launchers);
        Assert.Contains(pack.Faults, f => f.Reason.Contains(reason));
    }

    [Fact]
    public void ARetardingTailWithNoChuteToOpenItIsRefused()
    {
        string noChute = ASnakeye.Replace("ChuteSinkMetresPerSecond=\"85\" ", "");

        PackContents pack = Read(Wrap(noChute));

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("Retarder"));
    }

    [Fact]
    public void ARetardingTailWithNoHingeIsRefused()
    {
        PackContents pack = Read(Wrap(ASnakeye.Replace("HingeStation=\"-1.045\" ", "")));

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("HingeStation"));
    }

    [Fact]
    public void ACarriageNamesItsStationAndItsRackAndIsNoWeapon()
    {
        PackContents pack = Read(Wrap(
            """<Carriage PartId="TestPack_Mount" StoreConnector="_station" CarriageMarker="Rack" />"""));

        Assert.Empty(pack.Faults);
        CarriageProfile mount = Assert.Single(pack.Carriages);
        Assert.Equal(("TestPack_Mount", "_station", "Rack"), (mount.PartId, mount.StoreConnector, mount.CarriageMarker));
        Assert.Empty(pack.Components);
        Assert.Contains(Read(Wrap("""<Carriage PartId="TestPack_Mount" CarriageMarker="Rack" />""")).Faults,
                        f => f.Reason == "needs a StoreConnector");
    }

    [Fact]
    public void AFamilyOnAPacksRootIsRefusedAndOnTheCoresIsRead()
    {
        string file = """<WeaponPack Schema="1" Family="Guns"><Sensor Name="Eye" DisplayName="Eye" /></WeaponPack>""";

        Assert.Contains(Read(file).Faults, f => f.Reason.Contains("Family"));
        Assert.Null(Read(file).Family);

        PackContents core = PackReader.Read(file, PackReader.BuiltInSource, NoRounds, NoSets);
        Assert.Empty(core.Faults);
        Assert.Equal("Guns", core.Family);
    }

    [Fact]
    public void OneBadDefinitionDoesNotCostThePackItsOthers()
    {
        PackContents pack = Read(Wrap(
            ARound + ASet + ARail + """<Munition DisplayName="nameless" />"""));

        Assert.Single(pack.Faults);
        Assert.Equal(3, pack.Accepted);
    }

    /// <summary>Every attribute is consumed, so a misspelling is refused rather than leaving a number nothing reads.</summary>
    [Fact]
    public void AMisspeltAttributeIsRefusedRatherThanIgnored()
    {
        PackContents pack = Read(Wrap("""<Munition Name="Dart" DisplayName="Dart" NavConstnat="6" />"""));

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("NavConstnat"));
    }

    [Fact]
    public void AnEjectorsPushAndMotorDelayAreRead()
    {
        LauncherProfile ejector = Assert.Single(Read(Wrap(ARound + ASet + """
            <Launcher PartId="TestPack_Prefab_Ejector" DisplayName="Test ejector"
                      Munition="Dart" Sensor="Eye" EjectSpeed="6" MotorDelaySeconds="0.5">
              <Tube Position="0.3, 1, 0" Direction="0, 1, 0" />
            </Launcher>
            """)).Launchers);
        LauncherProfile rail = Assert.Single(Read(Wrap(ARound + ASet + ARail)).Launchers);

        Assert.Equal(6f, ejector.EjectSpeed);
        Assert.Equal(0.5f, ejector.MotorDelaySeconds);
        Assert.Equal(0f, rail.EjectSpeed);
        Assert.Equal(0f, rail.MotorDelaySeconds);
    }

    [Theory]
    [InlineData("EjectSpeed")]
    [InlineData("MotorDelaySeconds")]
    public void ANegativeEjectionIsRefused(string attribute)
    {
        PackContents pack = Read(Wrap(ARound + ASet + $"""
            <Launcher PartId="TestPack_Prefab_Ejector" DisplayName="Test ejector"
                      Munition="Dart" Sensor="Eye" {attribute}="-1">
              <Tube Position="0.3, 1, 0" Direction="0, 1, 0" />
            </Launcher>
            """));

        Assert.Empty(pack.Launchers);
        Assert.Contains(pack.Faults, f => f.Reason.Contains(attribute));
    }

    [Fact]
    public void ANameNothingCarriesIsRefusedAtReadRatherThanFlownAsElementZero()
    {
        PackContents pack = Read(Wrap(
            ASet + """
            <Launcher PartId="TestPack_Prefab_Rail" DisplayName="Test rail"
                      Munition="NoSuchRound" Sensor="Eye">
              <Tube Position="0, 0, 0.9" />
            </Launcher>
            """));

        Assert.Empty(pack.Launchers);
        Assert.Empty(pack.Components);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("names nothing registered"));
    }

    [Theory]
    [InlineData("Munition")]
    [InlineData("GunMunition")]
    public void ALauncherNamingARefusedRoundIsToldWhyTheRoundWasRefused(string attribute)
    {
        PackContents pack = Read(Wrap(
            ASet + $"""
            <Munition Name="Dart" DisplayName="Dart" Spread="0.3" />
            <Launcher PartId="TestPack_Prefab_Rail" DisplayName="Test rail"
                      Munition="Dart" Sensor="Eye" {(attribute == "GunMunition" ? "GunMunition=\"Dart\"" : "")}>
              <Tube Position="0, 0, 0.9" />
              <Muzzle At="0, 0, 1" />
            </Launcher>
            """));

        Assert.Empty(pack.Launchers);
        PackFault launcher = Assert.Single(pack.Faults, f => f.Element == "Launcher" && f.Reason.StartsWith(attribute + "="));
        Assert.Contains("was refused above", launcher.Reason);
        Assert.Contains("Spread", launcher.Reason);
    }

    [Fact]
    public void ALauncherNamingARefusedSensorIsToldWhyTheSensorWasRefused()
    {
        PackContents pack = Read(Wrap(
            ARound + """
            <Sensor Name="Eye" DisplayName="Eye" Rnage="9000" />
            <Launcher PartId="TestPack_Prefab_Rail" DisplayName="Test rail"
                      Munition="Dart" Sensor="Eye">
              <Tube Position="0, 0, 0.9" />
            </Launcher>
            """));

        PackFault launcher = Assert.Single(pack.Faults, f => f.Element == "Launcher");
        Assert.Contains("was refused above", launcher.Reason);
        Assert.Contains("Rnage", launcher.Reason);
    }

    [Theory]
    [InlineData("Guidance=\"Telepathy\"", "Guidance")]
    [InlineData("MaxRange=\"far\"", "MaxRange")]
    [InlineData("FinsPerRound=\"4.5\"", "FinsPerRound")]
    [InlineData("TimedFuse=\"yes\"", "TimedFuse")]
    public void AValueThatIsNotWhatTheFieldTakesIsRefusedAndNamed(string attribute, string expected)
    {
        PackContents pack = Read(Wrap($"""<Munition Name="Dart" DisplayName="Dart" {attribute} />"""));

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains(expected));
    }

    [Fact]
    public void ARoundDeclaredTwiceIsRefusedTheSecondTime()
    {
        PackContents pack = Read(Wrap(ARound + ARound));

        Assert.Single(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("declared twice"));
    }

    [Fact]
    public void ALauncherThatCanShootWithNothingIsRefused()
    {
        PackContents pack = Read(Wrap(
            ARound + ASet + """
            <Launcher PartId="TestPack_Prefab_Empty" DisplayName="Empty"
                      Munition="Dart" Sensor="Eye" />
            """));

        Assert.Empty(pack.Launchers);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("cannot shoot"));
    }

    /// <summary>
    /// A trunnion at the turret's own centre swings the assembly about the vehicle rather than
    /// about a pivot, which is a pod orbiting the hull and no error anywhere.
    /// </summary>
    [Fact]
    public void ElevatingGearWithNoTrunnionOffsetIsRefused()
    {
        PackContents pack = Read(Wrap(
            ARound + ASet + """
            <Launcher PartId="TestPack_Prefab_Turret" DisplayName="Turret"
                      Munition="Dart" Sensor="Eye"
                      TurretMarker="Turret" PodsMarker="Pods">
              <Tube Position="0, 0, 1" />
            </Launcher>
            """));

        Assert.Empty(pack.Launchers);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("PodPivotFromTurret"));
    }

    [Fact]
    public void ARollNodHeadWithoutTheBodyThatRollsIsRefused()
    {
        PackContents pack = Read(Wrap(
            ASet + """
            <Optic PartId="TestPack_Prefab_Pod" DisplayName="Pod" Sensor="Eye" Gimbal="RollNod"
                   BaseMarker="Body" HeadMarker="Head" HeadPivot="0, 0, 1.2" />
            """));

        Assert.Empty(pack.Optics);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("RollMarker"));
    }

    [Fact]
    public void AFileThatIsNotXmlIsRefusedWholeAndSaysSo()
    {
        PackContents pack = Read("this is not xml <<<");

        Assert.Equal(0, pack.Accepted);
        PackFault fault = Assert.Single(pack.Faults);
        Assert.Equal("WeaponPack", fault.Element);
    }

    [Fact]
    public void AFileWrittenForALaterSchemaIsRefusedWholeRatherThanReadAsFarAsItGoes()
    {
        PackContents pack = Read($"""
            <WeaponPack Schema="{PackReader.Schema + 1}">{ARound}</WeaponPack>
            """);

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("Update KSArmory"));
    }

    [Fact]
    public void AFileDeclaringNoSchemaIsRefused()
    {
        PackContents pack = Read($"<WeaponPack>{ARound}</WeaponPack>");

        Assert.Empty(pack.Munitions);
        Assert.Contains(pack.Faults, f => f.Reason.Contains("Schema"));
    }

    [Fact]
    public void AnEmptyPackIsNotAFault()
    {
        PackContents pack = Read(Wrap(""));

        Assert.Empty(pack.Faults);
        Assert.Equal(0, pack.Accepted);
    }

    [Fact]
    public void APackNeedsNothingRegisteredToBeReadable()
    {
        PackContents pack = PackReader.Read(Wrap(ARound + ASet + ARail), "TestPack", NoRounds, NoSets);

        Assert.Empty(pack.Faults);
        Assert.Equal(3, pack.Accepted);
    }

    /// <summary>
    /// On a machine whose decimal separator is a comma, a culture-sensitive parse reads 2.4 as 24:
    /// ten times the boost, and nothing to see.
    /// </summary>

    [Fact]
    public void NumbersAreReadTheSameWhateverTheMachinesCulture()
    {
        CultureInfo was = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            MunitionProfile round = Read(Wrap(
                """<Munition Name="Dart" DisplayName="Dart" BoostSeconds="2.4" DragK="3.0e-5" />"""))
                .Munitions[0];

            Assert.Equal(2.4f, round.BoostSeconds, 5);
            Assert.Equal(3.0e-5f, round.DragK, 9);
        }
        finally
        {
            CultureInfo.CurrentCulture = was;
        }
    }

    /// <summary>
    /// A round's drag from what it is: mass, calibre and coefficient come through and decide it over any DragK,
    /// and a round given only some of them is refused rather than flying on a DragK nobody meant.
    /// </summary>
    [Fact]
    public void ARoundsDragComesFromItsMassCalibreAndCoefficient()
    {
        MunitionProfile round = Read(Wrap(
            """<Munition Name="Shell" DisplayName="Shell" MassKg="31.75" CalibreMm="127" DragCoefficient="0.306" DragK="9" />"""))
            .Munitions[0];

        Assert.True(round.DragFromShape);
        Assert.InRange(round.AppliedDragK, 7.45e-5, 7.51e-5);

        PackContents partial = Read(Wrap("""<Munition Name="Half" DisplayName="Half" MassKg="31.75" CalibreMm="127" />"""));
        Assert.Empty(partial.Munitions);
        Assert.Contains(partial.Faults, f => f.ToString().Contains("DragCoefficient", StringComparison.Ordinal));
    }

    [Fact]
    public void AVectorIsThreeNumbersAndAnythingElseIsRefused()
    {
        Assert.Contains(Read(Wrap(
            ARound + ASet + """
            <Launcher PartId="TestPack_Prefab_Rail" DisplayName="Test rail"
                      Munition="Dart" Sensor="Eye" TurretPivot="0, 1">
              <Tube Position="0, 0, 1" />
            </Launcher>
            """)).Faults, f => f.Reason.Contains("TurretPivot"));
    }

    [Fact]
    public void AnAngleIsWrittenInDegreesAndHeldInRadians()
    {
        LauncherProfile rail = Read(Wrap(
            ARound + ASet + """
            <Launcher PartId="TestPack_Prefab_Rail" DisplayName="Test rail"
                      Munition="Dart" Sensor="Eye" PodReferenceElevationDeg="22">
              <Tube Position="0, 0, 1" />
            </Launcher>
            """)).Launchers[0];

        Assert.Equal(double.DegreesToRadians(22), rail.PodReferenceElevationRad, 9);
    }

    [Fact]
    public void AnElementThisBuildDoesNotKnowIsRefusedRatherThanSkipped()
    {
        PackContents pack = Read(Wrap("<Torpedo Name=\"Fish\" />"));

        Assert.Contains(pack.Faults, f => f.Element == "Torpedo");
    }
}
