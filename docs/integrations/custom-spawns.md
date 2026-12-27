# Mermaids 1.1.0 · Custom Siren spawns

[Server guide](../server-guide.md) · [Finding a Siren](../server-guide.md#finding-a-siren)

Use the [built-in settings](../server-guide.md#server-settings) for a biome change or a lower encounter chance. To force a particular level or interval, choose **one** of the following tools. Both examples edit the same world spawn rule. The short intervals and 100% chance are for testing in a disposable world.

## Prepare a test world

1. Install Mermaids and its dependencies on the server and client. Add either Spawn That 1.2.20 or Expand World Data 1.86.0 with its dependencies. Use matching versions. These examples target Valheim 1.0.32.
2. Start once to generate the configuration. Stop the game and server. Back up the world and the affected files under `BepInEx/config`. Edit the server files in multiplayer or the local files in solo play.
3. In `Odin_Sons.Mermaids.cfg`, change the existing keys below. Restart. Mermaids registers a disabled rule named `Mermaids_Swamp`. The chosen tool will enable and edit that rule. Leave level and spawn overrides from other mods off during the test.

```ini
[Siren]
Encounter - Biomes = Swamp
Encounter - ChancePercent = 0
```

## Spawn That 1.2.20

In `spawn_that.cfg`, under `[WorldSpawner]`, keep `AlwaysAppend` and `ClearAllExisting` false. Set `WriteSpawnTablesToFileBeforeChanges` and `WriteSpawnTablesToFileAfterChanges` to true. Load the world and check the pre-change world spawner export under `BepInEx/Debug`. Find the section for `Siren`. Stop the server.

Edit `spawn_that.world_spawners_advanced.cfg`. **Replace 57 with your exported index.** Recheck it after changing the mod list. If the entry is missing, stop and check the Mermaids startup log. An incorrect index can change an unrelated creature or add another rule.

```ini
[WorldSpawner.57]
Name=Mermaids_Swamp
PrefabName=Siren
Enabled=True
SpawnChance=100
LevelMin=2
LevelMax=2
SpawnInterval=3
```

Restart and join the server. Check the **connected client**'s `BepInEx/Debug/spawn_that.world_spawners_post_changes.txt` for one Siren rule. In our dedicated test the server export still showed the disabled defaults, while the connected client applied the override. Expect one star (level 2, 360 HP with default health) and a three-second interval.

## Expand World Data 1.86.0

A spawn rule tells Valheim where and how often to try creating a creature. The prefab is the creature itself. Being able to summon `Siren` from the console only confirms the prefab loaded.

In `expand_world_data.cfg`, set `Spawn data = On` under `[3. Data]`. Load the world and stop the server. In `expand_world/expand_spawns.yaml`, replace only the existing Siren entry. Keep the rest of the generated list intact. If your file predates Mermaids, back it up and compare it with a fresh export from a disposable profile with the same mods.

```yaml
- prefab: Siren
  enabled: true
  name: Mermaids_Swamp
  spawnChance: 100
  minLevel: 3
  maxLevel: 3
  biome: Swamp
  maxSpawned: 1
  spawnInterval: 2
  minAltitude: -6
  maxAltitude: -1.2
  spawnDistance: 95
  spawnRadiusMin: 12
  spawnRadiusMax: 30
  groupRadius: 3
```

Restart and look for two stars (level 3, 540 HP with default health) and a two-second interval. This example uses Expand World Data alone. Expand World Prefabs is a separate mod.

## Check the result and roll back

We tested the examples separately in solo play and with one client on a dedicated server. Both runs for each tool produced the expected level and health with one Siren rule in the zone. On the dedicated server, only the server had the custom spawn file.

Swim near an unprotected Swamp coast. Use a fresh zone with no existing Siren nearby. Wait for a natural encounter. A console spawn skips the rule. Check the stars and whether the Siren responds to you. The interval controls attempts. Even at 100%, the game can reject every candidate.

Both examples retain the water check. A candidate needs 2–12 m of water, both dry terrain and shallow water within 48 m and a straight passage at least 1.6 m deep reaching water at least 3.25 m deep at 36 m. The same checks apply when a world spawn rule selects a custom biome. The Mermaids biome setting lists vanilla biomes only. Changing the biome name or widening the altitude range cannot bypass the habitat checks. The check samples terrain and cannot guarantee a path around logs or structures.

Stop the server and restore the chosen tool's files from backup. Remove only files created for this test. Restart with the Mermaids chance still at zero and check that no new natural Sirens appear. Existing creatures may remain. Use a fresh test world or restore the original world backup before testing the other tool. Restore the original Mermaids settings and restart to resume regular encounters.

These examples cover world spawns only. They do not provide permanent guards, fixed spawn points or an automatic cleanup command for existing creatures. Avoid editing the same rule with both tools or using global creature removal commands on a live world.
