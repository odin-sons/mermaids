# Comparing Mermaids builds

At task completion, measure the paths the task changed against the starting revision. For release review, compare the candidate against the last published version. Use the existing issue numbers for findings. Reuse valid evidence for unchanged builds. Record why a task without runtime impact needs no timings.

## Capture

Use the [isolated playtest procedure](../../.agents/skills/mermaids-playtest/SKILL.md). Keep the same game, host, settings, dependencies, seed, coordinates, actors, warmup and sample counts in both runs. Record revisions and DLL hashes. Change only the variable being tested. Repeat in reverse order when results are close. Check behavior before interpreting timings.

- For movement and shore checks (#7), include an idle control, nearby and absent shallows, ladders in a harbor, and actions aimed at the local player and someone else. Compare cold and warm caches separately.
- For multiplayer (#4), include a dedicated server, connection and steady play. Separate total RPC traffic from work attributable to Mermaids. Report the client count and whether ownership changed.
- For releases, include an unmodified game control where comparable, neutral and crowded scenes, songs, nets, diving and ship rocking (#42). Measure frame time, managed allocations and collections alongside individual calls. Report any gaps, including untested mod combinations.

## Generate a local report

Feed the renderer two UTF-8 logs from the same probe. Each metric has one line per file. Use a short prefix such as a timestamp, then `perf`, scenario ID, calls per batch, median managed bytes per call and comma-separated **microseconds per call** for every measured batch. Exclude warmup, logging and setup from the timer. Use a decimal point. For example, a **synthetic** input line looks like this.

```text
12:00:00 perf Shallows4 5 0 7.1,7.2,7.3
```

Describe each scenario in [scenarios.json](scenarios.json), keyed by metric ID, or pass a separate JSON file with `--descriptions`. Explain what the probe does, the conditions and what a comparison means. Avoid relying on the accompanying chat. Use labeled radio buttons for statistics so all choices stay visible.

Calibrate allocation counters with a known allocation before passing `--allocation-counter-verified` to report bytes. If the runtime cannot observe that allocation, mark the counter unavailable. Track collection counts and heap changes separately. A frame containing a collection is not a measurement of the pause itself.

Write the context, limitations and observed outcomes in a plain text notes file. With Python 3, run from the repository root.

```sh
python tests/performance/report.py .local/before.txt .local/after.txt .local/performance.html --title "Mermaids comparison" --notes .local/method.txt
```

Use at least 100 batches to distinguish P99 from the maximum. Recheck large relative changes on very short paths with larger batches, retaining the original batch size for comparison.

Open the HTML offline. Check medians, tails, allocations and behavior separately. Each bar pair uses its own scale. A microbenchmark cannot establish an FPS improvement. Keep raw logs private, remove personal identifiers from notes and link the report with the task or release evidence. Keep probes and reports out of the release archive.

## Dedicated server comparison

Use one private capture directory per build. The renderer reads completed traces and never starts Valheim or modifies a profile.

```sh
python tests/performance/release.py .local/comparison.html .local/control .local/old .local/new --notes .local/method.txt --followup .local/grip-check.txt
```

Pass `--artificial-grip` for historical captures using the flotation box. Use `--grip-images old.png new.png` to embed a pair of reviewed screenshots. For a reverse-order run, launch new, old and control in that order. Still pass directories to the renderer in control, old and new order. Supply the original directories with `--previous CONTROL OLD NEW`. Measure 20 live boars with AI disabled in three 16 s windows named `crowd`, `crowd2` and `crowd3`. Use 14 s idle windows named `idle` before spawning and `rest` after removal. Keep boar counts, host RPC traffic, GC counts and focus coverage alongside the timings. Treat successive windows as repeated observations within a session.

The optional follow-up file describes direct contact and grip validation outside the timed comparison. Each directory contains a `build` marker (`control`, `old` or `new`), matching client and host plugin snapshots under `{client,host}/plugins`, and the following UTF-8 traces. Keep the snapshots private. The control has the same measurement probe and loader without Mermaids.

- `{client,host}.csv` uses space-separated columns. Each row contains the phase, elapsed seconds, CPU seconds, thread bytes, collection counts for generations 0 through 2, contact count, contact µs, local contacts, guard replay count, replay µs, filtered batches, received RPC count, RPC bytes, dispatch µs, active frames, frame count and comma-separated frame times in ms.
- `{client,host}.heap` contains phase, focused frames, start and end managed bytes, positive deltas, marked frames and longest marked frame in ms.
- `{client,host}.events` contains UTC ticks, event name, optional measurements, stopwatch ticks and frequency. Use `join` and `player` on the client to bound the external server samples. Use µs for timed events and bytes for payloads.
- `cpu.csv` contains comma-separated UTC ticks, phase, client and host process CPU ticks and host working set bytes. Use 100 ns ticks on the same machine.

Document the actual game version, settings, state coverage, calibration and limits in the notes. Update the scenario descriptions and instrumentation labels in the template if the procedure changes. For Karve tests, call the build’s Rail.Find before timing. Discard missing grips and verify both palm pads against the moving targets. Never use the flotation box as a substitute for the visible edge. Keep scripted stress cases separate from normal gameplay and compare the same windows across builds.
