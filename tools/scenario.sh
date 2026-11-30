#!/usr/bin/env bash
#
# Flies one scripted scenario with nobody watching, and reports pass or fail.
#
#   ./tools/scenario.sh head-on          # build, deploy, launch, fly it, report
#   ./tools/scenario.sh overhead
#   ./tools/scenario.sh overhead:18000,60,400   # ...the drone crossing 18 km straight up, 60 s out at 400 m/s
#   ./tools/scenario.sh overhead:7500,40,500,20,burn   # ...tumbling at 20 deg/s with its engine lit
#   ./tools/scenario.sh passing
#   ./tools/scenario.sh drop             # a B61 off a climbing rocket, landing against the sight
#   ./tools/scenario.sh drop:1500,30,dumb,8   # ...at 1500 m, 30 deg over, unguided, craft lost 8 s on
#   ./tools/scenario.sh drop:6000,30,guided,,800     # ...then 800x timewarp once it is away
#   ./tools/scenario.sh drop:6000,30,guided,,auto    # ...then KSA's own warp-to-a-time, which it
#                                                    #    refuses a speed change during
#   ./tools/scenario.sh drop:6000,30,guided,,,20@800    # ...sent 800 m north 20 s after the release
#   ./tools/scenario.sh drop:6000,30,guided,,,20@9000   # ...sent somewhere it cannot reach
#   ./tools/scenario.sh drop:6000,30,guided,,,20@clear  # ...designation dropped; it keeps its aim
#   ./tools/scenario.sh gunnery          # a gun against drones crossing past it, every shell scored
#   ./tools/scenario.sh gunnery:6,passing,40,300,4000   # ...6 drones, 12 km out at 300 m/s, 4 km off
#   ./tools/scenario.sh gunnery:3,overhead,30,300,1500,20,burn   # ...tumbling at 20 deg/s, engine lit
#   ./tools/scenario.sh gunnery:3,ground,,,8000          # ...3 shells at the ground 8 km out, short or long
#   KSARMORY_SCENARIO_SAVE="BIG BOOM" ./tools/scenario.sh gunnery:1,craft   # ...a shell at the nearest craft
#   KSARMORY_SCENARIO_SAVE="BIG BOOM" ./tools/scenario.sh gunnery:1,craft,,,10000   # ...set down 10 km out first
#   KSARMORY_SCENARIO_CHASE=1 KSARMORY_SCENARIO_SPEEDS=0.05,0.1,0.25,1 ./tools/scenario.sh gunnery:1,ground,,,12000
#                                        # ...ride the shell's chase, 15 s of wall clock at each world speed
#   KSARMORY_SCENARIO_SYSTEM=Sol KSARMORY_SCENARIO_SITE=Mars,15,-160 ./tools/scenario.sh gunnery:1,ground,,,200000
#                                        # ...from Mars, which only the full system has: a shell in thin air
#   ./tools/scenario.sh mirv             # the ballistic shot, end to end
#   ./tools/scenario.sh mirv:26.485S,68.148W       # ...at somewhere else
#   ./tools/scenario.sh mirv:26.485S,68.148W,2     # ...and pass only under 2 km
#   ./tools/scenario.sh 'mirv:24S,62W;24.04S,62W'  # ...or one bus at two places, scored separately
#   ./tools/scenario.sh 'mirv:24S,62W;track:6x100'  # ...or six more 100 km apart uprange along the track
#                                        #   (across:6x100 lays them square to it), measured from each rocket's pad
#   KSARMORY_SCENARIO_UNCAPPED=1 ./tools/scenario.sh mirv   # ...with no acceleration cap, as a save at
#                                        #   the default flies; otherwise the harness forces 8 g
#   KSARMORY_SCENARIO_SAVE="ICBM E2E RAIL" KSARMORY_SCENARIO_SELECTOTHER=1 ./tools/scenario.sh mirv
#                                        # ...with the rocket's other launcher selected in the panel:
#                                        #   the bus must still be what releases
#     -- QUOTE IT: an unquoted ';' is the shell's own separator, so the second place never arrives
#   ./tools/scenario.sh head-on --keep   # leave the game running afterwards
#   ./tools/scenario.sh head-on --shots  # ...and screenshot on CAPTURE (whole screen, opt-in)
#   ./tools/scenario.sh mirv --no-deploy # fly whatever is already in the mods folder
#   KSARMORY_SCENARIO_SOUND=1 ./tools/scenario.sh drop   # with the game's sound on; every other run is muted
#   KSARMORY_SCENARIO_WINDOW=native ./tools/scenario.sh mirv   # the player's own display mode and size;
#       the default is a 1280x720 window, so a run does not cost the frame rate of a machine in use
#   KSARMORY_SCENARIO_VERBOSE=1 ./tools/scenario.sh head-on   # ...logging at DEBUG, per-part blast sweep included
#
#   KSARMORY_SCENARIO_CLOUDS=1 ./tools/scenario.sh drop:10,0,dumb   # a burst photographed rather
#                                        # than scored: the craft stays on the pad, the camera is
#                                        # pinned on the cloud, and every capture reports what the
#                                        # pass cost and how high the sun was
#   KSARMORY_SCENARIO_CLOUDS=1 KSARMORY_SCENARIO_CHASE=1 ./tools/scenario.sh drop:200,0,guided
#                                        # ...the scoring drop instead, chased, with its cloud drawn
#                                        # and photographed: what a player sees of the burst
#   KSARMORY_SCENARIO_NOSHADER=1 ...     # ...the same run with the pass off, as its control
#   KSARMORY_SCENARIO_TWOCLOUDS=1 ...    # ...and a second burst 1 km away, which is the only way
#                                        # to exercise the pass with more than one cloud standing
#   KSARMORY_SCENARIO_FUSE=1500 KSARMORY_SCENARIO_CHUTE=18 ./tools/scenario.sh drop:6000,0,dumb
#                                        # ...the store air-burst 1500 m up, under an 18 m/s chute
#   KSARMORY_SCENARIO_CLOUDWARP=20 ...   # ...watch the burst at 20x, or 0 to pause on it. The
#                                        #   fall's own warp is given back when the store lands, so
#                                        #   this is the only way the cloud is advanced at anything
#                                        #   but 1x. The capture ages are the world's, so a warped
#                                        #   run photographs the same cloud as a 1x one.
#   KSARMORY_SCENARIO_WATCHELEV=2 ...    # ...stand the watch 2 deg up instead of 14, which puts it
#                                        #   under the weather deck the default pose looks down on
#   KSARMORY_SCENARIO_STILLAT=20 ...     # ...freeze the world when the burst is 20 s old and
#                                        #   photograph it three times: what differs is render noise
#   KSARMORY_SCENARIO_BLACKOUT=20 ./tools/scenario.sh head-on   # a 20 kt burst halfway to the
#                                        #   target once the set holds it, and what it still holds
#   KSARMORY_SCENARIO_NOBLACKOUT=1 ...   # ...the same burst with the effect off, as its control
#   KSARMORY_SCENARIO_TWOCLOUDS=100 ...  # ...that second burst at 100x the store's yield, which is
#                                        # how anything but the B61's 0.3 kt gets looked at
#
# The gap this closes is not headless rendering -- KSA ships Windows-only natives and threads its
# simulation through a Vulkan renderer, so there is no headless to have. It is that verifying a
# behaviour change otherwise needs a person to click things. The game still draws to a window;
# nobody has to look at it.
#
# The mod reads the scenario from a one-line file beside its log, drives it, and writes SCENARIO
# lines. This waits for the verdict, screenshots whenever the mod says CAPTURE, and exits non-zero
# on FAIL or TIMEOUT so it can sit in a script.
#
# What it cannot judge is appearance. That is what the screenshots are for: they arrive without
# anyone sitting through the flight, and a person -- or a model -- looks at them afterwards.
#
# mirv: what it needs of you, and what it does for you
#
# You have to supply the rocket: a save holding a craft carrying a MIRV bus on the ground, with a
# launch solution available, named by KSARMORY_SCENARIO_SAVE (tools/make-rocket.py builds one).
# Point settings.toml's startVehicle at the craft, or name it here:
#
#   KSARMORY_SCENARIO_CRAFT="Peacekeeper" ./tools/scenario.sh mirv
#   KSARMORY_SCENARIO_HOLDKEYS=1 ./tools/scenario.sh mirv   # ...with the UI holding the keyboard throughout,
#                                     as KSA's update notice does to every launch once a newer build is out
#
# Everything after that is done for you: it finds whichever craft in the scene has a ballistic
# computer and its wheels on the ground, designates the aim point, arms, asks the world
# for timewarp once, and follows the flight -- cutoff, separation, the trim, every release with
# how far off the salvo's line its tube was, and every impact with its miss. The verdict is the
# worst warhead of the group against a bar you can move from the request line.
#
set -euo pipefail

# Nothing here reads stdin, and the Windows tools it runs would swallow a caller's heredoc.
exec </dev/null

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
    sed -n '2,40p' "${BASH_SOURCE[0]}" | sed 's/^# \?//'
    exit 0
fi

SCENARIO="${1:-head-on}"
KEEP=0
SHOTS_ON=0

# Whether to build and install the tree before flying it.
#
# On by default, because a scenario run from a checkout should fly that checkout. Off is for a
# batch that pre-built every arm before it started: what flies is then pinned to a binary rather
# than to a working tree, so nothing anyone does to the tree overnight can reach the shot in
# flight. tools/shot-batch.sh is the caller that wants it.
DEPLOY=1

# Which variant each rocket in the world flies, so two arms are compared inside one run rather than
# across a night of them: the same baseline read 14.49 km and 5.43 km on identical code three hours
# apart. See Sim/ShotArms.cs.
ARMS=""
ARM_PHASE=0

ARGS=("${@:2}")
i=0
while (( i < ${#ARGS[@]} )); do
    case "${ARGS[$i]}" in
        --keep)      KEEP=1 ;;
        --shots)     SHOTS_ON=1 ;;
        --no-deploy) DEPLOY=0 ;;
        --arms)      ARMS="${ARGS[$((i + 1))]:-}"; i=$(( i + 1 )) ;;
        --arm-phase) ARM_PHASE="${ARGS[$((i + 1))]:-0}"; i=$(( i + 1 )) ;;
    esac
    # Assignment, never (( i++ )): that yields the value BEFORE the increment, so the first pass
    # evaluates to 0, exits 1, and set -e kills the script with nothing on stdout to say why.
    i=$(( i + 1 ))
done

# The craft to boot into. It must carry a launcher, or the runner waits forever for a battery to
# crew: the default startVehicle is a plain Rocket and nothing crews on it.
#
# settings.toml's startVehicle; a save is loaded by the mod's own ScenarioRunner, through
# scenario.txt below. Install the craft with tools/install-testcraft.sh.
CRAFT="${KSARMORY_SCENARIO_CRAFT:-}"

# How long to wait for a verdict, and the scenario's own budget. A ballistic shot is seven minutes
# of simulated flight and the timewarp it asks for can be refused, so its budget has to cover the
# whole thing. A round may also slow the world below 1x through MunitionProfile.PreferredStepSeconds,
# so seven minutes of flight can be eight or more of wall clock, on top of the ascent.
DEADLINE_SECONDS=300

case "${SCENARIO%%:*}" in
    head-on|overhead|passing)
        # A save game, because these need a launcher on the ground and a scene to spawn a drone
        # into, and the boot craft alone is neither.
        SAVE="${KSARMORY_SCENARIO_SAVE:-rocket missile}"
        SYSTEM="${KSARMORY_SCENARIO_SYSTEM:-}"
        ;;
    drop)
        # A rocket standing on the ground with the rack on its side. The scenario flies it up, so
        # nothing about the save has to be in the air already.
        SAVE="${KSARMORY_SCENARIO_SAVE:-B61-13}"
        SYSTEM="${KSARMORY_SCENARIO_SYSTEM:-}"
        DEADLINE_SECONDS=420
        ;;
    gunnery)
        # A save with a gun standing on the ground; the drones are spawned into it one at a time.
        # The mod's own budget is sized from the request, so this only has to outlast it.
        SAVE="${KSARMORY_SCENARIO_SAVE:-5inch_gun}"
        SYSTEM="${KSARMORY_SCENARIO_SYSTEM:-}"
        # Must outlast GunneryScenario.BudgetSeconds, which is sized from the request:
        # 90 + drones * (GapSeconds + ShellFlightSeconds) for a ground or craft shot, so four
        # drones ask for 1902 s on their own (GunneryScenario.cs:48). A site adds
        # SiteBudgetSeconds and a chase adds more, and the mod's clock starts after the save
        # loads while this one starts before boot. 1800 cut healthy runs short and reported them
        # as an unclicked dialog.
        DEADLINE_SECONDS=2400
        ;;
    mirv)
        # No save by default: the rocket is the operator's, wherever they keep it, and a scenario
        # that insists on one particular save is one that only works on one machine.
        SAVE="${KSARMORY_SCENARIO_SAVE:-}"
        DEADLINE_SECONDS=3000

        # Earth and Moon, because a ballistic shot at Earth needs Earth and nothing else. KSA loads
        # lastSystemId, which defaults to the 25-body "Sol", and every celestial in it is work the
        # engine does per frame and work this mod does per ground lookup. Patched conics, so
        # dropping the outer planets cannot change an Earth trajectory. docs/MIRV-NEXT.md 8ac.
        # Set KSARMORY_SCENARIO_SYSTEM to something else to override it.
        SYSTEM="${KSARMORY_SCENARIO_SYSTEM:-SolLite}"
        ;;
    *)
        echo "usage: $0 {head-on|overhead|passing[:<m>[,<s>[,<m/s>[,<deg/s>[,burn]]]]]|drop[:<m>[,<deg>[,guided|dumb[,<s>[,<warp>|auto[,<s>@<m>|<s>@clear]]]]]]|gunnery[:<drones>[,passing|overhead|head-on|ground|craft[,<s>[,<m/s>[,<m>[,<deg/s spin>[,burn]]]]]]]|mirv[:<lat>,<lon>[,<km>][;<lat>,<lon>...]]}" \
             "[--keep] [--shots] [--no-deploy]" >&2
        exit 2
        ;;
esac

USER_DIR="$("$REPO_ROOT/tools/ksa-user-dir.sh")"
LOG="$USER_DIR/Logs/KSArmory.log"
SHOTS="$REPO_ROOT/screenshots"

# Consumed by the mod as it reads it, so a later launch cannot silently re-run this.
mkdir -p "$USER_DIR/Logs"
# Four lines, always, even when empty. The arm spec gets one of its own because it separates arms
# with the same "|" that separates the request from the save, and the options line is last because a
# line that is only sometimes written cannot be addressed by position.
#
# A file rather than the environment: the game is a Windows process launched from WSL and the
# environment does not survive that.
{
    printf '%s|%s\n' "$SCENARIO" "$SAVE"
    printf '%s\n%s\n' "$ARMS" "$ARM_PHASE"
    printf '%s %s %s %s %s %s %s %s %s %s %s %s %s %s %s %s %s %s %s\n' "${KSARMORY_SCENARIO_KEEPSTAGES:+keepstages}" "${KSARMORY_SCENARIO_TRACE:+trace}" \
        "${KSARMORY_SCENARIO_VERBOSE:+verbose}" "${KSARMORY_SCENARIO_CHASE:+chase}" "${KSARMORY_SCENARIO_CLOUDS:+clouds}" "${KSARMORY_SCENARIO_NOSHADER:+noshader}" "${KSARMORY_SCENARIO_TWOCLOUDS:+twoclouds=$KSARMORY_SCENARIO_TWOCLOUDS}" "${KSARMORY_SCENARIO_CLOUDWARP:+cloudwarp=$KSARMORY_SCENARIO_CLOUDWARP}" "${KSARMORY_SCENARIO_WATCHELEV:+watchelev=$KSARMORY_SCENARIO_WATCHELEV}" "${KSARMORY_SCENARIO_STILLAT:+stillat=$KSARMORY_SCENARIO_STILLAT}" "${KSARMORY_SCENARIO_BLACKOUT:+blackout=$KSARMORY_SCENARIO_BLACKOUT}" "${KSARMORY_SCENARIO_NOBLACKOUT:+noblackout}" \
        "${KSARMORY_SCENARIO_SPEEDS:+speeds=$KSARMORY_SCENARIO_SPEEDS}" \
        "${KSARMORY_SCENARIO_SITE:+site=$KSARMORY_SCENARIO_SITE}" \
        "${KSARMORY_SCENARIO_FUSE:+fuse=$KSARMORY_SCENARIO_FUSE}" "${KSARMORY_SCENARIO_CHUTE:+chute=$KSARMORY_SCENARIO_CHUTE}" \
        "${KSARMORY_SCENARIO_SELECTOTHER:+selectother}" "${KSARMORY_SCENARIO_HOLDKEYS:+holdkeys}" \
        "${KSARMORY_SCENARIO_UNCAPPED:+uncapped}"
} > "$USER_DIR/Logs/scenario.txt"

# KSA shows a configuration dialog at startup and waits for START KSA to be clicked, which is
# exactly the human this exists to remove. The dialog is the "Always Show" checkbox, persisted as
# selectSystemOnStart, and with it off the game boots straight into settings.toml's startVehicle.
# Restored on exit: it is the player's setting, not the harness's.
SETTINGS="$USER_DIR/settings.toml"
# The player's own lines, in a file a later run takes over while an earlier --keep run's restore waits:
# captured afresh they would be that run's harness values.
SETTINGS_WAS="$USER_DIR/Logs/scenario-settings-was.txt"
SETTINGS_OWNER="$USER_DIR/Logs/scenario-settings-owner.txt"
RUN_ID="$$-$(date +%s%N)"
if [[ -f "$SETTINGS" ]]; then
    if [[ ! -s "$SETTINGS_WAS" ]]; then
        grep -E '^(selectSystemOnStart|startVehicle|lastSystemId|mode|width|height|posX|posY|masterVolume) = ' \
            "$SETTINGS" > "$SETTINGS_WAS" || true
    fi
    echo "$RUN_ID" > "$SETTINGS_OWNER"

    sed -i 's/^selectSystemOnStart = true/selectSystemOnStart = false/' "$SETTINGS"

    # Skipping the dialog does not choose a system: the game loads lastSystemId, set from SYSTEM
    # above and restored on exit with everything else here.
    if [[ -n "${SYSTEM:-}" ]]; then
        sed -i "s|^lastSystemId = \".*\"|lastSystemId = \"$SYSTEM\"|" "$SETTINGS"
    fi

    [[ -n "$CRAFT" ]] && sed -i "s|^startVehicle = \".*\"|startVehicle = \"$CRAFT\"|" "$SETTINGS"

    WINDOW="${KSARMORY_SCENARIO_WINDOW:-1280x720}"
    if [[ "$WINDOW" =~ ^([0-9]+)x([0-9]+)$ ]]; then
        sed -i -e 's/^mode = ".*"/mode = "Windowed"/' \
               -e "s/^width = .*/width = ${BASH_REMATCH[1]}/" -e "s/^height = .*/height = ${BASH_REMATCH[2]}/" \
               -e 's/^posX = .*/posX = 40/' -e 's/^posY = .*/posY = 40/' "$SETTINGS"
    fi

    # Silent unless the run is about a sound; the player's volume comes back with the rest.
    [[ "${KSARMORY_SCENARIO_SOUND:-0}" == 1 ]] || sed -i 's/^masterVolume = .*/masterVolume = 0/' "$SETTINGS"
fi

# Any instance still up is one an earlier run left behind -- this launches its own either way, and
# a running game holds the mod's DLL, so leaving it alone means every interrupted run poisons the
# next one with a lock error rather than a verdict.
if tasklist.exe 2>/dev/null | grep -q StarMap; then
    echo "== closing a game left running"
    taskkill.exe /IM StarMap.exe /F >/dev/null 2>&1 || true
    sleep 2
fi

if (( DEPLOY )); then
    echo "== deploying"

    # Retried, because the process check above is not sufficient on its own. A game killed at the
    # end of the previous run leaves tasklist within a moment and holds the mod's DLL for a little
    # longer, so the guard sees nothing to close and the copy lands on a file Windows has not let go
    # of yet.
    for attempt in 1 2 3 4 5; do
        if "$REPO_ROOT/tools/deploy.sh" >/dev/null 2>&1; then
            break
        fi

        if (( attempt == 5 )); then
            echo "   the mods folder stayed locked; deploying once more for the error" >&2
            "$REPO_ROOT/tools/deploy.sh" >/dev/null
            break
        fi

        echo "   mods folder still locked, waiting (attempt $attempt)"
        taskkill.exe /IM StarMap.exe /F >/dev/null 2>&1 || true
        sleep 2
    done
else
    echo "== flying what is already installed"

    # The runner only starts on a developer's install (Build.Developer), and an install copied in by
    # hand -- shot-batch.sh's arms -- need not be marked as one.
    INSTALLED="${KSA_MODS_DIR:-$USER_DIR/mods}/KSArmory"
    [[ -d "$INSTALLED" ]] && : > "$INSTALLED/developer"
fi

echo "== launching, scenario '$SCENARIO', save '$SAVE'${CRAFT:+, craft '$CRAFT'}"
# The truncation below is what lets the poll loop read the log from its start, but KSArmory.prev.log
# cannot be the safety net for it: the game copies this file over prev on startup, so truncating
# first means the previous run is overwritten with nothing. Keep our own copy.
RUNS_DIR="$REPO_ROOT/runs"
mkdir -p "$RUNS_DIR" 2>/dev/null || true
if [[ -s "$LOG" ]]; then cp -f "$LOG" "$RUNS_DIR/previous-KSArmory.log" 2>/dev/null || true; fi
# stderr first: a redirect that fails is reported before a later 2>/dev/null applies, so on a
# fresh install with no Logs folder yet this printed an error it was written to swallow.
: 2>/dev/null > "$LOG" || true
"$REPO_ROOT/tools/run.sh" --no-build >/dev/null 2>&1 &
LAUNCHER=$!

# Only the newest run restores: an older --keep run's waiting restore otherwise lands on the
# settings a newer launch has just written.
restore_settings() {
    sleep 1
    [[ "$(cat "$SETTINGS_OWNER" 2>/dev/null)" == "$RUN_ID" && -s "$SETTINGS_WAS" ]] || return 0
    local line
    while IFS= read -r line; do
        sed -i "s|^${line%% = *} = .*|$line|" "$SETTINGS"
    done < "$SETTINGS_WAS"
    rm -f "$SETTINGS_WAS" "$SETTINGS_OWNER"
    return 0
}

cleanup() {
    if (( ! KEEP )); then
        cmd.exe /c "taskkill /IM StarMap.exe /F" >/dev/null 2>&1 || true
    fi
    kill "$LAUNCHER" 2>/dev/null || true


    # The game rewrites settings.toml on exit, so this has to run after it is gone -- and under --keep
    # it is not gone yet, so a restore made now would be overwritten when it closes.
    if [[ -f "$SETTINGS" ]]; then
        if (( KEEP )); then
            # A string test, not grep -q: under pipefail tasklist's SIGPIPE reads as "not running".
            ( while [[ "$(tasklist.exe 2>/dev/null)" == *StarMap.exe* ]]; do sleep 5; done
              restore_settings ) >/dev/null 2>&1 &
            disown
        else
            restore_settings
        fi
    fi

    # ScenarioRunner.Requested() deletes this as it reads it, but only if a game got far enough to
    # read it. A launch that died earlier would otherwise leave it for the operator's next ordinary
    # run.sh, which would then fly the scenario unasked.
    rm -f "$USER_DIR/Logs/scenario.txt" 2>/dev/null || true
}
trap cleanup EXIT

# StarMap shows a configuration dialog before the game starts, so the wall-clock budget has to
# cover a human-free start plus the flight itself.
DEADLINE=$(( SECONDS + DEADLINE_SECONDS ))
VERDICT=""
PRINTED=0
# A game that exits writes no verdict, so the wait would run to the deadline. Asked every ~10 s,
# and only once the game has been seen running, so a slow start is not read as an exit. A tasklist
# call that fails answers nothing at all, which reads exactly like no game: it is not counted, and
# it takes three answers in a row that list processes without StarMap to call the game gone.
GAME_SEEN=0
GAME_GONE=0
NEXT_GAME_CHECK=$SECONDS
# A game that never appears in any listing -- a bad deploy, a missing shader, a Vulkan failure --
# leaves GAME_SEEN at 0 forever, and the exit branch below needs it set, so nothing would end the
# wait before the flight deadline. Give the start its own short deadline.
STARTUP_GRACE=$(( SECONDS + 150 ))

while (( SECONDS < DEADLINE )); do
    [[ -f "$LOG" ]] || { sleep 2; continue; }

    # Counted rather than matched against everything seen, which is quadratic on a long log and can
    # hide a verdict inside a longer line. A shorter log is a restart or a truncation, read from its start.
    COUNT=$(grep -cF SCENARIO "$LOG" 2>/dev/null || true)
    (( ${COUNT:-0} < PRINTED )) && PRINTED=0
    mapfile -t FRESH < <(grep -F SCENARIO "$LOG" 2>/dev/null | tail -n +$(( PRINTED + 1 )))
    PRINTED=$(( PRINTED + ${#FRESH[@]} ))

    for line in "${FRESH[@]}"; do
        echo "   ${line#*SCENARIO }"

        case "$line" in
            *CAPTURE*)
                # Off unless asked for. screenshot.sh grabs the whole primary screen, not the game
                # window, so an unattended run photographs whatever happens to be in front.
                # Verifying by eye is the operator's job; this harness is for the things a log
                # can answer.
                if (( SHOTS_ON )); then
                    sleep 1
                    # Say what actually happened: screenshot.sh exits non-zero when the game is not
                    # the foreground window, which is the normal case on an unattended box, and
                    # announcing a file that was never written is worse than announcing nothing.
                    if SHOT_OUT=$("$REPO_ROOT/tools/screenshot.sh" 2>&1); then
                        echo "   -> ${SHOT_OUT##*$'\n'}"
                    else
                        echo "   -> no screenshot: ${SHOT_OUT##*$'\n'}" >&2
                    fi
                fi
                ;;
            *PASS*)    VERDICT=PASS ;;
            *FAIL*)    VERDICT=FAIL ;;
            *TIMEOUT*) VERDICT=TIMEOUT ;;
        esac
    done

    [[ -n "$VERDICT" ]] && break

    # KSArmoryMod.Fault() disables the mod after FaultLimit exceptions and lets go of the game.
    # StepOnce then returns before StepSimulation, so ScenarioRunner.Update is never called again
    # and no further SCENARIO line can ever arrive -- while the game stays in tasklist, so the exit
    # branch never fires either. Without this the run burns its whole deadline and is reported as an
    # unclicked configuration dialog.
    if grep -qF 'air defence disabled for this session' "$LOG" 2>/dev/null; then
        VERDICT=FAULTED
        break
    fi

    if (( SECONDS >= NEXT_GAME_CHECK )); then
        NEXT_GAME_CHECK=$(( SECONDS + 10 ))
        TASKS=$(tasklist.exe 2>/dev/null || true)
        if grep -q StarMap <<<"$TASKS"; then
            GAME_SEEN=1
            GAME_GONE=0
        elif (( GAME_SEEN )) && grep -qi '\.exe' <<<"$TASKS"; then
            GAME_GONE=$(( GAME_GONE + 1 ))
            (( GAME_GONE >= 3 )) && { VERDICT=EXITED; break; }
        fi

        # Never came up at all: end the wait here rather than at the flight deadline, which for
        # mirv is fifty minutes away.
        if (( ! GAME_SEEN )) && (( SECONDS >= STARTUP_GRACE )); then
            break
        fi
    fi
    sleep 2
done

# What a drop's verdict cannot say: whether the view behaved while it rode the store down.
if [[ "${SCENARIO%%:*}" == "drop" ]]; then
    echo "   chase: $(grep -c 'eye swung' "$LOG" || true) eye swing warning(s);" \
         "$(grep -oE 'chase: (taking|holding on the burst|released)[^,]*' "$LOG" | tr '\n' ';')"
fi

# Everything the operator would otherwise get by hand, on a second run, from a log the next launch
# has already truncated. SKILL.md section 3 prescribes these same two greps.
bundle() {
    local dir stamp
    stamp=$(date +%Y%m%d-%H%M%S)
    dir="$RUNS_DIR/$stamp-${SCENARIO%%:*}"
    mkdir -p "$dir" 2>/dev/null || return 0
    cp -f "$LOG" "$dir/KSArmory.log" 2>/dev/null || true
    local engine
    # shellcheck disable=SC2012  # KSA's own filenames are timestamps; ls -t is the simplest sort
    engine=$(ls -t "$USER_DIR"/Logs/KittenSpaceAgency.*.log 2>/dev/null | head -1)
    [[ -n "$engine" ]] && cp -f "$engine" "$dir/engine.log" 2>/dev/null || true
    {
        echo "scenario: $SCENARIO"
        echo "verdict:  ${VERDICT:-none}"
        echo "save:     $SAVE"
        echo "elapsed:  $(( SECONDS ))s of ${DEADLINE_SECONDS}s"
        env | grep '^KSARMORY_SCENARIO_' | sort || true
    } > "$dir/run.txt" 2>/dev/null || true
    echo "  evidence: $dir" >&2

    local errs
    errs=$(grep -E 'ERROR|Exception' "$LOG" 2>/dev/null | tail -8 || true)
    [[ -n "$errs" ]] && { echo "  the mod's last errors:" >&2; sed 's/^/    /' <<< "$errs" >&2; }
    [[ -n "$engine" ]] && {
        errs=$(grep -iE 'exception|Update task failed' "$engine" 2>/dev/null | tail -5 || true)
        [[ -n "$errs" ]] && { echo "  the engine's:" >&2; sed 's/^/    /' <<< "$errs" >&2; }
    }
    return 0
}

echo
case "$VERDICT" in
    PASS) echo "scenario '$SCENARIO': PASS" ;;
    FAULTED)
          echo "scenario '$SCENARIO': FAIL -- the mod took too many exceptions and disabled itself" >&2
          echo "  the game is still running but the scenario runner is dead; nothing more will be logged" >&2
          bundle
          exit 1 ;;
    EXITED) echo "scenario '$SCENARIO': FAIL -- the game exited before a verdict" >&2
          bundle
          exit 1 ;;
    "")   echo "scenario '$SCENARIO': no verdict within $(( DEADLINE_SECONDS / 60 )) minutes" >&2
          if (( ! GAME_SEEN )); then
              echo "  no game ever appeared in tasklist -- it failed to start; check the deploy and runs/" >&2
          else
              echo "  the game may still be on StarMap's configuration dialog -- it needs START KSA clicked" >&2
          fi
          bundle
          exit 1 ;;
    *)    echo "scenario '$SCENARIO': $VERDICT" >&2; bundle; exit 1 ;;
esac

# An `if` rather than `&&`: this is the last statement, so with --shots off a false `&&` would
# make the whole script exit 1 on a PASS and there would be nothing to script against.
if (( SHOTS_ON )); then
    ls -t "$SHOTS"/*.png 2>/dev/null | head -3 | sed 's|.*/|  shot: |' || true
fi
