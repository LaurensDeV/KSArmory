using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

public class StationFitTests
{
    // A store's node and a station's as the part XML declares them, each facing out along its own +X.
    private static readonly doubleQuat StoreNode = doubleQuat.CreateFromAxisAngle(double3.UnitZ, Math.PI);
    private static readonly double3 UnderAWing = new(-1.0, 0.0, 0.0);

    private static double3 Facing(doubleQuat store) => (store * StoreNode) * double3.UnitX;

    [Fact]
    public void AStoreAsItIsPickedUpIsRefusedUnderAWingAndTakenOnceTurned()
    {
        Assert.True(StationFit.Refused(Facing(doubleQuat.Identity), UnderAWing));
        Assert.False(StationFit.Refused(Facing(StationFit.Turned(doubleQuat.Identity)), UnderAWing));
    }

    [Fact]
    public void AStationOnAHullsSideTakesAStoreAsItIs()
        => Assert.False(StationFit.Refused(Facing(doubleQuat.Identity), new double3(0.0, 0.0, 1.0)));

    [Fact]
    public void ReachIsJudgedFromTheSameTwoPlacesWhicheverWayUpTheStoreIs()
    {
        double3 node = new(-0.19, 0.38, 0.05);
        double3 turned = StationFit.Turned(doubleQuat.Identity) * node;

        Assert.Equal(0.0, (StationFit.TurnedOffset(node, double3.UnitY) - turned).Length(), 9);
        Assert.Equal(0.0, (StationFit.TurnedOffset(turned, double3.UnitY) - node).Length(), 9);
    }

    [Fact]
    public void TurningAStoreKeepsItsNoseForward()
    {
        double3 nose = StationFit.Turned(doubleQuat.Identity) * double3.UnitY;
        Assert.Equal(1.0, double3.Dot(nose, double3.UnitY), 9);
    }
}
