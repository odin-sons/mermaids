# Mermaids development

Keep shared rules here and shared procedures in `.agents/skills/`. Claude Code skill entries in `.claude/skills/` point to those procedures. Keep tool-specific prompts out of the shared instructions.

## Before editing

- Check `git status -sb`, the target milestone and the issue's acceptance criteria. Preserve existing work and keep unrelated edits out of the change.
- For planning requests, keep proposals and open questions in the issue workflow described in [CONTRIBUTING.md](CONTRIBUTING.md#plan-work). Start implementation when requested.
- For feature work, switch to a dedicated branch based on the target `release/X.Y.Z` **before editing**. Name issue branches `<type>/<task-id>-<short-description>`, for example `feature/4-server-settings`. Use the numeric issue ID without `#`. Reuse an existing task branch when appropriate. Reserve release branches for integration and release preparation. Keep `main` for reviewed releases.
- When publishing an issue branch is authorized, follow the [linked branch workflow](CONTRIBUTING.md#release-workflow) and verify the link on GitHub. A number in a local branch name alone does not establish a link.

## Implementation

- Keep changes easy to extend. Separate policy from game hooks and isolate dependencies behind narrow boundaries. Check what adding another setting, creature or provider would touch. Introduce abstractions only for concrete variation.
- Write public text, code comments and source strings in English. Keep translations in their target language. Explain non-obvious constraints in comments.
- Prefer native Valheim, BepInEx and Harmony facilities. Check existing mod support before adding a dependency, protocol or configuration option. Use [mermaids-integration](.agents/skills/mermaids-integration/SKILL.md) for cross-mod decisions.
- Give each setting an owner. Enforce server policy for shared gameplay and preserve local presentation preferences. Avoid player switches for automatic behavior and migrations for discarded, unpublished options.
- Localize gameplay and Configuration Manager labels and descriptions together. Keep text concise. Follow [Translations](CONTRIBUTING.md#translations) for keys, overrides and language coverage.
- Log what actually became active and when. Distinguish a default, a negotiated mechanism and a received value. Keep verbose encounter diagnostics opt-in.

## Required review

Follow [mermaids-review](.agents/skills/mermaids-review/SKILL.md) before handing off a code change and again across the full release delta before release. Read the procedure directly if skill discovery is unavailable. Use existing results for the same revision and environment where valid. Run checks relevant to the change. Questions, planning and status updates do not trigger this workflow.

At task completion, check performance on the affected paths against the starting revision. Before each release, compare the full candidate with the previous published version, including dedicated server and client scenarios. Follow the [performance comparison procedure](tests/performance/README.md) and link the interactive HTML report with the existing task or release evidence. For changes with no runtime impact, record why measurements do not apply.

## Verification and delivery

- For code changes, run `dotnet run --project tests/Tests.csproj` and the relevant [build and verification steps](CONTRIBUTING.md#build-the-plugin). Use [mermaids-playtest](.agents/skills/mermaids-playtest/SKILL.md) for runtime, multiplayer and profile checks.
- Report the tested versions, observed outcomes and remaining gaps. Keep simulated connections, live multiplayer and visual inspection distinct.
- Follow [Versioning](CONTRIBUTING.md#versioning), [Changelog](CONTRIBUTING.md#changelog) and [Release workflow](CONTRIBUTING.md#release-workflow). Check public compatibility and installation changes. Resolve `Unreleased` entries before merging into a release branch.
- Sign every commit with GPG and verify it with `git verify-commit HEAD`. If the passphrase prompt expires, stop until the user explicitly requests a retry. Never bypass signing.
- Keep commits, merges, pushes, tags and publication within the user's authorization. A release tag can trigger publication.

## Project decisions

Append one entry per durable decision. State its scope, rationale, evidence and when to revisit it. Mark superseded entries with a link to their replacement.

### YamlDotNet advisory · Mermaids 1.1.0

- **Decision.** Treat NU1903 for [GHSA-r5w3-c3gf-w53h](https://github.com/advisories/GHSA-r5w3-c3gf-w53h) as reviewed and non-blocking. Keep auditing enabled and assess other advisories separately.
- **Evidence.** ValheimModding-YamlDotNet 16.3.1 contains upstream 16.3.0. [The translation reader](src/third-party/LocalizationManager/Translations.cs) uses `IDeserializer` with `Dictionary<string, string>` for embedded and local YAML. It does not use `YamlStream.Load` or the affected node hashing.
- **Revisit** when inputs, parsing, dependency versions or the advisory change. Track the upgrade to 18.1.2 in [Valheim-Modding/CommonPackages#1](https://github.com/Valheim-Modding/CommonPackages/issues/1).
