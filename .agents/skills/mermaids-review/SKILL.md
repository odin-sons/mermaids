---
name: mermaids-review
description: Review Mermaids code for regressions at task handoff, on explicit review requests or before a release. Skip routine questions, planning and status updates.
---

# Review a Mermaids change

## Establish scope

- For a task, compare the worktree with the merge base of the target branch. Include staged, unstaged and untracked task files. For a release, compare with the last shipped tag and inspect the actual package. Record the base and candidate. Separate unrelated work.
- Map each acceptance criterion to an observable outcome. Trace the changed path from the hook or input through state changes to cleanup. Identify who owns the state and what happens on failure.
- Review correctness, system design, architecture, security, performance, style and tests in that path. Look for duplicated policy, leaked subscriptions, stale static state, per-frame allocations, unbounded scans and new dependencies. Check whether a likely extension can be made without changing unrelated behavior.

## Select regression checks by impact

Use only applicable rows. For a new integration or unfamiliar Valheim pattern, follow [the source comparison procedure](../mermaids-integration/SKILL.md). Use [the playtest procedure](../mermaids-playtest/SKILL.md) for runtime evidence.

| Changed surface | Evidence to seek |
| --- | --- |
| BepInEx or Harmony | Build against the target game. Run the Harmony signature check. Inspect hook order, skipped originals, failure paths and vanilla behavior with the feature disabled. Check a second world load for duplicate registration. |
| Networking and settings | Trace sender identity, permissions, size limits and malformed input. Test missing and mismatched peers, early snapshots, rejected local edits, reload and A → B → A reconnects. Check local values on disk after logout. |
| Gameplay and persistence | Exercise boundaries, cancellation and repeated actions. Verify the fixture reaches the intended branch, such as a valid block before testing a parry. Check ownership changes and stable prefab IDs where relevant. |
| Configuration and localization | Check defaults and existing configs, key parity, initialization before binding, language changes, invalid overrides and fallback. Inspect the built resources. Verify affected UI on a client. |
| Dependencies and delivery | Check the actual runtime DLL and manifest against build references. Trace advisory reachability and consult [project decisions](../../../AGENTS.md#project-decisions). Inspect CI, install instructions and the ZIP for missing dependencies, licenses, probes or local artifacts. |

## Close the loop

- For a bug fix, demonstrate the regression against the previous behavior when feasible. Add a focused automated case where practical. Run the [repository checks](../../../CONTRIBUTING.md#verify-changes) appropriate to the change.
- With implementation authority, fix in-scope defects, review the revised diff and rerun affected checks. For a review-only request, report findings without editing.
- Lead with unresolved findings ordered by impact. Give the file and location, trigger, expected and actual effect, and verification evidence. Distinguish pre-existing issues from regressions. If none are found, state the scope and gaps. Never count source inspection or a simulated connection as a live playtest.
