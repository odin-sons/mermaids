# Contributing to Mermaids

Run commands from the repository root with the .NET 9 SDK. The unit tests run without Valheim.

```sh
dotnet run --project tests/Tests.csproj
```

## Plan work

Use the [Mermaids project guide](https://github.com/orgs/odin-sons/projects/3?pane=info)
to choose a view. Keep the scope and acceptance criteria in the issue, the workflow
status in the project and the target version in the milestone.

### Write a development task

Choose [Development task](.github/ISSUE_TEMPLATE/task.yml) from the
[issue forms](https://github.com/odin-sons/mermaids/issues/new/choose).
Start the title with an action verb and name the concrete outcome.
Keep it short, as in “Enforce server settings” or “Expand translations to 24 languages”.

| Section | What to include |
| --- | --- |
| Goal | What a player, administrator or contributor should be able to do. |
| Context and references | Optional background, constraints and links. Explain what each screenshot, sketch or clip illustrates. |
| Acceptance criteria | One observable outcome per checkbox. Tick it when verified. |
| Verification notes | Special setup, reproduction steps and a link to the [test matrix](https://github.com/orgs/odin-sons/projects/3/views/12). |

See [#4](https://github.com/odin-sons/mermaids/issues/4) for a worked example.

### Report a bug

Use the bug form or the compatibility form for a conflict with another mod.
Include reproduction steps, expected and actual behavior, versions and whether you
played alone, hosted a game or joined a dedicated server. For a conflict, name the
other mod and mention what happened without it if you already tried that setup.

A short excerpt from `LogOutput.log` is enough. Before uploading, search the copy
for usernames, local paths, IP addresses, player IDs, passwords and tokens.
Remove private details from logs and screenshots.

### Triage and refine

1. Review new issues in **Backlog**. Set **Release priority** on the issue after
   considering impact and dependencies. For bugs, also set **Severity** based on
   player impact. Both fields appear in the project. Leave unknown values blank.
2. Use **Refinement** to agree on scope, acceptance criteria and test scenarios.
   Split independently deliverable outcomes into sub-issues. Use **Blocked by**
   for prerequisites. A parent can span releases, with a milestone on each deliverable.
3. When a technical question could change the plan, create a **Spike** under the
   affected issue. State the question, run the smallest useful check and record the
   evidence and recommendation. Update the parent before closing the Spike.
   A research-only Spike can stay outside a release.
4. Assign a version milestone once the release scope is agreed. Use **Ready** when
   the work is clear and prerequisites are met. Move it to **In Progress** when work
   starts and **Testing** when the change is available to verify.
5. Return failed work to **In Progress** with reproduction steps. Mark it **Done**
   once the acceptance criteria and planned checks pass. Close a parent when all
   its required outcomes are complete.

### Plan and record tests

Use [Plan tests](https://github.com/orgs/odin-sons/projects/3/views/12) to select
checks for each deliverable. [Run tests](https://github.com/orgs/odin-sons/projects/3/views/8)
shows the same fields for issues in **Testing**.

| Risk | Fields to consider |
| --- | --- |
| Gameplay, hosting and client agreement | Solo, Dedicated, Two players |
| World generation and saved data | Existing world, New world |
| Installation and migration | Clean install, Upgrade, Uninstall |
| Optional dependencies and mod interactions | Test with |

Leave unplanned checks blank. Set selected scenarios to **Required**, then **Passed**
or **Failed** after running them. In **Test with**, mark each configuration separately,
for example `✅ CLLC alone · ⏳ CLLC + Epic Loot`. Use ❌ for a failure.
Apply the compatibility label to integration work and reported conflicts.

Record versions, reproduction steps and failure evidence in an issue comment.
Keep results in the matrix so a retest requires only one update. Distinguish automated
checks from in-game observations. A server probe alone cannot verify client behavior.

## Build the plugin

Install Valheim and [BepInExPack for Valheim](https://github.com/AzumattDev/BepInEx) (`denikson-BepInExPack_Valheim`). Set the paths to your game and profile. Omit BepInExPath when BepInEx is installed directly inside the game directory.

```sh
dotnet build src/Mermaids.csproj -c Release -p:GamePath="D:/Games/Valheim" -p:BepInExPath="D:/Profiles/Test/BepInEx"
```

After a Release build, run `./.github/scripts/check-harmony.ps1 -Managed "D:/Games/Valheim/valheim_Data/Managed" -BepInEx "D:/Profiles/Test/BepInEx"` in PowerShell 7 to validate patch signatures. Test matching, missing and mismatched versions in both directions before shipping multiplayer changes.

Install [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/) in the test profile. Copy `.local/bin/Mermaids/Release/netstandard2.1/Mermaids.dll` into the test profile's `BepInEx/plugins`. The plugin embeds the compressed rig and animations from `src/model/siren.bin.gz`, the item meshes and icons from `src/model/rewards.bin.gz` and the sound bank from `src/audio/Sounds.bin`. All resources are embedded.

## Verify changes

Run the tests and include the results in your pull request. For gameplay changes, describe the scenario, expected result and what you tested in solo or multiplayer. Update both languages in README.md for any player-facing changes.

For timing measurements, run `dotnet run -c Release --project tests/Tests.csproj -- --measure`.

The optional physics probe in `tests/probe/Probe.csproj` uses the same build properties. Only install Probe.dll alongside Mermaids on an isolated test server with a disposable world. It creates a physics scene, measures contact and motion, writes results and quits the process. It cannot verify live input, waves or network latency.

## Packaging

Build Release first. This generates `.local/README-Thunderstore.md` from README.md with absolute preview URLs. The Thunderstore CLI configuration in `thunderstore.toml` uses the root README, the package icon and the compiled DLL. Check the version against the plugin attribute and project file. Verify that both trailer previews are hosted before publishing. Keep local builds, test profiles and generated configs out of version control.

### Bundled source

Keep the original licenses with the source in `src/third-party/`. Include only required notices in the release ZIP. Review the license when adding or updating a component.

| Component | Upstream | License |
| --- | --- | --- |
| LocalizationManager | [blaxxun-boop](https://github.com/blaxxun-boop/LocalizationManager) | [MIT-0](src/third-party/LocalizationManager/LICENSE.txt) |
| ServerSync | [blaxxun-boop](https://github.com/blaxxun-boop/ServerSync) | [MIT-0](src/third-party/ServerSync/LICENSE.txt) |
| ConditionalConfigSync adapter | [shudnal](https://github.com/shudnal/ConditionalConfigSync) | [Unlicense](src/third-party/ConditionalConfigSync/LICENSE.txt) |

## Translations

Group player-facing strings by purpose. Keep names, descriptions and lore together in the same order across languages.

Keep the embedded dictionaries in `src/translations/` in sync. Use unique `mermaids_` keys without a leading dollar sign. For each setting, add a label and a description using the lowercased group and key with spaces replaced by underscores, for example `mermaids_config_song_radius` and `mermaids_config_song_radius_desc`. Keep the BepInEx identifiers stable. The English description also supplies the generated config comment.

The vendored [LocalizationManager v1.3](https://github.com/blaxxun-boop/LocalizationManager/tree/1bf7659b84dc9336572ff3300b61780893de78de) uses Valheim's language change event and a Harmony delegate for the private AddWord method. The Mermaids adaptation reads only `Mermaids.<Language>.yml` from the BepInEx config directory and overlays known keys on embedded translations. The Thunderstore dependency `ValheimModding-YamlDotNet-16.3.1` supplies YamlDotNet 16.3.0 at runtime. Keep `YamlDotNetVersion` in Directory.Build.props aligned with the upstream library in the shared package. Ship only Mermaids.dll in the plugins folder.

## Versioning

Mermaids follows [Semantic Versioning 2.0.0](https://semver.org/). Choose the release version by comparing all planned changes with the latest published release. Use the highest required bump and reset all lower components to zero.

The public API covers the BepInEx plugin ID, documented configuration keys and their accepted values and meanings, translation override filenames and keys, and prefab IDs used in saved worlds and inventories. Compatible upgrades must keep existing saves and settings usable, either directly or through automatic migration. Internal C# types, Harmony patches and network messages are implementation details.

| Bump | When to use it | Example from 1.0.0 |
| --- | --- | --- |
| MAJOR | An incompatible change to the public API | 2.0.0 removes a saved item ID without migration. |
| MINOR | A backward-compatible feature or public API deprecation | 1.1.0 adds languages and local YAML overrides. |
| PATCH | Backward-compatible fixes only | 1.0.1 corrects a tooltip or fixes a crash. |

Assess dependency changes by their effect on the public API. Document any manual upgrade steps in the changelog. Adding YamlDotNet for translations fits the 1.1.0 feature release.

Multiplayer requires the same Mermaids version on the server and every client, including the patch number. Update them together.

## Changelog

### Writing an entry

On a feature branch, you may draft entries under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md) or add them directly to the target version. Before merging into `release/X.Y.Z`, move any draft entries into `## [X.Y.Z]` and remove the draft heading. Reuse the version section if it already exists.

**Release branches and `main` must never contain `## [Unreleased]`, even when empty.**

Use `## [X.Y.Z] - In development` until the release is finalized. Keep the newest version first.

Add one bullet per change. Start with a type emoji and a **two- or three-word summary** in bold. Describe the effect on players or server admins in **120 characters or fewer**. Only the text after the bold summary counts toward this limit.

Example from version 1.0.0

```markdown
- ✨ **Siren encounters** Sirens spawn in the Swamp and Mistlands. Ocean spawns are optional.
```

| Emoji | Release heading |
| --- | --- |
| ⚠️ | Breaking changes |
| ✨ | Added |
| 🔄 | Changed |
| ⏳ | Deprecated |
| 🐛 | Fixed |
| 🗑️ | Removed |
| 🔒 | Security |

Use **Deprecated** for features that still work but are scheduled for removal. Name the replacement and explain how to migrate before removal.

### Preparing release notes

Before merging a release branch into `main`, finalize the version section on the release branch. Replace `In development` with the release date in `YYYY-MM-DD` format. Link the version to the GitHub comparison between the previous and current release tags. Link the first version to its GitHub release.

```markdown
## [1.1.0](https://github.com/odin-sons/mermaids/compare/v1.0.0...v1.1.0) - YYYY-MM-DD
```

1. Open with one short paragraph summarizing the release. Mention any required upgrade action first.
2. Group entries by type under the `###` headings listed above. Put `### Breaking changes` first when applicable. Omit empty sections.
3. For each breaking change, explain who is affected and what to do before upgrading. Include backup, migration and verification steps where needed to prevent breakage or data loss. Use separate numbered steps for longer instructions.

## Release workflow

Review the scope in [Plan releases](https://github.com/orgs/odin-sons/projects/3/views/2).
Prefix the milestone title with a two-digit sequence number so groups sort in release
order, for example `01 · v1.1.0`, `02 · v1.2.0` and `10 · v1.10.0`. Keep the Git tag
in `vX.Y.Z` format. Before tagging, review outstanding
issues and test results. Move deferred work to a later milestone or the backlog.

Choose the [release version](#versioning) and create a branch such as `release/1.1.0` from `main`. Branch features from that release branch and merge them back into it. Merge the reviewed release into `main` before tagging.

Name branches linked to an issue `<type>/<task-id>-<short-description>`. Use the issue number without `#` and a short lowercase description with hyphens, for example `feature/4-server-settings`.

To show the branch under **Development**, [create it from the issue](https://docs.github.com/en/issues/tracking-your-work-with-issues/using-issues/creating-a-branch-for-an-issue) before the first push. Select the published release branch as its source. For example, run `gh issue develop 4 --base release/1.1.0 --name feature/4-server-settings` and verify with `gh issue develop 4 --list`. If work started locally, fetch and compare the remote branch before pushing the local commits. Avoid recreating a branch that already exists on GitHub.

Pushes to branches and pull requests run CI without publishing credentials. CI runs the console tests, downloads Valheim dedicated server references through anonymous SteamCMD, verifies the BepInExPack checksum, builds Release and validates the TCLI archive. The `mermaids-release` artifact contains the installable ZIP and draft notes. Only the standard configuration is published.

Set these GitHub Actions secrets before tagging a release.

| Secret | Purpose |
| --- | --- |
| `VIRUSTOTAL_API_KEY` | Submit the public release ZIP and check the scan verdict |
| `THUNDERSTORE_API_TOKEN` | Publish as Odin_Sons on Thunderstore |
| `HEXIUM_API_TOKEN` | Publish as Odin_Sons on Hexium |

1. Prepare the [versioned changelog](#changelog) on the release branch before requesting merge approval.
2. Match the numeric version in src/Mermaids.csproj, the BepInPlugin attribute in src/Plugin.cs and thunderstore.toml. Use three components without suffixes.
3. To verify locally after building Release, install TCLI with `dotnet tool install --global tcli --version 0.2.4` and run `./.github/scripts/package.ps1 -Tag vX.Y.Z` in PowerShell 7 with the actual version. Inspect .local/release/. No upload occurs.
4. Only when ready to publish, push a `vX.Y.Z` tag pointing to the reviewed commit. The tag runs CI again. A clean VirusTotal scan of the exact ZIP is required before Thunderstore, Hexium and GitHub Releases run in order. GitHub uses its automatic token with write access only in the final job.
5. If a later job fails, check the stores for a completed submission and re-run only failed jobs in the same workflow run. Do not move a released tag or overwrite a published version.
6. After publication, link the GitHub release in the milestone description and close
   the milestone. Update the [current release board](https://github.com/orgs/odin-sons/projects/3/views/1)
   filter using the full next milestone title, for example `milestone:"02 · v1.2.0"`,
   and save the view.

After the Hexium upload, [Hexium metadata](.github/workflows/hexium-metadata.yml) sets the install location to both client and server and replaces the editable tags. Maintain the tag list in that workflow. To update the existing listing without uploading a ZIP, run **Actions → Hexium metadata → Run workflow** on `main`. Manage the license on Hexium separately.
