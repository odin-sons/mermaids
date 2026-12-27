# Mermaids 1.1.0 · Creature Level and Loot Control

[Server guide](../server-guide.md) · [Prefab IDs](../server-guide.md#prefab-ids)

Use [Creature Level and Loot Control (CLLC) 5.0.7](https://valheim.hexium.gg/mods/Smoothbrain/CreatureLevelAndLootControl) for the checks below. Install matching versions on the server and clients. The older 4.6.4 build failed to initialize on the tested Valheim 1.0.32 installation with `MissingFieldException` for `ZRoutedRpc.Everybody`. Check the BepInEx startup log first if level settings seem to have no effect.

## How levels and drops interact

Valheim's world spawner now handles natural Sirens. CLLC assigned one star (level 2, 360 HP) in the Swamp test with one star forced. Mermaids still creates reinforcements directly. The level argument in `spawn Siren 1 2` requests one star. CLLC can still apply effects, infusions and loot rules.

- With default health settings the level 1 Siren had **180 HP** and the level 2 Siren had **360 HP**.
- With CLLC's default `CalculateChance` mode, the one-star loot tests yielded up to **two Siren Necklaces** from a successful roll. The trophy stayed at one with `Creatures can drop multiple trophies = Off`. A stack of two does not by itself indicate two death rolls.
- CLLC can apply its own multiplier even when a Drop That row has `ScaleByLevel = false`. Use a fixed test quantity and compare unstarred and starred kills before balancing rare items.

## Reproduce the level test

Use a disposable solo profile with CLLC defaults. Back up both files in `BepInEx/config`. These settings affect other creatures too. In `org.bepinex.plugins.creaturelevelcontrol.cfg`, change the following keys.

```ini
[1 - General]
Use creature configuration yaml = On

[2 - Creatures]
Minimum stars = One
Maximum stars = One
Shift level up chance for no star vanilla creatures = 0
```

In the test profile, use this `CreatureConfig.yml`. Restart, try the [two console levels](../server-guide.md#prefab-ids) and compare with an [ocean encounter](../server-guide.md#restrict-encounters-to-the-ocean). Restore both files and restart afterwards.

```yaml
Siren:
  stars:
    0: [100]
  effect:
    Quick: 100
  infusion:
    Fire: 100
Leech:
  stars:
    0: [100]
```

| Spawn path | Observed level | HP | Effect | Infusion |
| --- | ---: | ---: | --- | --- |
| Ocean Siren (legacy direct spawn) | 1 | 180 | None | Fire |
| Console Siren, requested level 1 | 1 | 180 | None | Fire |
| Console Siren, requested level 2 | 2 | 360 | Quick | Fire |
| Two leeches summoned by the Siren | 1 each | 60 each | None | None |
| Leech created by Valheim's spawn system | 2 | 120 | None | None |

These are observed game values from a scripted run. A test hit starting at 10 blunt damage totaled 10 at level 1 and 15 at level 2, including 8.25 fire damage in both cases. This measures the hit before armor. It does not predict the health lost to a specific Siren attack. Star icons, ownership transfers and reconnects remain unverified.

## Keep Mermaids quantity rules

To leave star scaling to Valheim and the native drops, edit `BepInEx/config/org.bepinex.plugins.creaturelevelcontrol.cfg` and restart. This option affects **all creatures**. Back up your existing settings before changing it.

```ini
[3 - Loot]
Loot system to be used = Vanilla
```

With the [coin example](drop-that.md#guarantee-a-necklace-remove-bloodbags-and-add-coins), compare both console levels. In our test, both dropped seven coins and one Siren Necklace. The one-star Siren still had 360 HP. Restore your previous loot mode and restart to undo the change.
