# Mermaids 1.1.0 server guide

[Server settings](#server-settings) · [Finding a Siren](#finding-a-siren) · [Spawn checks](#how-natural-spawns-work) · [Prefab IDs](#prefab-ids) · [Mod guides](#optional-mod-guides)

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
- **Ocean islands.** Check [how natural spawns work](#how-natural-spawns-work) before changing the spawn chance. In a vanilla world, `Ocean` alone may yield no encounters. If the spawn site belongs to Plains, include `Plains` even if the adjacent deep water is Ocean. Nearby land and shallows can belong to other biomes.
- **Disable natural spawns.** Set `Encounter - ChancePercent = 0`. Existing Sirens remain and console spawning still works.
- **Swimmer safety.** If a swimmer has neither shallow water nor an active boarding ladder within 48 m, Sirens can still attack but cannot pull them closer or drag them underwater. The climbable storage boxes from Longship Upgrades do not count as boarding ladders. The check samples nearby terrain without testing a route or remaining stamina. A submerged shelf or a ship can qualify for rest without enabling natural spawns. A low rock or platform can expose a standing player to a grab over deep water. Ships retain their own attacks.
- **Check reinforcements.** Leave `Wail - Enabled` and `Wail - SpawnIfMissing` on. Stay in the water. A Siren can summon new creatures only while targeting a swimmer. A nearby wild leech prevents another group of leeches from spawning. The default `Wail - MaxCreatures = 4` includes eligible nearby wild creatures. Space, water depth and player bases can also limit the group. Use exact prefab IDs and counts from 1 to 12, separated by commas for multiple species. Clear the list to disable summons.

## Finding a Siren

Start on the **Swamp coast**. Swamp is the default for new configurations. Upgrades keep your biome choices. A Siren that spawned offshore can start singing when she reaches the shallows.

### How natural spawns work

Mermaids adds one Siren rule to Valheim’s world spawner. Valheim decides when to try and where to look. Mermaids can reject an unsuitable spot. It never schedules a second attempt of its own.

| Step | Who checks it? | What happens? |
| --- | --- | --- |
| 1. Try an encounter | Valheim | The default rule gives a 20% chance every 30 seconds in eligible zones. Population limits still apply. |
| 2. Pick a spot | Valheim | The game checks the selected biome, base protection and other placement rules. A failed check ends the test for that spot. |
| 3. Check the coast | Mermaids | The water must be 2–12 m deep. Within 48 m there must be both dry ground and shallows up to 0.8 m deep. |
| 4. Check for a way out | Mermaids | At least one straight stretch of water must let the Siren swim toward deeper water. This keeps her out of isolated pools and narrow ditches. |
| 5. Spawn the Siren | Valheim | If the spot passes and the remaining game rules allow it, Valheim creates the Siren. |

**Why a 100% chance can still produce no Sirens.** A steep island can have dry land nearby but no shallows. A swamp pool can have shallows but no deep exit. Raising the chance only changes the roll in step 1.

For the exit check, Mermaids samples 12 directions. At least one must reach water 3.25 m deep or deeper at 36 m. Every metre along that line, the water must be at least 1.6 m deep at the sample and at four points 1 m around it. This checks the shape of the seabed. It does not test collisions with objects or look for winding routes.

**What counts as shore?** Mermaids checks terrain height. A floating platform or a decorative rock alone cannot supply dry land. A ship ladder can help a swimmer escape after an encounter starts, but it cannot make a spawn site valid.

The extra checks apply only to `Siren` positions evaluated by Valheim’s world spawner, including rules edited with [Spawn That or Expand World Data](integrations/custom-spawns.md). They leave other creatures alone. The console command `spawn Siren` bypasses these checks.

[ESP](https://github.com/JereKuusela/valheim-esp#creature-spawning) shows the zone rule. The actual position and level can vary. Choose one tool to edit a given rule. With Spawn That, export the current world spawners again after changing the mod list. Reusing an old numeric index can create a second rule. With Expand World Data, check the Siren entry in `expand_spawns.yaml`. Test each tool separately.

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
