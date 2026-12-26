# Changelog

## [1.1.0] - In development

- ✨ **22 new translations** In-game text and Configuration Manager now support 24 languages.

- 🔄 **Tail strike range** Hits now use the full configured radius. Keep 1.85 m to match the animation.

- Mermaids now requires ValheimModding-YamlDotNet on clients and servers. Mod managers install it automatically.
- Added YAML translations for creatures, items, effects and Configuration Manager. Players can add a language or override individual lines in `BepInEx/config/Mermaids.<Language>.yml`.
- Removed an obsolete compatibility warning from the mod listing.

## [1.0.0]

Initial release of Mermaids.

- Added the Siren to the Swamp and Mistlands, with optional Ocean spawns.
- Added songs, nets, underwater grabs, ship rocking and overboard attacks. Players can use handholds and parries to resist attacks.
- Added the Siren Tail trophy, the Siren Necklace trinket with Second Wind, silver necklaces, amber pearls, bloodbags and rubies.
- Added configurable abilities, summons, audio and English and Russian localization.
- Added multiplayer support with matching versions required on the server and all clients. ConditionalConfigSync is optional.
