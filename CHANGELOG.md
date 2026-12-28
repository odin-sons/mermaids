# Changelog

This changelog is inspired by [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Mermaids follows [Semantic Versioning 2.0.0](https://semver.org/).

## [1.1.0](https://github.com/odin-sons/mermaids/compare/v1.0.0...v1.1.0) - 2026-12-28

**Update the server and all clients together.** For manual installs, copy the contents of the [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/) `plugins` folder into `BepInEx/plugins/` on each machine. Mod managers install this dependency automatically.

### Added

- ✨ **Server settings** Clients automatically use the server’s sync method (ServerSync or ConditionalConfigSync) to apply its gameplay settings.
- ✨ **22 new translations** Gameplay and Configuration Manager now support 24 languages.
- ✨ **Custom translations** [Override a few lines or an entire translation](https://github.com/odin-sons/mermaids#custom-translations).
- ✨ **Server guides** [Server setup, prefab IDs and mod guides](https://github.com/odin-sons/mermaids/blob/release/1.1.0/docs/server-guide.md)

### Changed

- 🔄 **World spawns** Valheim now manages Siren spawns. New configs default to Swamp only instead of Swamp and Mistlands.
- 🔄 **Coastal habitat** Sirens spawn in water 2–12 m deep with nearby land, shallows and a clear path to deeper water.
- 🔄 **Ship rocking** Sirens grip the boat’s edge and rock it harder with each pull. They can’t rock boats over 8 m wide or over 2,000 kg.
- 🔄 **Swimmer safety** To give swimmers a chance to escape, Sirens won’t pull them in or under beyond 48 m from shallows or a ship ladder.
- 🔄 **Shore attacks** Sirens can now start singing to lure you in when they reach shore, even if they spawned farther out.
- 🔄 **Shield defense** A regular block can now stop nets and grabs from boats. Parries respect changes to the timing window from other mods.
- 🔄 **Standalone Siren** The Siren prefab no longer depends on the Neck prefab. Existing worlds and commands keep the `Siren` ID.

Existing biome settings still work. We’re leaving the Mistlands and other biomes open for future mermaids. [Which encounters would you like to see?](https://github.com/odin-sons/mermaids/discussions/44)

### Fixed

- 🐛 **Ocean encounters** Sirens no longer spawn in open ocean. If `Ocean` alone yields no encounters, add `Swamp` to `Encounter - Biomes`.
- 🐛 **Tail strike range** Hits now use the full configured radius. Keep 1.85 m to match the animation.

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
