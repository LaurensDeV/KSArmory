# CLAUDE.md

A point-defence mod for **Kitten Space Agency** (KSA, RocketWerkz). A **Pantsir-S1** — search
radar, proportional-navigation interceptors, a proximity-fused warhead, twelve rounds in two pods
of six on an 8×8 chassis — and an **AIM-9J**, which slides off the launch rail it brings
and is the shipped example of a launcher with nothing that moves, an **AIM-120C**
on the same rail, with ten times the reach and the first *round*
whose art was authored rather than generated, an **AGM-88 HARM** on the rail, which
is the one whose target has a say in whether it is one: it homes only on a radar that is switched on, a
**Mk 15 Phalanx CIWS** that stacks on a 3 m node and is the one with no missiles at all, a
**5"/54 Mk 42 mount**, which is the other one with none and the opposite weapon — forty rounds a
minute to the Phalanx's four and a half thousand, and shells that burst on a time fuze rather than
having to hit — an **M197 chin turret**, a three-barrel 20 mm cannon that hangs under a nose and
traverses ±110° — and a **B61** on that launcher, which is the one that neither aims nor fires: it lets a bomb go
and the ground does the rest — and two **Zuni pods**, a LAU-10 of four and a pod of six, which are that rack's
release with a motor behind it: unguided rockets, fired without a lock and flown on their own burn. A **Mk 82
Snakeye** hangs from that rack by 14-inch hooks: a 500 lb bomb whose tail springs open into four blades as it
leaves, so it falls slowly enough for an aircraft releasing it low to get clear. The **ALE-47 dispensers**, one of flares and one of chaff, shoot nothing:
they throw decoys that take a missile's seeker away from the craft carrying them. The **IRST** finds what the sights look at: a
passive heat sensor whose head turns behind a faceted window, feeding one picture per craft. Three sights come with them, and they are the
same instrument on different mechanisms: an **EO director** on a mast, a **Rafael LITENING
pod**, whose whole nose rolls about the pod's centreline while the sight nods within it, and the
**YAL-1 nose turret**, that same roll-nod head scaled to a 1.5 m telescope and stacked on a 3 m node —
and the one sight that is also a weapon, burning through the part its megawatt beam is held on.
And an **F-16**, which is a craft rather than a weapon: a root part with a cockpit and a seat that
the stores face-snap onto, an M61A1 in its wing root that is aimed by pointing the jet, a rocket for an engine since KSA has no other kind, burning as a turbofan
because the mod replaces its thrust and fuel flow, and wheels that are the mod's springs. Its whole airframe is flown by the mod inside KSA's integrator, as Rhen's
Procedural Aeronautics flies its wings, and like the real jet it is unstable in pitch: its fly-by-wire
commands g with the gear up and a pitch rate with it down, short of a 25° angle of attack.
And an **F-35B**, the second craft and the opposite way round: KSA flies it, on two groups of its own rockets
that the mod keeps one of lit and an attitude hold the mod aims, so it hovers, converts to forward flight on **V** and stands on fixed pads. It brings
bays whose doors open for the store being released, a radar, a sight, and four stores: a **GBU-32**, an **AIM-9X**,
an **AIM-120C** on an ejector and a **GPU-9/A** gun pod.

## Read this first

**`docs/FRAMES-AND-EPOCHS.md` is the one to read before touching rounds, drawing or timing.**
A frame or epoch mismatch is multiplied by 29.8 km/s of ecliptic motion, and that file has the
engine's actual contract, the rules that follow from it, and how to tell the four failure shapes
apart.

**`docs/KSA-MODDING-NOTES.md` is the distilled result of reverse-engineering the game.** It has
the runtime, the loader contract, the type signatures, the reference frames and the gotchas.
Read it before touching anything KSA-facing — it will save you an hour of decompiling.

KSA has **no official code-modding API**. Everything is community tooling against a pre-release
game, so the API moves between builds.

**Reach a running game through the `mcp__ksa__*` tools, not by shelling out.** `ksa_status` answers
"is it up and what is in the world" in one call — do not poll `tasklist.exe` for it — and
`ksa_capture` hands back the screenshot inline. `python3 tools/ksa-mcp/server.py cli ...` is the
same server and is the fallback for when no MCP client is attached; it costs an extra round trip per
image and wipes `tools/ksa-mcp/last/` on every call, so a capture not copied out is gone.

## Comments and documentation

**Docs are part of the change, not a follow-up.** If a change makes a line in `CLAUDE.md`, a
`docs/` file, `README.md` or a comment untrue, fix it in the same commit. A stale line is worse
than a missing one: it is trusted, and nothing in a build fails when it goes wrong.

**Comment why, never what.** The code says what it does. A comment earns its place only when the
reason is not recoverable from reading it — an engine contract, a measured number, a constraint
imposed from somewhere else in the frame, an ordering that looks arbitrary and is not. Everything
else is noise that goes stale.

```csharp
// Anchor to the tube, not the orbit position: those differ by metres on a landed craft.   ok
double3 travelPart = asmb2Part * (ecl2Asmb * travelEcl);

// Convert the travel into the part frame.                                                 delete
double3 travelPart = asmb2Part * (ecl2Asmb * travelEcl);
```

**Keep them short.** A sentence or two. If a comment needs paragraphs, the explanation belongs in
`docs/` with a one-line pointer to it — that is what `docs/FRAMES-AND-EPOCHS.md` and
`docs/MODULARITY.md` are for.

**State the fact, not the history.** A comment says what is true now. It does not narrate what the
code used to do, what broke, when it was reported, or which commit fixed it — that belongs in git,
and the reasoning belongs in `docs/`. History in a comment ages badly, buries the invariant in
storytelling, and is unreadable to anyone who was not there.

```csharp
// elapsed is incremented after the step so the round's position and the back-dated
// target share an instant. Splitting them costs ~142 m at 29.8 km/s.                      ok

// elapsed used to be incremented first, which paired the round with the END of the
// sub-step. Reported from play as rounds appearing sideways; caught by
// ProjectileContractTests on its first run. See commit 6351118.                           delete
```

Both say why. Only the first will still be true and useful in a year.

**When in doubt, delete.** An unnecessary comment is not neutral: it is another thing that can
drift out of step with the code and mislead the next reader. Deleting one is a real improvement,
not a loss.

What stays is the *invariant* and its consequence — the ordering that looks arbitrary, the
measured number, the engine contract. What goes is how anyone came to know it.

### Writing them: the default is no comment

**Before writing a comment, name the fact it carries that the code does not.** If that fact
cannot be said in one clause — an engine contract, a measured number, a constraint from
elsewhere, an ordering that is not arbitrary, an approach that was tried and lost — there is
no comment to write. Most new lines get none.

**A comment describes the code, never the edit.** "Now reads the air alone", "changed to
midpoint", "new:", "fix for the short shot" are all the diff talking. What changed and why
goes in the commit body and in the reply to the user; the comment says only what is true of
the line as it stands.

**Rename before commenting.** If a comment explains what a name means, the name is wrong.
Fix the name and drop the comment.

**Two lines at the site, the rest in `docs/`.** A comment that wants a third line is a doc
paragraph with a one-line pointer. Do not put the derivation, the alternatives or the
measurement table in the source.

**A number carries its unit and what it was measured on.** "0.2 m, flown at 23 km" is a
fact; "about 0.2" is not, and neither is a rig number written as though it were flown.

**None of these, ever:**
- an XML `<summary>` that restates the member's name or signature
- section banners and dividers
- commented-out code
- a `TODO` with no condition that would close it
- a comment addressed to the reviewer ("note that", "as requested", "see above")

**In a test, the name says what is asserted.** A comment is for why the fixture is shaped as
it is — the platform advanced before the update, the step varied — because that is what a
later reader "simplifies" away.

### Reading and editing them

**A comment is a claim, not evidence.** Check it against the code before reasoning from it,
and never copy a claim from one comment into another, or into a doc, without having verified
it.

**Changing a line means re-reading the comments around it.** One the change makes untrue is
fixed or deleted in the same edit. That includes the method's doc comment and any `docs/`
line the comment points to.

**Trim a long comment to its invariant; do not delete the invariant with it.** A verbose
comment usually has one sentence worth keeping. Find it before cutting.

**Clean up over-commented code when you meet it.** In any file a task reaches, trim or delete
comments that restate the code, narrate history or run to paragraphs, whether or not the
task is about them. Keep the invariant; move reasoning worth keeping to `docs/` with a
pointer.

**In a commit of its own.** A comment cleanup is `style`, separate from the `fix` or `feat`
it rode in with, so the behaviour diff stays readable and the cleanup can be reverted alone.

## Committing

**Every commit message must be a [Conventional Commit](https://www.conventionalcommits.org/).**
This is not a style preference — semantic-release parses these to decide the next version, so a
message that does not parse silently produces no release and never appears in the changelog.

```
feat(turret): elevate the pods on their trunnions
fix(rounds): anchor bodies to the tube they left, not the orbit position
docs: write an install guide
refactor(sim): split launch geometry out of LauncherPart
```

| Type | Version effect |
| --- | --- |
| `feat`, `fix`, `perf`, `build`, `revert` | **patch** |
| `!` after the type, or a `BREAKING CHANGE:` footer | **major** — see the 1.0.0 note below before using this |
| `docs`, `refactor`, `test`, `chore`, `ci`, `style` | no release, and none of them appear in the changelog |
| a **minor** | never automatic — tag it by hand |

**The type says what a change is; it does not decide how big the version bump is.** `feat` cuts a
patch like everything else, so labelling something a feature is a changelog decision rather than a
release-size one. That split is deliberate: a mod's routine flow is features, enhancements and
fixes together, and bumping minor for each of them makes the middle digit a commit counter.

For calibration: a patch is the right size for a guidance overhaul, a new targeting UI and a dozen
fixes shipped together. A minor means more than that — a new weapon system, or a compatibility
milestone.

**A minor is a deliberate act.** When something genuinely lands — a new weapon system, a KSA
compatibility milestone — tag it:

```bash
git tag -a v0.9.0 -m "second weapon system"
git push origin v0.9.0
```

semantic-release reads the newest tag and carries on from it, so the next `fix` after that is
0.9.1. A tag is the only thing that anchors a version, which is why the first release needs one
too.

Scope is optional but useful; prefer the area touched — `turret`, `rounds`, `radar`, `sim`,
`model`, `ci`. Keep the subject in the imperative and under ~72 characters, and use the body to
say *why* when the reason is not obvious from the diff.

**`feat` still means a player can observe the difference in the shipped archive.** Capability that
nothing in the definition files or the panel yet uses is `refactor` — it becomes a feature in the commit
that uses it, which is also the first commit whose behaviour anyone can check. This matters for
the changelog rather than for the version now: a Features section listing things nobody can reach
is worse than a short one.

Scope is not consulted either: `feat(tools)` on a developer script is still a `feat` and still
cuts a release, publishing an archive identical to the last but for its version string. Developer
tooling is `chore`, `ci`, `test` or `refactor`. The
commit-msg hook warns when a `feat`/`fix`/`perf` commit touches nothing under `src/KSArmory/`;
it only warns, because a packaging fix in `tools/package.sh` genuinely changes what ships without
touching `src/` and no mechanical rule gets that right.

**No `Co-Authored-By` trailer, and no other attribution footer.** Commits carry the repository
owner's name and nothing else, whoever or whatever drafted them. This overrides any default to add
one.

Split unrelated work into separate commits rather than one large one: the changelog is generated
from these, so a commit that does three things describes none of them well.

**But "unrelated" is about the change, not about the hour it was made in.** A weapon system's
history runs to hundreds of commits, and measuring what dominates them says where the excess is:
of the 239 touching the ballistic surface, **89 reach the changelog and 76 are `docs`**. The
changelog is not the problem — it is about eleven lines a release. The research loop being recorded
twice is, once in `docs/` and again as a commit per finding.

Two rules follow, and neither touches the `feat`/`fix` split, which is real work a player can
observe:

**Batch a session's `docs` into one commit.** A night's measurements, the doc they land in, and
the stale lines they falsify are one unit of work, not five. Nothing is lost: `docs` never reaches
the changelog, and the file content is identical either way. Write the story in the body — that is
what makes the archaeology possible later, and it is worth more there than spread across five
subjects.

**An arm is squashed, or it never lands at all.** `Merge, do not squash` below is about `dev`→
`main`, where semantic-release reads individual commits to build the changelog; an `arm/*` or
`agent/*` branch has no such constraint. An arm that **loses** does not merge — it becomes one line
in the relevant `docs/` file and the branch is deleted, because a losing arm's internal steps are
noise nobody will read. An arm that **wins** is squashed into one `feat`/`fix` carrying the flown
numbers, which is what a reader wants anyway.

**Commit to `dev`, not to `main`.** `main` is the release branch and a push to it cuts a release
and publishes to SpaceDock — see [CI and releases](#ci-and-releases). Everything lands on `dev`
first and rides to `main` in a merge when a release is wanted.

**Do not commit a behaviour fix as a fix until it has been verified in game.** Compiling, passing
the suite, and having a plausible mechanism are not evidence — this mod's hardest bugs live in
the gap between the maths and what KSA actually does, and that gap is only visible in flight.

So: **ship the diagnostic, not the guess.** Instrumentation that will find a cause is worth
committing — say that is what it is. A speculative fix labelled as a fix buries the real cause and
makes the history lie about what was wrong. If something is unverified, write that in the commit
message and leave the decision to the user.

And a regression test only counts **if it fails against the old code**. Check that it does, every
time. A test that advances the platform by exactly the `v*dt` it passes in cancels the error it
is meant to detect, so it passes against the broken code as readily as the fixed — which looks
like proof and is worth nothing.

**This is enforced.** `tools/check-commit-msg.sh` runs both as a local `commit-msg` hook
(`./tools/install-hooks.sh`, using `core.hooksPath` so hooks arrive with a pull) and as a CI job
over every commit in a push or PR. One script drives both, so they cannot drift apart. It skips
merges, reverts and `fixup!`/`squash!`/`amend!`; semantic-release's own `chore(release):` commit
parses as it is.

## Environment

- **KSA install**: wherever the launcher put it -- `./tools/ksa-game-dir.sh` answers, and every
  tool takes `KSA_DIR` to override it. On this box the Ahwoo/Neutrino launcher's library,
  `/mnt/c/Program Files/Ahwoo/Games/Kitten Space Agency`; a hand-unpacked copy used to sit at
  `/mnt/c/Program Files/Kitten Space Agency`, which is still tried (Windows game, WSL dev)
- **KSA build these notes were taken against**: `2026.12.16.6121`
- The system `dotnet` is 8.0 and **cannot build this** — the mod targets **net10.0**
  (`error NETSDK1045`). A .NET 10 SDK is installed at `~/.dotnet`.
  **Use `tools/build.sh` / `tools/test.sh`**, which source `tools/env.sh` to fix PATH. Bare
  `dotnet` commands fail. In an interactive shell, `source tools/env.sh` once.

- `Import/` holds the game's assemblies and is **gitignored**. Repopulate with
  `./tools/sync-import.sh`. Nothing builds without it — though the build also finds a game
  install or a `ksa-game-assemblies` checkout on its own, see `Directory.Build.props`.
- **When KSA updates, four things have to move together**, not just `Import/`. See
  [After a KSA update](#after-a-ksa-update); getting it wrong makes CI build the mod against a
  different game from the one you are testing on, silently.
- **The game is launchable from WSL** — interop is enabled, so `tools/run.sh` starts
  `StarMap.exe` directly. `run.sh` finds it under the Windows user profile — override with
  `STARMAP_DIR`. It reads `./StarMapConfig.json` **relative to its own directory**, so it must be
  launched from there.
- **A developer's install is marked by a `developer` file beside the DLL**, which `tools/deploy.sh`
  writes and `tools/package.sh` never carries, since it stages from the build output. `Build.Developer`
  reads it at load, and only then do the bridge and the scenario runner start, and the panel show
  what exists for working on the mod: Capture for Claude, the shader-pass slider, the fin sweep, the
  diagnostic dump and warhead trace, tube markers and the Ballistic tab's Engineering fold. A player
  keeps the sandbox tools — slow motion, test targets, explosions on click, moving craft, the log and
  Verbose log, which is what a bug report wants. **A new developer-only control goes behind it**,
  and the startup line in the log says which kind of install is running.
- **The mod writes its own log** to `<KSA user dir>/Logs/KSArmory.log`, readable from WSL, with the
  session before kept as `KSArmory.prev.log` so relaunching to investigate does not erase the evidence;
  `./tools/ksa-user-dir.sh` prints that directory and `./tools/run.sh --attach` follows the log.
  `Console.WriteLine` only reaches stdout, and KSA's own log — one per session, the newest
  `KittenSpaceAgency.<yymmdd-hhmmss>.<pid>.log` in the same folder — is written by its internal
  logger which mods cannot reach, so the mod's own file is the debugging channel.
  KSA's log is still the place to look for mod discovery and asset/XML errors.

## Commands

```bash
./tools/doctor.sh                          # can this machine build, test and run it? -- start here
./tools/check-all.sh                       # everything CI runs (~45 s); also the pre-push hook
./tools/build.sh                           # build the mod (handles the SDK PATH)
./tools/test.sh                            # guidance + fuse tests; needs the assemblies, not the game
./tools/test.sh --studies                  # ...the instruments instead -- what a push does not wait for
./tools/validate-parts.py                  # part XML, launch geometry, registered PartIds; runs in deploy.sh
./tools/validate-parts.py --mod-root ../MyWeaponPack   # ...or a weapon pack's folder, against its own parts
./tools/pack-api.py --check                # has the API weapon packs bind to moved?
./tools/check-studies.py --check           # has a test been taken out of the push loop?
./tools/model/build.sh                     # rebuild the generated atlas and its palette (needs Blender)
./tools/model/checkswept.py                # does a cover stand proud, and is every trainer's travel swept?
./tools/model/checkring.py --check         # is a thruster ring steering on more than its axial pair?
./tools/check-boundary.sh                  # Sim/ must not reference KSA types
./tools/check-network.sh                   # the mod only reaches the network when Send is clicked
./tools/check-bodies.sh                    # the burst code names no planet, and every Earth constant is a stated reference
./tools/check-tunables.py                  # every setting has a control that reaches it
./tools/check-comments.sh                  # history in comments, XML docs on privates, ratios
./tools/check-shaders.sh                   # the compute shaders compile, against the game's library
./tools/check-docs.sh                      # layout table, API counts and KSA build vs reality
./tools/wiki/build.py --serve              # the wiki with its 3D models, at http://127.0.0.1:8000
./tools/package.sh                         # release zip into dist/ -- no symbols, no game DLLs
./tools/deploy.sh                          # build and install into the KSA mods folder
./tools/run.sh                             # build, deploy, launch, show the mod's output
./tools/run.sh --attach                    # follow a game that's already running
./tools/scenario.sh head-on                # fly one engagement unattended and report pass/fail
./tools/scenario.sh mirv                   # ...or the whole ballistic shot, and score the group
./tools/scenario.sh 'mirv:24S,62W;24.1S,62W'  # ...or one bus at several places, each scored on its own
./tools/scenario.sh drop                   # ...or a B61 off a climbing rocket, against the sight
./tools/scenario.sh gunnery                # ...or a gun against drones crossing past it, every shell scored
python3 tools/ksa-mcp/server.py cli status # bridge FALLBACK; prefer the mcp__ksa__* tools -- docs/VISUAL-TESTING.md
./tools/shot-batch.sh --arms base=dev,x=arm/x --blocks 12   # fly a night of them, interleaved
./tools/shot-report.py ~/shots/<night>     # ...and say what it settled -- read SHOT-PROTOCOL.md
./tools/ksa-user-dir.sh                    # where KSA keeps Logs/, mods/ and saves on this box
./tools/setup-starmap.sh                   # one-off: install StarMap and write its config
./tools/check-assemblies.sh --game         # has the installed game moved past the lock?
./tools/check-ksa-version.sh               # has RocketWerkz published a newer build?
./tools/api-surface.sh                     # record the KSA API this mod binds to
./tools/api-surface.sh --check             # ...and fail if the record is stale
./tools/decompile-assemblies.sh ../ksa-game-assemblies   # refresh the decompiled corpus
./tools/ksa-api-diff.sh ../ksa-game-assemblies           # which KSA changes hit this mod?
./tools/sync-import.sh                     # refresh Import/ -- NOT the whole story after a
                                           #   KSA update; see "After a KSA update" below

source tools/env.sh                        # then bare dotnet works in this shell
cd tools/apidump && dotnet run -- ../../Import members KSA.Vehicle   # inspect the game API
./tools/meshinfo.py "<KSA>/Content/Core/Meshes/CoreStructuralA_MeshAtlas.glb" Tube  # mesh bounds
```

## Layout

**The source is split by whether it touches KSA.** `Sim/` cannot; `Ksa/` does. That is not a
convention to remember — the test project links `Sim/**` wholesale and references no KSA
assembly, so a `using KSA;` under `Sim/` fails the test build. It also means a new file under
`Sim/` is tested the moment it exists, with no build plumbing to add.

**`docs/LAYOUT.md` is the file-by-file index**: what every file under `src/`, `tools/` and
`tests/` is for. A new file under `Sim/` or `Ksa/` needs a row there in the same commit, which
`./tools/check-docs.sh` enforces either way.

## 3D model pipeline

**New art is authored in Blender over MCP, in a live session** — a build script exec'd in the open
document, never a headless or CLI run nobody is watching. `.claude/skills/ksa-blender/SKILL.md` is
the whole procedure; the short version is that the `.blend` stays the source and the loop is build,
look, adjust rather than emit and hope, with renders from fixed views sent at every round. **A human signs off on
the geometry before anything is unwrapped, baked or exported**, because everything past that point
is welded to the shape.

**The headless generator still builds two parts and still has to keep working.** The LAU-7 rail and
the EO director come out of `tools/model/atlas.py` into one atlas sharing one
palette material. Keep it working; do not extend it. **Its rules are in `tools/model/CLAUDE.md`** —
the Blender install, the build-look-adjust loop, the two defects no preview shows, and what
`checkmesh.py`, `checkswept.py` and `validate-parts.py` each catch — which loads when those files
are touched.

**An authored asset's `.blend` is its source, and it is not in this repository** — what is committed
is the export. So a committed asset cannot be regenerated from a clean checkout, which is why
`checkmesh.py` and `validate-parts.py` matter more for authored art than for generated: they are the
only gate on something nobody can rebuild.

**An authored asset that obeys the contract needs no import step at all.** The suspension rail is
the demonstration: exported in part space with its origin on the mounting face, node names matching
mesh names, its own `_VM` twin and a `_ColPrim_` box carrying the collider, it is copied in as
exported and only declared. The pod needed a tool because its export did none of those things —
which is the difference the skill file exists to close.

**Run `./tools/model/checkmesh.py` on any export, generated or authored.** Flickering white speckle
in game is z-fighting or a degenerate UV, the two look identical, and the checker tells them apart
where an eye cannot.

### Runtime part transforms work — the turret traverses and the pods elevate

**Writing a subpart's transform each frame moves it**, confirmed in game.

**Subparts are `Part` objects in their own right.** `Part.SubParts` is a `ReadOnlySpan<Part>`,
each with settable `Asmb2ParentAsmb` *and* `PositionParentAsmb` — so the launcher stays a single
part in the editor and still articulates.

What it depends on:

- **`ResetCachedPosMatrixValues()` must be called after the write.** `Part` caches
  `_matrixAsmb2Parent` and friends; without the reset the new value is stored and ignored.
- **A subpart rotates about its own mesh origin.** The turret and pod meshes are exported
  recentred on their pivots and put back with `<Position>` in the XML. Without that, a subpart swings round the chassis like a wrecking ball.
- **SubParts do not nest.** The asset XML places every `<SubPart>` against the `<Part>`, so the
  pods and the search array are *siblings* of the turret, not children. The mod composes the
  rotations itself and rewrites their `PositionParentAsmb` every frame — otherwise they would
  turn on the spot while the turret rotated out from under them.
- **The pods are modelled at their working elevation, not flat**, and runtime elevation is
  applied as a rotation *away* from that reference. A refused write then leaves the vehicle in
  a pose that looks right rather than with its tubes through the tracking radar.
- **`Vehicle.Asmb2Ego` doubles as world→part orientation.** Ego is a pure translation of Ecl, so
  for a *direction* the two agree exactly, and its conjugate turns a world bearing into the part
  frame the drives work in.

Tube offsets are emitted **pod-local**, so the launch markers ride both axes for free — and
`Visuals.DrawLoadedTubes` must resolve them through `PodsPart`, **not** `TurretPart`. Passing
the turret compiles, looks right, and is very nearly right: the markers still follow the
traverse and simply refuse to go up and down with the pods.

**The pods will not depress into the vehicle's own bodywork.** `Turret.DepressionFloorAt`
raises the elevation floor to 15° across a forward arc, over the cab. The model's racks clear the hull
at level on every bearing and touch it at some from 3° below (swept in Blender), so there it is margin.
It eases in across the arc edge, and is enforced against
the *current* bearing in `Update` so traversing into the forward sector lifts the pods on the
way round rather than on arrival. A flat depression limit everywhere would be simpler and
worse — off the beam the pods can legitimately come down to level, which is the shot against
anything skimming the horizon.

`Visuals` draws a cyan line along where the drives think they point, on `Config.DrawTurretFacing`
— its own switch rather than riding on the radar volume, because it is what separates "the maths
is wrong" from "the engine ignored the write" and is the one line worth keeping when everything
else is off.

The overlay is drawn for **one** system by default. There are as many overlays as there are crewed
systems, and four search cones around four craft is not four times as useful;
`Config.DrawOverlayForFocusedOnly` off draws them all, which is the case for comparing two sites.

**And the Pantsir drives, on its own wheels** (`Ksa/Trucks.cs`, `Sim/PantsirRig.cs`): **G** raises and lowers
its four levelling legs, and with them up the pitch keys drive it, the yaw keys steer and **B** brakes. With
the legs down it stands at the part's origin on one collider plate under them, and its springs are not stepped.
**The plate is one wide box because KSA judges a landing by the area that takes it**: a pad the size of a real
foot broke the truck at half a metre a second. **Off its legs it is stowed for the road and fires nothing**:
the turret locks forward with the tubes level, the search array stops on a face, and fire control holds with
`on its wheels, lower the legs to fire`. Left standing on its wheels it is parked after a second, and from
about 10x KSA holds it still. **Its centre of mass stays at the part's origin**, on the ground under it,
because a save places a craft by its centre of mass and moving it buries every saved one; so it does not roll over.

The turret traverses on the chassis. The pods, the cannon and the tracking radar's drum ride it
and elevate, the drum by 0.88 of what the cannon does, and the director points for itself. The **search
array** has two faces and turns continuously off the clock rather than off the track — it is a search set,
so it never stops and never aims.

The Pantsir's boresight is local "up" — its set sweeps a hemisphere regardless of where the tubes
are aimed, and the spinning array is cosmetic. That is its `SensorProfile`'s choice rather than a
limit: `BoresightMode` also offers `PartForward`, which the Sidewinder rail uses because a seeker
head looks where the rail points, `TurretAxis`, which follows the traverse, and `MountNormal`,
out of the face the part is bolted to, for a sight.

## Adding a weapon system

The mod is built around profile types and a registry, so a new launcher, round or sensor is
**data plus art**, not new logic. Every built-in is defined in a file in `src/KSArmory/KSArmory/`,
one per family, read by the same reader a third-party pack goes through (`docs/WEAPON-PACKS.md` has
every element and attribute). No fire-control, guidance or drive code names any of them; anything
else naming one is a doc comment citing what it was modelled on. **The LAU-7's entries in
`KSArmory/Rails.xml` are the worked example** — a whole second system in a few dozen lines. That
part is now hidden from the editor and kept for saves, and its mesh comes from the headless
`tools/model/sidewinder.py`, which new art does not follow.

1. **Model it** — authored in Blender over MCP, per `.claude/skills/ksa-blender/SKILL.md` and
   [3D model pipeline](#3d-model-pipeline); the headless generator is not extended. Run
   `tools/model/checkmesh.py` on the export, and sweep a mount's travel in Blender:
   `tools/model/checkswept.py` fails a launcher that trains until its `SWEPT` names that sweep. Between
   them they catch the defects that are invisible in a preview render and obvious in game.
2. **Declare the part.** A `<SubPart>` per moving assembly plus a `<Part>` in
   `KSArmoryAssets.xml`, and a `<Part Modify="Patch">` in `KSArmoryGameData.xml` with its colliders
   and mass (`docs/KSA-MODDING-NOTES.md` has the format).

   **A shipped part's subpart list is append-only.** KSA pairs a saved part's subpart state with its
   current definition positionally (`PartTree.Deserialize`). Since 2026.11.10.5801 the loop is bounded
   by both lengths, so a removed `<SubPart>` no longer throws: the saved state past the end is dropped
   with a warning, and **everything after a removed middle entry lands on the wrong subpart**. Read
   from the source, not yet flown. Adding at the end is free. Leave a stub to hold the count, or
   repair the saves with `tools/repair-saves.py`; `docs/KSA-MODDING-NOTES.md` has the loop.

   **Nor is a shipped `<Part>` Id renameable.** A save names it (`PartRef InstanceOf`), and
   `CelestialSystem.DeserializeSave` drops any craft naming a part that no longer exists, with an
   on-screen alert — so the player's craft is gone from the world, and the next save makes that
   permanent. A save names each subpart's template the same way (`SubPartRef InstanceOf`), which
   that check does not walk, so treat those as fixed too until a rename of one alone has been loaded.

   **A drive finds its subpart by the Id the `<Part>` gives it**, not the `<SubPart>` template's Id:
   the CIWS's marker is `Ciws_Turret`, from `KSArmory_Ciws_Turret`. The template's spelling matches
   nothing, and a body never found is never moved, with nothing in the log.

   **A stacking connector carries its diameter as `<Scale>`.** A Core tank has a second, `Internal`
   node just inside each end, and KSA mates a part there whenever the part's own node is no larger
   than it. An unsized node is size one, so a 3 m part sinks onto it — 8 cm into a 2 m tank, 24.5 cm
   into a 3 m one — and nothing reports it. `validate-parts.py` fails an unsized one.
3. **Define it** in a file in `src/KSArmory/KSArmory/`: a `<Launcher>` on the part Id, naming the
   `<Munition>` and `<Sensor>` it uses, and its tube or muzzle geometry; an `<Optic>`,
   `<SearchSet>` or `<Dispenser>` for a part that looks or throws decoys. Then teach
   `validate-parts.py` to check that geometry: against `muzzles.json` for generated art, and for
   authored art by adding the launcher to its authored tables, which derive it from the seat in the
   part XML and the mesh. The art and the definition hold the same numbers in two files, which is
   the shape that drifts.

   **The definition also gives the part its panel row.** Launchers and components are two registries
   keyed on the same part Id: `Launchers` says how the thing shoots, `Components` is what
   `WeaponSurvey` reads to decide a craft is a weapons system *at all*. The reader adds a component
   row for every launcher (minted, or its own `<Provides>` under `MintRows="false"`), standalone
   optic, search set and dispenser, so a definition cannot leave its part invisible. `ArsenalTests.EveryRegisteredLauncherIsAlsoARecognisedComponent`
   holds that.
4. **Then nothing else.** `LauncherPart.Find` matches against every registered part Id, and the
   system selects whichever profile it finds. `ArsenalTests` checks the registries agree and that
   each built-in hangs together; `validate-parts.py` checks the geometry still matches the mesh, and
   that every registered `PartId` is declared in the XML — a profile naming a part that exists
   nowhere otherwise passes every gate and finds no launcher in game.

**A launcher need not carry missiles.** The CIWS declares no `<Tube>`, so `TubeCount` is zero and
the magazine holds nothing; it fires entirely through `GunMunition` and `GunMuzzles`. Neither
"every launcher has a tube" nor "every turret has pods" is an invariant. What is required is that
a launcher can shoot with *something*, and that a traverse carries something that moves with it.

**Nor a round at all.** The YAL-1's laser is a `LauncherProfile` on the director's own part with
`FiresBeam` and no munition (`LoadoutFor` answers `MunitionProfile.None`, never the first
registered round). It owns nothing that moves: fire control picks the target — a designation, else
on auto-engage the craft's picture — and cues the director on its part, which aims, casts and burns, while `Sim/BeamTrigger.cs` decides when it lases and the
ladder's beam rungs say why not. Everything about the target is auto-engage's, as for a gun, and
nothing is rationed per target or bounded by a round's envelope. The director's own laser button is
the designator only.

**Its radome elevates with the gun, and that is the whole articulation.** The dome carries the
track antenna, which has to stay boresighted with the barrels, so the housing, the barrels and the
dome are one rigid body swinging on a trunnion between two cheeks that traverse. Splitting them —
dome held upright by the traverse, barrels elevating alone — reads as a mount that articulates in
a way no real one does. The clearance that makes it work is **a gap in Z**: elevation turns about
+Z, so the dome being narrower than the gap between the cheeks holds at every pose. The FLIR is the
one thing outside that gap, and it clears by height instead — it rides at least 0.7 m from the
trunnion, above anywhere the cheeks reach. That was swept in Blender.

**And it stacks rather than surface-attaching.** A `<Connector>` with no `<Flags>` is a node
connector; `ToSurface` is the opt-in for radial. So the CIWS sits on top of any 3 m tank, decoupler
or adapter, and has one connector because nothing stacks on a gun.

**And the mod applies that same rule to a craft a breakup produced.** Isolating a failed part
splits the vehicle at every severable connection, so a targeting pod or a missile rail ends up as a
vehicle in its own right, lying on the ground, rooted on a part whose connectors say it can only
ride — the exact craft the editor refuses to let anybody build. `KsaWorld.PartRides` asks the game
rather than recording the answer here, reading the same `ToSurface`/`FromSurface` flags
`IsAllowedAsRootPart` rejects, and `WeaponInventory.HasPlatform` is false when *every* part rides.
Such a craft is not an installation, is not a weapons system, gets no optical head, and is not a
craft a launcher may be followed onto. **A hull with one director on it is still an observation
post**, because a hull is not a store — which is why this is a question about what the parts are and
not a part count. An unreadable or unrecognised part is a platform, because the cost of guessing
wrong that way is a craft the mod stops recognising.

**A part that surface-attaches cannot start a craft.** `IsAllowedAsRootPart` rejects a part if
*any* of its connectors is `ToSurface` or `FromSurface`, whatever tags it carries — so the choice
is one or the other, and it is why the Pantsir and the CIWS stack while the rail, the rack and the
director attach radially. A vehicle roots; a store rides. Nothing logs when it is wrong: the part
is simply greyed out while the editor is empty.

**And Core's `Radial` tag stops anything being mounted on the part carrying it**, because the
editor's face-snap target blacklist beats its whitelist. On a store that is right; on a launcher it
means no director can be fitted. `docs/KSA-MODDING-NOTES.md` has all three gates.

A launcher that does not train is the same `LauncherProfile` with `TurretMarker` and `PodsMarker`
left null — `Trains` is then false, the drives are skipped and `IsLaid` stays true, so fire
control cannot deadlock waiting for something that will never move.
`ArsenalTests.AFixedLauncherIsJustAProfileWithNothingThatMoves` pins that shape, and
`DriveFailureTests` pins the difference between that and a drive the engine refused.

**The mod reaches the network exactly once, and only because a player clicked Send.** There is no
version ping, no update check, no usage count — anything of that shape would be a request nobody
agreed to, arriving as a surprise in someone's firewall log. The click is the permission, which is
why there is no consent dialog to dismiss: the window says what will be sent before it is sent.
`tools/check-network.sh` enforces it textually, the way `check-boundary.sh` guards the Sim/Ksa
split, and it fails the build if any networking type appears outside `Ksa/FeedbackClient.cs`.

That is also why **the "report only against the latest version" rule lives on the server**. The mod
sends its version inside the report it was already sending, and the endpoint answers 426 with the
number needed. Asking the game to check whether it is current would mean a request at startup, for
a rule the server can apply for free.

**The panel is organised by what owns a thing, and there are four owners.** A control's home
follows from which one it belongs to, and that is the only rule needed to place a new one:

| Owner | Where it lives | Test |
| --- | --- | --- |
| the **session** | the settings window, off the main panel | two sites could not sensibly disagree — one screen, one pair of ears, one clock |
| a **component** | that part's row under **Components** | it describes or drives one part of one installation |
| the **installation** | the header strip above the tabs | it is about the whole system and no part of it — whether it is shooting, and what is in the air |
| a **shared profile** | the **Tuning** tab | it says what a Pantsir *is*, so editing it reaches every Pantsir in the world |

The last is why the tuning numbers did not move onto the component rows with everything else: a
slider under a named part on a named craft reads as belonging to that craft, and these do not. The
tab says so at the top, because it is the most surprising thing about it.

The header strip is above the tab bar rather than inside a row for a reason worth keeping: every
gate in fire control returns quietly, so an empty launcher, one with no lock, one still settling
and one whose drives the engine refused all look identical from outside. `Holding: <why>` is
the only thing that separates them, and it is no use behind a fold or on a tab nobody is looking
at.

**And not every gate binds the trigger, so the line has to say which kind it is.** Auto-engage was
kept out of the ladder so that "clear to fire" means the trigger will work — but the *envelope* and
the *salvo count* were left in it, and `WeaponSystem.Fire` consults neither. They are automatic
fire's economy rather than the round's capability: a floor about a round still boosting and a
ceiling about one expiring short, neither of which stops the shot happening. So closing inside the
minimum reported `Holding fire: target out of reach` beside a button that then fired, and the round
flew at the target — the panel describing a refusal that does not exist. `FireHold.BindsTrigger`
splits them: a binding one reads `Holding: …`, and an auto-only one reads `Ready` with `auto: …`
after it in grey, shown only while auto-engage is on.

**Which gates bind depends on what the trigger fires.** A missile needs something locked to leave
the rail; a burst goes where the guns are laid, so for a gun everything about a target — nothing
detected, no lock, IFF — is auto-engage's, and the drives are asked first because they are all its
trigger waits for. A lock that is not yet a firing solution is auto-engage's for a missile too: the
trigger fires at whatever is locked. `WeaponSystem.TriggerHold` is the ladder asked of the
trigger's armament and target, and it is what the line beside a trigger reads; `Hold` stays the one
automatic fire obeys.

**And the trigger goes through the station group, from every button.** Two rails carrying the same
store are drawn as one weapon with two stations, and firing the *selected* one reaches the same rail
every time — so the second is never fired at all, however often the button is pressed.
`Ui.FireGroup` steps between them, skipping empty ones, and is the only thing in the panel that
reaches `WeaponSystem.FireAtLock`, so every trigger in the panel, the header's included, steps the
same way.

**And everything else about a weapon goes through the group too.** A shift-click designates every
station (`WeaponSystems.DesignateWeapon`), because a mark held by the selected rack alone released
the next rack's bomb unguided. Every station runs on the selected one's settings
(`ShareStationSettings`), and the pipper is drawn once, for the station the trigger reaches next.
Eight racks otherwise drew eight sights and flew eight copies of one fall. Every store still
falling gets a **dashed white** lethal ring where it will land, so it cannot be mistaken for the
pipper's solid orange one, and the store released last gets a **blue patch** over the ground its fins
can still reach: shaded rather than ringed, so it is not read as a second landing.

**A view riding a store shows that store's fall and nothing else of ours on the ground**
(`Sim/FallView.cs`): the patch, its lethal ring solid with a dot at the middle, and the seconds left,
the ring red where the mark is past the fins by more than the charge reaches. The pipper is about the
next release and the designation mark's range is the launcher's, so neither draws; a mark the store did
not take still does, or a refused shift-click would show nothing. All of it clears two seconds out and
through the hold on the burst.

**The Components tab is sectioned by kind of part, not by role.** A rack is a launcher, a release
and a sight, so sectioning by role listed it under three headings; one section per kind holds all
of a part's rows once, however many stations of it are fitted.

**And a mount carrying several cannon is one weapon per cannon.** A `<Gun>` is a further cannon on the
launcher's mount, with its own belt and switcher row, and the trigger fires the one picked there
(`WeaponSystem.TriggerGun`). Every cannon rides one mount, so only one is laid for at a time: auto-engage
takes the first whose round reaches the lock (`FireGate.ChooseGun`) and keeps it through the burst.
Barrels are numbered across every cannon, so a round's barrel still says which one fired it.

**And a launcher carrying tubes and a belt is two weapons.** The switcher lists the Pantsir's
missiles and its cannon as two rows, and `WeaponSystem.TriggerArmament` is which one the trigger
fires — set on every station of the group, because the trigger steps between them. A trigger that
reaches only the tubes leaves the cannon to auto-engage alone. `Designator` follows it too, so with
the cannon selected a click on the world is a burst rather than a missile.

**And the trigger shoots what was shift-clicked.** The turret follows a designated craft ahead of the
radar's own pick, so `FireAtLock` fires at the set's track *for that craft* rather than at the lock,
and says so when the set cannot see it. The designation deliberately does not become the radar's
lock: auto-engage's guns fire at the lock with no threat test, so a craft shift-clicked only to be
watched — which with the default IFF is any craft — would be shot at.

**And the line beside a trigger describes the station that trigger will reach.** Both come from
`Ui.NextStationIndex`, which is the point: `Hold` read off the *selected* station says
`out of rounds` about a pair whose first rail has just fired, while the second is loaded and clear
to go — a launcher reported as empty with half its stores still on it. The fallback when every
station is dry is the selected one, because then its refusal is exactly what an operator wants to
read; the fallback when the selection cannot be resolved at all is the system in hand, never null,
because null paints a green "clear to fire" over a launcher that is holding.

**Auto-engage and FIRE are on that strip too, and belong there by the same test.**
Whether the installation is shooting is about the whole system and no part of it, so the
fire-control component row is the wrong home for it however sensible the part sounds — that row is
for what fire control *decides*: rounds per target and what it will not shoot at. The mouse
controls are on the strip beside auto-engage, since they are reached for mid-engagement.

**There is no master arm, and FIRE works on a system nobody has touched.** A safety in front of a
trigger guards an input that can fire by accident, and FIRE is a labelled button pressed on purpose
— so all one adds there is a step a new player does not know to take, and a weapon that looks
broken until they find it. What
can surprise a player is a site shooting on its own, so that is the switch: auto-engage, off by
default. The switcher's shield is auto-engage on every weapon aboard, and a craft carrying only
stores has no shield. **Fire at the mouse** turns an ordinary click into a shot, and its own opt-in
tick box is its arming. The ballistic computer keeps its own `Armed`, because a launch cannot be
taken back.

**Ownership says where a control lives; it does not license how deep.** The two rules are
independent, and obeying only the first is what buried the fire controls and the sight three folds
down. So: a component row opens **expanded**, anything reached *during* an engagement — slow
motion, the target spawner, the log — is at most one window from the panel, and a control that is
the answer to "why is nothing happening" is never behind a disclosure triangle. A fold is for
detail nobody needs on the way past, which is what the manual-drive sub-node and a director's
Settings fold are.

**One field, one control.** `Config.DrawOverlays` had two, under two names with two explanations,
so toggling either silently moved the other. `check-tunables.py` cannot catch this — it asks that
every setting has *a* control, never that it has only one — so it is a review question. Where a
second surface genuinely helps, it reports the state and names where the switch is rather than
being a second switch.

**A control that opens a window is a button, never a tick box.** A checkmark reads as "this
setting is on", so a window arriving instead is unannounced and the tick says nothing about where
it went. Opening a window is an action; tick boxes are for state — auto-engage, what to
draw, a tool being active. Tint the button if open/closed is worth showing.

**An explanation is a tooltip; a line under a control is state the operator has to act on.** What a
control does and why goes in `Tip()` right after it, and what a whole section is about in a `Help()`
marker beside its heading — both in `Ksa/Ui/Ui.cs`. What stays inline is what nobody should have to
hover for: a live readout, a warning about what the current setting costs, and anything answering
"why is nothing happening", which a tooltip hides as surely as a fold does. A tick box's on/off
meaning is an explanation, not state — the tick already says which.

**A setting nobody can reach is not a setting, and that is enforced.** The panel enumerates its
controls by hand, so a field added to `SensorProfile`, `MunitionProfile`, `SystemConfig`,
`OpticConfig`, `IcbmConfig` or `Config` is read by the code, described in the docs, shipped in the archive,
and untouchable. Nothing fails and nothing appears in any log. `SensorProfile.HorizonMasking` and
`TerrainMarginMetres` shipped that way, with a whole section of `CHECKLIST.md` asking for them to be
toggled.

**And the list of scanned types has to grow with the mod**, which is the failure one level up:
`IcbmConfig` went unscanned for its whole first life, so a ballistic setting with no control would
have passed, and `Config` -- the session's own settings, the most player-facing of all -- for longer. Adding a settings type without adding it to `TUNABLE` puts every field on it back
outside the check, silently.

`tools/check-tunables.py` fails the build on it. Textual, like `check-boundary.sh`, and for the
same reason: the panel is under `Ksa/` and the test project cannot reference it. It requires a
**write** rather than a mention — a control's value is read back beside it, in its tooltip or a
line of state, so a check accepting any occurrence passes with the slider deleted and the
explanation left behind. Two escape hatches, both of which name their reason: `EXEMPT` for a
member no control could sensibly reach — generated geometry, a derived value, an identity string —
and `VIA` for one the panel drives through a helper, which names the helper so deleting the
control still fails.

**A weapon's discrimination fields are off at zero, and zero is the default.**
`ReferenceCrossSectionM2`, `NotchSpeed`, `ClutterFloorMetres` and `TerrainSamples` all start at
nothing, so a profile that says nothing about them behaves exactly as it did before they existed.
Each is a real capability with a real cost rather than an upgrade: a Doppler notch rejects clutter
*and* loses the target crossing exactly abeam, which is the one geometry `ThreatRadius` exists to
keep engageable, and a clutter floor of any size makes a short-range set useless at the job it is
for. Detection range goes as the **fourth** root of cross-section — a target a hundredth the size
is seen at a third of the range, not a hundredth — so a round is a far smaller target than the
craft that threw it with nothing having to know a round from a craft.

**A setting belongs to a system or to the session, and which one is the whole distinction.**
`SystemConfig` holds what can differ between two launchers in the same world —
auto-engage, which weapons are live, turret mode, whether the craft
being flown is protected, and **which team it is on**, because two sites on opposite sides is
exactly the case. `Config` holds what cannot: the roster of team names, **each team's rules of
engagement** (`Config.TeamRules`, the Teams window), what gets drawn, how much is logged. The test
to apply is not importance but whether two sites could sensibly disagree — and two sites on one
team cannot sensibly disagree about who that team is at war with, so every system on a team takes
its rules each frame (`Sim/TeamRules.cs`) and saves its team's copy, which is how they come back.

**And `IffPolicy.OwnTeam` is both halves of an allegiance, not one.** It is the side an
installation fights *for*, and it is also the side every other sensor reads that craft — and its
rounds — on, through `Sim/TeamRoster.cs`, which `KSArmoryMod` declares once a frame off those same
policies. Writing only the first half is what a switcher flag looks like it does and must not:
two sites whose flags both say Blue then classify each other `Unknown`, which `EngageUnknown`
engages by default. A craft with no flag to set — a drone, an airliner, anything carrying nothing of
this mod's — is on **no team**; it is never placed by its name, which says what a craft is called
and not whose it is.

It only shows on the rounds. Two mounts standing on the same ground are under
`SensorProfile.MinTargetSpeed` and never enter each other's track lists at all, so the first
evidence either is hostile to the other is a shell crossing at a kilometre a second. **A
classification nothing ever exercises is not a classification that works**, and the same
confusion sat in the scope's own symbol, which classified `Contact.TeamKey` — a craft *name* —
where `Classify` wants a team.

Weapon *performance* is neither: range, guidance and fuse live on the profiles, because two
Pantsirs on opposite sides of the map share a flight model and disagree about whether they
engage on their own.

**Every weapons system in the world runs its own fire control.** `Ksa/WeaponSystems.cs` crews a craft
the moment a survey recognises a part on it, pins the system there and forgets it when the craft
dies. Each carries its own `SystemConfig`, so arming one site, sending it a target or putting it
on a team says nothing about any other.

**A weapon system belongs to the installation running it, not to the session.** `WeaponSystem`
carries its own `Profile`, `Munition` and `Sensor`, paired by `Catalogue.LoadoutFor` when it
recognises the part; `Config` deliberately holds none of the three. A session-wide selection is
what makes two different systems in one world impossible — every reader outside a system's own
update gets whichever system resolved last, silently. The profiles are the shared `Catalogue`
instances, so panel tuning still reaches every system running that loadout, which is the intent.

**The unit that over-commits is the craft, not the weapon.** Each system counts only the rounds it
fired itself, so two rails on one aircraft each find capacity under the same `RoundsPerTarget` and
each fire a full salvo at one target: the limit obeyed twice over, and twice the missiles spent.
`Sim/TargetAllocation.cs` is one tally per craft, keyed on the target *handle* rather than on a
track — two sensors hold their own track for the same aircraft, so a tally keyed on anything a
weapon derives has nothing in common with its neighbour's. It is refreshed before the fire loop for
the same reason the airborne sample is, and a round is counted the moment it leaves rather than on
the next rebuild, or every system on a craft fires before any of them sees the first round go.
`Config.ShareTargetsAcrossWeapons` is the way back, because putting four rounds on a target is a
thing somebody might have fitted two launchers to do.

**`Ksa/Armaments.cs` is derived every frame and never pinned, and that is the whole design.** The
rosters that follow a *part* have to be pinned: they carry an operator's settings and a magazine
that must survive a craft splitting in two. A coordinator carrying only a tally rebuilt from the
rounds actually in the air has nothing a split could lose, so re-deriving it costs what carrying it
would and cannot be wrong. That answers every split case without any handover logic — the half
keeping the launcher keeps the coordination, the half keeping only the cockpit gets none, and a
craft breaking into two armed halves gets one each — and it is *better* than sharing the handover:
a third roster searching for itself could land the coordinator on one fragment and its weapons on
the other. **Control has nothing to do with it**, because a Pantsir on a hillside with nobody
aboard defends itself.

**The world is walked once a frame, not once per system.** `KsaWorld.Vehicles` is a census shared by
every radar scan, contact sweep and blast sweep. Anything removing a vehicle, and each hook that can
start a pass, calls `InvalidateCensus`, because a held list keeps a destroyed vehicle as a disposed
reference; its doc comment has the rest.

**A craft carries one weapon system per launcher part, and the player picks between them.**
`WeaponSystems` keys on the craft *and* the launcher's ordinal, so two rails on one aircraft are
two systems — and once crewed, a system holds its part by reference (`WeaponSystem.HeldPart`),
because KSA moves parts whole through a split and it is the ordinal that renumbers: following the
ordinal swapped two racks' magazines when one dropped. Each has its own magazine, drives and rounds in the air, shown to the player as one
weapon with two stations. The picker beside FIRE on the header strip chooses which weapon the panel
and the trigger are pointed at, because several kinds of weapon share that one trigger and a
selector anywhere else leaves it unclear what FIRE releases. `For(craft)` is
what returns it — which is why the sight, the chase camera and the manual trigger all followed the
selection without changing.

Re-pointing a single system at a different launcher would have been smaller and wrong: the
magazine is sized and filled per profile, so switching would refill it, and a player could drop,
switch, drop, switch back and find the bomb had returned. It is also why the settings key carries
the ordinal past the first — two racks sharing one entry would share one set of switches.

**What is still not general:** the roster is KSA-facing and unreachable from the test project, so
only `Sim/WeaponSelection.cs` — the stepping arithmetic — is covered. See `docs/MODULARITY.md`
change 2 for what that leaves unproven.

## CI and releases

Building needs KSA's own assemblies — `KSA.dll`, `Brutal.Numerics.dll` and friends — and
the tests need them too, for `double3`. They are RocketWerkz's copyrighted files and **must
never be committed here or published anywhere**.

They live instead in the private repository **`LaurensDeV/ksa-game-assemblies`**, checked out by
CI with a **read-only deploy key** held in the `KSA_ASSEMBLIES_KEY` secret. Keeping your own
licensed copy privately is fine; publishing it is not. `tools/sync-assemblies.sh` refreshes the
mirror after a KSA update, refusing if a csproj references something it does not know to copy.
It mirrors the whole SDK by default — see *The mirror is a general KSA SDK* below for why, and
for the `--subset` flag that narrows it to the fourteen assemblies this repository alone references.

`Directory.Build.props` resolves the folder in tiers, first match wins: `KSA_DLL_DIR` (what CI
sets), then `Import/`, then a sibling `ksa-game-assemblies` checkout, then the game install — so
a machine with any one of them needs no configuration.

### After a KSA update

**You will be told when this happens**, twice over:

- **Before the update is installed** — RocketWerkz publish the current build at
  `http://ksa-master1.rocketwerkz.com:8082/version`, which returns
  `{"Version": "...", "Url": "..."}`. `./tools/check-ksa-version.sh` compares it to the lock,
  and the `ksa-version.yml` workflow does the same daily and **opens an issue** when they
  diverge. It opens an issue rather than failing: nothing is broken when the game moves, there
  is just work to do, and a red cross on an unrelated commit says that badly.
- **After it is installed** — `./tools/build.sh` checks the install against the lock on every
  build, silent unless it has moved. `./tools/check-assemblies.sh --game` asks on demand.

The version check is deliberately *not* wired into `build.sh`: a network call on every build is
slow, breaks offline, and would be the first thing anyone disabled.

That check deliberately looks at the *install*, not at whatever the build resolved: `Import/` is
a copy, so it still matches the lock after a game update and would report all-clear.

The assemblies exist in two places that drift apart silently: your `Import/`, and the
private repo CI compiles against. Update one and not the other and CI is building the mod
against a different game from the one you are testing against — which surfaces as behaviour
nobody can reproduce, not as an error.

`ksa-assemblies.lock` records the expected SHA-256 of each referenced assembly plus the game
build. It holds hashes and names only, so it is safe in a public repository. The `build` job and
the release workflow check the assemblies against it and fail if they disagree, and
`sync-import.sh` reports the same thing locally the moment you refresh.

The dance, in order — **or just run the `upgrade-ksa` skill, which is this written out with the
reasoning attached**:

```bash
./tools/sync-import.sh                                    # refresh Import/; it reports the drift
./tools/sync-assemblies.sh      ../ksa-game-assemblies    # the mirror's DLLs
./tools/decompile-assemblies.sh ../ksa-game-assemblies    # the mirror's sources
#   set current/KSA_BUILD, commit BOTH together, push there
./tools/ksa-api-diff.sh ../ksa-game-assemblies      # what actually broke — read this
./tools/check-assemblies.sh --update                # record the new digests
./tools/api-surface.sh                              # the surface moves if the fixes did
#   edit the `build` line in ksa-assemblies.lock, commit it here
```

Then **recheck `docs/BLOCKED-ON-KSA.md`**. It lists what this mod wants and cannot build, with the
engine reason for each; a KSA update is the only thing that changes any of them, and none will show
up in `ksa-api-diff.sh` because they are calls that do not happen rather than members that moved.

Do the private repo *before* pushing here, or CI fails on the lock it cannot satisfy yet.

**The compiler only finds half of it.** A renamed member is a build error you fix in seconds. A
member that keeps its name and signature and changes its *meaning* — a different reference
frame, different units, a reordered enum — compiles clean and is wrong in flight. That is what
the decompiled corpus is for, and `ksa-api-diff.sh` narrows it from about 770,000 lines to the files
defining the types this mod actually uses (the count is in the generated file's own header).

**The mirror is a general KSA SDK, not this mod's dependencies.** It carries all 35 RocketWerkz
first-party assemblies plus the game-shipped third-party — 41 in total —
so any KSA mod can build against it. The loader is not in it: `StarMap.API` and `Lib.Harmony`
are NuGet packages, which a mod references directly. `sync-assemblies.sh --subset` narrows it to the minimal set.
Per-mod pinning still comes from that mod's own `ksa-assemblies.lock`, which covers only what it
references, so the drift check stays exact without the mirror being narrow.

The build number is written down in the lock, in `current/KSA_BUILD` in the private repo, and in the
prose files `check-docs.sh` lists — the **KSA build** line under Environment above, `README.md`,
`docs/KSA-MODDING-NOTES.md`, `docs/KSA-CAMERAS.md`, `docs/BLOCKED-ON-KSA.md`, and any of `docs/LAYOUT.md`,
`docs/WEAPON-PACKS.md` and the upgrade skill that names a build at all. The lock is the source of truth and
`check-docs.sh` fails on any of those that does not name it; `current/KSA_BUILD` is the one nothing here can check.

CI is split the same way the source is:

- **`commits` (hosted)** — `check-commit-msg.sh` over every commit in the push or PR.
- **`tooling` (hosted, always runs)** — `tools/check-all.sh`, which is everything that does not
  need the game (the list is the script; `--list` prints it).
- **`build` (hosted)** — the lock check, the real build, the tests and the studies,
  `validate-parts.py --offline`, the API surface and the package, against the checked-out
  assemblies. If the secret is absent — a fork — the job skips with a notice instead of failing
  on something a contributor cannot fix.

shellcheck runs at `-S warning`. At the default level it flags every `source tools/env.sh` as
unfollowable, which it is, and CI would fail on nothing.

**Work happens on `dev`; `main` is the release branch.** Push to `dev` as often as you like — CI
runs on every branch and every pull request, so the build, the tests and every other check
still gate each push, and nothing is released. A release is then a deliberate act: merge `dev` into
`main`, and semantic-release cuts one release covering everything that accumulated.

Releasing on every push cuts a version per push — four in a day, each a patch on the one before.
A release is what a player downloads; it should be worth downloading.

**Merge, do not squash.** semantic-release reads the individual commits to build the changelog, so
a squash collapses a fortnight of features and fixes into one line and loses the notes. A merge
commit keeps every subject, and the release notes list them all.

**Versioning is automatic and commit messages are the input.** semantic-release runs on every
push to `main`, reads the Conventional Commits since the last tag, and cuts the release: version,
`CHANGELOG.md`, the `<Version>` in the csproj (via `tools/set-version.sh`), the tag and the
GitHub Release.

**The changelog is written for players, not for this repository.** Those same notes are what
SpaceDock shows, so only `feat`, `fix`, `perf` and `build` appear in it; a refactor or a docs
change tells a player nothing and is in `git log` for anyone who wants it. That is a reason to
label a commit by what a player can observe rather than by which files it touched. **Never edit a
version by hand** — it will be overwritten. `feat`/`fix`/`perf`/`build`/`revert` all cut a
**patch**, `!` or a `BREAKING CHANGE:` footer a major; `docs`, `chore`, `ci`, `test`, `style` and
`refactor` cut no release. A commit that does not parse is treated as no release, so a stray `wip`
cannot publish anything.

That workflow's first job decides the version and creates the release **as a draft**, and the
second builds the archive, attaches it and publishes the release, so no release is ever public
without its archive. The content index the Borea mod manager installs from polls GitHub releases,
and reports one it finds with no archive as broken, in an issue against the listing — and the build
takes about seventeen minutes for a poll to land in. `spacedock.yml` then **publishes what is attached to SpaceDock** — called
from the release, or run by hand with a version for a release whose upload failed, because it
uploads the release's own archive rather than building again. A failed upload request is checked
against SpaceDock's version list before it fails the run, because SpaceDock's gateway can time out
on an upload its backend then completes. `deploy.yml` then redeploys the feedback endpoint, which
learns the newest version at deploy time and refuses older reports by it. All hosted. The release commit
carries `[skip ci]` so it does not retrigger CI.

SpaceDock needs three settings, and the step skips with a notice if any is missing — a fork cannot
have them, and the GitHub release is the real artefact either way:

| | |
| --- | --- |
| `SPACEDOCK_MOD_ID` | repository **variable** — the number in the mod's SpaceDock URL |
| `SPACEDOCK_USERNAME` | repository **variable** |
| `SPACEDOCK_PASSWORD` | repository **secret** |

The KSA version it claims compatibility with comes from `ksa-assemblies.lock`, so what SpaceDock
advertises cannot drift from the build CI actually enforced. `SPACEDOCK_GAME_VERSION` overrides it
for the case where SpaceDock does not list that build yet. It notifies followers on every upload.

**SpaceDock refuses a changelog over 10,000 characters, and the archive with it.** A release's notes
list every `feat` and `fix` since the last one, so a long run on `dev` overruns that — 0.9.0's were
60,691. `tools/spacedock-changelog.py` sends a section that fits exactly as written and cuts one
that does not: the commit links first, then the tail of each section, ending on a link to the full
notes on GitHub. `check-all.sh` runs every released section through it.

Three things that will bite:

- **Branch protection on `main`** blocks the release commit unless the token can bypass it.
- **A shallow checkout** makes semantic-release believe every push is a first release — hence
  `fetch-depth: 0`.
- **A release with no prior tag is 1.0.0.** semantic-release reads "no tags" as "no releases" and
  the `<Version>` in the csproj has no bearing on it. Tags anchor everything, which is also how a
  minor is cut here — see the Committing section. Promotion to 1.0.0 is a deliberate
  `git tag -a v1.0.0`; a `BREAKING CHANGE:` footer would also do it, which is worth avoiding
  until it is meant.

**Releases** are `./tools/package.sh`, locally or from the release workflow — the archive is
identical either way. `./tools/publish-release.sh` does both halves from a machine with KSA:
build, then attach to the draft semantic-release created and publish it — not as the latest if a
newer release is already out, which GitHub would otherwise make it. That is the fallback for when the
assemblies secret is unavailable, and it refuses rather than guessing if the tag or the release
does not exist.

**One archive covers Windows and Linux.** The mod is a portable `net10.0` assembly: no
`RuntimeIdentifier`, no P/Invoke, no Windows-only API. There is nothing to build twice, and
adding a per-platform build would produce two identical files. What *does* differ by platform:

- **Case sensitivity.** A mismatched filename loads on Windows and fails on Linux. The hosted CI
  job runs `validate-parts.py --offline` for exactly this — on Linux, where case matters — and
  it compares against the real directory listing rather than trusting `is_file()`.
- **Where KSA's user directory is.** `Log.cs` tries Documents, `XDG_DATA_HOME`, `~/.local/share`
  and `~/.config` in turn, only ever using one that already exists, and falls back to temp.
  `deploy.sh` searches the same set.
- **The loader.** StarMap ships `StarMap.exe` plus a portable `StarMap.dll`, so `dotnet
  StarMap.dll` is the Linux equivalent. *Not verified here* — this machine is WSL and runs the
  Windows build. Release builds carry **no debug symbols** (`DebugType=none` in the csproj)
and the log starts at `INFO` rather than `DEBUG`, because the developer detail runs to hundreds
of lines per engagement. `Log.Threshold` and the panel's **Verbose log** tick box put it back
without needing a different build, which is what you want from a bug report. The packaging
script refuses to ship a `.pdb` or any DLL that is not ours — that is the last gate before an
archive leaves the machine.

## Design decisions worth not re-litigating

**Rounds are simulated by this mod, not by KSA's vehicle physics — and the reason is the fuse, not
the flight.** The engine steps a vehicle once a frame. A 20 mm shell leaves at **1100 m/s** with a
**2.5 m** fuse radius, so one 60 fps frame is 18 m of travel across a 2.5 m trigger — seven times
past it. A 57E6 closing on a crosser at ~1100 m/s has a 15 m fuse and the same problem.
`Interceptor` sub-steps at **5 ms**, up to 64 of them, and `Sim/ContactSweep.cs` sweeps the segment
rather than testing the endpoint, because even 5 ms is 5.5 m against that 2.5 m radius. None of
that is expressible as a vehicle. Nor is the count: a CIWS burst is 150 shells in the air, and
`Sim/StageDisposal.cs` exists because frame time is the only thing that buys simulation rate.
Self-simulation also cannot corrupt a save.

**What it costs is the drawing.** Rounds are real subparts of the launcher, so the engine draws the
mesh while the mod owns the state, and every drawn quantity has to be paired across that seam by
hand — the offset's epoch, the body's roll, the camera's anchor. A real vehicle would get its
attitude, its placement and a followable camera for nothing.

**The case worth revisiting is the unfused store, not the missile.** A B61 and a Mk 21 carry
`FuseRadius = 0` and stop on terrain, so neither needs a sub-frame anything, and they are the only
rounds a vehicle could carry without losing something. Against that: `IProjectile` is the contract
every frame and epoch rule is pinned against, so one weapon outside it is a second set of rules —
plus a part template, and a save that now contains a bomb.

**Everything is computed in the ecliptic (`Ecl`) frame** and converted to camera-relative `Ego`
only at draw time. `Ego` is a pure translation of `Ecl`, so this is exact — see the notes.

**Threat classification uses closest point of approach, not closing speed.** That is what makes
targets *passing by* engageable and not just ones flying straight at the launcher.

**A round is the exception and has to be closing.** It cannot turn round, and a seeker steers onto
its own target rather than back at a bystander, so one that is opening will never be nearer than it
is now. Without that a round a neighbouring mount fires is *born* inside the threat radius — at
nine metres apart that is the only geometry there is — and reads as a threat for the whole of its
flight whichever way it is going: a Phalanx beside a Pantsir spent its entire 1,550-round belt on
the Pantsir's outgoing rounds and shot down one of its missiles 0.9 s after launch, with two drones
crossing unengaged. A craft keeps the CPA rule on its own, because a craft can come back.
`IContact.IsMunition` is the seam, and it changes nothing about what is *tracked*: a friendly round
is still on the scope, and an incoming one is still engaged on geometry alone with nothing having
been told whose side it is on.

**That is geometry, and it is not a substitute for a team.** Two mounts far enough apart for one's
rounds to spend real time closing on the other still read each other's salvoes as threats until
somebody sets the flag — `IffPolicy.EngageUnknown` is true by default, and with no team declared
every round is `Unknown`. Flown on a Pantsir and a Phalanx nine metres apart: no teams, one missile
destroyed and 1,549 shells wasted; both on one team, neither fires at the other and the rounds are
tracked and left alone.

**`Sim/` must stay free of KSA types**, and this enforces itself — see the Layout note. When
something KSA-facing turns out to have testable maths inside it, move the maths into `Sim/`
rather than leaving it unverifiable; `FireGeometry` is `LauncherPart`'s launch geometry moved out
for exactly that reason, and launch angle is only testable once it is there.

**And a `Sim/` entry point differences its own inputs.** It takes both frame-carrying terms —
`(shooterPos, shooterVel, targetPos, targetVel)` — never a `relativeVelocity` computed in `Ksa/`,
because that moves the subtraction carrying the whole frame contract to a call site no test
reaches. Test it for *invariance*: add the same velocity to both inputs, assert the answer does
not move. `docs/FRAMES-AND-EPOCHS.md` has why, and `BallisticLead` is where it bites hardest.

**Weapon performance lives on profiles, not in `Config`.** `Config` is the *player's* settings:
auto-engage, what to draw. Range, guidance, fuse and launcher geometry belong to a
weapon system and vary per system, so they sit on `SensorProfile`, `MunitionProfile` and
`LauncherProfile`. The panel edits the profiles of whichever system it is showing, so live
tuning still works — it just tunes that system rather than the whole mod.

**The bomb sight is flown, not solved.** `Sim/BombSight.cs` steps the *same* `Slug` the bomb will
be, through the same gravity, the same air density and the same ground — so the ring sits wherever
the round will actually go, including anything about the flight model that is wrong. A closed form
exists only without drag, and this round's drag grows as it falls into thicker air; a sight derived
from a tidier model than the round obeys is a sight that lies at the moment it matters. It is
re-solved a few times a second rather than per frame, and the integration step is a *separate*
number from the refresh interval — sharing them puts 55 m of fall between terrain samples, and
the ring then hops between two places.

**And it is flown against a planet that turns.** The fall is flown in a frame carried with the ground
under the release, against a planet sampled once, so `BombSight.TryPredict` reads gravity and air where
the round is against where that ground has carried the frame round the centre, takes the frame's own
acceleration off the pull, and carries the landing back onto the ground that will be under it. **The
terrain is the exception**: the frame turns with the ground, so the height under a point in it is the
height that was there at release, and read at the carried point it comes from 15 km upwind. Over 150 m
ridges, holding the planet still put the ring 36.5 m from where a 5 km drop at 250 m/s strikes heading
east and 16.4 m heading north, against the drop scenario's 30 m bar; the upwind height put it 26.7 and
190.6 m off; and the sight as it is, 0.6 and 0.7 m (`BombSightSpinTests`).

**A designation that arrives after release reaches the store, and it is pushed once rather than
read live.** The aimpoint used to be bound in `Commit` and never re-read, so naming a place while a
store was falling did nothing at all — no steering, and no line saying why. `WeaponSystem.Designate`
now hands it to the rounds in the air whose munition `SteersItsFall` and that `Sim/StoreRetarget.cs`
lets take it, through
`IProjectile.Retarget`, which moves the aimpoint and the handle **together**: writing the aimpoint
alone leaves `SampleTarget` resolving through a stale or null handle, which samples nothing and
steers on nothing, silently. Pushed rather than pulled, because the round has to keep carrying its
own aimpoint — that is what lets it outlive its launcher, where a loose system has no designation at
all, and what stops `ClearDesignation` turning a store halfway down back into an unguided one.

**But only the store released last, and only inside its reach.** A new mark reaches the store
released last (`WeaponSystem.Steerable`), as often as the operator likes, until the weapon releases
again — and only where its fins can still take it. A shift-click is also how the next release is
aimed, and the reach is what tells the two apart: a click inside it is correcting the falling store,
one outside is aiming the next, and the falling store keeps its target. Steering every store in the
air swung a whole stick onto the second target anyone marked; steering only an unmarked one left
nothing steerable once anything had been marked, because a mark stays for the next release.

**And only onto a place its fins can still reach** (`StoreRetarget.Reaches`). Steered at one they
cannot, a store closes on it — flown, a place 6 km out from a 5 km release closes to 4.1 km — and
lands in between on nothing, where it would have hit what it was already sent at. The mark still
stands for the next release, and the log says which store kept its aim. That makes the reach patch a
decision rather than a readout, so it has to stay a floor, and the drop scenario's `again` send is
the one designation allowed past it: a store sent further than the patch claims is the only in-game
evidence that it is one.

**A store with no proximity fuse must not hold the world to a proximity fuse's step.**
`MaxFaithfulStepSeconds` and `PreferredStepSeconds` both default to `Interceptor.MaxFaithfulStep`,
0.32 s, which bounds how far a round may move before it steps over its own `FuseRadius`. The B61's
`FuseRadius` is **zero** — the ground stops it — so that number bounds nothing about it, and a
release from altitude asked `WarpPolicy` to hold the world at about **19x for a fall lasting
minutes**. Reported from play as a store released high and then simply gone.

**But the step is what makes the policy engage; what deletes the store is KSA refusing to be
slowed.** `Decide` returns early while `dtSim <= faithfulStep`, so the B61, which takes 30 s frames,
is left alone up to about 1,800x at 60 fps and there is nothing to refuse. Past that it asks — and the
engine **rejects a speed change outright while its own warp-to-a-time runs**, which is exactly what
a player does while waiting minutes for a store to land. From inside the policy that refusal is
indistinguishable from a write that has not landed, so `FramesAwaitingWrite` counts to four and
abandons everything in the air, which at warp is under a second. So the policy stands down while
KSA's auto-warp runs (`autoWarpRunning`), as `Ksa/Icbm/IcbmComputers.cs` does, and
`WarpPolicyTests.KsasOwnWarpIsNotAbandonedOver` fails without that guard.

**The step it can take is what the fall is worth, not what it can survive.** Flown from 250 km at
0.32, 1, 5, 8 and 20 s frames the store lands in the **same place to the metre** and arrives at the
same age to a tenth of a second, because it sub-steps at its own 5 ms whatever the frame is and
`MunitionProfile.MaxSubSteps` is derived so the two stay consistent. What grows is the sub-step
count: 0.024 ms a frame at 0.32 s, 0.328 at 5 s and about 1.3 at 30, and only on a frame that long.
`Slug.FaithfulStepSeconds` still clamps to `Medium.FaithfulStepInAir` the moment there is air, so a
long coast and a fine entry come out of one weapon with nothing to configure
(`StoreWarpStepTests`).

**And it is sized to cover the frame rather than to be conservative, because what it bounds is a
clamp that DISCARDS the rest.** A store given less than the frame flies less than the world does and
lands wherever that leaves it — flown at 400x with eight seconds: the store's own clock stepping
exactly 8 s at a time and a landing **2,776 m** from the ring, against **0 m** at thirty. The
sub-stepping is what makes a long frame safe; this number is only about not throwing the rest of it
away. Small is not the safe direction here, which is the opposite of nearly every other constant in
this file.

**And abandoning spares a round the ground stops** — the third guard, and the one that holds if the
policy ever abandons for a reason nobody has thought of yet. "Stepping them by a huge delta would fly them
through their targets" is the whole reason for dropping one, and a store falling at a place on the
ground has no target to be flown through. Deleting it is not recoverable and lagging is, so
`AbandonFlight` keeps what `HitsTerrain` and drops the rest — **and only hides the round bodies when
nothing was kept**, because that call hides every body on the launcher rather than the dropped ones,
which over a survivor hides the survivor and is the disappearance again by another route.

**The expensive half of a sight is its solve, not its draw.** `sight` in `FrameBudget` is
`BombSightOverlay.Draw`; the `BombSight.MaxSteps` flight under it runs in `Update` and is measured
as `sight solve`, and `StoreReach`'s as `reach solve`. What they cost is **terrain lookups rather than
arithmetic**: a reach solve at the pipper's 0.05 s step is 2,395 of them, and since the round
sub-steps at 5 ms regardless, the outer step sets only how often the ground is sampled — 0.05 to
0.40 moves the radius **under a metre** on answers of 634, 1,610 and 2,898 m while the lookups fall
eightfold. `StoreReach` runs at 0.20 for that reason, and a trivial ground test is what hides the
whole cost headlessly. **The draw's cost was lookups too**: its two rings were draped, 80 terrain
lookups a frame, which was 0.98 of the mod's 1.16 ms on the pad. **Every ring is now painted by the
ring pass**, which needs no terrain at all, and there is no line fallback: with the pass's shader
missing a ring does not draw, which is the honest failure rather than an expensive one. A scenario's
pass skips only the cloud, so its rings are painted too.

**And the region it can still be walked into had to be flown, which is a finding rather than a
preference.** `½·a·t²` is not a bound at any constant fraction: a lateral push does not accumulate
against drag, it settles at the drift where fin authority and lateral drag balance, so displacement
stops growing as the square. The share of `a·t²` the shipped kit delivers is **0.46 at a 21 s fall,
0.27 at 54 s and 0.18 at 95 s**, so a constant fitted at two kilometres promises three times the
truth from twenty. `Sim/TailKitReach.cs` flies the same `Slug` through the same `TailKit` law three
times — once untouched for the landing, then at full authority along the ground track and across it
— and takes the **narrower**, because the footprint is an ellipse and which axis is the short one
swaps with release speed. The probe is aimed past what anything can reach only to saturate the law,
and **not further**: at four times the kinematic ceiling a 20 km release was sent at a point 70 km
away, which stretched the fall past `BombSight.MaxSteps` so the probe never landed and a store with
a perfectly good landing reported no region at all.

**A swept extreme is not a settleable one**, and the gap is measured. A kit sent near the edge is
still pushing when the ground arrives, so it sweeps past the place it could have stopped on: across
ten geometries the extreme ran up to **1.24x** what the store settled within 25 m of, all of the
overshoot on the cross-track probe of a moving release. `SettlingMargin` is three quarters, and
`TailKitReachTests` fails if a geometry ever comes in under it — in both directions, because a ring
drawn at a fraction of what the kit can do sends an operator away from a shot that would have
worked, which is the same failure with the sign flipped.

**Its ceiling is the pipper's own horizon.** The probes are flown, so they are bounded by
`BombSight.MaxSteps`, and a steered flight is longer than the ballistic one it is measured against —
from 20 km at 300 m/s the fall is 95 s of a 102 s horizon and there is no room for the excursion. The
region is then reported **unknown rather than absent**: reading a probe that never landed as a region
of zero told a store with a perfectly good landing that it had nothing to move it with.

**The gun's lead flies a target on the engine's own aerodynamic loads.** Since 2026.11.16.5901 a craft
in air is flown per panel, with Mach, lift and a moment, and `Ksa/AeroTables.cs` samples that same law
over 642 airflow directions into a `Sim/AeroTable.cs` the lead's `DragShape` reads; the old drag box
stands in until a table is built, as it does in the engine. `Sim/AttitudeTrack.cs` turns the target under
the table's moment and its own inertia, because the moment tumbles a drone and the lift turns with it.
`docs/BLOCKED-ON-KSA.md` has the numbers and the check. The lead also reads what no radar
could — mass, fuel, body rates — so it is true to the game's physics, not to a real director.
`docs/CIWS-REALISM.md` has what a real director would do instead, and when that would be worth it.

**The ballistic computer and the MIRV bus — `docs/ICBM-GUIDANCE.md` is the reference.** These are
the decisions not to re-open; the section named in each has the evidence.

- **Velocity-to-be-gained, re-solved against the vehicle's actual state.** A bad ascent costs
  propellant, not accuracy, so there is no stored trajectory and no launch solver (*The algorithm*).
- **Cutoff is a countdown, not a threshold**: stepped every frame, solved a few times a second. A
  threshold on velocity still to gain hunts until the stage is dry (*Cutting off is a timing problem*).
- **Flight time is the parameter, and the arrival is latched at closed-loop handover.** A loft
  multiplied onto the cheapest arc every cycle runs away from the shot (*Flight time is the parameter*).
- **Arrival angle is a bound on the search, never a nudge** (`IcbmConfig.MinArrivalAngleDeg`): a
  predicate is idempotent where a multiplier is not, and loft from orbit inverts the angle (*Arrival angle*).
- **A solve that can fail on some geometry returns a fallback answer, never `false`** — failure leaves
  the burn flown open loop on a frozen answer (*Nothing is flown open loop*).
- **The roll reference is carried forward (`Sim/AimFrame.cs`), never re-derived** — re-derived, it
  reverses through the vertical and spins a vertical rise (*Roll, and the direction that has no answer*).
- **Everything is `Cci`, and the ascent gates on dynamic pressure**, which is what makes an airless
  launch work unannounced (*Frames*, *The ascent*).
- **It joins the flight wherever the vehicle is, and when to burn is `BurnWindow`'s question** across a
  day of departures; a hold keeps the window it chose (*When to burn is a separate question from how*).
- **Attitude is driven in every active phase but a hold**, which drifts until the turn onto its burn is
  due or the jets are empty before the trim needs them (*Attitude is driven for every phase*).
- **A guided burn and the trim hold timewarp down through `WarpPolicy`, and never compete with KSA's own
  warp** — the computer ends an auto-warp itself, and a burn the world outran is abandoned and reported
  (*Timewarp is held down for a burn*, *The wait is handed to the game*).
- **The prediction flies the warhead** — its drag, its ejection, the real height field, the air alone —
  **and the miss is scored against the target.** A correction loop can only remove what its observer
  can see, so every observer rule there is load-bearing (*The aim is corrected by what the flown
  prediction loses*).
- **The miss is the velocity left at cutoff times `dMiss/dV`, and the throttle is the only lever**, read
  as the throttle the vehicle reports (*The error budget*, *Hold the direction frames before cutoff*).
- **`BusTrim` nulls the split against the conic the guidance flew to**, on the bus's own axes one
  direction at a time, and holds the release until it has. Re-solving a transfer instead goes stale as
  the bus coasts (*The split costs a metre a second*).
- **The pointing deadband is re-assigned every frame**, because KSA only ever raises it and a separation
  transient otherwise holds it at 11° for the whole deployment; `tools/model/checkring.py` gates the
  ring quantum under it (*What it commands, and what it does not*).
- **One computer per craft**, not per launcher, and **a shot short of propellant is flown, reported and
  holds its warheads** rather than refused at launch, since KSA reports only the running stage.

**Attitude is written from a Harmony prefix, and it is one of seventeen patches.** KSA
double-buffers a vehicle's flight computer: `ApplyVehicleSolvers` writes the worker's result over
it, `ExecuteNextVehicleSolvers` snapshots it for the next worker, and *then* the GUI pass runs — so
a command written from any StarMap hook is not in the snapshot and is overwritten before anything
reads it. Measured over thousands of frames as `before Manual/None -> after Auto/Custom`, every one,
with the engine's own error angles at zero. `Vehicle.PrepareWorker` is the only thing inside that
window a mod can reach, which is why `Ksa/AttitudeHook.cs` prefixes it and why cairn5's
PoweredGuidance does the same.

**Staging goes through the same window, for a different reason.** The worker that snapshot feeds
is running during the GUI pass, and for the controlled craft, while the engine-control gauge or the
staging list is open, it walks the live sequence list that `ActivateNextSequence` rebuilds. Staged
from a hook the two race, and KSA prints `Update task failed` out of
`SequencePerformanceList.Recompute`. `AttitudeHook.Stage` queues it for the prefix instead;
`docs/KSA-FRAME-ORDER.md` §1 has the engine code.

**The rule this bends is about *private* methods, and the target is `public virtual`.**
`AttitudeHook.PinTheSignature` is never called and exists only to put the patched method in this
assembly's metadata, so `docs/KSA-API-SURFACE.md` tracks it and a KSA signature change is a build
error rather than a rocket that quietly stops steering. Harmony ships with StarMap, so this asks a
player to install nothing. **Nothing in the prefix may throw** — it runs inside the engine's frame
loop, where an exception is the game rather than a log line.

**The second patch is on a private method, and what makes that acceptable is what losing it
costs.** `Ksa/PreRenderHook.cs` prefixes `Program.OnFrameCelestials`, because StarMap's three
per-frame hooks are the whole list and none is both pre-render and outside `if (DrawUI)` — so with
the UI hidden the mod could step before the render or at all, and `FrameLatch` alone can only pick
the second. Stepping after the render draws every round a frame late, 4 m at 250 m/s, jittering
with the display's pacing. **A prefix and not a postfix**: that phase resolves the camera-nearby
body and updates the planet's shader data, so stepping after it renders the ground as open water.
There is no signature to pin and no build error to be had, which is exactly why the failure must
degrade: a rename makes the patch not apply, it is logged once, and `[StarMapAfterOnFrame]` runs
the step as before. A patch whose absence is the status quo is a different risk from one whose
absence is a rocket that stops steering.

**The third is how the mod knows a save was loaded, because nothing else can tell it.** StarMap
has no load hook — `BeforeMain`, `ImmediateLoad`, `AllModsLoaded`, `Unload`, `AfterOnFrame`,
`BeforeGui`, `AfterGui` is the whole list — and `KsaWorld.InFlightScene` stays **true** right
across one: a save of the running system only replaces what is inside the system built at startup,
so the mod never leaves the scene and the out-of-flight path never runs. A save of another installed
system rebuilds the system and its renderers first (`Program.SwapSystem`), and `OnGameLoaded` still
follows it, which is why a renderer reached by reflection is read every call rather than held. What
that costs is rounds outliving their world. `Universe.DeserializeSave` calls `DestroyAllVehicles`,
so every craft dies on one frame and each system still flying rounds goes **loose** — which is
right for a launcher shot out from under them and wrong for the world being taken away. The loose
systems then step the old scene's rounds into the new one until each expires, measured from play
as a Pantsir burst logging shell expiries for five seconds after a reload.

`Ksa/WorldReloadHook.cs` postfixes `Program.OnGameLoaded`, which is called from exactly one place,
immediately after `DeserializeSave` has rebuilt the world. It is `public static`, so
`PinTheSignature` puts it in `docs/KSA-API-SURFACE.md` and a KSA change to it is a build error —
the property `AttitudeHook` has and `PreRenderHook` does not. It fires for a later save as readily
as an earlier one, which is what a clock-rewind test would not do. And the failure degrades: a
patch that does not apply is logged once and costs one reload's worth of stale rounds.
`WeaponSystems.Discard` is the reset it drives — **not `Clear`**, because `Clear` writes the
settings down first, and the settings about to be read belong to the save being opened.

**The fourth is what keeps a long shot visible.** `Vehicle.UpdateRenderData` draws none of a craft
whose bounding sphere is under a pixel across from the camera, and a round's body is a subpart of its
launcher — so a chase camera 3.7 m behind a 5"/54 shell lost it part-way down a 60 km shot while the
mod went on placing it. On a 1440p screen at a 50° field a craft is under a pixel 1.65 km out for every
metre it is across — the Mk 42 mount in `5inch_gun` went under at 20.1 km, flown — and
`Ksa/RoundBodyDrawHook.cs` logs the number the first time it draws. It
postfixes that method, asks the engine's own pixel test again and draws the parts exactly when the engine did not,
and only for a craft with rounds in the air: never twice, and a launcher drawn at under a pixel is
nothing anyone sees. `public virtual`, so pinned like `AttitudeHook`; a patch that does not apply leaves
the cull.

**`Ksa/VehicleCommand.cs` is the only place this mod flies somebody else's rocket**, and every write
in it is one the game already makes for itself: the flight computer's `Custom` attitude target,
which is how `PhysicsBubble` points a manoeuvring unit, and `Vehicle.ProcessInput`, which is what
the keyboard calls — ordinary calls, not patches; the prefix above is only the window they run in.
The aiming rotation is laid out exactly as KSA's own `GetTgt2Cci` lays it out rather than to a
layout of this mod's own, because guessing which body axis is the nose — and getting that wrong —
is a vehicle holding a perfectly steady attitude ninety degrees from the one asked for.

**And the throttle and the trim are held controls, which KSA drops on the craft being flown.**
`Vehicle.PrepareWorker` clears them on `Program.ControlledVehicle`, before reading them, whenever the
UI holds the keyboard, that vehicle is marked inactive, or the world runs past 30x. So a modal, the
console or a focused text field freezes the controlled rocket's throttle mid-burn, and KSA opens a modal
by itself at every launch once a newer build is published — a rocket under it keeps full throttle
through a staging that needs it lowered, past its airframe's limit. So whenever `KsaWorld.DiscardsHeldControls`
says the clear will run -- a modal, or a player typing into a panel -- the throttle's step and the trim's jets are
put back from `AttitudeHook`'s window (`IcbmConfig.ThrottleThroughTheKeyboardClear`,
`JetsThroughTheKeyboardClear`), and `ScenarioRunner` closes KSA's popups as well. `docs/KSA-MODDING-NOTES.md` has the
engine code.

**A boost motor pushes along the round, which is the velocity it has *gained* — never the velocity
it has.** A rail-launched round inherits the whole of its craft's velocity and adds `LaunchSpeed` of
its own: 25 m/s against several hundred. So its total velocity points wherever the craft was going,
whatever the rail was aimed at, and thrusting along it drove an AGM-88 **1,050 m/s in the craft's
direction of travel** over a five-second boost — away from the target for a launcher that had turned
round, and into the ground for one that was descending. What it has gained starts as the ejection up
the tube and accumulates along the thrust, and proportional navigation's lateral term lands in it
too, so the round still curves onto its target rather than flying the rail's bearing for ever.
An ejector's push (`LauncherProfile.EjectSpeed`) is inherited along with the craft's velocity, and a
motor that lights late (`MotorDelaySeconds`) measures what it has gained from ignition, not release:
measured from release it holds the fall and the push, and the motor lights 100° off the tube
(`EjectedMotorTests`).

**For a launcher standing still the gain *is* the velocity**, so a ground launcher flies as it would
along its flight path, and only a moving one tells the two apart. The release log prints
`<n> deg from the platform's track` to show it; on the shot that found the fault, that was near 180.

**A round flies in the ground's frame, not the launcher's.** `KsaWorld.GroundVelocityAt` is the
parent body's own motion plus its spin at that radius, and it is what a round's airspeed, its drag
and the direction it points are all measured against. For a launcher standing still on the ground
that is the same number as the launching craft's velocity; a store released from something
**moving** is what separates the two. A round still *inherits* the craft's velocity at launch; it
does not measure its airspeed against it.

**And the spin is taken at the round's own instant.** The radius it acts on is measured to the body's
end-of-frame sample, so a read from a round part-way through the frame is back-dated by the body's
travel exactly as the density read beside it is. Undated, a frame of the planet's 29.8 km/s is a
steady false wind — 0.055 m/s at 25 ms — and it was 30 mm of cross-range on every warhead
(`docs/ACCURACY-PLAN.md` 3el).

**Rounds are drawn as real subparts, anchored to the tube they left.** Twelve `Missile`
subparts, scaled to nothing until fired, with their transform written each frame, until the round is
10 km from its launcher and is drawn as an instance instead (see *Not done*). A gun's shells
leave no tube and have no subpart: each is an instance of the shell's model, drawn by
`WeaponSystem.DrawShellBodies` from `Ksa/LooseBodyDrawHook.cs` at the camera's view of the craft plus
`TryRoundEffectEcl` less the craft's position — `Vehicle.GetMatrixAsmb2Ego`, the placement the engine
gives the launcher's own parts. The model is the munition's `BodyModel`, a `<SubPart>` template no part
instances, so however many shells are up the mount declares none. Three rules:

- **Anchor to the tube, add only the travel *since* launch.** `OffsetFromPlatform` is measured
  from the platform's *analytic* orbit position; a subpart is placed against the vehicle's
  *physics* origin. Those differ by metres on a landed craft — the same distinction
  `DrawAnchor` exists to preserve — so the absolute offset puts every round inside the
  search radar. `Interceptor.TravelSinceLaunch` is a difference between two positions in one
  frame, so it carries none of that.
- **Orient off `VelocityLocal`, never `VelocityEcl`.** The latter carries ~29.8 km/s of ecliptic
  motion and points every round the same way.
- **Build the attitude in the ecliptic, not in the part frame: a direction is not a rotation, and
  the leftover is the roll.** A shortest arc onto the flight direction leaves that roll to whatever
  the arc gives — a function of the direction *and* of the launcher's attitude, both of which move.
  The mesh's nose is square to the plane a fall sweeps through, so the residual tracks the
  flight-path angle one for one: **51° over a 5 km drop**, at 1–5°/s. Solving in the part frame
  glues it to the craft besides, a degree per degree the launcher turns on rounds already gone. The
  fins are not involved — `FinMixer` is drawn only, and no fin model holds a roll the drawing
  invents. So a body leaves at the launcher's roll and is **turned on from where it was last
  drawn**, a frame's turn at a time about the axis square to its nose and the airflow, which adds
  none — at a rate the dynamic pressure sets. Not re-derived from the release each frame: a store
  thrown upwards comes down facing the other way, there is no one turn between opposite directions,
  and a derived attitude flipped over the top of the climb and rolled 2.2° a frame about its nose
  on the way down. It is `AimFrame`'s carry-the-reference-forward answer again.

`RoundBodyAnchorTests` and `FireGeometryTests` hold the first two, `TubeGeometryTests` and
`ThrownStoreAttitudeTests` the third.

**A scenario cannot place a craft through the *system XML*, but the mod can place one itself.**
`LoadVehicleFromLibrary` in a system XML resolves through `DefaultVehicleSaves`, whose
`SaveFolderPath` is **hardcoded** to `Content/Core/defaultvehicles` under the game install — not
per-mod, and not writable without elevation. That door is shut.

`VehicleSaves` is a different registry and is not: its `SaveFolderPath` is the user's own
`Documents/Vehicles`, where `tools/install-testcraft.sh` and `tools/make-rocket.py`'s designs go,
and its `Refresh()`/`AsSpan()` and `VehicleSave.Load` are public. The bridge's `spawn`
(`TestTarget.SpawnParked`) loads a stock or library craft from there, builds it with
`Vehicle.CreateVehicle` and sets it down with `Vehicle.TeleportToLocation`, not through the launch
menu. With `control`, `remove` and `save` that is how a scenario save is made; `tools/scenario.sh
mirv` flies the craft already in the save it loads.

**A system mounts to the craft carrying the launcher part, and stays there.** It does not
follow the player's control: a system that re-homed onto whichever craft was being flown would
move onto the target the moment the player took its seat, and the target could then not be shot
at, because a system never aims at its own platform.
`PinPlatform` is how `WeaponSystems` mounts each system on creation, and nothing moves it after:
`ResolvePlatform` returns early for a pinned platform, so without that every system would elect
the craft being flown and they would all pile onto it.

**And it stays there after the craft dies.** A pinned system whose craft is destroyed is neither
sampled nor stepped until the roster retires it and hands its rounds to the body, and the roster does
that at the start of the step as well as when it crews at the end of it. Un-pinning instead elected any craft carrying
a launcher: the dead rocket's HARM system took over the Pantsir's with twelve fresh rounds, a
Pantsir's shells were re-based onto the rocket that killed it, and in a world with no other launcher
its rounds were cleared before they could go loose. The hand-over is anchored at the body's position
**when the platform was last sampled**, the instant the rounds' offsets are measured at, because a
craft that died in the engine's own step was sampled a frame ago.

**Except where its own part survives on a piece with a hull.** A crash can destroy the craft object and
leave the launcher part whole on a fragment, and crewed afresh there the system starts with a full
magazine: a rack that had dropped its bomb showed it again, and could drop it twice. So retiring first
looks for the very part — by reference, never by Id, and only on a craft `HasPlatform` — and moves the
system there as a decoupler's split does. Flown: a HARM rail fired and shot down followed onto
`NewRocket_1_2` with "0 round(s) aboard", where it used to be crewed with `ammo=1`.

**A round's drawn offset is `PositionEcl − platformEcl`, measured *after* the step against the
platform sample from the *same* frame, with no extrapolation.** Write the update index as `k`,
the platform sample as `Q(k)` and the round's position after its step as `P(k)`. Measured by a
probe in the frame hook, where both are produced, over thousands of frames:

```
( P(k) − P(k−1) ) − ( Q(k) − Q(k−1) )  ==  localVelocity * dt(k)      violated on 2 frames
```

So `P(k)` and `Q(k)` advance in lockstep, and `P(k) − Q(k)` therefore changes by exactly the
round's own flight each frame. That is the entire requirement, and it is why this form cannot
jitter.

**The phase is the whole story, and it is not what it looks like.** The platform sample arriving
at update `k` has already moved by `v * dt(k)` — the step *that same* update is given, not the
previous one. That follows from what `Universe.GetLastSimStep()` means: at frame `k` it reports
the step the engine has just finished applying, which is precisely the interval the sample moved
across.

Three forms are possible. Two pair mismatched instants, and both leak the same term:

| | Symptom |
| --- | --- |
| `P(k−1) − Q(k)` — measured before the step | the round's motion at frame `k−1` against the platform's at frame `k` |
| `P(k) − (Q(k) + frameVel*dt)` — extrapolated | re-projects `Q` by a `dt` that has already changed |
| **`P(k) − Q(k)` — after the step, no extrapolation** | **correct; confirmed in game** |

Each of the first two differences to `local*dt − v*dstep`. At ~29.8 km/s a 1 ms wobble in the
step is 30 m, and changing simulation speed swings the step by ~17 ms, which is **500 m in a
single frame** — measured at 507.37 m. Run side by side in flight the two wrong forms agree to
0.6 m: they share a cause rather than being alternatives.

**The tests advance the platform *before* the update**, and that ordering is what makes them mean
anything. Advancing it after — `Q(k+1) − Q(k) == v*dt(k)` — is indistinguishable with a constant
step and only separates when the step changes: a suite built that way advances the platform by
exactly the `v*dt` it passes in, the error cancels, and both wrong forms pass.
`RoundOffsetStabilityTests` and `FrameRegressionTests` hold the correct ordering, and every
offset test fails against both wrong forms.

`OffsetPhaseTests` holds the measurement and varies the step the way changing simulation speed
does, which is the case a constant-step test cannot see.

**The draw anchor uses two different instants on purpose.** `DrawAnchor.Ego` is sampled this
frame; `DrawAnchor.Ecl` is the platform position the geometry was measured against, one update
earlier. The difference between them *is* the frame's ecliptic motion (~500 m at 60 fps), and
differencing against the older reference is what cancels it. **Collapsing them into one sample
puts the entire overlay beside the craft.** `DrawAnchorTests` fails if they are collapsed into
one — read `DrawAnchor.cs` before touching it.

**Fire control runs on simulated time, never on player time.** StarMap's frame hook hands you
`currentPlayerTime` and a player-time delta, and both are deliberately ignored. Player time is
wall-clock, which is wrong twice over: it keeps running while the game is **paused**, so the
radar accumulates dwell, matures a firing solution and launches into a frozen world; and it
ignores **timewarp**, so at 10× the world moves ten times further per frame than the rounds do
and tracking falls apart. Fire control reads `KsaWorld.ConsumeSimStep()` instead — the span between step
boundaries, classified by `Sim/SimClock.cs`, which is `Universe.GetLastSimStep()` plus
`Universe.IsPaused()`.

`SimClock` classifies steps it cannot integrate. `Interceptor` subdivides internally but clamps
at 64 sub-steps, so beyond `Interceptor.MaxFaithfulStep` (0.32 s) a round at 700 m/s starts
stepping over its own fuse radius, and `SimClock.Classify` answers `Skipped`.

**Past that step the world is slowed rather than the round being lied to.** `Sim/WarpPolicy.cs`
holds timewarp down while anything is in the air and gives the player's speed back when it lands
— so the unsimulatable state is prevented instead of being chosen between. The limit is a *step*,
not a warp factor: it is `MaxFaithfulStep / frameTime`, about 19× at 60 fps and lower on a slow
frame, and the policy calibrates off the step it was just handed rather than assuming a frame
rate.

**It is a control loop against an actuator that answers late and is shared with the player**, and
three rules follow from that:

- **Never judge a request on a step that predates it.** The step arriving on the frame a write
  takes effect still measures the interval *before* it, so dividing by it again reduces on top of
  a reduction already in flight — 30× to 9.9× to 3.2×, oscillating for the whole salvo.
  `SettleSteps` waits it out; `AStaleStepDoesNotReduceTheSpeedTwice` pins it.
- **Stop competing.** The player's warp control and KSA's auto-warp write the same field, and
  trading writes frame by frame is a loop neither side wins. After `OverridesBeforeYielding` the
  mod stands down for the rest of the salvo and says so — it is the guest.
- **A request never observed is a refusal.** KSA rejects a speed change outright while auto-warp
  runs, which is indistinguishable from a slow write until `FramesAwaitingWrite` have passed.
  Then the salvo is abandoned: a lost salvo the player is told about beats the silent
  alternative, which is a **124 km closest approach against 15–20 m unwarped**.

A player who moves the speed while it is held has overridden the mod, so the held value is not
restored over the top of a deliberate choice. `Config.LimitWarpInFlight` turns the whole thing
off, and then rounds lag the world at warp.

The clamp remains and still discards time: the frame that overran cannot be un-run, and the
policy only takes effect from the next one. What it stops is the next thousand frames doing the
same thing silently.

**A target's own behaviour decides whether it is a target, and that is what emission is for.**
`SensorProfile.Emits` says a set transmits, which is what kind of set it is; `SystemConfig.RadarSilent`
says whether it is transmitting *now*, which is the operator's. Of the rounds, only
`GuidanceMode.AntiRadiation` reads them — every other sees `TargetState.Emitting` default to true and
flies as it would without the field.

Silence is a trade rather than a free defence: a silent set cannot be homed on **and cannot see**,
so `Radar.Scan` returns early. It reads `SystemConfig.IsSilent`, which is also true for a seeker on a craft whose own
search set has been silenced (`SearchSets.QuietSeekers`). And it only saves a site that also *moves* — a round already in the
air carries on to where the emission last came from.

**That memory is a position *and the velocity it was seen with*, replayed on the round's own
clock.** Never a bare ecliptic coordinate: the velocity carries the planet's ~29.8 km/s, so
replaying it keeps the remembered spot on the ground it belongs to, where storing the point alone
is left behind by ~30 km per second of flight. Same rule as the draw anchor and the round bodies.
`AntiRadiationTests.TheRememberedEmissionCarriesTheFramesEclipticMotion` fails against the bare
point — and fails by never detonating at all, not by a near miss.

**A blast breaks parts, and nothing picks which.** Every part of a craft is judged on its own
distance from the burst and its own `CrashTolerancePascals` — the template's own where it declares
one (Core's engines say 3 MPa), otherwise derived by the engine from the part's mass and volume — so a warhead against a booster's tail takes the engines and leaves the
payload, and no profile says anything about damage. `Sim/BlastDamage.cs` is the whole rule.

**And a part has health, which a hit spends rather than tests.** A burst costs each part three
things against the energy that breaks it (`Sim/PartToughness.cs`, its mass to the two thirds): the
blast's `BlastDamage.Share`, **held under what the part's area intercepts of the charge**; the
fragments that hit it (`Sim/Fragmentation.cs`); and, for the part a shell struck, the shell's own
impact. `Sim/PartHealth.cs` takes that times `Config.DamageScale` off a part that starts at one, and
**no one hit costs more than a whole share**. So a 20 mm strike holes a 2 t tank and breaks a fin, and a
missile breaks what its fragments reach in numbers, not everything inside a radius: the overpressure law
alone broke every hollow part 43 m from a 20 kg warhead, because KSA's tolerance reads density and
never size. A nuclear charge is judged on its pressure alone, which is what its reach is calibrated
on. `docs/DAMAGE-PLAN.md` has the calibration. The ledger holds the engine's `Part` weakly, so nothing
prunes it, and it is not saved: a reload starts every part whole. With `DamageIndividualParts` off
there are no parts to charge, and a burst in the lethal radius still destroys the craft.

**A conventional charge's shock is carried by the air it went off in** (`BlastDamage.ShareInAir`, by
Sachs), so it is the sea-level share at sea level and nothing in vacuum, where fragments are all a missile
has. Inside its fireball the detonation products still load a part whatever the air.

**And one under water is split by the sea** (`GroundReflection.Sea`, `Sim/SeaBurst.cs`): what is in the water
takes the shock through it, what is over it the share of the yield that gets out, and a hull at the waterline the
worse of the two. Only a nuclear charge; `docs/BURST-FILMS.md`, *Under water*, has it and the films such a burst plays.

**The blast's own reach is the mod's law re-anchored, before the ceiling holds it.** Cube-root scaling says a
given overpressure is felt at a fixed *scaled* distance and pressure near the burst falls as the
cube of it, so the radius at which a part's tolerance is reached goes as `(W/P)^(1/3)` — which is
`Warhead.LethalRadius` with a second cube root on the strength ratio. `BlastDamage.ReferencePascals` is
KSA's own base strength, so a part of that strength fails at *exactly* the lethal radius and the
57E6's flown calibration does not move: it says which part it was calibrated on. **It has to move
when KSA's does**, or every warhead's reach against every part moves by the cube root of the
change. A derived tolerance is the base strength times a density term held to 0.1–8, so 0.9–72 MPa,
which is 2.15x to 0.5x of that radius; a declared one is not clamped. The weak end is capped at
`BlastRadius` — the radius the panel, the overlay and the near-miss line all describe the weapon
by, and a damage rule reaching past it would make all three lie.

**And a burst high in the air is judged on less than its charge.** A burst loses blast to radiation
where the air is thin, so every verdict path -- the fuse's confirmed hit, the round intercept, the splash
over rounds and the part sweep -- judges a copy of the profile carrying `BlastAltitude.EquivalentChargeKg`,
read at the burst carried to the sample. It is the whole charge up to about 13 km on KSA's Earth, so a
low burst is the same profile object and judged exactly as before; and it comes back to the whole charge
above the air, where X-rays reach past the lethal radius. Flown with 50 Mt over the 5"/54 mount: at 70 km,
2.2% of the blast, nothing loaded where two parts had been; at 33 km, 73%, and the part still breaks.

**Whether losing that many parts kills the craft is KSA's judgement, asked rather than
reproduced.** `PartFailure.TrippedTheFragmentGuard` is the engine's own rule about what its
fragment machinery can survive, so a warhead that engulfs a drone is still a kill and only a craft
big enough to lose a piece loses one. A copy of the threshold here would be a number free to drift
from the code that has to cope with the answer.

**A fuze's verdict says a round reached its target, not that it broke anything.** What breaks is
the costs' alone, so a burst whose fragments missed and whose blast fell short leaves the craft
damaged or untouched and says so. The exception is a part tree that could not be read: there a
confirmed hit destroys the craft, as the hull test falls back, because an unreadable craft must not
be bulletproof.

**And a part that a warhead destroys is one a decoupler could never have taken away.** A decoupler
leaves a launcher somewhere, so `PlatformHandover`'s "absence never moves anything" was the whole
answer; a warhead leaves it nowhere, and an entry then searched the world every frame for ever and
never fired again. Both rosters bound the fruitless search — 120 consecutive empty ones, far past
any staging rebuild — and retire the entry, a weapons system going loose so its rounds still fly.

**And a part failure is queued for the engine, never applied by the mod.** Every mod hook runs
between a worker run being staged and its results being applied, so splitting a vehicle there hands
results computed against the whole craft to its fragments — measured as an
`ArgumentOutOfRangeException` out of `FlightComputer.UpdateTvcParams`, once per frame per fragment,
for ever, with the errors on screen. Destroying is safe from the same place for the reason
splitting is not: a corpse's staged results have nowhere to land. So
`KsaWorld.TryQueuePartFailure` writes `VehicleUpdateState.PartFailureEvent`, which is exactly what
`PartFailure.Detect` does with the engine's own crash damage, and `ApplyRenderEventsToVehicles`
applies it at the right instant. `docs/KSA-FRAME-ORDER.md` has the ordering and the measurement.
Reaching that state needs one verified reflection, and losing it turns the feature off rather than
breaking it.

**And what a burst loads short of breaking, it dents, through the engine's own impact path.**
KSA dents a part when a collision presses it past half its crash tolerance, and
`FxDeformation.ReportContact` is public, thread-safe and honours the player's Impact Dents
setting. `BlastDamage.PressureRatio` is the same law the failure radius comes from — one where a
part fails, half at the cube root of two further out — and `KsaWorld.ReportBlastDent` hands each
surviving part's load to the engine on the face toward the burst, pushed along the blast, so the
threshold, the depth and the merging are KSA's and not a second rule. **Past the failure radius
the load follows the real blast wave rather than the cube law** (`BlastDamage.DentRatio`): KSA dents
from half a part's tolerance, the cube law reaches that 1.26x the failure radius out, and skin yields
at about a fifth of what tears it, which the real fall-off puts 2.6–3.4x out — so a part of the
reference strength dents all the way to the blast radius. **It lands when the front
does, not at the flash**: `Ksa/BlastArrivals.cs` follows each front on the simulated clock against where
the part is that step — never an arrival time and a direction fixed at the flash, which a craft in
flight turns and flies away from — and from the burst **carried to the sample with the ground it went
off on** (`BlastSweep.GroundAtSample`): a round bursts part-way through a step, and anchored where it
stood it sits up to a step of the planet's 30 km/s off, which put a burst 100 m under a rocket level
with it and threw the rocket sideways into the ground — so 0.3 kt at 800 m reaches the part under it 2.09 s after the burst, its front running as a free-air sphere, and in air the struck face
throws a puff of dust along the blast (`Ksa/BlastPuff.cs`) and the wind behind the front pushes the
craft (`Sim/BlastShove.cs`), written from `AttitudeHook`'s window the way `Vehicle.Split` pushes two
halves apart: into the physics state, off rails, orbit rebuilt. **Never faster than the wind**: the
push is worked out as though the craft stood still, which from inside a 340 kt fireball is 5.5 km/s,
so it is brought under the speed of the air behind the front (`BlastWave.WindSpeed`,
`BlastShove.Saturate`) and the spin cut by the same share, because the same falling relative wind
drives both. `AttitudeHook` reads every shove back two steps later: 0.0–0.3° from straight away from
the burst, beside the craft and below it. **Several fronts at one part load it
together**: a front another will follow inside its positive phase hands its load on, and the part is
loaded at the last with what is left of each (Friedlander's decay) and the most head-on pair meeting
as at a wall rather than adding — a reflection counted once, off the weaker of the pair, because
fronts from several sides do not each meet every other at a wall. So two bursts either side of a
craft dent what neither dents alone, and **break** what neither breaks alone, through the engine's
failure queue behind one worker join as the kill path does. The dust and the push go on arriving
front by front, because those add anyway. Where there is no air the front is the
debris itself and there is no delay to model, so it lands at once. **The craft that fired and
the one being flown are judged like any other**: "Never target the vehicle I'm flying" is a choice
about what to aim at, not an immunity to what a burst does, so a craft's own warhead going off beside
it breaks it. Only a bridge burst asked to spare them (`spare_own`) dents them alone. Flown with a damaging bridge burst against the rocket on the pad: 0.3 kt dented four
of its five parts at 1300 m and at 1450 m, and a fifth only with a second burst beside it -- before the
ground's reflection was in the law (`Sim/GroundReflection.cs`); with it, the same surface burst dents all
five at 1300 m, and the same yield 300, 1000 and 3000 m up dents four, three and none. Re-flown once the blast went by the air at the burst: the same four counts, since the pad's air leaves
the whole charge. Read back
from where the engine stores them, every dent pushes along the line from its burst to within 0.1°,
east, north and on both diagonals.

`Config.DamageIndividualParts` is the way back to binary kills, which is what shipped before KSA
had a failure model: `LethalRadius` destroys, and between lethal and `BlastRadius` the mod logs a
near miss and the target survives. It is worth keeping because fragments cost frame time — one
craft becomes several, and every one of them is simulated.

`docs/BLOCKED-ON-KSA.md` has what is still not expressible: a launcher's sensors are **subparts**,
and `PartFailureEvent` fails parts, so a Pantsir loses its whole launcher or nothing.

**A shell has to touch what it kills; a warhead does not — but a warhead that touches bursts
there.** Both ask `Sim/IHullTest.cs`, and what separates them is what a refusal costs: a shell
that cannot be told it struck does not go off at all, while a missile still has its proximity
fuse. So the two are **layered rather than exchanged** — the hull decides a contact, and
everything it does not answer for falls through to the nearest point of the pass
(`HullContactBurstTests`). That layering is what makes the contact trigger affordable to add:
no craft can be made bulletproof by it, and nothing goes back to bursting at the fuse's edge.

Without it a missile aimed at a craft's centre flies through the skin to get there, which on an
89-part craft is a burst inside the hull: one 5 kg charge broke 63 of its parts, where a real one
meets the nose and breaks the nose. Flown on contact, the same shot breaks 47 and leaves 42
standing out to 19.6 m. The whole point of judging parts individually is that a warhead against a
booster's tail takes the engines and leaves the payload, and a burst always at the centre cannot
do that whatever direction it came from.

The hook stays *off* `IProjectile`, which is now about what a round **is** rather than about
keeping it from the missile: a bomb and a reentry vehicle are stopped by the ground and have no
skin to find.

Five rules hold that together:

- **The sphere only rejects; the hull decides.** A craft's `MeanRadius` is the half-diagonal of
  its bounding box — a number built for orbital clearance margins, standing ten metres clear of
  a rocket's skin. Used as a contact radius it destroys things the shell visibly missed, at a
  miss distance of 8 m. It stays as the broad phase because a sphere containing the mesh
  cannot produce a false negative, and because it is what stops a round at 1100 m/s tunnelling.
- **A hull test that cannot answer falls back to the sphere, never to "no hit".** A craft the
  engine will not resolve would otherwise become silently bulletproof, which is worse than
  firing early and far harder to notice.
- **A round names what it struck.** Fire control decides what to shoot at; it does not decide
  what a shell in the air passes through. Scoring a strike on a bystander against the *target's*
  lethal range destroys something the round never reached.
- **Touching does not wait for the fuze to arm, and before it arms a touch is a dud.** A shell runs
  into what is in its way whatever the fuze says -- the 5"/54 arms 363 m out, and a tank stack 180 m
  from the mount was once flown straight through -- but until it arms it stops there as
  `RoundState.Dud`: the struck part pays one share (`WeaponSystem.StrikeInert`) and nothing explodes,
  which is what an arming delay is for. A missile is the same: one meeting the ground early is a dud,
  and so is one that reaches a skin before its fuze arms — it cannot pass through what it ran into.
  The mount itself is never a contact candidate.
- **A missile asks about its own target and nothing else.** `ContactCandidates` stays shell-only: it
  is walked per round per sub-step, and a twelve-round salvo cannot afford it on top of what a burst
  of 150 shells already pays. So a missile still flies through a bystander, which is the one way this
  is less than real and is a cost decision rather than a judgement about geometry.

**A round can be shot down, and that needed a path of its own rather than a wider blast.** A round
is not a `Vehicle`, so none of the machinery above reaches one: `ContactCandidates` collects craft,
`SampleTarget` refused anything that was not a craft, and the kill path calls
`DestroyVehicleFromEvent`. The result was a Pantsir that tracked an incoming missile, laid the
guns on its ballistic lead, fired the whole way in and could not have hit it at any aim — a
dead-centre shell tested against nothing and passed through. `IProjectile.ShootDown` is the only
way one ends, and `RoundState.ShotDown` is deliberately not `Detonated`: an intercepted round's
warhead never fired, and reading the two as one lets a missile splash the thing it was intercepted
over.

Three things follow, and the first is the one that bites:

- **The airborne sample is taken once for every system, before any of them steps.** A round is
  advanced by its own launcher's update, so a live reference is start-of-step or end-of-step
  depending on roster order — metres of closing motion, across a shell's fuse radius, decided by a
  dictionary's iteration order. `docs/FRAMES-AND-EPOCHS.md` has the rule.
- **A shell reaches a round only as its *designated* target, never as a bystander.**
  `ContactCandidates` is still craft-only on purpose: it is walked per round per sub-step, and a
  CIWS burst is 150 shells, so adding every round in the air to it multiplies that loop by the size
  of the salvo. The burst is aimed at the missile, which is the case that matters; the cost of the
  general one has never been measured, and CLAUDE.md's rule about unmeasured per-frame costs
  applies.
- **A round in the air pays as a part does**, keyed on the round in the same ledger: blast, fragments
  and a shell's impact, against `PartToughness.RoundVulnerability` of a part its mass. A gun shell's
  proximity fuse firing on the round it was aimed at counts as striking it, which is what that fuse
  stands in for.

**A fired round does not belong to its launcher any more, so destroying the launcher does not
un-fire it.** A seeker head is aboard the round, and an anti-radiation round already carries the
emission it remembers — both are built to outlive what they were fired at, so outliving the
*shooter* costs them nothing. `WeaponSystem.GoLoose` hands such a system's rounds to the body they
are flying over and `WeaponSystems` keeps it, running nothing but `UpdateLoose`, until the last one
lands. `MunitionProfile.NeedsUplink` is the one thing that decides who survives: a command-link
round carries no seeker at all, so it is cut loose and coasts, which is what a command-link round
*is*. The guard for that is `Platform is null → no target`; writing it the other way round —
`&& Platform is not null` — skips the uplink check on a destroyed launcher and steers the round on
with nothing behind it.

Three rules hold it together:

- **The anchor becomes the parent body, and every offset moves at once.** `IProjectile.Reanchor`
  shifts the current offset, the launch offset and every trail point together. Only
  `OffsetFromPlatform` self-corrects on the next step, so a partial re-anchor looks right and draws
  the trail to where the launcher used to be — a planet's radius away. `ProjectileContractTests`
  holds it for every projectile, including that `TravelSinceLaunch` does not notice.
- **The roster holds a `Celestial` and a captured name, never the dead `Vehicle`.** That is this
  file's own rule about not keeping a destroyed craft reachable, and it is what bounds the
  lifetime to one flight rather than the session. The name carries the team as well as the label,
  so allegiance outlives the craft too.
- **A loose system runs no fire control.** No scan, no lay, no trigger — and that is a cost
  decision as much as a correctness one: the filter that stops a system shooting its own salvo
  walks every round in the world against every round it owns, which for a system whose rounds are
  *all* it has is the whole airborne list squared.

**A loose round keeps its plume, its tracer and its body.** The body is a subpart of the launching
craft, and a destroyed craft's parts are released with it — but the *mesh* a part is drawn with is
not. `PartModel` is shared by every part of its template and outlives any craft, and
`PartModel.AddInstance` draws it at any matrix with the part shader, lighting and shadows, which is
how the editor draws its part thumbnails with no craft at all. So `GoLoose` takes each round's models
off its subparts while they still exist, and `Ksa/LooseBodyDrawHook.cs` — a prefix on
`PartModelRenderer.UpdateRenderData`, once per visible viewport, pinned like `AttitudeHook` — adds
them as instances each frame. Placed at the camera's view of the body plus the round's offset from
it, the pairing the plume hangs on, and turned on by `BodyAttitude.Turn` from where the launcher last
drew it. A shell with a model is carried the same way; one without is a streak anyway.

The effects were never the launcher's: every emitter this mod starts sets `Context.Astronomical` and
leaves `Context.Vehicle` null, so a plume has always hung on the *body* rather than on the craft, and
only the position lookup went through the launcher's part tree. `IEffectSource.EffectBody` and
`TryRoundEffectEcl` are that split made explicit — the drawn body's position while there is one, and
the round's own against its anchor once there is not, which is exact rather than approximate
precisely because there is no part to disagree with it. The chase camera still rides such a round to
its burst: it keeps the system it is riding rather than asking the panel, which has nothing left it
can focus that owns the round. The motor sound and the diagnostic gizmo overlay are not carried
over, both because they convert through a `Vehicle` to get camera-relative. `docs/CODE-HEALTH.md`
has what closing those would take.

`Ksa/HullTest.cs` needs no camera: `Vehicle.GetMatrixAsmb2Ego` takes the frame origin as an
argument, so passing the round-relative separation puts the whole per-triangle cast in a
metres-scale frame centred on the round. What it is fed is the *analytic* position while the mesh
is drawn at the *physics* one; the verbose world dump prints that gap per craft, because it is
noise against a 22 m trigger and the entire error budget against a hull.

**A store that falls is reaped on the fall, not on the flight.** `MaxFlightSeconds` is a
self-destruct for a round that misses the world, and for anything the ground does not stop that is
exactly right — a shell has no ending of its own. A round with `HitsTerrain` does: it ends by
arriving, and a long fall is long rather than stuck. So its clock counts only where arriving
happens, and what catches the store that can *never* arrive is `Sim/RoundReach.cs` — a conic whose
lowest point is above the ceiling never reaches it, which is exact out there because there is no
drag to bend it and because drag only ever lowers a periapsis.

**And a path that can only land runs no clock at all.** Inside the ceiling, a conic whose lowest point is
under the lowest the ground can be — the mean radius less the highest terrain — ends on the ground for
the same reason, so `Approach.Landing` holds the clock and the ground is the reaper. A shell lobbed under a
weak pull stays up for minutes: from Mars a 5"/54 at its longest reach flies past its two-minute clock, and
reaping it on that clock, with the lay searched only within the same clock, ended the gun's reach at 90 km.

**The clock still has to be able to run.** Holding it for everything that is not failing leaves a round
nothing reaps at all — a body with no atmosphere never starts an air clock, so a store falling towards the
Moon has only the ground to end it and nothing whatsoever where the ground cannot be read. So
`Approach.Arriving` is **geometric rather than atmospheric**: below the ceiling, whatever the ceiling is
made of, which on an airless body is its highest ground — and it keeps the clock for what the conic cannot
vouch for, a path skimming above the lowest ground and a round already under it. `Unknown` runs the clock
too, so a round that can be neither classified nor stopped cannot be immortal — and since it then advances
every step, it *is* the age limit, which is what every round had before any of this.

The 120 s the B61 shipped with was a coast being counted against a fall. A release at 100 km takes
**152 s** to arrive and one at 250 km **246 s**, nearly all of it above the air, so the bomb was
destroyed in flight with the descent still to come — and a bomb released *in orbit* keeps the
craft's orbital velocity, flies alongside it, and is now reaped at once rather than holding
`WarpPolicy` down for two minutes first. An unanswerable trajectory — open, or purely radial, which
want opposite verdicts — is not judged at all and falls back to the clock.

**A warhead is one number: `MunitionProfile.ChargeKg`.** Lethal radius, blast radius and the size
of the fireball are all read off it in `Sim/Warhead.cs`, as the **cube root** — Hopkinson–Cranz,
`R = Z · W^(1/3)`. Doubling a warhead multiplies its reach by 1.26, not by 2, which is the one
thing about explosives worth encoding rather than leaving to whoever types the next profile. Three
free radii could also describe a round whose lethal radius exceeds its blast radius;
`WarheadTests` pins that it cannot. The scaled distances are calibrated to the 57E6's flown
numbers: 20 kg → 20 m lethal, 60 m blast. **What it kills with past a few metres is its fragments**,
which are their own numbers (`MunitionProfile.FragmentCount` and beside it): `ChargeKg` is the explosive
alone, 5 kg of the 57E6's 20.

The *drawn* size is KSA's, and it has a floor the radii do not. `ExplosionSystem` sizes a burst by
the cube root of its energy over 5×10¹⁰ J and floors that at 0.05, which every conventional warhead
in the mod sits under — a 20 mm shell and an AGM-88 would go off the same. So
`Sim/WarheadExplosion.cs` picks KSA's preset by the charge's own fireball radius, and the energy
only grows a nuclear one. Whatever the burst kills gets KSA's own destruction explosion on top.

**The launcher ships its own art, and the asset XML lives at the mod root.** Instancing Core's
meshes by Id and shipping nothing works, and is the right answer for a part that can be assembled
from Core's kit; a Pantsir cannot be. The mod carries its own mesh atlases and their textures,
declared with `<MeshAtlas>` and `<PbrMaterial>` exactly as Core does.

The XML sits at `src/KSArmory/*.xml` rather than in an `Assets/` subfolder **on purpose**.
`<MeshAtlas Path="Meshes/…">` is relative, and it is not documented whether it resolves against
the mod root or against the XML's own directory. With the XML at the root those are the same
directory, so the question never has to be answered. Moving it into a subfolder reopens a
silent-failure mode.

`Textures` are **PNG, not `.ktx2`** — KSA loads both, and `CharacterAssets.xml` mixes them in
one material. No `toktx` needed.

Run `./tools/validate-parts.py` after touching any of it: a bad Id or path is a *silent*
in-game failure. It also checks mesh Ids against the atlas and texture paths against disk.

**The part is inert; the behaviour is in C#.** KSA sees structure with mass and a collider.
`LauncherPart.Find` looks for it on the vehicle and the system mounts there. This sidesteps
registering a custom module type into the engine's internal update lists, which is not
reachable without patching.

**Launch and slew geometry live in the model, and the definition repeats them.** `validate-parts.py`
**measures the committed mesh and fails if the two disagree**, because geometry duplicated across a
boundary drifts: for the Pantsir, each tube mouth, each muzzle and the round's length. The tube count is
`LauncherProfile.Tubes.Length`.

**A system will not fire while its launcher is slewing.** `WeaponSystem.IsLaid` requires
both axes on target for `LauncherProfile.SettleSeconds` first. Without that gate it launches the
instant it has a lock, out of tubes still pointing somewhere else; guidance recovers and the
intercepts still land, so nothing but watching it shows the difference.

**A launcher with nothing to aim and one that cannot aim are different, and `FireGate` keeps them
apart.** A profile declaring no training gear is always laid, so fire control cannot deadlock on
a launcher that will never move. A profile that declares gear whose transform the engine then
refuses is frozen wherever it stopped, and holds fire — treating that as laid ejects rounds along
a stale tube transform, which guidance recovers from well enough that nothing but the drawn
facing line shows it happened.

**Drive failures latch per assembly, not for the whole launcher.** `DriveStatus` carries one bit
per `DriveChannel`, so a refused search-array spin — cosmetic — does not freeze the traverse,
the pods and the cannon with it. `Clear()` resets the latches, because they record what one
vehicle's part tree refused and a new platform deserves a fresh assessment.

**Being laid is asked per weapon, for the same reason.** The cannon and the pods share only the
traverse, so `GunsAreLaid` reads `GunAimingAccepted` and the guns' own subpart while `IsLaid`
reads the pods'. Pointing both at one flag silences a working cannon whenever a pod elevation is
refused — or whenever the pods marker resolves to nothing, which needs no engine refusal at all.

**Mouse aim points the launcher, it does not fire it.** `SystemConfig.MouseAim` sends the turret at
whatever the cursor is over, and a director's own `OpticConfig.MouseAim` does the same for its head,
ahead of the radar *and* ahead of the tracking
switch — with it on the operator is the sensor, so needing to enable radar tracking first would be
surprising. Auto-engage still decides when to shoot, and `Aiming` counts mouse aim so `IsLaid`
still makes the drives settle: without that, rounds leave along a tube that is still swinging.
Over sky the operator is the gun's solution, so a gun on mouse aim still solves the lead on a designated
craft, else the radar contact nearest the cursor -- held until another is clearly nearer -- else the lock, and `Ksa/MouseAimOverlay.cs` draws it beside where the barrels point, never laying on it.
So shift-clicking a craft for a gun leaves the mouse controls on; any other designation switches them off,
since the cursor outranks a designation and it would never drive.

**A gun-only mount over the ground is laid to land there, not along the line to it.** A shell only
goes where it is thrown, and the cursor cannot be put above a point on flat ground — so the line of
sight leaves the barrel level and the shell short by its whole drop, and caps the range at wherever
level fire meets the dirt. `WeaponSystem.TryGunLay` flies the solve a tracked target's lead uses onto
the ground under the cursor, a designated place, or a designated craft — which keeps the ground's pace
while it rests on something and carries its own acceleration while it flies. Laid along the line of
sight instead, a craft designated 9.7 km out drew a shell that came down about halfway. Over sky, or a
craft under the mouse, the line of sight stands, because there the operator is judging the lead. Beyond
its reach a gun is thrown as far as it goes along the line to the target instead —
`BallisticLead.TrySolveFlownOrReach`, within the shell's own lifetime — and the header strip and the
designation mark say so, because laid along the line of sight a shell sent 24 km lands a kilometre or two
out and nothing on screen tells the two apart. It is searched **over the ground** when the target is on it,
each place with its own ground's motion: along the straight line a place far out is under the ground, and
from Mars the shell came down 3.9 km short of the 90.3 km it was said to reach.

**And the reach is the whole reach.** Near it a lobbed shell comes down steeper than it went up, so
turning the barrel along the miss moves its path mostly along itself and takes out less every pass: on a
shell with almost no drag the lay gave up at 55 km of a 64.8 km reach, and read everything past as out of
it. `TrySolveFlown` learns what a turn does to the miss from the turns it has already flown (Broyden's
update), still one flight a pass, and lays 97% of the reach inside the lethal radius on the range table's
drag and on almost none.

**A round's drag is what it is, not a number typed for it.** `MunitionProfile.MassKg`, `CalibreMm` and
`DragCoefficient` give `k = ½ρ·Cd·A/m` in Earth's sea-level air. Constants typed by hand were 45 times too
light on the 5"/54 and 30–45 times on both cannons, and nothing looked wrong until a lifetime was raised and
a shell flew 65 km; a shape's coefficient sits near 0.3, so a wrong one shows. The 5"/54's 0.306 gives its
range table's 23.69 km at 47°, and one constant cannot also give the ceiling — 16.1 km straight up against
14.8 — because real drag peaks near Mach 1. `DragK` stays for what no constant coefficient describes: a
bomb's drag rises through the speed of sound, and a missile's changes as it burns and drops its
booster. The Mk 21's drag is its shape's: 270 kg on a 55 cm base at a Cd of 0.1.
`ArsenalTests.EveryRoundsDragComesFromWhatItIsUnlessNamedHere` names the eight whose drag is still typed by hand, so a
new round cannot join them by accident.

**And the air is the air that is there.** A density ratio is a multiple of `Medium.ReferenceDensityKgPerM3`,
1.225 kg/m³, over every body, and `DragShape` reads a craft's drag against the same. Divided by each body's
own sea level instead, a round over Mars flew through air as thick as Earth's.

**And a gun's shells step second order**, as a released warhead does (`Slug.SecondOrder`). A first-order
step moves on the velocity a frame ends with, and against that drag it leaves a shell metres off the path
the lead was flown on: 3.8 m at 15.7 km at 60 fps against 1.3 m, and more as the frame rate falls. **And its
drag is taken at the sub-step's midpoint speed** (`Slug.DragAtMidpointVelocity`): at the speed a sub-step
starts with it is always too large, so always short — 2.8 m at 23 km.

**And the ground a shell is flown against turns.** `BallisticLead.TrySolveFlown` takes the ground's
acceleration beside its velocity and takes it off the round and the target alike. Without it the shell
falls under a gravity the ground does not feel: a 5"/54 on flat ground at 28.6° N landed 15 m long at
8 km and 33 m at 15 km, every shell within a metre of the others — where against a drone at the same
range the same error is under a metre of height and inside the fuse.

**And it turns under the shell, not only with it.** The lay is flown in a frame carried with the mount's
ground against a planet sampled once, so a pull read at the mount plus the offset treats the centre as
keeping pace with the gun while the ground carries the gun round it — 465 m/s on the equator. The pull
turns the wrong way by V·t/R and the shell lands g·V·t³/6R off: nothing over a CIWS's two seconds, a
metre at twenty, and 79.8 m on a 60 km shot that flew 92 s, flown twice. `TrySolveFlown` takes the body's
velocity beside the ground's and reads the round's pull and air where it is against the moved centre.
**Not the target's**: its acceleration was measured against the pull at the start and what holds it up is
held with it, so turning its pull alone walks a place on the ground away by as much as the round's own
correction brings it back.

**And the air turns with it, so the lay reads the air where the shell is.** Against the mount the air a
distance x away moves at the spin times x, 1.7 m/s at 23 km, and the frame the lay is flown in falls toward
the axis by ½·A·t², 67 m down over a 72 s shot. Held still and read without the fall, a 5"/54 laid 23 km
onto flat ground landed 7.6–10.3 m off, flown. `TrySolveFlown` takes the ground's velocity as a field and
samples the frame's fall: **0.2 m**, five shells of five. **It reads the air alone**
(`KsaWorld.AirDensityRatioAt`): a place designated on the sea sits on the waterline, and a lay reading the
ocean a hair under it stops its shell dead and cannot reach 23 km at all — which is what reading the round
where it truly is did, until the ocean came out.

**And a lay that solved last frame is re-solved from nothing before it is called out of reach.** Seeded that
close, near the longest reach the solve could stall, and the fallback laid the gun short and flashed
"beyond reach" on a place in reach: a shell fired on one of those frames came down 33 m short. A tracked
target's lead does the same before falling back to the target.

**And the meeting is found to the instant, not to the step.** The flight is integrated in 50 ms steps and
the closest approach interpolated between two of them, which at a CIWS's head-on closing speed of 1,300 m/s
left 0.1 to 0.15 m of miss along the closing line: no turn of the barrel takes that out, and the solve
stalled against its 0.1 m tolerance. A 20 mm lead failed on most close geometries and, seeded, on the frame
after every one it solved, so the gun swung between the lead and the target and never settled. One
straight-line closest-approach step removes it; flown, 4 shells and no hit became 9 hits on two drones.

**Turning the cursor into a mouse-aim bearing takes three corrections, not one.** `Camera.ScreenToEgoRay` divides by *its own* `FramebufferSize` while ImGui reports the cursor
across every window, so the cursor has to be offset into the viewport **and scaled from viewport
pixels into framebuffer pixels** — a render or display scale makes those different sizes, and
getting only the offset right leaves an error that is zero at the top-left corner and grows across
the screen. `Sim/CursorAim.TryToFramebuffer` does both and is tested against an offset viewport
rendered at twice its size.

The third is that **a cursor gives a ray, and a drive needs a bearing from the mount.** They are
not the same thing: the camera stands well away from the launcher, so its direction and the
launcher's coincide only for something infinitely far away. Against sky they agree; against
ground a few tens of metres off they disagree by tens of degrees, which reads as a turret that
follows the cursor perfectly above the horizon and points somewhere else entirely below it. So
`KsaWorld.TryCursorAimEcl` takes a mount, resolves the ray to a *point* against the terrain, and
`Sim/CursorAim.TryAimFromMount` does the subtraction. **There is deliberately no direction-only
form of it** — the two are indistinguishable wherever anyone tests them first, which is at the
sky.

The ray comes back in Ego, and a *direction* is identical in Ecl because the two differ by a
translation, so nothing converts it. An **origin** is not: `KsaWorld.TryCursorRayEcl` takes both
off one camera, because pairing a direction from the viewport under the pointer with a position
from `GetMainCamera()` puts the ray a viewport away from the cursor.

The overlay itself — search volume, tracks, tracers, drive facing — is diagnostic and off by
default (`Config.DrawOverlays`, under **Settings → Display → World overlay**). Round *bodies* are real
subparts and are unaffected.

**An optical head drives the main view or a camera window, and since 2026.10.7.5541 both draw a
planet.** A window draws terrain, sky and, since 2026.10.25.5707, clouds, but still no ocean or clustered
lights (`docs/BLOCKED-ON-KSA.md`), so `Ksa/SightCamera.cs` borrowing the player's view is still the full
picture. A window is how a site is watched while flying something else: **every head with one
drives it, whichever craft the panel shows**, one head per window, and the magnification is taken
against the engine's default 50°. `KsaWorld.TryLookFromViewport` derives the window camera's
nearby-body context from that camera, as `Program.OnFrameCelestials` does for the main one —
the terrain LOD reads its altitude, and a copy of the main camera's picks the mesh for wherever
the player is. A window let go gets its field of view back.

**And a window draws every craft somewhere else from the main view.** `Camera.GetPositionEgo` answers
by what the camera follows: the main one follows the player's craft and draws the others in its
physics bubble at their physics positions, while a window follows nothing and draws them at their
simulated ones — metres apart, by a different amount each frame. So the window's eye, its re-aim onto
the target and its bracket are all read through *its* camera (`KsaWorld.TryDrawnMiddleEcl` and
`TryDrawnCentreEcl` with a view index). Read through the main camera they are a fixed angle of shake
that grows with the zoom, and a crosshair beside its target. **And `Camera.LookAt` sets only the
rotation**: the view matrix is rebuilt in `Camera.OnFrame`, which KSA runs in the viewport pass
before the mod, so `TryLookFromViewport` calls it after the write. Without that the window draws
last frame's aim, and the probe reading the rotation back says it is exactly on target.

**A camera window can be dragged onto another monitor, and the sight has to follow it there.**
KSA turns on ImGui's platform viewports and puts a secondary view in a plain window, so tearing
one off is the player's to do and costs this mod nothing — `KsaWorld.TryOpenCameraWindow` only
leases one of the four the game builds at startup, which is what **Camera** on the director's
row does. What costs something is that a sight is *painted*, so every coordinate it paints with —
the draw list, the centre, the field of view and both projections — has to come from the window's
camera. Taken from the main view, a camera window's sight is drawn over the view the player is
flying from, computed from the wrong camera.

**And `Ego` belongs to the camera that sampled it, which is the trap under all of this.**
`Camera.GetPositionEgo` returns `-PositionCce` for the object a camera follows, so Ego is that
camera's own frame — not a shared one. Everything upstream of the sight samples against the *main*
camera (`KsaWorld.TryVehicleEgo`, `TryEgoToEcl`), so handing a bracket's Ego straight to another
window's camera displaces it by however far the two cameras are apart: a few degrees at a
kilometre with the player parked near the craft, and unbounded once they pull back.
`TryProjectEgoOrClamp` re-bases through Ecl whenever the window is not the main one. A *direction*
still needs no conversion — Ego is a pure translation of Ecl — which is exactly why the position
case looks safe and is not.

`Ksa/SightSurface.cs` resolves the window once and everything downstream reads it. Two rules are
in it rather than in the sight, because they are about windows rather than about sights: the main
view is painted on the **background** list so the sight stays under the panel, and a camera window
on the **foreground** list of its own platform viewport, clipped to the picture — its image is an
opaque `Image` in a window, so the background list is behind it, and naming the platform viewport
is the whole of what follows the window onto a second monitor. A window whose platform viewport
cannot be resolved is painted on **nothing**, never on the main view: falling back there is the
original fault by another route.

**A bracket says a contact is held; it never says anything is being done about it.** A director
brackets whatever its sensor holds, and only slews onto it if something told it to — so a head at
rest with a contact tracked paints a bracket well off the boresight and reads, from the picture
alone, as a camera that has stopped working. `Sim/OpticHold.cs` is the director's half of
`FireHold`, and its ordering is not a preference: it mirrors `OpticalHead.AimPartFrame`, which
takes the mouse first, then the sliders, then a designation, then a weapon on its own part firing
through it, then a laser spot its tracker found, then its launcher's cue and its own set under the
tracking switch. All of them can be true at once, so a reason read in any other order
names a rung the head never reached.

**The view's re-solve onto a settled head's target asks the same question, and does not ask it
again.** `AimPartFrame` records the rung it took and `TryFollowedDrawnEcl` reads that, so the
camera is only ever re-aimed at what the head was actually aimed at. A head held by the mouse is
settled on wherever the operator left it; re-solving that onto the radar's contact snaps the
picture away from a head that has not moved.

**The sight magnifies by rewriting the field of view every frame, and it has to.** The player's own
zoom keys route through `Camera.ChangeFieldOfView`, which clamps to 15°–120°, so one keypress
throws away anything narrower and says nothing about having done so; only rewriting puts it back.
`Camera.SetFieldOfView` is the unclamped one and takes **degrees**, while `GetFieldOfView` answers
in **radians** — a factor of 57.3 between the two directions, which is why both are wrapped in
`KsaWorld` rather than called anywhere else. Unclamped also means unguarded:
`CreatePerspectiveFieldOfViewReverseZ` *throws* for a field of zero or more than half a turn, out
of the frame hook, so `SightZoom.MinFovDeg` is a crash guard rather than a preference.

**And a magnification, never an angle.** `OpticConfig.Magnification` is a factor on whatever
field the player already had, so the same setting is the same instrument to two people with
different preferences. The relation is optical — `tan(fov/2) = tan(base/2) / m` — so halving a
50° field is 2.10×, not 2×, and the gap grows without bound as the field narrows: what a linear
rule would call 16× from 50° is 17.1× (`Sim/SightZoom.cs`). `MainView` carries the field it borrowed for the same reason it carries
the follow: handing back everything except the zoom leaves the player at 3° with no control that
reaches it, because their own keys clamp at 15° and cannot widen past it.

**Two reticules, because one ring can only be laid on one solution.** The turret points at the
cannon's ballistic lead whenever `FireGate.GunsHaveTheEngagement`, and at the target otherwise, so
the pipper and the target bracket separate exactly when the lead matters and the line between them
is the lead being taken. `Ksa/Sight.cs` reads where the ring was actually sent back off fire
control rather than solving again: a second solve takes the target's position from a later instant
and paints a pipper the turret was never sent to. The pipper's *size* is what the shell covers at
that range, off `Warhead.LethalRadius`, so the ring closing on the bracket is the shot coming
together.

**A borrower that outranks another inherits its picture, not just its claim.** The chase outranks
the sight and the sight *yields* rather than releasing, so a transition begun at 16× would be flown
down a three-degree straw. The general rule: **what one borrower changed about the view is part of
what the next one inherits**, and the field of view is the first thing that is neither the pose nor
the follow.

So the field is **part of driving the view rather than something set beside it**.
`KsaWorld.TryLookFromMainViewport` requires it and `IViewPose.TryPose` answers it, both without a
default — a borrower with no opinion has to state the field it wants anyway, which is what makes
inheriting one impossible rather than merely unlikely. The only writes outside that path are
restores. `ChaseCamera.Field` is where "the player's own" is resolved: the sight's base while it
holds underneath, otherwise what the view was showing when the chase took it.

**The camera's aim is resolved inside the engine's frame pass, not written a frame early.** The
mod's whole update and draw is a postfix on `OnDrawUiViewports`, which runs *after* the viewport
pass that builds the frame's matrices — so a pose written there is consumed on the **next** frame,
and the scene is drawn along a direction solved against an older world. That gap is one frame of
the target's angular motion **times the simulation speed**: invisible paused, a couple of pixels at
1×, and a third of the picture at 16× magnification under warp. `Ksa/LevelHorizonController.cs` is
the only mod code that runs inside that pass, so `IViewPose` asks for the pose again there. A
refusal leaves the written fields alone, and nothing on that path may throw — it is inside the
engine's loop.

**And a sight is aimed from the sight, not from the hull.** `OpticalHead.AimPartFrame` measures
the head's bearing from the head's own pivot, because a command measured from the part's origin
lays the head *parallel* to the right bearing and displaced off it — a fixed distance, so a
shrinking angle: a tenth of the picture at a few hundred metres and nothing at 9 km.
`WeaponSystem.AimOriginEcl` is the same correction for the tube drives and carries the full
reasoning.

**Everything the mod draws is a step behind the world it is drawn against, and leading the aim to
correct it made things worse.** The mod integrates from the GUI hook, a postfix on the engine's UI
pass; the scene is built in the viewport pass of the *next* frame. So the ball's transform, the
camera's aim and the pipper are placed against a target that has since moved on by one step —
**0.007° per unit of simulation speed**, measured through the sight on a 156 m/s crosser at 7.7 km.
Steady, and invisible below high magnification.

Carrying the aim one step forward at the drive's own last turn rate removes that term and costs far
more than it saves. That rate is a per-frame report, so the lead varies frame to frame and the
picture shakes: measured at **0.35° at 10× against a target crossing 0.0037°** — ninety times
further than the target actually moved, and noisy. A small steady offset reads as a slightly
off-centre picture; a large varying one reads as jitter, which is worse at every speed above 1×.

So the aim is **not** extrapolated. A lead taken from the *target's* angular rate rather than the
drive's own turn would be the principled version, and is not built. The probe in
`Ksa/SightCamera.cs` measured both numbers and stays: the next thing to arrive a frame late will
look exactly like this, and the fix that looks obvious is the one already tried.

**`OpticalHead.AimWhenDrawn` is the only way to read the aim, and that part stands.** The ball, the
camera and the pipper are three views of one direction; taking two of them from different instants
separates them on screen, which is worse than the lag either would have had alone.

**A pointing head needs its roll chosen, not inferred.** `OpticGeometry.Rotation` carries the
rest direction onto the aim and then rolls about the aim by a *signed* angle, so the ball's own up
stays as near the mount's normal as the aim allows. A shortest-arc rotation instead has no axis
looking dead astern — the aim is exactly opposite the rest direction, any perpendicular is equally
correct, and the one picked flips as the aim creeps past, snapping the whole picture through half
a turn. The roll is built about a *named* axis for the same reason at 180°: a shortest arc there
picks a perpendicular that tips the aim off target, which is a wrecked bearing rather than a roll.

**The head is its own part, and a weapon is not what gives a craft one.** `Ksa/OpticalHead.cs` is
crewed per director fitted rather than per weapons system, holds what it is handed through its own
`SensorProfile`, and needs no weapon on the craft at all — so a hull with one director on it is an
observation post.

**And it finds nothing by itself.** A director is a telescope: its view is a straw and its picture
says nothing about which dot matters, so every director's set is `CuedOnly` and holds only what it
is handed — the operator's shift-click, or what the launcher on its own part cues it with, as a
Pantsir's radar cues its 1TPP1, or a laser spot somebody else is making on its code
(`Sim/SpotSearch.cs`, the **Spot** switch), or under **Track** the best contact of its craft's
picture (`Ksa/CraftPicture.cs`), which every searching set aboard feeds: an IRST part
(`Ksa/SearchSets.cs`) or a launcher's own radar — `docs/IRST-PLAN.md`. That it cost nothing in the
sight, the chase camera or the claim ladder is
`IOpticalHead` earning its place: the interface was written when the head *was* launcher gear, and
every consumer of it was already reading a role rather than a system.

**A launcher may still carry one, and the Pantsir does.** Its turret roof holds a director that is
a second `OpticProfile` on the launcher's own part Id, instancing the same two bodies the standalone
part uses. Nothing downstream can tell the difference: `OpticParts` finds it, `OpticalHead` crews
it, and the sight neither knows nor asks that this one sits on a weapon. What the *launcher* knows
is one subpart — `OpticBaseMarker` — which its traverse carries round with everything else that
rides it.

**A head reads where its base is; it never reconstructs it.** `Sim/OpticGeometry.MountFrame` is the
base's pose as the engine has it, and every question a head asks — where its pivot is, where the
eye sits, which way is up, how far down it may look — is asked in those terms. That is the whole
reason a director can ride a traverse without either side learning about the other, and it is what
a hinge, an arm or anything else not built yet gets for free. The alternative, handing the head its
host's angle, works for exactly the one kind of host somebody taught it about.

`MountFrame.Fixed` is a director bolted to a hull, and reduces all of it to the constants — so the
common case pays nothing and the fallback when a base cannot be resolved is the ordinary answer
rather than a guess. The ordering that makes it safe: the drive owning a mount writes it in
`WeaponSystem.Update`, which `KSArmoryMod` runs before any head's `Update` and before anything
draws.

**A head's *mechanism* is its own field, and there are two.** `OpticProfile.Gimbal` decides three
things nothing can infer from the geometry: which axis the travel is measured from, which roll the
mesh is given, and where the head parks. A mast head elevates over its mounting face and keeps its
own up near that face's normal. A **roll-nod** head — the LITENING pod — turns its whole nose about
the pod's centreline and nods the sight within that turning frame, which is what every targeting
pod of the class actually is: the roll axis carries its mass close to the axis of symmetry, so it
slews and settles far faster than an az-el head of the same mass, and a body of revolution keeps
one drag profile whichever way it looks.

The two are **one expression apart**, and that is the thing worth not rediscovering.
`OpticGeometry.Rotation` swings the rest direction onto the aim and then rolls about the aim to
bring the head's own up onto a reference; make that reference the far side of the mount's
*centreline* instead of its *normal*, and the result is exactly a roll about the centreline
followed by a tilt square to it. Two bodies, one rotation, no second solve —
`RollNodGimbalTests.TheWindowOnlyEverNodsWithinTheShell` is the whole contract, and it fails
against the mast head's reference.

**Its travel is one number, and the aperture is measured beside it rather than assumed.** 360° of
roll makes every bearing the same bearing, so what bounds a roll-nod head is the nod alone.
`MaxOffBoresightDeg` is set to whichever binds first, the gimbal's stop or the shell: LITENING III
publishes 150°, and the slot's slanted floor stops the sightline from the ball's centre at 147°, so
the pod's is 147. The closed side never binds because **the nod is never negative** and the roll is
what puts the open side on the target — which is why the roll mesh is modelled with its slot on
the side the nod tilts towards: half a turn out and the sight looks through the closed side.

**And the far end of the travel is a singularity rather than a stop.** Dead along the roll axis
there is no roll angle at all, and near it a target crossing the nose asks for unbounded roll rate
— the same singularity an alt-az telescope has at zenith. `KeyholeDeg` holds the command out of
that cone, which is also why a pod parks looking *out of its mounting face* rather than along the
host: `OpticGeometry.RestAim`, because the mast head's rest direction is the pod's keyhole. Once
settled there a pod nods on by `OpticProfile.StowTuckDeg` (`Sim/StowTuck.cs`), past its travel, so its
windows face into the nose as a stowed pod's do, and untucks before it slews anywhere else.

**A rolling nose turns the scene in the focal plane, and the picture is derotated.** Half a turn of
roll and the image is upside down; every pod of the class counters it, optically with a K-mirror or
Pechan prism at half the roll rate, or — as Litening does, being digital end to end — in the video
processor. `OpticalHead.RollReferenceEcl` takes the *forward* side of the nod plane for a roll-nod
head instead of the head's own up, which is that counter-rotation: what the pod hangs from stays at
the top of the picture however far the nose has rolled. Its two singular directions are the keyhole
and dead astern, and the travel excludes both.

**The map is sampled, not borrowed, and that is what makes it a square of relief.** KSA exposes no
map view a mod can take, so `Ksa/TerrainMapScan.cs` asks the height field for a grid of its own —
which is also why there is no ground texture, no coastline and no colour on it:
`GetTerrainHeightFromDirCce` answers with heights and nothing else.

**Its cost is a grid, and the grid is cached.** One refresh is `Cells²` lookups — 4096 at the
default — and `SensorProfile.TerrainSamples` defaults to zero precisely because that per-frame cost
has never been measured. So the scan is paid on *movement*, on a slow frame count, or on the
Rescan button, and never per frame; the map is a picture of the ground, and the ground does not
move. `TerrainMapScan.LastScanMs` is logged so the number stops being a guess.

**Its frame is the body's, not the ecliptic's.** North is `Celestial.GetRotationAxisCce`, so a map
is not wrong by the body's obliquity — 23° on Earth. And every coordinate on it is a *difference*
against the anchor, which is what cancels the ecliptic motion both terms carry;
`TerrainMapTests.TheFrameCarriesNoEclipticMotion` is that rule, and it is the same one the draw
anchor and the round bodies obey. There is no map at the poles, where up and the axis are one line
and no bearing exists — `MapFrame.TryAt` returns null rather than picking a perpendicular.

**A cell the height field will not answer for is drawn as unknown, never as flat.** Reading zero
from an unreadable field would put a whole square at the mean sphere with nothing to say it had.

`ISightPicture` is what a weapon beside the head contributes to the picture — the arm state, the
ammo, the gun's pipper. `Sight.Draw` takes it as **optional**, so an unarmed craft still gets the
bracket, the reference and the zoom, which are about looking rather than shooting.

**Two things borrow that view, and the loser waits rather than tidying up.** `Sim/ViewClaim.cs` is
the ladder: the player reclaiming the view outranks everything, then the chase camera, then the
sight. The rung that is not obvious is **Yield** — a sight that is no longer wanted must *not*
restore while the chase is driving. Both keep their own recording of what the view was doing, and
they were made in order, so restoring the older one undoes a takeover that happened this frame and
leaves the chase holding a recording of the *sight* to hand back at the end. The player is then
returned to a borrowed pose that nothing is driving. `ViewClaimTests` fails against that shape.

**A view is taken back in two halves, and watching one of them is how a borrower keeps driving a
view that is no longer its own.** The camera-mode menu changes the **mode** and leaves the follow;
`[` and `]` do the opposite — `Universe.SeekNextVehicle` calls `SetFollow` and never touches
`CameraMode` — and so do clicking a name in the panel's switcher and KSA's `FollowWreckage`. So
`ViewClaim.StillOurs` asks both, and a borrower that asked only about the mode goes on writing an
offset measured from *its* craft against whatever craft the player switched to, which places the
camera wherever the two happen to be apart.

The exception that makes the rest safe is **outranked**: a stronger claim inside the mod sets its
own mode and follows its own object, so both halves read as taken while the borrower is the mod
itself. Standing down there clears the recording the chase is holding on the sight's behalf, which
is the Yield failure above by another route.

**And a hand-back gives up only the half the player did not take.** Whichever of the mode and the
follow they moved is their decision and stays; the other is the mod's leavings and goes back.
Restoring both drags them off the vessel they just switched to; restoring neither leaves them in
Fixed, which is a mode no input can leave. The **field of view** is outside that rule and is always
handed back — see `docs/KSA-CAMERAS.md`.

**And the simulation itself is gated on the scene, not on the craft.** Gating it on
`KsaWorld.InFlight` freezes every round in the air the instant a launcher dies: they stop being
stepped, so they neither land nor expire, and a salvo hangs suspended mid-flight — which reads from
outside as rounds that despawned. Confirmed in play with six warheads three minutes past their
impact time. `GoLoose` exists precisely so a fired round outlives its launcher, and it is worth
nothing if nothing steps it.

**Losing the craft being flown is not leaving flight.** `Universe.DestroyVehicle` clears
`Program.ControlledVehicle` and the scene carries straight on, so `KsaWorld.InFlight` is the wrong
question for anything handing the view back — it reads a destroyed craft as a scene change and
skips the hand-back in the one case that most needs it, stranding the player at the sight's
magnification with the only recording of their view thrown away. `KsaWorld.InFlightScene` is the
one to ask.

**The camera's roll is the engine's, and getting it needs the one extension point KSA leaves
open.** `FixedController` derives up by crossing the view with the camera reference frame's +Z,
and `GetFrame2Ecl` dispatches on the followed object's *type* — a followable that is not a
`Vehicle` or a `Celestial` gets the Identity frame and its declared `CameraReferenceFrame` is
never read. `RoundFollowable` is one, so the axis is ecliptic +Z and the horizon arrives rolled by
the site's angle from that pole, snapping to it the instant the view is taken.
`Ksa/LevelHorizonController.cs` subclasses the controller and supplies the up vector instead —
`FixedController` is public and unsealed and `OnFrame` is virtual, so this is subclassing rather
than patching. **Installing it is the part that is not promised**: `IGameViewport.FixedController`
is get-only and `GameViewport`'s setter is protected, so `KsaWorld` writes the backing field by
reflection, the same shape as `PlumeSmoke`'s reflected renderer — it checks the write took, and
warns and leaves KSA's own controller in place if the field ever moves. **Following the launching craft instead does not work**: its
frame would give local vertical, but `PrepareFrame` advances vehicle positions before the viewport
pass while a round's is integrated after it, so the engine would add a frame-newer platform
position to an offset built against the older one — ~500 m per frame, which is what
`RoundFollowable` exists to prevent.

**And what `RoundFollowable` reports has to be carried into the engine's epoch**, because the
answer it gives is a frame old. The engine advances the world in `PrepareFrame` and calls
`GetPositionEcl` in the viewport pass, both before the mod has stepped anything, so
`round.PositionEcl` belongs to a different instant from every celestial and vehicle just placed —
and a camera on it sits one simulated step out of register with the scene. That is 715 m on a
24 ms frame against 238 m on a 9 ms one, and the display's frame pacing alternates between exactly
those, so the camera's height over the ground swings **±145 m every frame**.

**It resolves through `IEffectSource.TryRoundEffectEcl` — the call that places the body — and that
is the whole rule: the camera is not trying to be right, it is trying to be paired.** Nothing here
can be right in absolute terms. The mod's reading of a round is a step behind the world the engine
just advanced, and a craft's analytic orbit position is not where its parts are drawn — a gap that
opens and closes as the craft goes off rails and back, which is what **lighting an engine does**.
None of that is visible. The separation between eye and mesh is, and every term cancels out of it
once both sides come from one expression. **So correcting one side alone is worse than leaving both
wrong**: a term putting the camera in the engine's epoch takes it away from the mesh, which stayed
in the mod's. The plume and the tracer hang on this call for the same reason.

It must also be the same answer all frame. `GetPositionEclFromCce` and `GetPositionCceFromEcl` come
through the same method and the engine converts at phases the mod does not choose, so an answer that
moves when the mod steps disagrees with itself inside one frame. This one moves by the round's own
flight, which is metres; `round.PositionEcl` moves by a whole step of the ecliptic's ~29.8 km/s.

**And the anchor under that expression is read live, because the engine clamps the camera to the
ground before the mod has stepped.** `Camera.OnFrame` runs `ClampCamera` in the viewport pass, where it
measures the camera through the followed round against a planet `PrepareFrame` has already moved. A
platform position cached at the mod's last step is a step behind that planet, so the clamp saw a chase
camera lower than it was by the planet's vertical speed times the step — 9.4 km/s where the gunnery
scenario flies, 150 m at 1x — and pushed it up on the frames where that reached the ground and not on
the others. Flown at 1x: 203 frames jumping by up to 60 m, then none with the camera down to 10 m. Once
the mod has stepped the live read and the cached sample are one number, so nothing the mesh, the plume
or the tracer is paired with moved.

**A burst is anchored to the body it happened over, and nothing else will do.** The linger holds
the view on the burst for at least three seconds (`ChaseView.MinLingerSeconds`), which is long enough for every wrong anchor to show:
against the launching craft it flies off with it, and as a bare ecliptic point the planet leaves it
89 km behind. `KsaWorld.TryAnchorToGround` and `TryGroundAnchorEcl` are an exact pair, and the
craft is kept only as the fallback for a burst no body could be resolved for. And it is anchored
where the burst is at the end of the frame, never at the round's own position, which is taken at the
instant inside the step it went off: the ground has moved on since by up to a frame of the planet's
~30 km/s, 400 m at 60 fps, and a hold aimed at the raw position looks that far wide of the explosion.

It only shows on a small body. The same error exists on Earth and is dwarfed there: what makes it
visible is that a camera translation displaces an object by roughly `1/range`, and the terrain a
chase transition flies over is three and a half times closer on the Moon.

That controller is the one place the mod stands on something nobody promised. It is bound through
`docs/KSA-API-SURFACE.md`, so a signature change is caught; if it ever cannot be installed the
engine's own stays and the roll comes back, which is a worse picture and not a crash.

**A view a mod is driving cannot be taken back by mouse or keyboard**, so anything that borrows it
owes the player a way out and has to say what it is. `FixedController` reads no input at all, and
`Shift+C` routes through `Viewport.NextCameraMode`, whose switch has no `Fixed` case and returns
false — so both reflexes are dead and only KSA's **View** menu sets a mode outright. The panel
says so beside the control, and **off** is the mod's own route back. `docs/KSA-CAMERAS.md` has the
evidence. This is why the chase camera releasing itself matters: it holds for seconds, where the
sight holds until told otherwise.

**The chase can still be looked around, and that is the one input a borrowed view takes.**
`LevelHorizonController` overrides the controller's own input handlers rather than polling ImGui, so
a drag works with the UI hidden, and while the chase rides a round it takes the right-button drag and
the wheel as KSA's orbit camera would — `Sim/ChaseOrbit.cs`. The whole rig turns about the round, so
the round stays where it was in the picture, and letting go eases the view back behind it. Two
things about it are load-bearing: `IsMouseDrag` is what the engine asks before a right-release opens
the window of the part under the cursor, and the button is read again each frame because the engine
drops a release made over a panel.

**A camera move that tracks a round runs on simulated time too.** The rule in *Fire control runs
on simulated time* is not only about fire control: the chase transition advances on the step, so
it holds still through a pause and slows with the panel's slow-motion buttons, which is the whole
point of having them. On player time it slides the view across a world that is not moving.
Lingering on a burst, easing a turned view back behind the round and pulling the eye back to local
up are the exceptions — viewing durations, not things tracking an object — so they run at the
player's rate through slow motion. **But they stop in a pause**, on `SimClock.Viewing`: a pause is
for looking, and a view handed back off a burst or swung back behind its round while nothing moves
takes away what the player stopped the world to see.

**Attaching the view to a round moves the camera before the mod gets a say.** `Camera.SetFollow`
sets `PositionEcl` to the followed object plus 2.5 mean radii *before* switching what is followed,
and a round's mean radius is one metre — so the camera lands next to the missile, and the stored
offset is re-read against a different body frame on the way out, which is 9.8 m to 164 m of
displacement depending on the craft's attitude. Read the pose you mean to ease away from **before**
the follow swap, and put the camera back afterwards: this frame's view matrix is already built and
the controller does not pick the offset up until the next one.

**The rig stands behind the round on the line to what it is flying at, not on its flight path.**
For anything steering onto a target the two are a lead angle apart and it barely shows. A bomb's
target is tens of degrees below the path it falls along — 32° from five kilometres at 250 m/s, and
it grows with release height — so a rig built on the flight path has it nowhere in frame for the
whole fall. Three rules go with it: the look-at is taken *along* that axis rather than at the target,
so the **round** stays centred however far off the target is; the axis is **held within 80°** of the
flight path, because a round that goes past its target sees that line swing through abeam and
reverse, and clamping is continuous where refusing is not; and the aim stays on the target all the
way in, because proportional navigation holds a lead angle to impact, so handing back to the flight
path at the end would swing the view off the target (`ChaseViewTests.ClosingOnTheTargetKeepsTheAimOnIt`).

What it is flying at is resolved **once** a frame and read four times — by the transition, the
closing curve, the pose and the brackets — so the camera and the brackets cannot disagree about
where the same point is. With nothing to fly at, everything falls back to the flight path, which is
what an undesignated bomb is.

**A launcher's altitude is the ground only while the round is still above it.**
`FloorBelowLauncher` keeps the eye out of the hillside a Pantsir is parked on, which is a launch
case; applied for the whole flight it pins the camera at the aircraft's altitude for the whole of a
bomb's fall, hundreds of metres above the thing it is meant to be riding.

**The chase travels onto the round rather than cutting to it, and the look turns from the round
onto what it is flying at.** The eye eases from where the player had it to behind the round; the
look starts **on the round** and is fully on the target when the transition ends, on the same ease
— a lerp of the two as seen from wherever the eye has got to. So the take's one cut is a turn onto
the round, which is what the chase is about, and the transition then brings the target in behind
it until the two are in line, which is the settled pose. Both ends of the turn are taken at the
**same depth** — the round's direction carried out to the range of what it is flying at — because
a round a hundred metres off lerped against a target kilometres away is taken over by the far point
at once, and seven-eighths of the turn is spent in the first fifth of the transition. The far end is
at the target's range rather than the look-ahead for the same reason from the other side: 120 m out
it is a point just past the round, and the view turns onto that instead of onto the target.
`ChaseView.TryBlend` lerps **points** at that depth, which is a lerp of directions that also keeps
the frame translation below exact; an exactly opposed pair lerps to nothing halfway and is refused,
which finishes the transition, rather than normalised into NaN. Every point is rebuilt from this
frame's samples, held as separations from the craft and the round; a point stored in the ecliptic
at the take falls half a kilometre behind per frame.

**The transition's two ends are offsets from the round, never a pair of ecliptic positions.**
`PlatformEcl` is sampled in `SampleWorld` before the round is stepped and `round.PositionEcl` read
after it, so differencing them across the blend carries one whole step of the planet's motion —
715 m on a 24 ms frame against 286 m on a 9 ms one. That difference alternates with the display's
frame pacing, and the camera then reverses its vertical direction **every frame**, ±270 m against
a path that should climb steadily. `Interceptor.OffsetFromPlatform` is the round measured against
the *same* frame's platform sample, which is the pairing that cancels it; `TryBlend` is a lerp of
points, so running it in that translated frame is the same answer with none of the carrier.
`ChaseBlendFrameTests` runs both forms on identical inputs and fails if the differenced form
stops reproducing the fault.

A fault of that shape is found by measuring, not by guessing at a cause: `ChaseCamera.ProbeBlend`
logs what the camera *meant* to do beside what the engine *had*, per frame, through a transition,
under a verbose log.

**The transition runs on an evened-out step, and it is the only thing that may.** KSA's step is a
report rather than a clock — `dtPlayer × achievedFraction × simSpeed` — and `dtPlayer` carries the
display's frame pacing. On a 120 Hz screen at a nominal 60 fps it beats 1-3-1-3, measured in flight
as an alternation between **8.33 ms and 25.0 ms**, exactly one and three vsync intervals. Fed
straight into the blend that is a camera advancing three times as far along its path on alternate
frames. `Sim/SmoothedStep.cs` averages it for the ease and for nothing else — anything integrating
the world must take the step as it comes. Both properties that made simulated time the right input
survive, because it is still the step being averaged: a paused world contributes nothing and a
warped one scales the whole average.

**`ChaseView.TryPose` decides where the chase stands and is not the transition's business.** The
transition lerps towards whatever it says. Changing the pose to improve the transition changes the
shot everyone actually watches, and that is a separate decision.

**A chased round with nothing left to arrive at is let go of, two seconds later.** It can only run
out of flight: a missile whose target a sibling has killed flies on until `MaxFlightSeconds` reaps
it, and riding it all that way is watching a despawn. `Sim/ChaseInterest.cs` counts how long the
round has been closing on nothing — its target gone, or gone past — and `GraceSeconds` keeps the
moment it lost the target, which is usually a burst ahead of it in frame. Then the chase hands the
view back and passes over everything else in the air, the same stand-down a burst gets, because the
siblings have usually lost the same target. The grace runs on **simulated** time, because the camera
is still riding the round: a pause holds it, where wall clock would cut away from a frozen world. A
store the ground stops is exempt — a bomb dropped on nothing ends by arriving, and the arrival is
what the chase is for. The same test decides the take, so a round going nowhere is not taken only to
be handed straight back, and one still turning onto its target is picked up once it closes. An
**expiry** gets no linger either: nothing went off.

**The chase stops short of the arrival and watches it go in.** Riding the round all the way held the
burst from the last pose — a few metres behind it, inside the explosion the linger is there to show.
So once the round is inside `ChaseView.StopShortMetres` of where it lands and within
`ChaseView.WatchSeconds` of getting there — that distance at 500 m/s, so 6.4 s at 0.3 kt and 67 s at
340 kt — the eye is held on the ground where it is and only the look
follows the round in, and the linger holds on the burst from there. **What is left is the straight line
to the landing, gravity included** — never time to go times the speed now, which a bomb thrown upwards
reads as nothing at the top of its climb, letting go of it there for the whole fall. And the time bound
is what rides a bomb whose whole flight is inside the distance, as a low release of a large yield is,
down to its last seconds rather than letting go at release. Six fireball radii with a 60 m floor: every conventional round is
watched from about 60 m, a 300-tonne bomb from a kilometre and a 20-kiloton warhead from four. What it
has left is the soonest of three countdowns — the closing curve's own, the line of sight to the
target, and the fall to the ground under a round the ground stops — because a store's own countdown
is the fall to its aim's height, which a shell fired level at a craft reaches long after it has hit.
Flown on a 5"/54 shell 8 km out: stopped about 90 ms before it landed and held on the burst from 59 m.

**A burst that grows a cloud is handed to an observer instead, by a cut.** What is worth watching
is then the cloud, and a hold wherever the chase happened to be put the eye 336 m straight over a
0.3 kt burst with the column about to rise through it. So at the same moment the view cuts to
`ChaseView.ObserverDistanceMetres` out — `CloudWatch`'s distance, 3.7 km at 0.3 kt — 14° up and
**back along the bearing the chase was looking**, so the cut is the same view from further off
rather than a different one; it climbs until the ground no longer hides the burst or the column.
It never moves after that: the lens frames the bomb and where it lands, tightest on the fireball at
impact, then widens as the column rises (`ChaseView.Frame`), which is how the test films were shot
— fixed cameras kilometres out on long lenses. Moving the eye back to that distance instead reads as a sudden zoom
out. `KSARMORY_SCENARIO_CLOUDS=1 KSARMORY_SCENARIO_CHASE=1` flies a drop this
way and photographs it.

**And it stands off in the round's own lengths.** The stand-off was framed on the 57E6's 3.1 m body,
so a 0.43 m shell chased from 26 m was a speck. `ChaseView.StandOffScale` multiplies all four
distances by `BodyLength` against that — 3.6 m behind the shell — bounded to 0.1–2, so the closest
approach stays clear of the engine's 0.1 m near plane and a pack's long store is not chased from afar.

**Reclaiming it has to switch the setting off, not just release the view once.** The setting is
what asks for it, so a borrower that stands down and leaves the request standing takes the view
straight back on the next frame — one frame of the player's camera, then the mod's again, which
reads as it refusing to let go. A stand-down gives back whichever half the player did not take —
the follow after a mode change, the mode after a vessel switch — and the sight and the chase both
go through `KsaWorld.StandDownMainView` to do it, because a borrower that drops its recording
instead leaves the view in Fixed, which no input can leave.

The camera follows the launcher's own craft while the sight holds it, whatever the player was
following. `FixedController` places the camera at `following.GetPositionEcl() + CameraOffset`
during its own pass, so the offset handed over must be a pure separation: `eye − PlatformEcl`,
both from one sample. Measured from any other craft it carries a frame of that craft's motion
every frame and the sight shivers. Same reason `ChaseCamera` follows the round it rides.

**Only one weapon can own the bearing, and the cannon win the overlap.** The turret lays on the
gun's *ballistic lead* whenever `FireGate.GunsHaveTheEngagement`, and rounds leave along the tube
— so a missile released in that state departs ~18° off a 300 m/s crosser. `FireGate.MissilesMayFire`
holds them. The gate asks where the ring actually points rather than whether the guns are in
range, because a lead solve that fails leaves the ring on the target, which the missiles can use.
Proportional navigation recovers from an off-axis launch well enough that nothing but arithmetic
shows it happened, which is why the condition is a tested function rather than an assumption.

**The class is `WeaponSystem`, not `Battery` and not `DefenceBattery`.** Two reasons, and
only the first is about names colliding: `KSA.Battery` is the game's electrical battery and these
files have `using KSA;`. The second is that a battery is an air-defence *fire unit*, several
launchers under one fire control, which a rail bolted to a booster and a gun on a stack node are
not. `docs/BATTERY-SPLIT.md` has the argument, and the word for a launcher that engages on its own
if a craft ever carries two.

**Consumers take a role, not the system.** `Ksa/WeaponSystemRoles.cs` names what each one actually
needs: rounds in flight, an effect source, an optical head, manual fire, a read-only view. Every
effect — plume, smoke, spin jets, muzzle flash, motor and gun sound — the chase camera, the sight
and the ballistic computer take one and nothing else.

What takes the class either commands it — the frame hook, the roster, the panel, the bridge and the
scenario runners — or reads a member no role carries yet: `Visuals` and `ShellTracers` for
`ShellDrawnAsBody`, `LockCueOverlay` for `Hold`, `StoreReach` for `Steerable`, `TargetLock` for the
designation and the gun lay's reach, and `TravelSweeps`, which writes the turret's travel map.
`BombSightOverlay` stays within `IWeaponSystemView` and could take it. Designating is a command,
which is why `IOpticalHead.Designation` is read-only and `TargetLock` designates through a delegate
it is handed rather than through the system.

## Testing

**The system works end to end in game** — search, lock, slew, salvo, intercept, kill, and the
overlay. `CHECKLIST.md` records what has been confirmed and what has not; update its tick-boxes
and the risk table as items are proved or disproved. It is the list of what is *still* unverified
that matters, not the headline.

That does **not** weaken the rule in [Committing](#committing): a behaviour change is unverified
until it has been flown, whatever the suite says. The two facts sit together — most of the mod is
confirmed working, and each new change still has to earn that separately.

`tests/KSArmory.Tests` flies whole engagements headlessly. Three suites are load-bearing and
should not be weakened without understanding what they buy:

- `GuidanceDiscriminationTests` asserts the crossing-target scenario **misses** with the nav
  constant off. Without it a hit test can pass on a geometry that never needed a lead.
- `ProjectileContractTests` runs the frame and epoch rules against **every** `IProjectile`. Those
  rules belong to the engine, not to a weapon, so a new projectile type inherits the whole trap
  list — a sub-step phase error is 142 m at 29.8 km/s, and nothing else in the suite looks for it.
- `OffsetPhaseTests` varies the step the way a simulation-speed change does. A constant `dt`
  cannot distinguish the right phase from the wrong one, so a suite built on one passes against
  both.

**The tests listed in `tests/KSArmory.Tests/STUDIES.md` are instruments rather than guards, and
`./tools/test.sh` leaves them out.** A study
measures a term of the flight model — the staircase the engine's float-packed terrain leaves, what
the sub-step does to the walk's scatter, where the arrival floor sits — and writes the finding out
for a reader. Its only assertions are that the flight completed, so it catches no regression while
costing 28 s of a 60 s suite. `[Trait("kind", "study")]` is what marks one, `--studies` runs them,
`--all` runs both, and CI has a step of its own so nothing goes unrun before a merge. Same trade
`check-all.sh` makes for the drive sweep.

**Marking one is a claim that nothing in it asserts a behaviour, and the claim is worth checking.**
`ProbeCrossingFloorTests` reads like a study, sweeping slopes and printing a table, and is not: it
bounds the scatter quantitatively and guards a shipped flag
(`IcbmConfig.PredictionStopsOnTheTerrain`) at `Mean(on) < Mean(off) * 0.35`. It stays in the push
loop, and it costs nothing to keep — `DeorbitTests` is the suite's wall-clock floor either way.
`WalkFloorTests` is split down the middle for the same reason: `TwoSeedsAgree` is what says the
three studies under it are trustworthy, so the thing that validates the instruments runs on every
push even though the instruments do not.

**The tag is a label, and nothing can verify it is honest** — which is the one gap in this
arrangement, so it is worth knowing rather than being surprised by. Tagging a test removes it from
every local push, silently: the suite goes green with one fewer test in it and no count anywhere
disagrees. No checker can close it, because a study's `Assert.True(ArrivalFrame.TryAt(...))` and a
guard's `Assert.True(Mean(on) < Mean(off) * 0.35)` are the same call, and what separates them is
what the number means.

So `tools/check-studies.py` does not judge the tag — it makes the set **visible**. The record in
`tests/KSArmory.Tests/STUDIES.md` is committed and checked, so adding a trait puts a line in the
author's own diff, which is where "is this really a study?" can still be asked cheaply. It catches
a swap as well as a count, which is the whole reason it pins names rather than a number. The
failure is bounded at the far end too: `ci.yml` runs the studies in a step of its own, so a
mis-tagged guard is found before a merge rather than never — what is lost is *when*.

## Not done

- **The mod is stepped from more than one hook, because KSA guards one of them.** `Program.OnFrame` wraps
  the whole UI pass — `OnDrawUiViewports` included — in `if (DrawUI)`, and **`DrawUI` is a player
  keybind**: `InputAction.ToggleUi`, F2 by default. `ScreenshotCapture` clears it too. A postfix on
  an uncalled method never runs, so the mod's entire simulation used to stop while the world
  carried on — rounds frozen, fire control halted, and a guided burn handed the whole skipped span
  in one step when the UI came back, measured as **73 seconds at 1x with no timewarp**, worth
  12,710 m/s in a single frame and a shot 3.1 km/s past its own cutoff.

  `KSArmoryMod.StepOnce` runs from **whichever hook reaches it first**, latched by
  `Sim/FrameLatch.cs`. The GUI pass is still the preferred one and that is not arbitrary: stepping
  there is what makes a round's offset and the anchor it is drawn against share an epoch, where the
  frame postfix lands *after* the render and would be drawn on the next frame against a platform
  ~500 m further on. So a frame that drew is stepped in the GUI pass, and a frame that did not is
  stepped before the render by a prefix on `Program.OnFrameCelestials` (`Ksa/PreRenderHook.cs`); the
  frame postfix runs it only where that patch did not apply. **The release must be unconditional** —
  a latch left set stops the mod for the session rather than for a frame, which is what
  `FrameLatchTests` pins.

  **Driving a camera is not drawing, so it goes with the step and not with the panel.** F2 is
  supposed to take the HUD away, and the overlay, the brackets and the sight's painting run from the
  UI pass, so they go with it. (The F-16's HUD is the exception: `Ksa/AlwaysDrawnHook.cs` postfixes `Program.DrawFps`, which KSA
  calls outside the `DrawUI` gate and inside the ImGui frame, because a HUD is the jet's and not the
  game's interface. The sight could be drawn the same way; it is not.) A view the mod has *borrowed* is not in that category: left
  unrestated it freezes at whatever offset it last had — no closing, no transition, no aim — while
  the world it is pointed at carries on, and the player cannot take it back by hand because
  `FixedController` reads no input. So `KSArmoryMod.DriveCameras` runs from `StepOnce` rather than
  from the GUI hook, outside the flight gate so a view is still handed back on the way out, and
  `ChaseCamera` supplies an `IViewPose` as `SightCamera` already did. The same rule sends
  `NuclearClouds.Update` there: a thing in the world, not a duration somebody is watching. **So do
  clicks on the world** — fire at the mouse, shift-click, the site designator and the debug tools —
  through `KSArmoryMod.UpdateWorldClicks`: KSA runs `ImGui.NewFrame` before the `DrawUI` gate, so the
  mouse is read every frame and only the pass that asked about it stops. Their markers stay with the UI.
  **And so does crewing**: `KSArmoryMod.Crew` surveys the craft, crews and follows their systems and carries
  the panel's selection across a split, because a save loaded with the UI hidden otherwise has no weapons.

- **A frame in which this mod's hook never runs is integrated on the next one.** Still true for any
  frame the mod genuinely misses, and the mitigation stands underneath the hook arrangement
  above. `Universe.GetLastSimStep` reports only the most recent step, leaving a skipped one
  unintegrated while the world advanced across it — the whole deficit landing in the drawn offset
  at 29.8 km/s. Measured in flight as a bomb thrown **656 m sideways in one frame** and lost off
  screen. `KsaWorld.ConsumeSimStep` hands `StepGate` the span between step boundaries rather than
  the last step alone, so the gap closes on the next frame. `SkippedFrameTests` fails against the
  step-only form.

- Round bodies survive at long range: measured in flight to **79.5 km with 0.0 m drift**, never
  dropping the subpart link or clamped; past 10 km they are drawn as instances instead (below). They are culled with their launcher once it is under a pixel
  across, which `Ksa/RoundBodyDrawHook.cs` draws past. The gizmo tracers stay on as a fallback
  anyway, and `WeaponSystem.RoundBodiesWork` still turns the whole thing off if a write is
  refused — the engine is under no obligation to keep behaving this way.
- The guns elevate on the same solution as the pods — one turret, one aim. The cannon have a
  firing solution of their own in `AimPointEcl`'s ballistic lead, but no axis of their own to put
  it on, so they cannot engage a different target from the missiles.
- The Pantsir's search volume does not follow its turret, because its profile boresights on local
  "up". `BoresightMode.TurretAxis` exists and nothing registered uses it yet.
- The generated atlas has no normal or occlusion detail — flat palette swatches only, behind a
  normal map of one colour. Faceted lighting is the whole look of the two parts `atlas.py`
  builds, which suits KSA's art style, but it is a floor not a ceiling. The authored atlases are
  baked and carry both.
- A round that is **not** the one being chased still shows a very slight stutter, millimetres of
  shift, most visible at 0.01x where it recurs about every 500 ms. Not measured to a cause. Ruled
  out: the engine coalescing sim steps at low speed — the dump shows a step arriving every frame,
  0.16 ms at 0.01x — and the drives, the array and the chase blend, all of which are frame pacing
  and are handled. The chased round cannot show it, because the camera moves with it.

- A round body placed as a subpart has a floor of a few millimetres at range, and it is the engine's.
  A part's matrix to its vehicle's frame and that frame's to **Ego** are each packed to `float` and
  multiplied there (`PartTreeRenderData.ToPerInstanceData`), so the quantum follows the larger of the
  body's distance from its launcher and the launcher's from the camera — 0.6 mm at 10 km and 9.5 mm
  at 80 km. **A chased round is not immune**: the camera is metres from it, but both terms are the
  shot's length. Flown: a MIRV warhead 4,077 km from its bus, chased from 15 m, shook visibly. So past
  `WeaponSystem.FarBodyMetres`, 10 km, a round is drawn as an instance placed off the camera instead
  (`DrawFarBodies`), which packs only its few metres from the camera.

- Shells collide with terrain only when their profile asks; **every missile does**, and goes off on
  the ground it meets (`Interceptor.Ground`), since a salvo is a dozen rounds and a HARM fired downhill
  otherwise flew through the hill still steering. Not through `HitsTerrain`, which also means a store
  that ends by landing — it keeps a round through a warp abandon and rides the chase camera down.
  `MunitionProfile.HitsTerrain` is set
  for the two bombs, the reentry vehicle, the Zuni and the 5"/54 shell, and nothing else, because it costs a terrain
  sample per round per frame and a CIWS burst is 150 shells in the air. The 5"/54 is on the list
  because both halves of that trade go the other way for it: a few dozen shells in the air at most, each
  alive long enough that one missing would fall through the planet. Its path can only end on the ground, so
  no clock runs and the ground ends a long shot, and the flown lead follows it as long as a shell that fast
  could stay up under the pull at the mount; its two minutes are left for a shell nobody can judge. So a
  20 mm shell still passes through a hill. A reentry vehicle also re-reads the
  ground under every sub-step within 200 m of it, because a frame's first sample is the height of
  ground it has already left — `IcbmConfig.ResampleGroundAtImpact`, 0.30x on the walk, flown.
  Structures are not collided with at all: where a launch
  pad's surface is has no answer in this engine, so a bomb dropped on one bursts at ground level
  beside it.
- The radar can mask against the real skyline, and ships not doing it.
  `SensorProfile.TerrainSamples` is the number of height-map lookups one contact may cost, and it
  defaults to **zero** — the mean sphere alone, with `TerrainMarginMetres` inflating it. The cost
  has never been measured in a frame, and a number that says exactly what it spends is a more
  honest thing to ship off than a switch.

  The order the rejects run in is what makes it affordable at all, and it is the opposite of the
  order they read in: range, cone and the planet's own bulk all reject first, and only what
  survives all three is sampled. `TerrainMask.TryBandBelow` then narrows it again in closed form
  to the part of the line that passes under the body's highest terrain, so a contact well above
  the ground costs nothing whatever the count says. A sphere containing the terrain cannot produce
  a false negative, which is why the cheap test can stand in front of the exact one — **and
  `MaxTerrainHeightApprox` is not such a sphere.** It is the highest of a few thousand sampled
  directions, refined by a local search, so it can only undershoot, and on a body with modifiers it
  is zero until the planet's render data is built. The mask uses `KsaWorld.MaxTerrainHeightMetres`
  instead: the template's exact base-field maximum plus 8 km of modifier headroom. `docs/KSA-TERRAIN.md` has the reading.

  An unreadable height field makes **no claim** rather than reading as flat ground: flat would put
  every sensor's horizon back at the mean sphere, planet-wide, with nothing to announce it.
- Weapon-system settings live **inside the save**, at `saves/<save>/KSArmory/systems.json`. KSA's save
  format cannot be extended (`UniverseData` is a fixed XML-mapped class) and StarMap has no save or
  load hook — but a save is a *directory*, so the file sits beside the `universe.xml` it belongs
  to, under a mod-named folder so several mods can do this without agreeing on filenames.

  That placement is chosen because it makes the awkward cases vanish rather than need code:
  deleting a save deletes its settings, copying copies them, renaming takes them along. A session
  with no save open falls back to `<user dir>/KSArmory/`, and the first save opened adopts it.

  **Settings are written when the game writes its save**, seen through `Ksa/SaveHook.cs`'s postfix on
  `UncompressedSave.Make`, which is every save, overwrite and save-as and knows its name — not continuously.
  Where the hook cannot be installed, `universe.xml`'s timestamp is watched instead. A continuous write is what stops a reload restoring anything: the
  file is always already up to date with the session, so there is nothing older to go back to.
  What is *not* persisted is system *state* — ammo, tracks, rounds in flight all start fresh.

  A ballistic computer's setup rides the same write into `ballistic.json` beside it, keyed on the
  craft's name: its `IcbmConfig` and its target set, **never its flight**, so a computer saved armed,
  burning or coasting comes back disarmed and idle with its targets. Verified in game 2026-10-11: a save-as mid-flight
  wrote two non-default settings and both targets, and a fresh game loading it logged them restored, disarmed.
