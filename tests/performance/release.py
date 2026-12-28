"""Render paired client and dedicated server traces as a private offline report."""
import argparse
import base64
import hashlib
import html
import json
import math
import statistics
from pathlib import Path


FIELDS = ("seconds cpu threadBytes gc gen1 gen2 contacts contactUs localContacts "
          "guardCount guardUs suppressed packets bytes rpcUs active count").split()


def read_trace(folder, role):
    rows = {}
    for line in (folder / f"{role}.csv").read_text().splitlines():
        name, *parts = line.split()
        if name == "join" and role == "host":
            # The server is already running before the client starts to join.
            continue
        if name in rows or len(parts) != len(FIELDS) + 1:
            raise ValueError(f"{folder}/{role} invalid phase {name}")
        frames = [float(x) for x in parts[-1].split(",")]
        row = dict(zip(FIELDS, map(float, parts[:-1])))
        if not frames or len(frames) != row["count"] or not all(math.isfinite(x) and x >= 0 for x in frames):
            raise ValueError(f"{folder}/{role} invalid frame times for {name}")
        row["frames"] = frames
        rows[name] = row
    for line in (folder / f"{role}.heap").read_text().splitlines():
        name, focus, start, end, growth, marked, longest = line.split()
        if name == "join" and role == "host":
            continue
        rows[name].update(focus=int(focus), heap=(int(end) - int(start)) / 1048576,
                          marked=int(marked), longest=float(longest))
    for name, row in rows.items():
        if "heap" not in row or not row["seconds"]:
            raise ValueError(f"{folder}/{role} incomplete metrics for {name}")
    return rows


def events(folder, role):
    result = {}
    for line in (folder / f"{role}.events").read_text().splitlines():
        utc, key, *values, ticks, frequency = line.split()
        result.setdefault(key, []).append({
            "at": int(ticks) / int(frequency), "utc": int(utc),
            "value": [float(x) for x in values],
        })
    return result


def summarize(folder):
    run = {role: read_trace(folder, role) for role in ("client", "host")}
    run["build"] = (folder / "build").read_text().strip()
    if run["build"] not in ("control", "old", "new"):
        raise ValueError("Unknown build")
    for role in ("client", "host"):
        dll = folder / role / "plugins" / "Mermaids.dll"
        digest = hashlib.sha256(dll.read_bytes()).hexdigest() if dll.exists() else None
        if (digest is None) != (run["build"] == "control"):
            raise ValueError(f"{folder} unexpected installation")
        if role == "host" and digest != run["sha"]:
            raise ValueError("Mismatched server and client")
        run["sha"] = digest
        run[role + "Events"] = events(folder, role)
    if run["client"].keys() - {"join"} != run["host"].keys():
        raise ValueError(f"{folder} missing phase")
    start = run["clientEvents"]["join"][0]["utc"]
    end = run["clientEvents"]["player"][0]["utc"]
    join_samples = []
    for line in (folder / "cpu.csv").read_text().splitlines():
        time, phase, client, server, rss = line.split(",")
        if start <= int(time) <= end:
            join_samples.append((int(time), int(server), int(rss)))
        if phase in run["host"]:
            row = run["host"][phase]
            row.setdefault("memorySamples", []).append(int(rss) / 1048576)
    # Both external counters use 100 ns ticks. Exclude the earlier server startup.
    if len(join_samples) < 2:
        raise ValueError(f"{folder} missing join CPU samples")
    first, last = join_samples[0], join_samples[-1]
    run["joinServerCpu"] = 100 * (last[1] - first[1]) / (last[0] - first[0])
    run["joinServerPeak"] = max(x[2] for x in join_samples) / 1048576
    for row in run["host"].values():
        values = row.pop("memorySamples", [])
        row["memory"] = statistics.median(values) if values else None
    return run


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("runs", nargs="+", type=Path)
    parser.add_argument("--notes", required=True, type=Path)
    parser.add_argument("--followup", type=Path)
    parser.add_argument("--grip-images", type=Path, nargs=2, metavar=("OLD", "NEW"))
    parser.add_argument("--artificial-grip", action="store_true")
    parser.add_argument("--previous", type=Path, nargs=3, metavar=("CONTROL", "OLD", "NEW"))
    args = parser.parse_args()
    if args.output.suffix.lower() != ".html":
        parser.error("Choose an HTML output")
    runs = [summarize(path) for path in args.runs]
    if [r["build"] for r in runs] != ["control", "old", "new"]:
        parser.error("Pass control, old and new captures in that order")
    shared = {"join", "idle", "crowd", "swim", "boat"}
    if any(not shared.issubset(run["client"]) for run in runs):
        parser.error("Missing shared scenario")
    extensions = {"crowd2", "crowd3", "rest"}
    if any(extensions.intersection(r["client"]) for r in runs):
        if any(not extensions.issubset(r["client"]) for r in runs):
            parser.error("Incomplete repeated boar windows")
    if runs[1]["client"].keys() != runs[2]["client"].keys():
        parser.error("The two mod builds must have the same phases")
    page = Path(__file__).with_name("release.html").read_text(encoding="utf-8")
    previous = []
    for path, current in zip(args.previous or [], runs):
        prior = summarize(path)
        if prior["build"] != current["build"]:
            parser.error("Pass original captures in control, old and new order")
        window = prior["host"]["crowd"]
        previous.append(100 * window["cpu"] / window["seconds"])
    page = page.replace("@PREVIOUS@", json.dumps(previous, allow_nan=False))
    page = page.replace("@DATA@", json.dumps(runs, allow_nan=False).replace("<", "\\u003c"))
    followup = args.followup.read_text(encoding="utf-8-sig") if args.followup else "No separate check recorded."
    images = []
    for version, path in zip(("1.0.0", "1.1.0"), args.grip_images or []):
        data = path.read_bytes()
        if not data.startswith(bytes.fromhex("89504e470d0a1a0a")):
            parser.error("Expected PNG screenshots")
        src = base64.b64encode(data).decode("ascii")
        images.append(
            f'<figure><figcaption>{version} · Karve</figcaption>'
            f'<img alt="Siren gripping the Karve during roll in {version}" '
            f'src="data:image/png;base64,{src}"></figure>'
        )
    page = page.replace("@IMAGES@", "".join(images))
    grip = ("Artificial anchors on the flotation box can leave the hands in the air."
            if args.artificial_grip else "Rail.Find selects both anchors before timing.")
    page = page.replace("@GRIP@", grip)
    page = page.replace("@FOLLOWUP@", html.escape(followup))
    page = page.replace("@NOTES@", html.escape(args.notes.read_text(encoding="utf-8-sig")))
    args.output.write_text(page, encoding="utf-8")


if __name__ == "__main__":
    main()
