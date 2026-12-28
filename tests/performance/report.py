"""Build a self-contained HTML comparison of paired Valheim probe logs."""
import argparse
import html
import json
import math
import re
from pathlib import Path


def read(path):
    rows = {}
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        if " perf " not in line:
            continue
        key, batch, allocated, samples = line.split(" perf ", 1)[1].split()
        values = [float(v) for v in samples.split(",")]
        if key in rows or int(batch) < 1 or int(allocated) < 0 or not re.fullmatch(r"[a-zA-Z0-9_.-]+", key):
            raise ValueError(f"Invalid or duplicate metric {key}")
        if len(values) < 2 or not all(math.isfinite(v) and v >= 0 for v in values):
            raise ValueError(f"Invalid measurements for {key}")
        rows[key] = dict(batch=int(batch), allocated=int(allocated), times=values)
    if not rows:
        raise ValueError(f"No measurements in {path}")
    return rows


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("before", "after", "output"):
        parser.add_argument(name, type=Path)
    parser.add_argument("--title", required=True)
    parser.add_argument("--notes", required=True, type=Path)
    parser.add_argument("--descriptions", type=Path, default=Path(__file__).with_name("scenarios.json"))
    parser.add_argument("--allocation-counter-verified", action="store_true",
                        help="Show byte counts only after validating the counter against a known allocation")
    args = parser.parse_args()
    if args.output.suffix.lower() != ".html":
        parser.error("Choose an HTML output file")
    a, b = read(args.before), read(args.after)
    if a.keys() != b.keys() or any(
        a[k]["batch"] != b[k]["batch"] or len(a[k]["times"]) != len(b[k]["times"]) for k in a
    ):
        parser.error("Match scenario names, batch sizes and sample counts before comparing")
    descriptions = json.loads(args.descriptions.read_text(encoding="utf-8-sig"))
    for name in a:
        description = descriptions.get(name)
        if not isinstance(description, str) or not description.strip():
            parser.error(f"Missing scenario description for {name}")
        a[name]["description"] = description
        if not args.allocation_counter_verified:
            a[name]["allocated"] = b[name]["allocated"] = None
    template = Path(__file__).with_name("report.html").read_text(encoding="utf-8")
    page = template.replace("@DATA@", json.dumps([a, b], allow_nan=False).replace("<", "\\u003c"))
    page = page.replace("@TITLE@", html.escape(args.title))
    page = page.replace("@NOTES@", html.escape(args.notes.read_text(encoding="utf-8-sig")))
    args.output.write_text(page, encoding="utf-8")


if __name__ == "__main__":
    main()
