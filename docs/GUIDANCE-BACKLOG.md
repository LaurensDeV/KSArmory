# Guidance backlog

**A backlog, not a record.** The guidance and seeker types worth adding eventually, what each one
needs, and what already exists that it can build on. Collected from the KSA Discord's *Guidance
Systems* thread and from the notch and multipath discussion. Nothing here is scheduled.

[`WEAPON-TAXONOMY.md`](WEAPON-TAXONOMY.md) is the same question asked about whole weapon families;
where an item here depends on one of its gaps, the gap is named by its number there.

## What exists

| Real-world type | Here | Where |
| --- | --- | --- |
| Active radar homing (ARH) | `GuidanceMode.Seeker` with `SeekerBand.Radar` — AIM-120C | `Sim/Interceptor.cs`, `Sim/SeekerLock.cs` |
| Infrared homing | `GuidanceMode.Seeker` with `SeekerBand.Infrared` — AIM-9J | same |
| Passive radar homing / anti-radiation | `GuidanceMode.AntiRadiation` — AGM-88 | `Sim/MunitionProfile.cs` |
| Semi-active radar homing (SARH) | `GuidanceMode.SemiActive` — no shipped weapon uses it | `MunitionProfile.NeedsIllumination`, `WeaponSystem.Illuminating` |
| Semi-active laser (SAL) | `GuidanceMode.LaserHoming` — no shipped weapon uses it | `MunitionProfile.NeedsIllumination`, `WeaponSystem.TrySpotFor`, `Sim/SpotSearch.cs` |
| Command guidance (target-referenced) | `GuidanceMode.CommandLink` — 57E6 | `MunitionProfile.NeedsUplink` |
| Inertial / coordinate | `GuidanceMode.Inertial` — B61-12 tail kit | `Sim/TailKit.cs` |
| Proportional navigation | one law, N·(ω × Vc) projected square to the flight path | `Interceptor.GuidanceAccel` |

## Seeker and guidance types to add

Roughly in order of how much existing code each one reuses.

1. ~~**Semi-active radar homing (SARH).**~~ **Built**, unflown: `GuidanceMode.SemiActive`, lit while
   the launcher's set transmits with the contact in its volume and its track off chaff. Unlit the
   round coasts with its fuse armed and steers again if the light comes back, so the launcher cannot
   turn away, go silent or die until impact. Chaff in the target's cell takes it as it takes an
   active seeker, and `FireLadder` holds the shot while the set is not lighting the lock. The
   illuminator as a scarce channel (Aegis) is taxonomy gap 4 and still not built.

2. ~~**Semi-active laser (SAL).**~~ **Built**, unflown: `GuidanceMode.LaserHoming` homes on a spot
   on the weapon's own code (`SystemConfig.LaserCode`), whichever craft is holding it, re-read every
   step from the round's own eye through its seeker cone and the ground in between
   (`WeaponSystem.TrySpotFor`). With no spot it is unlit and coasts with its fuse armed, exactly as
   an unlit SARH round does, and a mark coming back puts it back on the engagement. It is fired at
   the mark rather than at a track, so `FireAtLock` needs no lock and `FireLadder` holds the shot
   until somebody is lasing — and never fires it on auto-engage, which would send it at whatever the
   set happened to hold. The seeker cone is gated at the launcher like an active seeker's and, unlike
   every other round, a designation does not waive that: the mark **is** its target.

   What a real SAL weapon still does not do here: pick its spot up part way down after a blind
   launch is the ordinary case rather than a special one, since a round with no spot simply coasts
   until one appears; but nothing models the seeker's own field narrowing with range, laser
   atmospherics, or a pulse code mismatch as anything but a different number.

3. **Seeker notch.** A Doppler seeker that loses a beaming target with no chaff involved, but only
   when **looking down**, with the ground behind the target; looking up against the sky there is no
   clutter to filter and beaming buys nothing. `SeekerLock` already computes both closing speeds for
   the chaff gate. Off at zero, like every discrimination field.

4. **TV / contrast seeker.** An imaging head locked before launch on a target's contrast
   against its background. No decoy fools it (`SeekerBand.None` already means that), but it needs
   light: it should fail at night and against a target in shadow. The sun factor `TracerLook` uses for
   ball rounds is the same question. Maverick, early Hellfire alternatives.

5. **Millimetre-wave radar.** A radar seeker with a small resolution cell, so chaff has to be much
   closer to the target to matter (`ChaffNotch.CellMetres` becomes per-munition), and one that can pick a
   ground vehicle out of clutter. Brimstone, Longbow Hellfire. Most of it is profile numbers once the
   cell size is a profile field.

6. **Augmented PN (APN).** PN plus a term for the target's own acceleration, so a manoeuvring target
   costs less miss. `Sim/AccelerationEstimate.cs` already produces a checked target acceleration for
   the gun's lead. Zero-effort-miss PN is the same idea stated differently. Worth doing only with a
   headless engagement that PN misses and APN hits, in the style of `GuidanceDiscriminationTests`.

7. ~~**Mid-course plus terminal guidance.**~~ **Built**, unflown: `MunitionProfile.Terminal` is a
   mode and a handover bound, and `IProjectile.Guidance` is what a round in flight is asked. One
   handover rather than an arbitrary sequence, which is what every two-phase weapon in the list is.
   No built-in uses it; a pack declares `<Terminal>`.

8. **Beam riding and SACLOS.** The launcher owns a line and the round flies along it: Kornet,
   Starstreak, TOW. Taxonomy cluster 3; a launcher-referenced law, not a bearing to the target.

9. **Multipath.** A radar seeker's elevation track degrading near a reflecting surface, worst over
   calm sea. Deferred until there is a low-level threat worth modelling (a sea-skimmer or a cruise
   missile). If it arrives before then, noise in the seeker's elevation estimate growing as height
   above the surface falls is enough; a two-path model is not needed.

## Out of scope for now

- **Procedural missiles**, built from parts with a guidance type assigned to a command part. Rounds are
  simulated by the mod rather than as KSA vehicles, for reasons in `CLAUDE.md` (*Design decisions*),
  so a missile assembled from parts would need a different model. Data-defined missiles through a
  weapon pack ([`WEAPON-PACKS.md`](WEAPON-PACKS.md)) are the supported way to make your own today.
- **Guidance for ordinary craft** — landing on a site or flying to meet another craft. That is an
  autopilot rather than a weapon; the ballistic computer's `VehicleCommand` is the only precedent.
- **Air-launched guidance from aircraft in atmospheric flight** waits on KSA's aerodynamics, which
  RocketWerkz are working on.
