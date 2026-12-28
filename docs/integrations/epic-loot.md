# Mermaids 1.1.0 · Epic Loot

[Server guide](../server-guide.md) · [Prefab IDs](../server-guide.md#prefab-ids)

[Epic Loot](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/) 0.16.4 assigned `Siren` to `Tier4Mob` in the test world. **No Mermaids patch is needed with these defaults.** Installing Epic Loot adds a separate reward roll. It leaves the six native rows in place. A Siren Necklace and an Epic Loot item can therefore appear together.

To check your server, load the world once and inspect the server's `BepInEx/config/EpicLoot/baseconfig/loottables.json`. Look for an entry with `"Object": "Siren"`, `"RefObject": "Tier4Mob"` and `"Auto": true`. Epic Loot can recalculate automatic assignments at world load. If the entry is missing, check `Auto Add Creatures To Loot Tables` under `[1 - General]` in `BepInEx/config/randyknapp.mods.epicloot.cfg` and review existing custom rules before adding a mapping. Avoid a second entry for the same creature.

## Check a kill

Kill several ordinary and starred Sirens as a player. Look for the usual pearls and bloodbags alongside any additional reward. In our solo test with the [coin example](drop-that.md#guarantee-a-necklace-remove-bloodbags-and-add-coins), an ordinary Siren dropped `Yellow_Magic_ShardStone` alongside seven coins and a Siren Necklace. On a dedicated server, a one-star Siren dropped `Cyan_Magic_ShardStone` alongside pearls, bloodbags and a Siren Tail. These are examples of possible rewards.

We recorded one Epic Loot death callback per Siren across 21 scripted player kills. The dedicated server runs used one connected client, with seven kills without CLLC and eight with CLLC. Solo runs covered two kills with Drop That and four with CLLC. Each run had one active loot table for `Siren`. Several items from one kill can come from the same roll.

## What the default table rolls

These are the **configured chances of a positive base roll** in the tested Tier4Mob table, before item eligibility, progression and player bonuses. The figures come from the configured weights and star increments. Both the global drop rate and star scaling were 1.

| Stars | Level | Positive base roll |
| ---: | ---: | ---: |
| 0 | 1 | 20% |
| 1 | 2 | 35.2% |
| 2 | 3 | 50.4% |
| 3 | 4 | 70% |

The level 1 table adds 15.2 percentage points per star until level 4, which has its own distribution. Epic Loot draws from `Tier3Everything` and `Tier4Everything`. A successful roll can include bonus items. A kill can still yield only ordinary loot. The native Siren Necklace keeps its own drop rule.
