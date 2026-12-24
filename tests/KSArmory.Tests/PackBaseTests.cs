using Xunit;

namespace KSArmory.Tests;

[Collection("catalogue")]
public class PackBaseTests
{
    private static PackContents Read(string body, string source = "VariantPack")
        => PackReader.Read($"<WeaponPack Schema=\"1\">{body}</WeaponPack>", source, Catalogue.Munitions,
                           Catalogue.Sensors, Catalogue.Decoys, Catalogue.ArmourMaterials, Catalogue.Written);

    private static string OnlyFault(PackContents pack) => Assert.Single(pack.Faults).Reason;

    [Fact]
    public void AVariantIsItsBaseWithWhatItSaysChanged()
    {
        PackContents pack = Read("""
            <Munition Name="AIM120D" DisplayName="AIM-120D" Base="KSArmory:AIM120C" MaxRange="99000" />
            """);

        Assert.Empty(pack.Faults);
        MunitionProfile built = Catalogue.MunitionNamed("AIM120C");
        MunitionProfile variant = Assert.Single(pack.Munitions);

        Assert.Equal(("VariantPack:AIM120D", "AIM-120D", 99000f), (variant.Name, variant.DisplayName, variant.MaxRange));
        Assert.NotEqual(built.MaxRange, variant.MaxRange);
        string[] changed = ["Name", "DisplayName", "MaxRange"];
        foreach (var property in typeof(MunitionProfile).GetProperties().Where(p => !changed.Contains(p.Name)))
        {
            object? expected = property.GetValue(built), actual = property.GetValue(variant);
            if (expected is System.Collections.IEnumerable and not string) Assert.Equivalent(expected, actual);
            else Assert.True(Equals(expected, actual), $"{property.Name}: {expected} became {actual}");
        }
    }

    // A bare Sensor="AIM120SEEK" in KSArmory's file means KSArmory's, whoever inherits it.
    [Fact]
    public void AnInheritedNameStillMeansTheBasesOwn()
    {
        PackContents pack = Read("""
            <Launcher PartId="VariantPack_Prefab_Rail" DisplayName="Rail" Base="KSArmory_Prefab_Aim120C" />
            """);

        Assert.Empty(pack.Faults);
        LauncherProfile built = Catalogue.LauncherForPart("KSArmory_Prefab_Aim120C")!;
        LauncherProfile rail = Assert.Single(pack.Launchers);
        Assert.Equal((built.Munition, built.Sensor), (rail.Munition, rail.Sensor));
        Assert.Equal(built.Tubes, rail.Tubes);
    }

    [Fact]
    public void ChildrenAreRestatedAllTogether()
    {
        PackContents pack = Read("""
            <Launcher PartId="VariantPack_Prefab_Pod" DisplayName="Pod" Base="KSArmory_Prefab_Lau10">
              <Tube Position="0, 0, 1" Direction="1, 0, 0" />
            </Launcher>
            """);

        Assert.Empty(pack.Faults);
        Assert.True(Catalogue.LauncherForPart("KSArmory_Prefab_Lau10")!.TubeCount > 1);
        Assert.Equal(1, Assert.Single(pack.Launchers).TubeCount);
    }

    [Fact]
    public void AnEmptyAttributeOrChildDropsTheInheritedOne()
    {
        PackContents pack = Read("""
            <Munition Name="Slick" DisplayName="Slick" Base="Snake" BodyMarker="" ChuteSinkMetresPerSecond="" ><Retarder /></Munition>
            <Munition Name="Snake" DisplayName="Snake" BodyMarker="Snake" HitsTerrain="true" ChuteSinkMetresPerSecond="40">
              <Retarder BladeMarker="Blade" HingeStation="-1" HingeRadius="0.1" OpenDeg="90" />
            </Munition>
            """);

        Assert.Empty(pack.Faults);
        MunitionProfile slick = pack.Munitions.Single(m => m.DisplayName == "Slick");
        Assert.Equal((null, null, 0f, true), (slick.BodyMarker, slick.Retarder, slick.ChuteSinkMetresPerSecond, slick.HitsTerrain));
    }

    [Fact]
    public void ABaseMayHaveABase()
    {
        PackContents pack = Read("""
            <Sensor Name="C" DisplayName="C" Base="B" LockSeconds="3" />
            <Sensor Name="B" DisplayName="B" Base="A" ConeDeg="20" />
            <Sensor Name="A" DisplayName="A" Range="777" ConeDeg="10" LockSeconds="1" />
            """);

        Assert.Empty(pack.Faults);
        SensorProfile c = pack.Sensors.Single(s => s.DisplayName == "C");
        Assert.Equal((777f, 20f, 3f), (c.Range, c.ConeDeg, c.LockSeconds));
    }

    [Fact]
    public void ABaseThatLeadsBackToItselfIsRefused()
    {
        PackContents pack = Read("""
            <Sensor Name="A" DisplayName="A" Base="B" />
            <Sensor Name="B" DisplayName="B" Base="A" />
            """);

        Assert.Empty(pack.Sensors);
        Assert.Equal(2, pack.Faults.Count);
        Assert.All(pack.Faults, f => Assert.Contains("leads back", f.Reason));
    }

    [Theory]
    [InlineData("""<Munition Name="X" DisplayName="X" Base="KSArmory:NOPE" />""", "names no <Munition>")]
    [InlineData("""<Munition Name="X" DisplayName="X" Base="KSArmory:VPS2" />""", "names no <Munition>")]
    [InlineData("""<Launcher PartId="X" DisplayName="X" Base="KSArmory:AIM120C" />""", "takes that definition's PartId")]
    [InlineData("""<Munition Name="X" Base="KSArmory:AIM120C" />""", "needs a DisplayName")]
    public void ABaseThatDoesNotResolveIsRefusedWithTheReason(string definition, string reason)
        => Assert.Contains(reason, OnlyFault(Read(definition)));

    [Fact]
    public void AnInheritedMisspellingNamesWhereItCameFrom()
    {
        PackContents pack = Read("""
            <Munition Name="A" DisplayName="A" NavConstnat="6" />
            <Munition Name="B" DisplayName="B" Base="A" />
            """);

        Assert.Contains("comes from Base=\"A\"", pack.Faults.Single(f => f.Name == "B").Reason);
        Assert.DoesNotContain("comes from", pack.Faults.Single(f => f.Name == "A").Reason);
    }

    // The commonest replacement: the same mount with one number changed, on the same part.
    [Fact]
    public void AReplacementMayStartFromTheBuiltInOnItsOwnPart()
    {
        PackContents pack = Read("""
            <Launcher PartId="KSArmory_Prefab_Ciws" DisplayName="Phalanx" Base="KSArmory_Prefab_Ciws" GunAmmo="3000" />
            """);

        Assert.Empty(pack.Faults);
        LauncherProfile ciws = Assert.Single(pack.Launchers);
        Assert.Equal(3000, ciws.GunAmmo);
        Assert.Equal(Catalogue.LauncherForPart("KSArmory_Prefab_Ciws")!.GunMuzzles, ciws.GunMuzzles);
    }

    [Fact]
    public void ABaseMayBeInAnotherFileOfTheSamePack()
    {
        var results = PackFiles.Register(
        [
            ("a.xml", """<WeaponPack Schema="1"><Munition Name="Late" DisplayName="Late" Base="Early" MaxRange="5" /></WeaponPack>"""),
            ("b.xml", """<WeaponPack Schema="1"><Munition Name="Early" DisplayName="Early" MinRange="4" /></WeaponPack>"""),
        ], "AcrossFiles");

        Assert.All(results, r => Assert.True(r.Result.Complete, string.Join("; ", r.Result.Faults)));
        MunitionProfile late = Catalogue.MunitionNamed("AcrossFiles:Late");
        Assert.Equal((4f, 5f), (late.MinRange, late.MaxRange));

        Assert.True(Armoury.Register("""
            <WeaponPack Schema="1"><Munition Name="Third" DisplayName="Third" Base="AcrossFiles:Late" /></WeaponPack>
            """, "AnotherMod").Complete);
        Assert.Equal(5f, Catalogue.MunitionNamed("AnotherMod:Third").MaxRange);
    }
}
