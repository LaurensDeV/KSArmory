using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class PackLooksTests
{
    // KSArmoryBeam.comp's OwnColour, in single precision as the shader has it.
    private static (float R, float G, float B)? Unpacked(float w)
    {
        float packed = w - 1f;
        if (!(packed > -0.5f)) return null;
        return (MathF.Floor(packed / 65536f) / 255f, MathF.Floor(packed / 256f) % 256f / 255f, packed % 256f / 255f);
    }

    [Theory]
    [InlineData(1.0, 1.0, 1.0)]
    [InlineData(1.0, 0.1, 0.05)]
    [InlineData(0.0, 0.0, 0.0)]
    [InlineData(0.0, 0.0, 1.0)]
    [InlineData(0.25, 1.0, 0.996)]
    public void ABeamsColourReachesTheShader(double r, double g, double b)
    {
        Assert.NotNull(Unpacked(BeamProfile.PackedColour(new double3(r, g, b))));
        (float R, float G, float B) = Unpacked(BeamProfile.PackedColour(new double3(r, g, b)))!.Value;

        Assert.Equal(r, R, 0.003);
        Assert.Equal(g, G, 0.003);
        Assert.Equal(b, B, 0.003);
    }

    [Fact]
    public void ABeamThatStatesNoColourIsTheShadersOwn()
    {
        Assert.Null(Unpacked(BeamProfile.PackedColour(null)));
        Assert.Null(Unpacked(BeamProfile.PackedColour(new double3(double.NaN, 1, 1))));
    }

    [Fact]
    public void ADefinitionStatesHowItLooksAndSounds()
    {
        PackContents pack = PackReader.Read(
            """
            <WeaponPack Schema="1">
              <Munition Name="Quiet" DisplayName="Quiet" MotorSoundId="MyMotor" MotorSmokeWidth="0" />
              <Decoy Name="Star" DisplayName="Star" Kind="Flare" Effect="MyFlare" SmokeWidth="0.4" />
              <Sensor Name="Eye" DisplayName="Eye" Range="12000" />
              <Optic PartId="Pack_Laser" DisplayName="Laser" Sensor="Eye" BaseMarker="Base" HeadMarker="Head"
                     HeadPivot="0.1, 0, 0"><Beam Colour="1, 0.1, 0.05" /></Optic>
            </WeaponPack>
            """, "Pack", Catalogue.Munitions, Catalogue.Sensors);
        Assert.Empty(pack.Faults.Select(f => f.ToString()));

        MunitionProfile quiet = Assert.Single(pack.Munitions);
        Assert.Equal(("MyMotor", 0f), (quiet.MotorSoundId, quiet.MotorSmokeWidth));

        DecoyProfile star = Assert.Single(pack.Decoys);
        Assert.Equal(("MyFlare", 0.4f), (star.Effect, star.SmokeWidth));

        Assert.Equal(new double3(1, 0.1, 0.05), pack.Optics.FirstOrDefault()?.Beam?.Colour);
    }
}
