using Brutal.Numerics;
using Xunit;

namespace KSArmory.Tests;

/// <summary>
/// The registry contract, which is what adding a weapon system relies on.
///
/// These are cheap and mostly obvious, which is the point: the failure mode of a registry is a
/// typo in a name or a mismatched count, and neither shows up until something silently picks
/// the wrong profile in game.
/// </summary>
[Collection("catalogue")]
public class ArsenalTests
{
    [Fact]
    public void EveryLauncherNamesARegisteredMunitionAndSensor()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            // A beam throws no round, and is the one launcher allowed to name none.
            if (launcher.Munition.Length > 0 || !launcher.FiresBeam)
            {
                Assert.Equal(launcher.Munition, Catalogue.MunitionNamed(launcher.Munition).Name);
            }

            Assert.Equal(launcher.Sensor, Catalogue.SensorNamed(launcher.Sensor).Name);

            // The cannon's round as well as the missile's. MunitionNamed falls back to the first
            // registered round, so a gun naming a shell that does not exist compiles, loads, passes
            // every other gate and fires whichever round registered first.
            if (launcher.GunMunition is { } shell)
            {
                Assert.Equal(shell, Catalogue.MunitionNamed(shell).Name);
            }
        }
    }

    [Fact]
    public void EveryDirectorsSetHoldsOnlyWhatItIsHanded()
    {
        foreach (OpticProfile optic in Catalogue.Optics)
        {
            Assert.True(Catalogue.SensorNamed(optic.Sensor).CuedOnly,
                        $"{optic.DisplayName} searches for targets a telescope cannot find");
        }
    }

    [Fact]
    public void ALauncherWithNoDirectorOnItsPartStillSearches()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            if (Catalogue.OpticForPart(launcher.PartId) is not null) continue;
            Assert.False(Catalogue.SensorNamed(launcher.Sensor).CuedOnly,
                         $"{launcher.DisplayName} has nothing to hand it a target");
        }
    }

    [Fact]
    public void LauncherPartIdsAreUniqueAndNonEmpty()
    {
        // Discovery is by part Id, so a duplicate would make which system you get depend on
        // registration order.
        var seen = new HashSet<string>();
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            Assert.False(string.IsNullOrWhiteSpace(launcher.PartId));
            Assert.True(seen.Add(launcher.PartId), $"duplicate part Id {launcher.PartId}");
        }
    }

    [Fact]
    public void MunitionAndSensorNamesAreUnique()
    {
        Assert.Equal(Catalogue.Munitions.Count, Catalogue.Munitions.Select(m => m.Name).Distinct().Count());
        Assert.Equal(Catalogue.Sensors.Count, Catalogue.Sensors.Select(s => s.Name).Distinct().Count());
    }

    [Fact]
    public void LauncherLookupMatchesOnPartIdAndRejectsAnythingElse()
    {
        Assert.Same(BuiltIns.PantsirS1, Catalogue.LauncherForPart(BuiltIns.PantsirS1.PartId));
        Assert.Null(Catalogue.LauncherForPart("SomeOtherMod_Prefab_Thing"));
        Assert.Null(Catalogue.LauncherForPart(null));
        Assert.Null(Catalogue.LauncherForPart(""));
    }

    [Fact]
    public void UnknownNamesFallBackRatherThanThrow()
    {
        // A launcher naming a round that does not exist is a typo in a definition file, not a reason for
        // the game to fall over mid-flight. The suite runs strict, so this asks as the game does.
        Catalogue.MissingNameThrows = false;
        try
        {
            Assert.NotNull(Catalogue.MunitionNamed("no such round"));
            Assert.NotNull(Catalogue.SensorNamed("no such sensor"));
        }
        finally
        {
            Catalogue.MissingNameThrows = true;
        }
    }

    [Fact]
    public void EveryLauncherHasAsManyTubesAsItHasTubePositions()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            Assert.Equal(launcher.Tubes.Length, launcher.TubeCount);
        }
    }

    /// <summary>
    /// A launcher must be able to shoot with <em>something</em>: tubes, a cannon, or both.
    ///
    /// <para>Not "every launcher has a tube": a CIWS is a gun and nothing else, and
    /// <c>TubeCount</c> of zero is a supported shape rather than a broken profile. A launcher with
    /// neither is a part that can never fire, and nothing else would report that.</para>
    /// </summary>
    [Fact]
    public void EveryLauncherCanActuallyShootWithSomething()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            bool beam = launcher.FiresBeam && Catalogue.OpticForPart(launcher.PartId)?.Beam is not null;
            Assert.True(launcher.TubeCount > 0 || launcher.HasCannon || beam,
                        $"{launcher.DisplayName} has no tubes, no cannon and no beam on its part");
        }
    }

    [Fact]
    public void ATurretedLauncherDeclaresThePiecesItAnimates()
    {
        // A traverse has to carry something, or it turns and nothing follows. What it carries can
        // be pods or a cannon -- a CIWS traverses a gun and has no launcher assembly at all -- but
        // whichever it declares needs a trunnion offset, because a pivot measured from nothing is
        // an assembly that swings around the mount instead of elevating in place.
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            if (launcher.TurretMarker is null) continue;

            Assert.True(launcher.PodsMarker is not null || launcher.GunsMarker is not null,
                        $"{launcher.DisplayName} traverses but carries nothing that moves with it");

            if (launcher.PodsMarker is not null)
            {
                Assert.True(Vec.Len(launcher.PodPivotFromTurret) > 0.0,
                            $"{launcher.DisplayName} elevates pods with no trunnion offset");
            }

            if (launcher.GunsMarker is not null)
            {
                Assert.True(Vec.Len(launcher.GunPivotFromTurret) > 0.0,
                            $"{launcher.DisplayName} elevates guns with no trunnion offset");
            }
        }
    }

    [Fact]
    public void ProfilesAreSelectableAndDriveTheTurretLimits()
    {
        (MunitionProfile munition, SensorProfile sensor) = Catalogue.LoadoutFor(BuiltIns.PantsirS1);

        Assert.Equal("57E6", munition.Name);
        Assert.Equal("1RS1", sensor.Name);

        var turret = new Turret();
        BuiltIns.PantsirS1.ConfigureTurret(turret);
        Assert.Equal(float.DegreesToRadians(BuiltIns.PantsirS1.MaxElevationDeg), turret.MaxElevationRad, 9);
        Assert.Equal(float.DegreesToRadians(BuiltIns.PantsirS1.ForwardArcDeg), turret.ForwardArcRad, 9);
        Assert.Equal(float.DegreesToRadians(BuiltIns.PantsirS1.ForwardPlateauDeg), turret.ForwardPlateauRad, 9);
    }

    /// <summary>
    /// The registry ships more than one system, and they have to resolve to different weapons.
    ///
    /// <para>Every other assertion in this file is satisfied by a registry of one. This is the one
    /// that distinguishes "picked the right system" from "picked the only system", and it is what
    /// a further entry inherits.</para>
    /// </summary>
    [Fact]
    public void TwoRegisteredSystemsResolveToDifferentWeapons()
    {
        Assert.True(Catalogue.Launchers.Count >= 2);

        (MunitionProfile pantsirRound, SensorProfile pantsirSet) = Catalogue.LoadoutFor(BuiltIns.PantsirS1);
        (MunitionProfile railRound, SensorProfile railSet) = Catalogue.LoadoutFor(BuiltIns.SidewinderRail);

        Assert.NotSame(pantsirRound, railRound);
        Assert.NotSame(pantsirSet, railSet);

        Assert.Same(BuiltIns.SidewinderRail, Catalogue.LauncherForPart(BuiltIns.SidewinderRail.PartId));
        Assert.Same(BuiltIns.PantsirS1, Catalogue.LauncherForPart(BuiltIns.PantsirS1.PartId));
    }

    /// <summary>
    /// The AIM-9J boosts hard and then coasts, which is what a Sidewinder does and what decides
    /// how it looks in flight.
    ///
    /// <para>The Mk 17 is a booster with no sustainer: about 2.2 s of thrust to roughly Mach 2.5,
    /// then drag for the rest of the flight. Written down because the alternative is not a
    /// slightly different number but a different weapon — a five-second burn holds speed like the
    /// Pantsir's two-stage round and reads as far too quick.</para>
    /// </summary>
    [Fact]
    public void TheSidewinderBoostsBrieflyAndThenCoasts()
    {
        MunitionProfile round = BuiltIns.Missile9J;

        // A booster, not a sustainer. Anything approaching the flight time is the wrong shape.
        Assert.InRange(round.BoostSeconds, 1.5f, 3.0f);
        Assert.True(round.BoostSeconds < round.MaxFlightSeconds / 10f);

        // Peak speed at burnout, before drag: about Mach 2.5 at sea level.
        double peak = round.LaunchSpeed + (round.BoostAccel * round.BoostSeconds);
        Assert.InRange(peak, 800.0, 900.0);

        // And it must actually bleed that off, or "coasts" means "holds speed forever".
        Assert.True(round.DragK > 0f);
    }

    /// <summary>
    /// A round's drag is computed from what it is. The rounds that still carry a constant by hand are named here
    /// with the reason, so a new one cannot join them by accident: a bomb's drag rises through the speed of sound
    /// and a missile's changes as it burns and sheds its booster, which one coefficient cannot follow, and every
    /// flown ballistic baseline rests on the reentry vehicle's.
    /// </summary>
    [Fact]
    public void EveryRoundsDragComesFromWhatItIsUnlessNamedHere()
    {
        string[] byHand = ["AIM9J", "AIM120C", "AGM88", "57E6", "B61", "MK82", "GBU32", "AIM9X"];

        // The shipped rounds only: a pack's name is qualified, and a pack may type its drag by hand.
        foreach (MunitionProfile round in Catalogue.Munitions.Where(m => !m.Name.Contains(':')))
        {
            Assert.True(round.DragFromShape != byHand.Contains(round.Name),
                        $"{round.Name}: drag {(round.DragFromShape ? "from its shape" : "by hand")}");
        }

        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            if (launcher.GunMunition is { } gun && !gun.Contains(':'))
            {
                Assert.True(Catalogue.MunitionNamed(gun).DragFromShape, gun);
            }
        }
    }

    [Theory]
    [InlineData("KSArmory_Prefab_Aim9J", "KSArmory_Prefab_SidewinderRail")]
    [InlineData("KSArmory_Prefab_Aim120C", "KSArmory_Prefab_AmraamRail")]
    [InlineData("KSArmory_Prefab_Agm88", "KSArmory_Prefab_HarmRail")]
    [InlineData("KSArmory_Prefab_B61", "KSArmory_Prefab_NukeRack")]
    public void AStoreOnTheEjectorIsTheRoundItsOldPartCarried(string store, string old)
    {
        LauncherProfile fitted = Catalogue.LauncherForPart(store)!;
        LauncherProfile shipped = Catalogue.LauncherForPart(old)!;

        Assert.Equal(shipped.Munition, fitted.Munition);
        Assert.Equal(shipped.Sensor, fitted.Sensor);
        Assert.Equal(shipped.StoreMassKg, fitted.StoreMassKg);
        Assert.Equal(1, fitted.TubeCount);
        Assert.Equal(shipped.Tubes[0].Direction, fitted.Tubes[0].Direction);
        Assert.Equal(shipped.Tubes[0].Position.Y, fitted.Tubes[0].Position.Y);
    }

    [Theory]
    [InlineData("KSArmory_Prefab_B61")]
    public void AnEjectedStoreHangsFromTheEjectorAndIsThrownOffIt(string part)
    {
        LauncherProfile store = Catalogue.LauncherForPart(part)!;

        Assert.Equal("Carriage", store.CarriageMarker);
        Assert.False(string.IsNullOrEmpty(store.EjectorArmMarker));
        Assert.True(store.EjectSpeed > 0f);
        Assert.True(store.EjectorStrokeMetres > 0f);
    }

    [Theory]
    [InlineData("KSArmory_Prefab_Aim9J")]
    [InlineData("KSArmory_Prefab_Aim120C")]
    [InlineData("KSArmory_Prefab_Agm88")]
    public void ARailedMissileSlidesOffItsLaunchRailUnderItsOwnMotor(string part)
    {
        LauncherProfile store = Catalogue.LauncherForPart(part)!;

        Assert.Equal("LaunchRail", store.CarriageMarker);
        Assert.True(string.IsNullOrEmpty(store.EjectorArmMarker));
        Assert.Equal(0f, store.EjectSpeed);
        Assert.Equal(0f, store.MotorDelaySeconds);
        Assert.True(store.LaunchAlongTube);
        Assert.True(Catalogue.LoadoutFor(store).Munition.LaunchSpeed > 0f);
    }

    /// <summary>A motor on a rail lights at once; a bomb has none to light.</summary>
    [Theory]
    [InlineData("KSArmory_Prefab_Aim9J")]
    [InlineData("KSArmory_Prefab_Aim120C")]
    [InlineData("KSArmory_Prefab_Agm88")]
    [InlineData("KSArmory_Prefab_B61")]
    public void NoBuiltInStoreWaitsToLightAMotor(string part)
    {
        Assert.Equal(0f, Catalogue.LauncherForPart(part)!.MotorDelaySeconds);
    }

    /// <summary>
    /// The rail is the shipped example of a launcher with nothing that moves, so the shape
    /// <see cref="AFixedLauncherIsJustAProfileWithNothingThatMoves"/> describes has to hold for a
    /// real entry rather than only for one the test builds.
    /// </summary>
    [Fact]
    public void TheSidewinderRailIsAFixedLauncherAndSaysSo()
    {
        LauncherProfile rail = BuiltIns.SidewinderRail;

        Assert.Null(rail.TurretMarker);
        Assert.Null(rail.PodsMarker);
        Assert.False(rail.Trains);
        Assert.False(rail.HasCannon);
        Assert.Equal(1, rail.TubeCount);

        // A fixed launcher's rounds have no pods to follow, so the tube is the only thing that
        // says which way they leave. Without a direction they would depart along whatever the
        // fallback produces, which for a rail is into the craft it is bolted to.
        Assert.True(rail.Tubes[0].HasOwnDirection);

        // Never refilled: the round count in the panel is the number of rails fitted.
        Assert.Equal(0f, rail.ReloadSeconds);

        // Slides forward off the rail rather than pivoting onto the target at the muzzle.
        Assert.True(rail.LaunchAlongTube);
        Assert.Equal(0f, rail.LaunchLoft);

        // And coasts before it steers, so the turn onto the target happens clear of the craft.
        Assert.True(Catalogue.MunitionNamed(rail.Munition).SeparationSeconds > 0f);
    }

    [Fact]
    public void AFixedLauncherIsJustAProfileWithNothingThatMoves()
    {
        // The shape a future non-turreted system takes. Nothing should require a turret.
        var fixedLauncher = new LauncherProfile
        {
            PartId = "Test_Prefab_FixedRail",
            DisplayName = "test rail",
            Munition = "57E6",
            Sensor = "1RS1",
            Tubes = [new(1, 0, 0), new(1, 0, 0.4)],
            LaunchAlongTube = false,
        };

        Assert.Null(fixedLauncher.TurretMarker);
        Assert.Null(fixedLauncher.PodsMarker);
        Assert.Equal(2, fixedLauncher.TubeCount);
        Assert.NotNull(Catalogue.MunitionNamed(fixedLauncher.Munition));
    }

    /// <summary>
    /// A prefab is one Part with its radar, optical head and cannon as SubParts, so the survey
    /// walking parts finds a launcher and stops. The roles it carries have to be declared, or a
    /// system with a camera reports as having none.
    /// </summary>
    [Fact]
    public void ThePantsirReportsTheRolesItCarriesInside()
    {
        List<SurveyedPart> parts =
            [new SurveyedPart(BuiltIns.PantsirS1.PartId, default, doubleQuat.Identity)];

        WeaponInventory inv = WeaponSurvey.Survey(parts, Catalogue.Components);

        Assert.Equal(1, inv.CountOf(WeaponRole.Launcher));
        Assert.Equal(1, inv.CountOf(WeaponRole.Sensor));
        Assert.Equal(1, inv.CountOf(WeaponRole.Gun));

        // The director on its turret roof. Declared rather than found, because it is a subpart of
        // the launcher and the survey only walks parts -- which is the whole reason Provides
        // exists. A standalone director fitted beside it is found on its own and counts again.
        Assert.Equal(1, inv.CountOf(WeaponRole.Camera));
        Assert.Equal(1, inv.CountOf(WeaponRole.FireControl));
    }

    /// <summary>
    /// Declared roles are not a licence to invent parts: a built-in still needs the part it is
    /// built into, so a craft carrying nothing of ours reports nothing.
    /// </summary>
    [Fact]
    public void BuiltInRolesNeedThePartTheyAreBuiltInto()
    {
        List<SurveyedPart> parts = [new SurveyedPart("SomeoneElsesTank", default, doubleQuat.Identity)];

        Assert.False(WeaponSurvey.Survey(parts, Catalogue.Components).IsWeaponSystem);
    }

    /// <summary>
    /// Only a bus flies the rocket under it. Every other weapon is a weapons system with
    /// nothing to fly, and a ballistic computer crewed on it is a tab nobody can use.
    /// </summary>
    [Fact]
    public void OnlyABusIsGivenABallisticComputer()
    {
        foreach (ComponentProfile component in Catalogue.Components)
        {
            List<SurveyedPart> parts = [new SurveyedPart(component.PartId, default, doubleQuat.Identity)];
            bool isBus = component.PartId == BuiltIns.MirvBus.PartId;

            Assert.True(isBus == WeaponSurvey.Survey(parts, Catalogue.Components).HasGuidance,
                        $"{component.DisplayName} gets a ballistic computer only if it is a bus");
        }
    }

    [Fact]
    public void EverySearchSetIsASensorComponentSearchingWithARegisteredSet()
    {
        // The shipped sets: a test pack's may search with anything.
        foreach (SearchSetProfile set in Catalogue.SearchSets.Where(s => s.PartId.StartsWith("KSArmory_")))
        {
            ComponentProfile row = Assert.Single(Catalogue.Components, c => c.PartId == set.PartId);
            Assert.True(row.Role == WeaponRole.Sensor || row.Provides.Any(p => p.Role == WeaponRole.Sensor),
                        $"{set.DisplayName} has no row of its own in the panel");

            SensorProfile? sensor = Catalogue.TrySensorNamed(set.Sensor);
            Assert.NotNull(sensor);
            Assert.False(sensor.CuedOnly, $"{set.DisplayName} searches with a set that finds nothing by itself");
            Assert.Equal(ScopePresentation.Search, sensor.Scope);
        }
    }

    /// <summary>
    /// Every launcher is also a component, because they are two registries keyed on the same part
    /// Id and only one of them decides whether a craft is a weapons system at all.
    ///
    /// <para>A launcher missing here loads, resolves its tubes, matches <c>LauncherForPart</c> and
    /// is then invisible: the panel says "no weapons systems" about a craft carrying it, with
    /// nothing in any log and nothing on screen but a part that does nothing.</para>
    /// </summary>
    [Fact]
    public void EveryRegisteredLauncherIsAlsoARecognisedComponent()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            Assert.True(Catalogue.Components.Any(c => c.PartId == launcher.PartId),
                        $"{launcher.DisplayName} ({launcher.PartId}) is registered as a launcher "
                        + "but not as a component, so no craft carrying it becomes a weapons system");
        }
    }

    /// <summary>
    /// The panel decides whether to draw the guidance section from <c>Armament.Steers</c>; the
    /// system decides which flight model to build when it fires. Two answers to one question, and
    /// they have to agree for every registered launcher.
    ///
    /// <para>The two magazines reach that decision differently, which is what makes this worth
    /// pinning: a belt is built as a <c>Slug</c> outright, so its munition's <c>Guidance</c> is
    /// never read and is left at a default that says the opposite. Only a tube reaches the branch.
    /// Reading either term alone is wrong, and each is wrong about a different launcher — the slot
    /// alone offers a bomb rack a guidance section, the round alone offers one to a Phalanx.</para>
    /// </summary>
    [Fact]
    public void SteersAgreesWithTheFlightModelForEveryArmament()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            WeaponFit fit = WeaponFit.Of(launcher, Catalogue.SensorNamed(launcher.Sensor));

            foreach (Armament arm in fit.Armaments)
            {
                bool flownAsInterceptor =
                    arm.Kind == ArmamentKind.Tubes
                    && Catalogue.MunitionNamed(arm.Munition).Guidance != GuidanceMode.None;

                Assert.True(arm.Steers == flownAsInterceptor,
                            $"{launcher.DisplayName} / {arm.Label}: the panel says "
                            + $"Steers={arm.Steers} while the round is flown as "
                            + (flownAsInterceptor ? "an Interceptor" : "a Slug"));
            }
        }
    }

    /// <summary>
    /// And the reverse: a component naming a launcher role must name a launcher that exists, or
    /// the survey reports a system the loadout cannot be resolved for.
    /// </summary>
    [Fact]
    public void EveryLauncherComponentNamesARegisteredLauncher()
    {
        foreach (ComponentProfile component in Catalogue.Components)
        {
            if (component.Role != WeaponRole.Launcher) continue;

            Assert.True(Catalogue.Launchers.Any(l => l.PartId == component.PartId),
                        $"component {component.DisplayName} ({component.PartId}) claims to be a "
                        + "launcher, but no LauncherProfile has that part Id");
        }
    }

    /// <summary>
    /// A provided row is declared as a profile's DisplayName, and the panel decides whether that row
    /// belongs to the crewed system by matching it back against the profile the system is running.
    /// So the two have to be the same string, resolved from the same registry — anything else is a
    /// second name for one thing, and it fails silently in the only place nobody can unit-test.
    ///
    /// <para>What that costs: a Pantsir reports its working cannon as "fitted, not run" the moment
    /// the panel matches a row called "2A38M 30 mm cannon" against <c>Armament.Label</c>, which is
    /// the belt's heading — "Cannon". Fire control reads neither, so the gun fires throughout and
    /// only the panel lies.</para>
    /// </summary>
    [Fact]
    public void EveryProvidedGunAndSensorRowNamesTheProfileItsSystemRuns()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            ComponentProfile? component = null;
            for (int i = 0; i < Catalogue.Components.Count; i++)
            {
                if (Catalogue.Components[i].PartId == launcher.PartId
                    && Catalogue.Components[i].Role == WeaponRole.Launcher)
                {
                    component = Catalogue.Components[i];
                }
            }

            Assert.NotNull(component);

            WeaponFit fit = WeaponFit.Of(launcher, Catalogue.SensorNamed(launcher.Sensor));

            foreach (BuiltInComponent provided in component!.Provides)
            {
                if (provided.Role == WeaponRole.Sensor)
                {
                    Assert.Equal(Catalogue.SensorNamed(launcher.Sensor).DisplayName, provided.DisplayName);
                }
                else if (provided.Role == WeaponRole.Gun)
                {
                    Assert.True(fit.FirstOf(ArmamentKind.Belt) is not null,
                        $"{launcher.DisplayName} declares a Gun row and its fit carries no belt");

                    // The question the panel asks, asked here where it can be checked.
                    Assert.True(fit.Describes(ArmamentKind.Belt, provided.DisplayName),
                        $"{launcher.DisplayName}'s Gun row is called '{provided.DisplayName}', "
                        + "which its own fit does not recognise -- the panel will report a working "
                        + "gun as 'fitted, not run'");
                }
            }
        }
    }

    /// <summary>
    /// The heading a belt is displayed under is not its identity. <c>Armament.Label</c> is
    /// "Cannon"; the row naming that armament is "2A38M 30 mm cannon". Matching on the first
    /// reports every Pantsir's gun as not run.
    /// </summary>
    [Fact]
    public void AFitDoesNotRecogniseItsArmamentByTheHeadingItIsListedUnder()
    {
        WeaponFit fit = WeaponFit.Of(BuiltIns.PantsirS1, BuiltIns.SearchRadar1Rs1);
        Armament belt = fit.FirstOf(ArmamentKind.Belt)!.Value;

        Assert.True(fit.Describes(ArmamentKind.Belt, BuiltIns.Cannon30Mm.DisplayName));

        // The two are different strings, and only one of them identifies the armament.
        Assert.NotEqual(belt.Label, BuiltIns.Cannon30Mm.DisplayName);
        Assert.False(fit.Describes(ArmamentKind.Belt, belt.Label));

        // A launcher with no belt recognises nothing, rather than matching on a null.
        WeaponFit rail = WeaponFit.Of(BuiltIns.SidewinderRail, BuiltIns.SeekerHeadAim9);
        Assert.False(rail.Describes(ArmamentKind.Belt, BuiltIns.Cannon30Mm.DisplayName));
    }

    /// <summary>
    /// Every launcher has fire control, because fire control is the thing that decides to shoot and
    /// nothing that shoots can lack one.
    ///
    /// <para>It is a declared role rather than a found part, so a launcher that omits it gets no
    /// fire-control row — and every control that lives on that row goes with it: FIRE,
    /// aim with the mouse, fire at the mouse, protecting the craft being flown, and resetting the
    /// installation.</para>
    ///
    /// <para><c>tools/check-tunables.py</c> cannot catch this: it asks whether
    /// a setting is written <em>somewhere</em> in the panel, and <c>MouseFire</c> is — on the one row
    /// only a Pantsir has. Reachable for one system is not reachable.</para>
    /// </summary>
    [Fact]
    public void EveryLauncherProvidesFireControl()
    {
        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            ComponentProfile? component = null;
            for (int i = 0; i < Catalogue.Components.Count; i++)
            {
                if (Catalogue.Components[i].PartId == launcher.PartId
                    && Catalogue.Components[i].Role == WeaponRole.Launcher)
                {
                    component = Catalogue.Components[i];
                }
            }

            Assert.True(component is not null, $"{launcher.DisplayName} has no launcher component");

            bool declares = false;
            foreach (BuiltInComponent provided in component!.Provides)
            {
                if (provided.Role == WeaponRole.FireControl) declares = true;
            }

            Assert.True(declares,
                $"{launcher.DisplayName} declares no fire control, so its panel has no FIRE, "
                + "no mouse aim and no fire at the mouse");
        }
    }

    /// <summary>
    /// What each mode needs from the launcher it was fired by: the uplink that steers it, and the
    /// light it holds its target on. Those are different losses — one cuts the round loose, the
    /// other leaves it flying with its receiver and nothing to receive.
    ///
    /// <para>Every mode has to be named here, so a new one cannot arrive and be quietly assumed
    /// autonomous — the failure would be a round that goes on steering with nothing behind it,
    /// which looks exactly like one that is working.</para>
    /// </summary>
    [Theory]
    [InlineData(GuidanceMode.Seeker, false, false)]
    [InlineData(GuidanceMode.AntiRadiation, false, false)]
    // Its receiver is aboard, so it is not cut loose; what it loses with the launcher is the light.
    [InlineData(GuidanceMode.SemiActive, false, true)]
    // The light is anybody's, so it needs nothing of its launcher once it is off the rail.
    [InlineData(GuidanceMode.LaserHoming, false, true)]
    [InlineData(GuidanceMode.CommandLink, true, false)]
    // Told the point at release and left to it: nothing to uplink, and nothing to lose.
    [InlineData(GuidanceMode.Inertial, false, false)]
    [InlineData(GuidanceMode.None, false, false)]
    public void EachModeSaysWhatItNeedsFromItsLauncher(GuidanceMode mode, bool needsUplink, bool needsIllumination)
    {
        MunitionProfile round = new() { Name = "t", DisplayName = "t", Guidance = mode };

        Assert.Equal(needsUplink, round.NeedsUplink);
        Assert.Equal(needsIllumination, MunitionProfile.NeedsIllumination(mode));
    }

    /// <summary>And the list above covers the enum, so adding a mode fails here rather than in flight.</summary>
    [Fact]
    public void EveryGuidanceModeIsAccountedFor()
    {
        Assert.Equal(7, Enum.GetValues<GuidanceMode>().Length);
    }


    /// <summary>
    /// A weapon has to be able to be released over the target it was flown to.
    ///
    /// <para>Fire control refuses a shot beyond the round's <see cref="MunitionProfile.MaxRange"/>,
    /// which for anything with a motor is what that motor can manage. A reentry vehicle has no
    /// motor: its reach is entirely the arc the bus put it on, so reading the field as a
    /// performance figure caps an intercontinental weapon at whatever number looked reasonable and
    /// the bus then arrives over its target and refuses to let go — with the only symptom a line in
    /// a log about a range nobody thought was a limit.</para>
    /// </summary>
    [Fact]
    public void TheReentryVehicleCanBeReleasedAtIntercontinentalRange()
    {
        MunitionProfile rv = Catalogue.MunitionNamed(BuiltIns.MirvBus.Munition);

        Assert.Equal(GuidanceMode.None, rv.Guidance);

        // Further than any real ballistic missile flies, and short of the geometric limit, which is
        // half a circumference because past it the short way round is the other way.
        Assert.True(rv.MaxRange >= 13_000_000f,
                    $"{rv.DisplayName} can only be let go {rv.MaxRange / 1000f:F0} km from its target");

        // And long enough in the air to get there: half an hour of ballistic flight.
        Assert.True(rv.MaxFlightSeconds >= 1_500f);
    }

    /// <summary>
    /// The reentry vehicle integrates finer than everything else, and nothing else pays for it.
    ///
    /// <para>The round's own symplectic Euler is the largest remaining term in a ballistic shot —
    /// 143 m of the 149 m it lands from its own probe on flat ground, and the slope under a shallow
    /// arrival multiplies that.</para>
    ///
    /// <para>A cannon shell must <em>not</em> inherit it: six warheads at a millisecond is about 300
    /// sub-steps a frame, a 150-shell burst would be 7,500, and that cost has never been
    /// measured.</para>
    /// </summary>
    [Fact]
    public void TheReentryVehicleAsksForAFinerStepAndNothingElseDoes()
    {
        MunitionProfile rv = BuiltIns.ReentryVehicleMk21;

        Assert.True(rv.SubStep < Interceptor.SubStep,
                    $"the Mk 21 integrates at {rv.SubStep * 1000.0:F2} ms, the shared default");

        foreach (MunitionProfile m in Catalogue.Munitions)
        {
            if (ReferenceEquals(m, rv)) continue;

            Assert.True(m.SubStep >= Interceptor.SubStep,
                        $"{m.Name} asks for {m.SubStep * 1000.0:F2} ms, which nothing has priced");
        }
    }

    /// <summary>
    /// And a finer step must not shorten the round's faithful step, which is what
    /// <see cref="WarpPolicy"/> holds the world down to. Halving the step with a fixed sub-step cap
    /// would halve the span one frame may cover and quietly tighten the warp limit for everyone.
    /// </summary>
    [Fact]
    public void AFinerStepDoesNotMoveTheRoundsFaithfulStep()
    {
        foreach (MunitionProfile m in Catalogue.Munitions)
        {
            Assert.True(m.SubStep * m.MaxSubSteps >= m.MaxFaithfulStepSeconds,
                        $"{m.Name} spans {m.SubStep * m.MaxSubSteps:F3} s of frame against the "
                        + $"{m.MaxFaithfulStepSeconds:F3} s it claims to integrate faithfully");
        }
    }

    // 270 kg on a 55 cm base at a Cd of 0.1, in 1.225 kg/m3: the drag the warheads were flown with.
    [Fact]
    public void TheMk21sDragIsItsShapes()
    {
        MunitionProfile rv = BuiltIns.ReentryVehicleMk21;

        Assert.True(rv.DragFromShape);
        Assert.Equal(0.5 * 1.225 * 0.1 * Math.PI * 0.275 * 0.275 / 270.0, rv.AppliedDragK, 9);
    }

    /// <summary>
    /// The registered profile is shared by every rocket in the world, so a swap that edited it would
    /// put the arm under test on both arms of a paired night and read a dead heat.
    /// </summary>
    [Fact]
    public void FlyingARoundAtAnotherSubStepLeavesTheRegisteredProfileAlone()
    {
        double was = BuiltIns.ReentryVehicleMk21.SubStep;

        MunitionProfile fine = (BuiltIns.ReentryVehicleMk21).AtSubStep(0.000125);

        Assert.Equal(0.000125, fine.SubStep, 9);
        Assert.Equal(was, BuiltIns.ReentryVehicleMk21.SubStep, 9);
    }

    /// <summary>
    /// The sub-step count scales with the step, so a finer warhead does not shorten
    /// <see cref="MunitionProfile.MaxFaithfulStepSeconds"/> and hold the whole world's timewarp down
    /// with it.
    /// </summary>
    [Fact]
    public void AFinerSubStepDoesNotMoveTheFaithfulStep()
    {
        MunitionProfile shipped = BuiltIns.ReentryVehicleMk21;
        MunitionProfile fine = (shipped).AtSubStep(shipped.SubStep / 8.0);

        Assert.True(fine.SubStep * fine.MaxSubSteps >= shipped.MaxFaithfulStepSeconds,
                    $"a {fine.SubStep * 1000.0:F3} ms warhead spans only "
                    + $"{fine.SubStep * fine.MaxSubSteps:F3} s of frame against a faithful step of "
                    + $"{shipped.MaxFaithfulStepSeconds:F3} s");
    }

    /// <summary>
    /// Only the Pantsir refills itself. Everything else stays empty until somebody presses Reload.
    /// </summary>
    [Fact]
    public void NothingButThePantsirReloadsByItself()
    {
        Assert.Contains(Catalogue.Launchers, l => l.PartId == "KSArmory_Prefab_Launcher6");

        foreach (LauncherProfile launcher in Catalogue.Launchers)
        {
            bool pantsir = launcher.PartId == "KSArmory_Prefab_Launcher6";

            Assert.True(pantsir == (launcher.ReloadSeconds > 0f), $"{launcher.DisplayName} tubes");
            Assert.True(pantsir == (launcher.GunReloadSeconds > 0f), $"{launcher.DisplayName} belt");
        }
    }

    [Theory]
    [InlineData("AIM9XSEEK")]
    [InlineData("AIM120SEEK")]
    public void AFightersMissileHoldsACraftChasedAtItsOwnSpeedAndNotAParkedOne(string sensor)
    {
        SensorProfile seeker = Catalogue.SensorNamed(sensor);
        Brutal.Numerics.double3 ahead = new(0, 5000, 0), nose = new(0, 1, 0);
        ThreatModel.ContactSignature fighter = new(8.0, 3000.0);

        Assert.True(ThreatModel.TryAssess(ahead, new(0, 5, 0), nose, seeker, fighter, out _));
        Assert.False(ThreatModel.TryAssess(ahead, new(0, 0, 0), nose, seeker, fighter, out _));
    }

    [Fact]
    public void OnlyTheF35BsCameraStartsWithALevelHorizon()
        => Assert.Equal([F35BRig.PartId], Catalogue.Optics.Where(o => o.LevelHorizon).Select(o => o.PartId));
}
