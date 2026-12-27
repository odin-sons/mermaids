# Mermaids 1.1.0 server guide

[Server settings](#server-settings) · [Finding a Siren](#finding-a-siren) · [Prefab IDs](#prefab-ids)

## Server settings

Tested on Valheim 1.0.32. The examples below use Mermaids 1.1.0.

Install the same version of Mermaids and its [required dependencies](../README.md#installation) on the server and every client. Start once to generate `BepInEx/config/Odin_Sons.Mermaids.cfg`. Stop the server, back up the file and edit the existing keys in their sections. Restart and reconnect after changing Mermaids settings.

| Who controls it | Settings |
| --- | --- |
| Server | Encounter rules, faction, attacks, damage, cooldowns and reinforcements |
| Each player | Audio, display language, translation overrides and diagnostic logging |

Mermaids includes ServerSync. A server with active ConditionalConfigSync (CCS) requires CCS on every client. A client with CCS can also join a ServerSync server. Mermaids restores local gameplay settings on logout.

### Restrict encounters to the ocean

This example locks gameplay settings for regular players, disables singing and restricts natural encounters to coastal water classified as Ocean. It also asks for two leeches when a Siren calls for help.

```ini
[General]
Lock Configuration = true

[Siren]
Song - Enabled = false
Encounter - Biomes = Ocean
Encounter - ShoreAmbush = false
Wail - Prefabs = Leech:2
```

- **Check the lock.** Join as a regular player with singing enabled locally. It should be off on the server and return to the local value after logout. Players can still adjust their own volume.
- **Check encounters.** In a test world, temporarily set `Encounter - ChancePercent = 100` under `[Siren]` and swim near an island with shallow water in the Ocean biome. This guarantees the chance roll only. A Siren still needs a valid site, an eligible player and room under the zone population limit. Restore the default `20` afterwards.
- **Depth range.** Every biome requires water 2–12 m deep and dry terrain within 48 m. The area must also include water up to 0.8 m deep. A cliff without shallows or a level shelf without dry ground does not qualify. A small rock, a floating platform or a ship alone cannot provide a shore. In a vanilla world, `Ocean` alone may yield no encounters. If the spawn site belongs to Plains, include `Plains` even if the adjacent deep water is Ocean. Nearby land and shallows can belong to other biomes.
- **Disable natural spawns.** Set `Encounter - ChancePercent = 0`. Existing Sirens remain and console spawning still works.
- **Swimmer safety.** If a swimmer has neither shallow water nor an active boarding ladder within 48 m, Sirens can still attack but cannot pull them closer or drag them underwater. The climbable storage boxes from Longship Upgrades do not count as boarding ladders. The check samples nearby terrain without testing a route or remaining stamina. A submerged shelf or a ship can qualify for rest without enabling natural spawns. A low rock or platform can expose a standing player to a grab over deep water. Ships retain their own attacks.
- **Check reinforcements.** Leave `Wail - Enabled` and `Wail - SpawnIfMissing` on. Stay in the water. A Siren can summon new creatures only while targeting a swimmer. A nearby wild leech prevents another group of leeches from spawning. The default `Wail - MaxCreatures = 4` includes eligible nearby wild creatures. Space, water depth and player bases can also limit the group. Use exact prefab IDs and counts from 1 to 12, separated by commas for multiple species. Clear the list to disable summons.

## Finding a Siren

On a fresh installation, look along the **Swamp coast**. Existing configurations retain their biome selections. The default world spawn rule uses a 20% roll every 30 seconds. Valheim controls attempts, population and base protection. The default rule looks for water 2–12 m deep with a clear route to deeper water. A Siren can sing when she reaches the shallows.

[ESP](https://github.com/JereKuusela/valheim-esp#creature-spawning) shows the zone rule. The actual position and level can vary. Choose one tool to edit a given rule. With Spawn That, export the current world spawners again after changing the mod list. Reusing an old numeric index can create a second rule. With Expand World Data, check the Siren entry in `expand_spawns.yaml`. Test each tool separately.

To check the creature or its loot immediately, use a solo console command below. This bypasses the encounter rules.

## Prefab IDs

Use these exact names regardless of language. Each spawn command creates an object. Use a disposable **solo** world and test character away from buildings. Developer commands can permanently flag the character for achievements. Launch with `-console`, press F5, enter `devcommands` and follow the in-game confirmation prompt.

| ID | Type | Console check | Expected result |
| --- | --- | --- | --- |
| `Siren` | Hostile creature | `spawn Siren 1 1` | One level 1 Siren. Natural spawn settings do not govern this command. |
| `Siren` | Hostile creature | `spawn Siren 1 2` | One level 2 Siren (one star) with vanilla level rules. |
| `TrophySirenTail` | Trophy | `spawn TrophySirenTail 1` | One Siren Tail for an item stand. |
| `SirenNecklace` | Trinket | `spawn SirenNecklace 1` | One equippable Siren Necklace. |

Direct item spawns skip death loot rolls. To test loot, kill the creature as a player. The necklace applies `Mermaids_SirenNecklace` (Quick Drying) and uses `Mermaids_SecondWind` (Second Wind) at full adrenaline. These are status effects. Internal templates, models and the fishing net visual have no public spawn IDs.

## Optional mod guides

[Drop That](integrations/drop-that.md) · [Creature Level and Loot Control](integrations/cllc.md) · [Epic Loot](integrations/epic-loot.md)

[Custom Siren spawns with Spawn That or Expand World Data](integrations/custom-spawns.md)
