# Changelog

This changelog is inspired by [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Mermaids follows [Semantic Versioning 2.0.0](https://semver.org/).

## [Unreleased]

- 🌊 **Swamp encounters** — Valheim controls natural spawns. Sirens need a deep-water exit and can sing when they reach shore.
- 🧜 **Standalone Siren** — Sirens now use their own prefab and keep their existing spawn ID.

## [1.1.0] - In development

**Manual upgrades** require [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/). Copy its `plugins` contents into `BepInEx/plugins/` on the server and each client. Mod managers handle this automatically.

Mermaids now supports 24 languages, custom translations and a wider range of tail strikes.

### Added

- 🔌 **Connection details** — Missing CCS notices include additional unmatched ServerSync IDs when available.
- ✨ **Server settings** Built-in ServerSync syncs gameplay by default. Active ConditionalConfigSync takes priority.
- ✨ **Connection checks** Clients with CCS can also join ServerSync servers without restarting Valheim.
- ✨ **22 new translations** In-game text and Configuration Manager now support 24 languages.
- ✨ **Custom translations** Add or override text in `BepInEx/config/Mermaids.<Language>.yml`.

### Changed

- ⚓ **Ship rocking** — Sirens build up each swing and need a reachable rail on a light, narrow enough hull.
- 🛡️ **Shield defense** — Block grabs and nets. Valheim and installed mods determine when a block becomes a parry.
- 🔄 **New dependency** Mermaids now uses the shared `ValheimModding-YamlDotNet` package to load translations.
- 🔄 **Tail strike range** Hits now use the full configured radius. Keep 1.85 m to match the animation.

### Removed

- 🗑️ **Compatibility warning** Removed an outdated warning from the mod listing.

## [1.0.0](https://github.com/odin-sons/mermaids/releases/tag/v1.0.0) - 2026-12-24

Mermaids introduces the Siren, whose song draws swimmers and sailors into danger. Defeat her to claim her tail or a necklace that grants Second Wind.

### Added

- ✨ **Siren encounters** Sirens spawn in the Swamp and Mistlands. Ocean spawns are optional.
- ✨ **Underwater attacks** Sirens lure swimmers with song, cast nets and drag victims underwater.
- ✨ **Ship attacks** Sirens rock ships and pull sailors overboard. Hold on or parry to stay aboard.
- ✨ **Siren rewards** Collect the Siren Tail trophy or equip the Siren Necklace trinket for Second Wind.
- ✨ **Other loot** Sirens can also drop silver necklaces, amber pearls, bloodbags and rubies.
- ✨ **Siren settings** Customize abilities, summons and audio.
- ✨ **Language support** Play in English or Russian.
- ✨ **Multiplayer support** The server and all clients must run the same mod version. ConditionalConfigSync is optional.
