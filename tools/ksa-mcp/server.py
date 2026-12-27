#!/usr/bin/env python3
"""An MCP server that lets an agent drive a running KSA through the mod's bridge.

The mod reads commands from <KSA user dir>/Logs/bridge/in and answers in .../out (Ksa/Bridge.cs):
files, because the mod reaches the network only when a player clicks Send. This turns that folder
into tools -- pause, step, burst, camera, capture, reload the shaders -- and hands pictures back
inline, so a capture arrives in the conversation the way Blender's MCP returns a render.

Stdlib only: MCP is JSON-RPC over stdin and stdout, one message a line.

    python3 tools/ksa-mcp/server.py                          # serve MCP on stdio
    python3 tools/ksa-mcp/server.py cli status               # one tool from a shell
    python3 tools/ksa-mcp/server.py cli capture '{"label":"a","frames":4}'

docs/VISUAL-TESTING.md is why, and what each tool is for.
"""

from __future__ import annotations

import base64
import hashlib
import json
import os
import shutil
import signal
import subprocess
import sys
import time
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "vis"))

import vis  # noqa: E402

_user_dir: Path | None = None


def user_dir() -> Path:
    global _user_dir
    if _user_dir is None:
        out = subprocess.run([str(REPO / "tools" / "ksa-user-dir.sh")], capture_output=True, text=True)
        _user_dir = Path(out.stdout.strip())
    return _user_dir


def bridge() -> Path:
    return user_dir() / "Logs" / "bridge"


def game_running() -> bool:
    try:
        out = subprocess.run(["tasklist.exe"], capture_output=True, text=True, timeout=15).stdout.lower()
    except (OSError, subprocess.TimeoutExpired):
        return False
    return "starmap.exe" in out or "kittenspaceagency" in out


class Refused(Exception):
    pass


def wsl(path: str) -> str:
    """A path the mod wrote, from Windows, as this side reads it."""
    if len(path) > 2 and path[1] == ":" and path[2] in "\\/":
        return f"/mnt/{path[0].lower()}/" + path[3:].replace("\\", "/")
    return path


def send(cmd: str, timeout: float = 30.0, **args) -> dict:
    """One command to the mod, and its reply. Raises Refused with the mod's own reason."""
    inbox, outbox = bridge() / "in", bridge() / "out"
    inbox.mkdir(parents=True, exist_ok=True)
    ident = f"{time.time_ns()}"
    body = {"id": ident, "cmd": cmd, **{k: v for k, v in args.items() if v is not None}}

    part = inbox / f"{ident}.json.part"
    part.write_text(json.dumps(body))
    part.rename(inbox / f"{ident}.json")

    reply_path = outbox / f"{ident}.json"
    deadline = time.time() + timeout
    while time.time() < deadline:
        if reply_path.exists():
            try:
                reply = json.loads(reply_path.read_text())
            except json.JSONDecodeError:
                time.sleep(0.05)
                continue
            reply_path.unlink(missing_ok=True)
            if not reply.get("ok"):
                raise Refused(reply.get("error") or "refused")
            return reply.get("data") or {}
        time.sleep(0.05)

    (inbox / f"{ident}.json").unlink(missing_ok=True)
    raise Refused(f"no reply to '{cmd}' in {timeout:.0f} s -- is the game running with this build?")


STATE = Path(__file__).resolve().parent / ".launched"


def launch(save: str | None = None) -> str:
    """Starts the game if none is running. Never a second one, and never over the player's."""
    if game_running():
        note = "a game is already running; using it"
    else:
        log = open(Path(__file__).resolve().parent / "launch.log", "w")
        proc = subprocess.Popen([str(REPO / "tools" / "run.sh")], cwd=REPO, stdout=log,
                                stderr=subprocess.STDOUT, start_new_session=True)
        # The pid alone is not enough to identify this game later: pids are recycled, and killing a
        # recycled one would signal an unrelated process group. Record when we started it.
        STATE.write_text(json.dumps({"pid": proc.pid, "started": time.time()}))
        note = "launched"

    # 120 s, not 300: run.sh does not touch settings.toml, so if the loader is showing its
    # configuration dialog nothing will ever answer and a five-minute wait only delays saying so.
    deadline = time.time() + 120
    while True:
        try:
            send("status", timeout=5)
            break
        except Refused:
            if time.time() > deadline:
                raise Refused("the game never answered on the bridge in 120 s. It may be waiting on "
                              "the loader's configuration dialog (scenario.sh clears "
                              "selectSystemOnStart for this reason), or it may have failed to "
                              f"start.\n{_tail(Path(__file__).resolve().parent / 'launch.log')}"
                              f"\n{_tail(user_dir() / 'Logs' / 'KSArmory.log')}")
            time.sleep(2)

    if save:
        data = send("load", timeout=90, save=save)
        note += f"; loaded '{save}', flying {data.get('craft')}"
    return note


def _tail(path: Path, lines: int = 20) -> str:
    try:
        tail = path.read_text(errors="replace").splitlines()[-lines:]
    except OSError:
        return f"({path.name}: not readable)"
    return f"--- {path.name}, last {len(tail)} line(s) ---\n" + "\n".join(tail)


def quit_game() -> str:
    """Closes a game this server launched, and refuses any other: that one is somebody's session."""
    if not STATE.exists():
        raise Refused("this server did not launch the running game; it is the player's to close")

    # run.sh ends in a pipeline, so its process group holds the interop relay and the log filter --
    # not StarMap.exe, which Windows owns. SIGTERM here left the game running while this function
    # reported "closed" and forgot the state, so the next call refused a game it had started.
    # taskkill is what scenario.sh uses for the same reason.
    try:
        state = json.loads(STATE.read_text())
        pid = int(state["pid"])
    except (ValueError, KeyError, TypeError):
        pid = int(STATE.read_text().strip())   # a state file from before this was recorded as JSON

    try:
        os.killpg(pid, signal.SIGTERM)
    except (ProcessLookupError, PermissionError, OSError):
        pass
    subprocess.run(["taskkill.exe", "/IM", "StarMap.exe", "/F"],
                   capture_output=True, text=True, timeout=30)

    deadline = time.time() + 30
    while game_running():
        if time.time() > deadline:
            # Leave STATE in place: the game is still ours and still open, so a retry must be
            # allowed to try again rather than be refused as the player's.
            raise Refused("asked the game to close and it is still in tasklist after 30 s")
        time.sleep(1)

    STATE.unlink(missing_ok=True)
    return "closed"


def capture(label: str = "shot", frames: int = 1, every_s: float | None = None,
            every_frames: int | None = None, variants: list[dict] | None = None,
            crop: bool = True, width: int = 960, ui: bool = False) -> list[dict]:
    """Pictures and what they show. Variants are taken in the same paused instant as the base, so a
    diff between them is the change and nothing else."""
    content: list[dict] = []

    if variants:
        was_paused = send("status").get("paused")
        send("pause")
        try:
            base = send("capture", timeout=60, label=f"{label}-base", frames=1)["frames"][0]
            shots = [("base", base)]
            for k, variant in enumerate(variants):
                old = {name: send("get", name=name)[name] for name in variant}
                for name, value in variant.items():
                    send("set", name=name, value=value)
                try:
                    shot = send("capture", timeout=60, label=f"{label}-v{k}", frames=1)["frames"][0]
                finally:
                    for name, value in old.items():
                        send("set", name=name, value=_typed(value))
                shots.append((json.dumps(variant), shot))
        finally:
            if not was_paused:
                send("resume")

        base_img = vis.load(wsl(base["file"]))
        for name, shot in shots:
            img = vis.load(wsl(shot["file"]))
            content.append(_text(f"{name}: {shot['file']}\n{_brief(shot)}"))
            content.append(_image(vis.crop(img, shot) if crop else img, width))
            if name != "base":
                d, stats = vis.diff(base_img, img)
                content.append(_text(f"diff against base: {stats}"))
                content.append(_image(vis.crop(d, shot) if crop else d, width))
        return content

    data = send("capture", timeout=60 + frames * 10, label=label, frames=frames,
                every_s=every_s, every_frames=every_frames, ui=ui)
    shots = data["frames"]
    imgs = [vis.load(wsl(s["file"])) for s in shots]

    if frames == 1:
        content.append(_text(f"{shots[0]['file']}\n{_brief(shots[0])}"))
        content.append(_image(vis.crop(imgs[0], shots[0]) if crop else imgs[0], width))
        return content

    folder = Path(wsl(data["folder"]))
    labels = [f"{s.get('burst_age_s', '?')} s" for s in shots]
    show = [vis.crop(i, s) if crop else i for i, s in zip(imgs, shots)]
    sheet_path = folder / "sheet.jpg"
    vis.sheet(show, labels, cols=min(4, len(show))).save(sheet_path, quality=88)
    gif_path = vis.gif(show, folder / "series.gif")
    t, stats = vis.temporal(imgs)
    t.save(folder / "temporal.png")

    content.append(_text(f"{frames} frames in {folder}\nsheet {sheet_path}\nanimation {gif_path}\n"
                         f"temporal {stats} -- with the world paused, bright is renderer noise\n"
                         + "\n".join(_brief(s) for s in shots)))
    content.append(_image(vis.load(sheet_path), 1280))
    content.append(_image(vis.crop(t, shots[0]) if crop else t, width))
    return content


def _typed(text):
    if isinstance(text, str):
        low = text.lower()
        if low in ("true", "false"):
            return low == "true"
        try:
            return float(text)
        except ValueError:
            return text
    return text


def _brief(shot: dict) -> str:
    keys = ("label", "burst_age_s", "kt", "camera_range_m", "camera_elevation_deg", "sun_elevation_deg",
            "whiteout", "glare", "paused", "speed", "shader_pass")
    return ", ".join(f"{k}={shot[k]}" for k in keys if k in shot)


def _text(text: str) -> dict:
    return {"type": "text", "text": text}


def _image(img, width: int) -> dict:
    return {"type": "image", "data": vis.jpeg_b64(img, width), "mimeType": "image/jpeg"}


def player_captures(name: str | None = None, crop: bool = False, width: int = 960) -> list[dict]:
    """What the player saved with Capture for Claude: the note, the frames as a sheet, and the
    temporal map of them, which is where flicker shows."""
    out = bridge() / "out"
    folders = sorted((p for p in out.glob("player-*") if p.is_dir()), reverse=True)
    if not folders:
        raise Refused("no player captures yet -- the button is in the KSArmory debug tools window")

    folder = next((f for f in folders if f.name == name), None) if name else folders[0]
    if folder is None:
        raise Refused(f"no capture '{name}'; there are {[f.name for f in folders[:10]]}")

    frames = sorted(folder.glob("*-player.png"))
    shots = [vis.manifest_for(f) for f in frames]
    imgs = [vis.load(f) for f in frames]
    note = json.loads((folder / "note.json").read_text()) if (folder / "note.json").exists() else {}

    content = [_text(f"{folder.name}: {len(frames)} frames, others {[f.name for f in folders[1:6]]}\n"
                     f"state {json.dumps(note.get('status', {}))}\n"
                     f"log tail {folder / 'log-tail.txt'}")]
    if imgs:
        show = [vis.crop(i, s) if crop else i for i, s in zip(imgs, shots)]
        content.append(_image(vis.sheet(show, [f"{s.get('burst_age_s', '?')} s" for s in shots],
                                        cols=4), 1280))
        if len(imgs) > 1:
            t, stats = vis.temporal(imgs)
            content.append(_text(f"temporal {stats} -- the world was running, so motion shows too"))
            content.append(_image(t, width))
    return content


def reload_shaders() -> str:
    """Copies the shaders from the tree into the installed mod and recompiles them in the game.

    A write from WSL can reach the game late, flushed or not, and it reports "reloaded" over the old
    file; so the reload is repeated until the reply's size and hash match the tree's."""
    src = REPO / "src" / "KSArmory" / "Shaders"
    dst = user_dir() / "mods" / "KSArmory" / "Shaders"
    want = {}

    # The includes first: the game reports only what it compiles, so nothing below can tell a stale one.
    for f in [*src.glob("Content/*.glsl"), *src.glob("*.comp")]:
        to = dst / f.relative_to(src)
        to.parent.mkdir(exist_ok=True)
        shutil.copy2(f, to)
        with open(to, "rb+") as out:
            os.fsync(out.fileno())
        if f.suffix != ".comp":
            continue
        want[f.name] = (f.stat().st_size, hashlib.sha1(f.read_bytes()).hexdigest()[:12])

    for attempt in range(8):
        data = send("reload_shaders", timeout=60)
        seen = " ".join(data.get("modules") or [])
        # By content where the game reports it, and by size where it does not.
        stale = [name for name, (size, sha1) in want.items()
                 if name in seen and f"{name}, {size} bytes" not in seen
                 or (name in seen and "sha1 " in seen and sha1 not in seen)]
        if not stale:
            return f"reloaded {data.get('reloaded')} as the tree has them" + (f" (attempt {attempt + 1})" if attempt else "")
        time.sleep(0.5)

    raise Refused(f"the game kept compiling an older {', '.join(stale)} than the tree's")


def log_tail(pattern: str = "", lines: int = 40) -> str:
    text = (user_dir() / "Logs" / "KSArmory.log").read_text(errors="replace").splitlines()
    if pattern:
        text = [t for t in text if pattern.lower() in t.lower()]
    return "\n".join(text[-lines:])


# Named poses round a burst, so a picture next month is the same shot as one today.
PRESETS = {
    "side": {"azimuth_deg": 0, "elevation_deg": 14, "distance_m": 0, "aim": 0.45},
    "under": {"azimuth_deg": 0, "elevation_deg": 2, "distance_m": 0, "aim": 0.45},
    "overhead": {"azimuth_deg": 0, "elevation_deg": 70, "distance_m": 0, "aim": 0.2},
    "far": {"azimuth_deg": 0, "elevation_deg": 5, "distance_m": 10000, "aim": 0.45},
    "downwind": {"azimuth_deg": 90, "elevation_deg": 14, "distance_m": 0, "aim": 0.45},
    # The high-altitude sky from above: a burst's shell, glow and aurora from 900 km, and on the limb
    # from 1,500 km, where the aurora's march is at its dearest.
    "orbit": {"azimuth_deg": 0, "elevation_deg": 35, "distance_m": 900000, "aim": 0.0},
    "limb": {"azimuth_deg": 0, "elevation_deg": 10, "distance_m": 1500000, "aim": 0.0},
}


def _num(desc):
    return {"type": "number", "description": desc}


TOOLS = {
    "ksa_status": ("What the game is doing: scene, craft, pause, speed, clouds, the newest burst.", {}, [],
                   lambda a: [_text(json.dumps(send("status"), indent=1))]),
    "ksa_launch": ("Start KSA with this tree's deployed build if it is not running, and optionally load a "
                   "save. Uses a running game rather than starting a second.",
                   {"save": {"type": "string"}}, [], lambda a: [_text(launch(a.get("save")))]),
    "ksa_quit": ("Close the game, only if this server launched it.", {}, [], lambda a: [_text(quit_game())]),
    "ksa_load": ("Load a save by name.", {"save": {"type": "string"}}, ["save"],
                 lambda a: [_text(json.dumps(send("load", timeout=90, save=a["save"])))]),
    "ksa_pause": ("Pause the world.", {}, [], lambda a: [_text(json.dumps(send("pause")))]),
    "ksa_resume": ("Resume the world.", {}, [], lambda a: [_text(json.dumps(send("resume")))]),
    "ksa_speed": ("Set the simulation speed.", {"x": _num("speed multiple")}, ["x"],
                  lambda a: [_text(json.dumps(send("speed", x=a["x"])))]),
    "ksa_step": ("Run the world for so many simulated seconds, then pause.", {"seconds": _num("sim seconds")},
                 ["seconds"], lambda a: [_text(json.dumps(send("step", timeout=a["seconds"] * 20 + 40,
                                                               seconds=a["seconds"])))]),
    "ksa_burst": ("Set off a nuclear burst on the ground east/north of the craft being flown. No damage unless "
                  "damage=true, which judges every craft as that warhead would -- the flown craft as its "
                  "platform, dented and never broken, unless spare_own=false. up_m sets it off that far "
                  "above the ground or the sea, or below zero that far under it, in_frame_s that long before the step's end as a round reports "
                  "it. explode=false leaves out KSA's own explosion.",
                  {"kt": _num("yield"), "east_m": _num("metres east"), "north_m": _num("metres north"),
                   "explode": {"type": "boolean"}, "damage": {"type": "boolean"},
                   "spare_own": {"type": "boolean"}, "up_m": _num("metres above the ground"),
                   "in_frame_s": _num("seconds before the step's end it went off, negative"),
                   "count": _num("how many in the same frame, as a bus's salvo (1-12)"),
                   "spacing_m": _num("metres east between them"),
                   "effect": {"type": "string", "description": "an explosion Id to go off as, as a munition's BurstEffect"}},
                  ["kt"], lambda a: [_text(json.dumps(send("burst", **a)))]),
    "ksa_dents": ("The dents the engine holds on the flown craft, each with the angle between its push and the "
                  "line from the last damaging burst to it. clear=true takes them all off.",
                  {"clear": {"type": "boolean"}}, [], lambda a: [_text(json.dumps(send("dents", **a), indent=1))]),
    "ksa_clear": ("Forget every cloud, mark and flash.", {}, [], lambda a: [_text(json.dumps(send("clear")))]),
    "ksa_camera": ("Hold the view on the newest burst: a preset (side, under, overhead, far, downwind), or "
                   "azimuth from across the wind, elevation, distance (0 = default), aim as a fraction of "
                   "the cloud's top. at_craft holds it on a named craft instead, distance_m out with aim in metres "
                   "above it. release=true hands the view back.",
                   {"preset": {"type": "string", "enum": list(PRESETS)}, "azimuth_deg": _num("deg"),
                    "elevation_deg": _num("deg"), "distance_m": _num("m"), "aim": _num("0..1"),
                    "turn_deg": _num("deg to turn the view from the burst; 180 looks away"),
                    "orbit_deg_s": _num("deg a second the view circles the burst, paused or not"),
                    "at_craft": {"type": "string"}, "release": {"type": "boolean"}}, [],
                   lambda a: [_text(json.dumps(send("camera", **{**PRESETS.get(a.pop("preset", ""), {}), **a})))]),
    "ksa_site": ("Set a craft (the flown one unless craft names another) down at a latitude and longitude, on its "
                 "body or a named one, and clear the clouds. Over the sea it lands on the seabed. Returns the sun's "
                 "elevation there: negative is night.",
                 {"lat": _num("deg"), "lon": _num("deg"), "body": {"type": "string"}, "craft": {"type": "string"}},
                 ["lat", "lon"],
                 lambda a: [_text(json.dumps(send("site", timeout=60, **a)))]),
    "ksa_capture": ("Screenshot the game. frames>1 takes a series (every_s simulated seconds, or every_frames "
                    "rendered frames when paused) and returns a sheet, an animation path and a temporal-noise "
                    "map. variants=[{setting: value}] photographs each in the same paused instant as the base "
                    "and returns the diffs. Crops round the cloud from the manifest unless crop=false. ui=true "
                    "leaves the game's panels and messages in.",
                    {"label": {"type": "string"}, "frames": _num("count"), "every_s": _num("sim s"),
                     "every_frames": _num("frames"), "variants": {"type": "array", "items": {"type": "object"}},
                     "crop": {"type": "boolean"}, "width": _num("px"), "ui": {"type": "boolean"}}, [],
                    lambda a: capture(**a)),
    "ksa_set": ("Set a Config field by name, as the panel would.", {"name": {"type": "string"}, "value": {}},
                ["name", "value"], lambda a: [_text(json.dumps(send("set", name=a["name"], value=a["value"])))]),
    "ksa_get": ("Read a Config field by name.", {"name": {"type": "string"}}, ["name"],
                lambda a: [_text(json.dumps(send("get", name=a["name"])))]),
    "ksa_reload_shaders": ("Copy src/KSArmory/Shaders into the installed mod and recompile them in the running "
                           "game. A compile error comes back as the error; the old shader stays.", {}, [],
                           lambda a: [_text(reload_shaders())]),
    "ksa_tune": ("Set a shader look constant while the game runs (a pipeline rebuild, no recompile), or "
                 "with no name list them; reset=true puts every one back. DebugView 1-8 swaps the picture "
                 "for one term: 1 coverage, 2 depth, 3 weather mask, 4 sunlight, 5 fireball share, 6 sky "
                 "ambient, 7 aerial inscatter, 8 light per unit of cover at a quarter.",
                 {"name": {"type": "string"}, "value": _num("value"), "reset": {"type": "boolean"}}, [],
                 lambda a: [_text(json.dumps(send("tune", **a), indent=1))]),
    "ksa_cost": ("What the cloud pass costs the GPU against the whole frame: reset=true starts measuring, "
                 "and a call without it a few seconds later reads what was measured.",
                 {"reset": {"type": "boolean"}}, [],
                 lambda a: [_text(json.dumps(send("cost", **a)))]),
    "ksa_player_capture": ("Press the Capture for Claude button, as the player would.", {}, [],
                           lambda a: [_text(json.dumps(send("player_capture")))]),
    "ksa_player_captures": ("What the player saved with the Capture for Claude button: the newest, or one by "
                            "name. Returns the game's state then, the frames and their temporal map.",
                            {"name": {"type": "string"}, "crop": {"type": "boolean"}}, [],
                            lambda a: player_captures(a.get("name"), bool(a.get("crop", False)))),
    "ksa_system": ("One craft's weapons settings, as its panel would set them: auto_engage, protect (never "
                   "target the flown craft), silent. seeker flies its missiles on an infrared, radar, "
                   "radar-gated, semi-active or laser seeker to test decoys and illumination against, resistance 0-1 "
                   "beside it; stock puts it back. yield_kt and burst_depth_m set its store's own, for every store of that kind, "
                   "as the Tuning tab does. focus turns the panel to the craft, and to its Nth launcher with station, "
                   "which is what the chase view follows. trigger "
                   "points the trigger at the cannon, the tubes or a beam; gun picks the launcher's Nth cannon and belt what it is fed; beam switches a beam weapon on or off. turret sets the "
                   "turret's mode as the panel does -- track, manual (bearing_deg/elevation_deg), stow or spin. Reads back each "
                   "weapon's hold and turret, whether the ring claims the gun lead, a beam's seconds left and whether it is "
                   "lasing, and for a laser-guided round the code it homes on and whether anybody is marking on it.",
                   {"craft": {"type": "string"}, "auto_engage": {"type": "boolean"},
                    "protect": {"type": "boolean"}, "silent": {"type": "boolean"}, "guns": {"type": "boolean"}, "chase": {"type": "boolean"}, "focus": {"type": "boolean"},
                    "station": _num("launcher number from 1, with focus"),
                    "seeker": {"type": "string", "enum": ["infrared", "radar", "radar-gated", "semi-active", "laser",
                                                         "stock"]},
                    "trigger": {"type": "string", "enum": ["cannon", "tubes", "beam"]}, "beam": {"type": "boolean"},
                    "gun": _num("cannon index from 0"), "belt": _num("belt index from 0"),
                    "resistance": _num("0..1"), "yield_kt": _num("kt"),
                    "burst_depth_m": _num("m under the sea it goes off at, 0 for the surface"),
                    "turret": {"type": "string", "enum": ["track", "manual", "stow", "spin"]},
                    "bearing_deg": _num("deg"), "elevation_deg": _num("deg"),
                    "code": _num("1111-1788, the code its laser-guided rounds home on")}, ["craft"],
                   lambda a: [_text(json.dumps(send("system", **a), indent=1))]),
    "ksa_optic": ("A craft's optical directors, as their rows would set them: view new (a spare camera "
                  "window), main, off or a window index; magnification; tracking; bearing_deg and elevation_deg aim it by hand; mouse false stops it following the cursor, which outranks the hand aim; at_craft designates a "
                  "craft by name; refill tops up a beam's chemicals; spot searches for a spot lased on its code; "
                  "lase and code fire its designator laser; a beam is a weapon, fired with ksa_fire. Reads each window's camera back, and a "
                  "beam's state: firing, its length, what it is burning and the magazine left.",
                  {"craft": {"type": "string"}, "view": {"type": "string"}, "magnification": _num("x"),
                   "tracking": {"type": "boolean"}, "manual": {"type": "boolean"},
                   "bearing_deg": _num("deg"), "elevation_deg": _num("deg"),
                   "sensor": {"type": "string", "enum": ["Colour", "Tv", "WhiteHot", "BlackHot"]},
                   "mouse": {"type": "boolean"}, "at_craft": {"type": "string"}, "refill": {"type": "boolean"},
                   "spot": {"type": "boolean"},
                   "lase": {"type": "boolean"}, "code": _num("1111-1788")}, ["craft"],
                  lambda a: [_text(json.dumps(send("optic", **a), indent=1))]),
    "ksa_search": ("A craft's infrared search sets: each one's contacts (name, range, heat, threat), how many it "
                   "found too faint, where its head points in the part frame, and what the craft's picture hands out.",
                   {"craft": {"type": "string"}}, ["craft"],
                   lambda a: [_text(json.dumps(send("search", **a), indent=1))]),
    "ksa_clouds": ("The cloud coverage maps a beam is stopped by, round a craft, as the mod reads them on the "
                   "CPU: per layer, rows north to south of tenths west to east, half_km either side, cells a side, round the "
                   "craft or round lat/lon on its body. A thin layer the beam passes through is left out.",
                   {"craft": {"type": "string"}, "half_km": _num("km"), "cells": _num("count"),
                    "lat": _num("deg"), "lon": _num("deg")}, ["craft"],
                   lambda a: [_text(json.dumps(send("clouds", **a), indent=1))]),
    "ksa_dispense": ("Press a craft's countermeasures: kind flare, chaff or both; auto sets auto-dispense. "
                     "The craft defaults to the one being flown.",
                     {"craft": {"type": "string"}, "kind": {"type": "string", "enum": ["flare", "chaff", "both"]},
                      "auto": {"type": "boolean"}}, [],
                     lambda a: [_text(json.dumps(send("dispense", **a)))]),
    "ksa_fly": ("Fly a craft by numbers: engine lit, full throttle, nose pitch_deg from the vertical on a "
                "compass heading_deg; stage=true stages once first; engine=false coasts on the same hold. "
                "stop=true throttles down and lets go.",
                {"craft": {"type": "string"}, "pitch_deg": _num("deg from vertical"),
                 "heading_deg": _num("deg, 0 north 90 east"), "stage": {"type": "boolean"},
                 "engine": {"type": "boolean"},
                 "stop": {"type": "boolean"}}, [],
                lambda a: [_text(json.dumps(send("fly", **a)))]),
    "ksa_burn": ("A timed burn for the exhaust velocity: what=engine (activated for it, staged or not) or jets "
                 "(forward translation) on craft for seconds of simulated time; dv off the accelerometer, "
                 "ve = dv / ln(m0/m1), beside KSA's declared vacuum ve. With no what, the last burn's result.",
                 {"craft": {"type": "string"}, "what": {"type": "string", "enum": ["engine", "jets"]},
                  "seconds": _num("s")}, [], lambda a: [_text(json.dumps(send("burn", **a), indent=1))]),
    "ksa_watch": ("Hold the main view on one round in the air, crewed or loose (its launcher destroyed), "
                  "distance_m from it at azimuth_deg/elevation_deg about its flight -- 0/0 is straight "
                  "behind, 180 ahead. craft names the system (its craft's name, or the dead one's); "
                  "loose=true only loose rounds; tube picks one. release=true hands the view back.",
                  {"craft": {"type": "string"}, "loose": {"type": "boolean"}, "tube": _num("tube number"),
                   "distance_m": _num("m"), "azimuth_deg": _num("deg"), "elevation_deg": _num("deg"),
                   "fov_deg": _num("deg"), "release": {"type": "boolean"}}, [],
                  lambda a: [_text(json.dumps(send("watch", **a), indent=1))]),
    "ksa_fire": ("Fire a craft's selected weapon at a point east_m/north_m/up_m of the craft (up_m defaults "
                 "to the ground under it). A gun or a launcher that trains is designated onto the point and "
                 "fires once it is laid, answering when the shot is away; lay=false fires it wherever it "
                 "points now. rounds sets how many a gun fires in place of its burst. station=N fires the "
                 "craft's Nth launcher instead of the selected one. gun=N fires that launcher's Nth cannon "
                 "(from 0). at_craft shoots at that named craft instead of the point, as a player does: a shift-click, then FIRE once the set holds it.",
                 {"craft": {"type": "string"}, "east_m": _num("m"), "north_m": _num("m"), "up_m": _num("m"),
                  "lay": {"type": "boolean"}, "rounds": _num("rounds"), "station": _num("launcher number"),
                  "gun": _num("cannon index from 0"), "at_craft": {"type": "string"}}, [],
                 lambda a: [_text(json.dumps(send("fire", **a)))]),
    "ksa_icbm_map": ("Open or close this mod's own ICBM map window on a craft (default: the one being flown). "
                    "open=0 shuts it, which also gives the planet texture back.",
                    {"craft": {"type": "string"}, "open": _num("0 or 1")}, [],
                    lambda a: [_text(json.dumps(send("icbm_map", **a)))]),
    "ksa_designate": ("Aim a craft's warheads at a latitude and longitude. The first call replaces the target "
                     "set; add=1 appends another, up to the bus's limit, past the reach outline. click=1 instead "
                     "goes through the outline as a click on the world does, and returns its verdict, whether it "
                     "was taken and the walk the reach now plans.",
                     {"lat": _num("deg"), "lon": _num("deg"), "label": {"type": "string"},
                      "add": _num("0 or 1"), "click": _num("0 or 1"), "craft": {"type": "string"}}, ["lat", "lon"],
                     lambda a: [_text(json.dumps(send("designate", **a)))]),
    "ksa_icbm_set": ("Set a craft's ballistic computer settings by field name, as a shot arm does: fields is "
                     "'Field=value,Field=value' over IcbmConfig, research switches included. Refused whole on an "
                     "unknown field or a value that does not parse.",
                     {"fields": {"type": "string"}, "craft": {"type": "string"}}, ["fields"],
                     lambda a: [_text(json.dumps(send("icbm_set", **a)))]),
    "ksa_ground_track": ("KSA's own ground-track map window, opened on a craft (default: the one being flown) "
                        "and pointed somewhere. open=0 closes it. zoom is 1 (whole planet) to 5000; pan_x/pan_y "
                        "are pixels, and lat/lon centres on a place instead, which is what you want. KSA re-clamps as it draws.",
                        {"craft": {"type": "string"}, "open": _num("0 or 1"), "zoom": _num("1-5000"),
                         "lat": _num("deg"), "lon": _num("deg"),
                         "pan_x": _num("px"), "pan_y": _num("px")}, [],
                        lambda a: [_text(json.dumps(send("ground_track", **a)))]),
    "ksa_control": ("Fly the named craft: the camera follows it and the controls drive it.",
                    {"craft": {"type": "string"}}, ["craft"], lambda a: [_text(json.dumps(send("control", **a)))]),
    "ksa_remove": ("Take a named craft out of the world, leaving no debris. Refuses the craft being flown.",
                   {"craft": {"type": "string"}}, ["craft"], lambda a: [_text(json.dumps(send("remove", **a)))]),
    "ksa_reseat": ("Set every landed craft whose origin is under the ground back down on it where it stands, "
                   "for a save written against older terrain; ksa_save keeps it.",
                   {}, [], lambda a: [_text(json.dumps(send("reseat", **a)))]),
    "ksa_spawn": ("Park a craft (craft, default Rocket) on the ground at lat/lon, named name: one of KSA's stock "
                  "designs, or one from the player's own design library. Given alt_m it flies level that high over "
                  "the ground or sea instead, at speed_ms on heading_deg (default 90, east), nose along the heading, "
                  "with a fuel share of its tanks full (default 1).",
                  {"craft": {"type": "string"}, "name": {"type": "string"}, "lat": _num("deg"), "lon": _num("deg"),
                   "alt_m": _num("m above the ground"), "speed_ms": _num("m/s over the ground"),
                   "heading_deg": _num("deg, 0 north 90 east"), "fuel": _num("0 to 1")},
                  ["lat", "lon"], lambda a: [_text(json.dumps(send("spawn", **a)))]),
    "ksa_aero_dump": ("Write a craft's aero shapes and the mesh KSA built from them (craft, default the one flown) to "
                      "<user dir>/exports/aero, as KSA's console dumpaero does: <name>_<time>.shapes.json and .obj.",
                      {"craft": {"type": "string"}}, [], lambda a: [_text(json.dumps(send("aero_dump", **a)))]),
    "ksa_crew": ("Seat a free kitten from the roster in the named craft's first empty seat: a craft with a seat "
                 "is a command pod to KSA, and cannot be flown with nobody in it.",
                 {"craft": {"type": "string"}}, ["craft"], lambda a: [_text(json.dumps(send("crew", **a)))]),
    "ksa_fly_aircraft": ("Fly an aircraft by numbers for a test: hold its stick (pitch, roll, yaw, each -1 to 1) until "
                         "changed or release=true hands it back to the keys; set throttle (0-1) and gear (up/down); ignite=true "
                         "switches its engines on, as a freshly spawned jet needs, and refill=true fills its tanks, which a parked "
                         "spawn leaves empty; view=cockpit puts the main view in the cockpit (KSA's IVA), view=outside back; "
                         "reads back speed, alpha, sideslip, pitch and bank against the horizon, body rates and the "
                         "fly-by-wire's commands. Craft defaults to the one flown.",
                         {"craft": {"type": "string"}, "pitch": _num("pitch"), "roll": _num("roll"), "yaw": _num("yaw"),
                          "throttle": _num("throttle"), "gear": {"type": "string"}, "release": {"type": "boolean"},
                          "ignite": {"type": "boolean"}, "refill": {"type": "boolean"},
                          "view": {"type": "string", "enum": ["cockpit", "outside"]}},
                         [], lambda a: [_text(json.dumps(send("fly_aircraft", **a)))]),
    "ksa_drive_truck": ("Drive a Pantsir by numbers for a test: hold throttle and steer (-1 to 1, forward and left positive) "
                        "and brake (0 to 1) until changed or release=true hands them back to the keys; legs up or down, which "
                        "it cannot drive on; reads back speed, legs, steering, wheel travel, heading, lean and whether KSA has "
                        "parked it. Craft defaults to the one flown.",
                        {"craft": {"type": "string"}, "throttle": _num("throttle"), "steer": _num("steer"),
                         "brake": _num("brake"), "legs": {"type": "string", "enum": ["up", "down"]},
                         "release": {"type": "boolean"}},
                        [], lambda a: [_text(json.dumps(send("drive_truck", **a)))]),
    "ksa_fly_f35b": ("Work an F-35B by numbers for a test: gear up or down, hover true converts it to its lift engines and "
                     "false back to forward flight, bays=true holds both weapon bays open for two seconds, ignite starts or "
                     "stops the engine, pitch/roll/yaw hold the player's keys (nose up, right, right; 0 lets go), hold_key "
                     "presses T, hard holds Shift with a pull, throttle (0-1) sets it, ahead holds the throttle keys (1 up, -1 down), "
                     "which lean it in the hover, and view looks from the seat or from outside; reads back how far through each it is, the share of thrust its "
                     "lift fan has, mass, pitch, bank, climb and speed along the nose. Craft defaults to the one flown.",
                     {"craft": {"type": "string"}, "gear": {"type": "string", "enum": ["up", "down"]},
                      "hover": {"type": "boolean"}, "bays": {"type": "boolean"}, "ignite": {"type": "boolean"},
                      "hold_key": {"type": "boolean"}, "hard": {"type": "boolean"}, "pitch": _num("-1..1"), "roll": _num("-1..1"), "yaw": _num("-1..1"),
                      "ahead": _num("-1..1"), "throttle": _num("throttle"), "view": {"type": "string", "enum": ["cockpit", "orbit"]}},
                     [], lambda a: [_text(json.dumps(send("fly_f35b", **a)))]),
    "ksa_dogfight": ("Two F-16s flown against each other by the mod's pilot, gun and rail missiles, under paintball, hits "
                     "counted per jet. action=start spawns Blue and Red (setup merge, offensive or abreast; seconds, "
                     "alt_m, speed_ms, and lat and lon, which default to late morning under the sun); status reads the score, modes and flight state, and the last "
                     "result; stop ends it. The score is logged every 5 s.",
                     {"action": {"type": "string"}, "setup": {"type": "string"}, "seconds": _num("s"),
                      "alt_m": _num("m"), "speed_ms": _num("m/s"), "lat": _num("deg"), "lon": _num("deg")},
                     ["action"], lambda a: [_text(json.dumps(send("dogfight", **a)))]),
    "ksa_ground": ("The ground's height against sea level at lat/lon (negative is seabed depth), or along a line "
                   "to to_lat/to_lon in steps. Reads the height field; places nothing.",
                   {"lat": _num("deg"), "lon": _num("deg"), "to_lat": _num("deg"), "to_lon": _num("deg"),
                    "steps": _num("count")}, ["lat", "lon"],
                   lambda a: [_text(json.dumps(send("ground", **a)))]),
    "ksa_orbit": ("Put a named craft on a circular orbit alt_km up (default 300), passing over lat/lon on "
                  "heading_deg (default 180, south), as KSA's own Set Orbit window does.",
                  {"craft": {"type": "string"}, "alt_km": _num("km"), "lat": _num("deg"), "lon": _num("deg"),
                   "heading_deg": _num("deg")}, ["lat", "lon"], lambda a: [_text(json.dumps(send("orbit", **a)))]),
    "ksa_attitude": ("KSA's own attitude hold on a craft, pressed as the navball button is (track: prograde, "
                     "retrograde, normal, ... none), and what its tracker holds: mode, deadband, rate limit, error.",
                     {"craft": {"type": "string"}, "track": {"type": "string"}}, ["craft"],
                     lambda a: [_text(json.dumps(send("attitude", **a), indent=1))]),
    "ksa_save": ("Write the game to a save of this name, as KSA's save console command does.",
                 {"name": {"type": "string"}}, ["name"], lambda a: [_text(json.dumps(send("save", **a)))]),
    "ksa_disable": ("Trip the mod's fault limit, as ten failures would: it lets go of the game and disables itself "
                    "for the session. The bridge goes with it -- nothing answers after this.", {}, [],
                    lambda a: [_text(json.dumps(send("disable")))]),
    "ksa_log": ("The mod's log, filtered.", {"pattern": {"type": "string"}, "lines": _num("count")}, [],
                lambda a: [_text(log_tail(a.get("pattern", ""), int(a.get("lines", 40))))]),
}


def call(name: str, args: dict) -> tuple[list[dict], bool]:
    if name not in TOOLS:
        return [_text(f"no tool {name}")], True
    try:
        return TOOLS[name][3](args or {}), False
    except Refused as e:
        return [_text(str(e))], True
    except Exception as e:  # noqa: BLE001 -- a tool that throws must still answer
        return [_text(f"{type(e).__name__}: {e}")], True


def serve() -> None:
    def reply(ident, result=None, error=None):
        msg = {"jsonrpc": "2.0", "id": ident}
        msg["result" if error is None else "error"] = result if error is None else error
        sys.stdout.write(json.dumps(msg) + "\n")
        sys.stdout.flush()

    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
        try:
            msg = json.loads(line)
        except json.JSONDecodeError:
            continue

        method, ident = msg.get("method"), msg.get("id")
        if ident is None:
            continue  # a notification

        if method == "initialize":
            version = (msg.get("params") or {}).get("protocolVersion", "2025-06-18")
            reply(ident, {"protocolVersion": version, "capabilities": {"tools": {"listChanged": False}},
                          "serverInfo": {"name": "ksa", "version": "0.1"}})
        elif method == "ping":
            reply(ident, {})
        elif method == "tools/list":
            reply(ident, {"tools": [{"name": n, "description": t[0],
                                     "inputSchema": {"type": "object", "properties": t[1], "required": t[2]}}
                                    for n, t in TOOLS.items()]})
        elif method == "tools/call":
            params = msg.get("params") or {}
            content, is_error = call(params.get("name", ""), params.get("arguments") or {})
            reply(ident, {"content": content, "isError": is_error})
        else:
            reply(ident, error={"code": -32601, "message": f"no method {method}"})


def cli(argv: list[str]) -> int:
    name = argv[0] if argv[0].startswith("ksa_") else f"ksa_{argv[0]}"
    args = json.loads(argv[1]) if len(argv) > 1 else {}
    content, is_error = call(name, args)

    # What an MCP client would be shown inline, written out so a shell can look at it too.
    shown = Path(__file__).resolve().parent / "last"
    shutil.rmtree(shown, ignore_errors=True)
    shown.mkdir()
    for k, c in enumerate(content):
        if c["type"] == "text":
            print(c["text"])
        else:
            path = shown / f"{k:02d}.jpg"
            path.write_bytes(base64.b64decode(c["data"]))
            print(f"[image] {path}")
    return 1 if is_error else 0


if __name__ == "__main__":
    if len(sys.argv) > 2 and sys.argv[1] == "cli":
        sys.exit(cli(sys.argv[2:]))
    serve()
