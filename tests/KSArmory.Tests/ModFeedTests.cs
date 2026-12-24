using Xunit;

namespace KSArmory.Tests;

// One static feed, so these run in turn with everything else that reaches Armoury.
[Collection("catalogue")]
public class ModFeedTests
{
    private readonly List<string> _complaints = [];

    private static ShotFired Shot(long round) => new(round, "Site", "KSArmory_Prefab_Ciws", "20MM");

    private void Serve(Func<WeaponRequest, string> serve) => ModFeed.Serve(serve, _complaints.Add);

    [Fact]
    public void AModIsToldOnceTheStepIsOver()
    {
        List<long> told = [];
        void Listen(ShotFired shot) => told.Add(shot.Round);

        Armoury.Fired += Listen;
        try
        {
            ModFeed.Fired.Raise(Shot(1));
            ModFeed.Fired.Raise(Shot(2));
            Assert.Empty(told);

            ModFeed.Deliver(_complaints.Add);
            ModFeed.Deliver(_complaints.Add);
        }
        finally
        {
            Armoury.Fired -= Listen;
        }

        Assert.Equal([1L, 2L], told);
        Assert.False(ModFeed.Fired.Wanted);
        Assert.Empty(_complaints);
    }

    [Fact]
    public void WhatNobodyListenedForIsNotKeptForALateListener()
    {
        int told = 0;
        void Listen(ShotFired _) => told++;

        ModFeed.Fired.Raise(Shot(1));
        Armoury.Fired += Listen;
        ModFeed.Deliver(_complaints.Add);
        Armoury.Fired -= Listen;

        Assert.Equal(0, told);
    }

    [Fact]
    public void OneModThrowingCostsNobodyElseTheEvent()
    {
        int threw = 0, told = 0;
        void Throws(ShotFired _) { threw++; throw new InvalidOperationException("theirs"); }
        void Listen(ShotFired _) => told++;

        Armoury.Fired += Throws;
        Armoury.Fired += Listen;
        try
        {
            ModFeed.Fired.Raise(Shot(1));
            ModFeed.Fired.Raise(Shot(2));
            ModFeed.Deliver(_complaints.Add);
            ModFeed.Fired.Raise(Shot(3));
            ModFeed.Deliver(_complaints.Add);
        }
        finally
        {
            Armoury.Fired -= Throws;
            Armoury.Fired -= Listen;
        }

        Assert.Equal(3, told);
        Assert.Equal(1, threw);
        Assert.Contains("theirs", Assert.Single(_complaints));
    }

    [Fact]
    public void AnEventRaisedWhileTellingWaitsForTheNextStep()
    {
        List<long> told = [];
        void Listen(ShotFired shot)
        {
            told.Add(shot.Round);
            if (shot.Round < 3) ModFeed.Fired.Raise(Shot(shot.Round + 1));
        }

        Armoury.Fired += Listen;
        try
        {
            ModFeed.Fired.Raise(Shot(1));
            ModFeed.Deliver(_complaints.Add);
            Assert.Equal([1L], told);

            ModFeed.Deliver(_complaints.Add);
            Assert.Equal([1L, 2L], told);
        }
        finally
        {
            ModFeed.Deliver(_complaints.Add);
            Armoury.Fired -= Listen;
        }
    }

    [Fact]
    public void AShotIsAskedForAndAnsweredLater()
    {
        List<string> answers = [];
        Armoury.Fire("Site", "Gun", answers.Add);
        Armoury.Aim("Site", "Gun", "Drone", answers.Add);
        Armoury.Fire("Site", "Rail");
        Assert.Empty(answers);

        List<WeaponRequest> served = [];
        Serve(r => { served.Add(r); return r.Target is null ? "refused: belt empty" : ""; });

        Assert.Equal(["refused: belt empty", ""], answers);
        Assert.Equal([null, "Drone", null], served.Select(r => r.Target));

        Serve(_ => throw new InvalidOperationException("nothing was asked"));
    }

    [Fact]
    public void AskingAgainFromTheAnswerDoesNotHoldTheFrame()
    {
        int asked = 0;
        void Again(string why) { if (++asked < 2) Armoury.Fire("Site", "Gun", Again); }

        Armoury.Fire("Site", "Gun", Again);
        Serve(_ => "refused");
        Assert.Equal(1, asked);

        Serve(_ => "refused");
        Assert.Equal(2, asked);

        Armoury.Fire("Site", "Gun", _ => throw new InvalidOperationException("theirs"));
        ModFeed.Serve(_ => "", _complaints.Add);
        Assert.Contains("theirs", Assert.Single(_complaints));
    }

    [Fact]
    public void ARoundKeepsItsNumber()
    {
        object first = new(), second = new();

        long number = ModFeed.NumberOf(first);
        Assert.NotEqual(number, ModFeed.NumberOf(second));
        Assert.Equal(number, ModFeed.NumberOf(first));
    }

    [Fact]
    public void NoWeaponsAreFittedBeforeTheGameIsRunning() => Assert.Empty(Armoury.WeaponsOn("Site"));
}
