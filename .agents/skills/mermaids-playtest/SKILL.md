---
name: mermaids-playtest
description: Run or plan isolated Mermaids runtime verification in Valheim. Use for dedicated server probes, live client behavior, Gale profile tests, multiplayer reconnects and save compatibility.
---

# Verify Mermaids in Valheim

## Prepare a reproducible run

- Use [the build instructions](../../../CONTRIBUTING.md#build-the-plugin) with the actual game and BepInEx references. Run the Harmony signature check against those assemblies. Record the game build, mod versions and configuration under test.
- Run Valheim client checks in a visible, windowed graphical client so the user can follow the scenario. Bring the game window to the foreground once as soon as it appears and verify focus. On Windows, pass the newly started process and its executable path to [Focus-Valheim.ps1](scripts/Focus-Valheim.ps1). Respect later manual focus changes. Identify the current check on screen or in chat. Keep dedicated servers headless. If graphics are unavailable, explain the limitation and distinguish any headless results from visual verification.
- For every spawn position check, save an interactive depth map covering all tested areas and positions. Include the number of distinct tested positions alongside each map name and coordinates in the selector, including zero. In parentheses, split accepted and rejected counts with green and orange markers for the selected filter. Include a labeled metric scale and zoom controls. Show accepted candidates as green dots, rejected candidates as orange crosses, observed spawns and player positions separately. Include depth on hover, coordinates, filter criteria and the reason for rejection. Distinguish terrain predictions from observed movement and link the map in the report.
- Prefer disposable worlds, characters and profiles under the ignored .local directory. Check actual save and log paths before creating data. A client may still use the standard character directory despite a custom save directory.
- Touch only the authorized Gale profile and settings. Close Gale before database edits. Preserve prior configuration and plugin state. Keep probes out of normal profiles and release archives.
- Establish a baseline with the minimum dependencies. For suspected conflicts, repeat with only the suspect mod changed. Confirm the fixture reaches the intended gameplay path before attributing a failure.

## Choose checks by risk

- **Settings and networking.** Follow [the probe procedure](../../../tests/probe/README.md) for automated checks. For live checks, use distinguishable server and local values, verify locks and reloads, then switch A → B → A in one client process. After each logout check local values and the saved file. Include missing and mismatched versions in both directions.
- **Gameplay and visuals.** Reproduce the relevant solo, hosted or dedicated scenario. Use encounter diagnostics only as needed. Inspect client rendering, audio, input and Configuration Manager in the game when affected. Check language switching and fallback for UI changes.
- **Persistence.** Work on copies. For removal tests compare load, save and reload outcomes separately for world objects, chest contents and player inventory.
- **Distribution.** Follow [Packaging](../../../CONTRIBUTING.md#packaging) and inspect the actual ZIP for required assets, dependencies and accidental test files.

## Finish

Restore temporary overrides and stop test processes you started. Keep evidence scoped to the run. Redact personal data, addresses and secrets from shared logs. Report each scenario with its expected and observed result, test method and any unverified paths.
