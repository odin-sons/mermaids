# Contributing to Mermaids

Run commands from the repository root with the .NET 9 SDK. The unit tests run without Valheim.

```sh
dotnet run --project tests/Tests.csproj
```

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

## Translations

Keep the embedded dictionaries in `src/translations/` in sync. Use unique `mermaids_` keys without a leading dollar sign. For each setting, add a label and a description using the lowercased group and key with spaces replaced by underscores, for example `mermaids_config_song_radius` and `mermaids_config_song_radius_desc`. Keep the BepInEx identifiers stable. The English description also supplies the generated config comment.

The vendored [LocalizationManager v1.3](https://github.com/blaxxun-boop/LocalizationManager/tree/1bf7659b84dc9336572ff3300b61780893de78de) uses Valheim's language change event and a Harmony delegate for the private AddWord method. The Mermaids adaptation reads only `Mermaids.<Language>.yml` from the BepInEx config directory and overlays known keys on embedded translations. The Thunderstore dependency `ValheimModding-YamlDotNet-16.3.1` supplies YamlDotNet 16.3.0 at runtime. Keep `YamlDotNetVersion` in Directory.Build.props aligned with the upstream library in the shared package. Ship only Mermaids.dll in the plugins folder.

## Release workflow

Create a release branch such as `release/1.1.0` from `main`. Branch features from that release branch and merge them back into it. Merge the reviewed release into `main` before tagging.

Pushes to branches and pull requests run CI without publishing credentials. CI runs the console tests, downloads Valheim dedicated server references through anonymous SteamCMD, verifies the BepInExPack checksum, builds Release and validates the TCLI archive. The `mermaids-release` artifact contains the installable ZIP and draft notes. Only the standard configuration is published.

Set these GitHub Actions secrets before tagging a release.

| Secret | Purpose |
| --- | --- |
| `VIRUSTOTAL_API_KEY` | Submit the public release ZIP and check the scan verdict |
| `THUNDERSTORE_API_TOKEN` | Publish as Odin_Sons on Thunderstore |
| `HEXIUM_API_TOKEN` | Publish as Odin_Sons on Hexium |

1. Keep pending changes under `## [Unreleased]` in CHANGELOG.md. For release, create a nonempty `## [X.Y.Z]` section.
2. Match the numeric version in src/Mermaids.csproj, the BepInPlugin attribute in src/Plugin.cs and thunderstore.toml. Use three components without suffixes.
3. To verify locally after building Release, install TCLI with `dotnet tool install --global tcli --version 0.2.4` and run `./.github/scripts/package.ps1 -Tag vX.Y.Z` in PowerShell 7 with the actual version. Inspect .local/release/. No upload occurs.
4. Only when ready to publish, push a `vX.Y.Z` tag pointing to the reviewed commit. The tag runs CI again. A clean VirusTotal scan of the exact ZIP is required before Thunderstore, Hexium and GitHub Releases run in order. GitHub uses its automatic token with write access only in the final job.
5. If a later job fails, check the stores for a completed submission and re-run only failed jobs in the same workflow run. Do not move a released tag or overwrite a published version.

After the Hexium upload, [Hexium metadata](.github/workflows/hexium-metadata.yml) sets the install location to both client and server and replaces the editable tags. Maintain the tag list in that workflow. To update the existing listing without uploading a ZIP, run **Actions → Hexium metadata → Run workflow** on `main`. Manage the license on Hexium separately.
