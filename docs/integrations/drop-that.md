# Mermaids 1.1.0 · Drop That

[Server guide](../server-guide.md) · [Prefab IDs](../server-guide.md#prefab-ids)

Mermaids supplies native Valheim drops. Install [Drop That](https://thunderstore.io/c/valheim/p/ASharpPen/Drop_That/) on the server and each client only if you want to edit them. In multiplayer, edit the **server's** `BepInEx/config/drop_that.character_drop.cfg`. In solo play, edit the local copy. The server sends its rules to connected clients.

## Reading a section name

Drop That uses `[CreaturePrefab.RowID]` for [character drops](https://github.com/ASharpPen/Valheim.DropThat/wiki/CharacterDrop-Configuration). In `[Siren.1]`, `Siren` selects the creature and `1` selects the **second** row because numbering starts at zero. That row contains `Bloodbag`. The ID stays the same for every star level. Set amounts with `AmountMin` and `AmountMax`.

Use an existing ID to edit that row. For example, `Enable = false` under `[Siren.1]` removes bloodbags and leaves `[Siren.5]` pointing to the Siren Necklace. Use an unused ID and specify `PrefabName` to add a reward. We chose `100` to leave space after the six defaults. It has no special meaning.

## Default rows

These indices apply to Mermaids 1.1.0. Check the row order again if another mod rebuilds the table. The chance column gives the configured value for an unstarred Siren. Valheim uses a counter for rare drops, so short runs can differ from the listed percentages. The last two columns indicate which multipliers apply.

| Section | Prefab | Amount | Chance | Stars | World resource rate |
| --- | --- | ---: | ---: | --- | --- |
| `[Siren.0]` | `AmberPearl` | 1–2 | 100% | Yes | Yes |
| `[Siren.1]` | `Bloodbag` | 1–2 | 100% | Yes | Yes |
| `[Siren.2]` | `Ruby` | 1 | 25% | Yes | Yes |
| `[Siren.3]` | `SilverNecklace` | 1 | 40% | No | No |
| `[Siren.4]` | `TrophySirenTail` | 1 | 20% | No | No |
| `[Siren.5]` | `SirenNecklace` | 1 | 8% | No | No |

With vanilla level rules, one star doubles the first two quantities to 2–4 and changes the Ruby roll to 50% for two rubies. A world resource multiplier changes quantities. At ×2 an unstarred Siren can drop 2–6 pearls because Valheim scales a floating-point roll and rounds it.

## Guarantee a necklace, remove bloodbags and add coins

Back up the file. Merge only the sections you want. If another rule already uses index 100, choose an unused index for the new row. Keep Drop That's table-clearing options off to retain unspecified drops.

```ini
[Siren.1]
Enable = false

[Siren.5]
ChanceToDrop = 100

[Siren.100]
PrefabName = Coins
AmountMin = 7
AmountMax = 7
ChanceToDrop = 100
ScaleByLevel = false
DisableResourceModifierScaling = true
```

**Use `Enable = false` to remove a row.** In Valheim 1.0.32 with Drop That 3.1.7 and the default rare-drop counter, `ChanceToDrop = 0` produced a drop on every test roll. The same behavior occurred on a vanilla boar.

For a range at the normal resource rate, `AmountMin = 3` and `AmountMax = 6` yielded 3–5 pearls on `[Siren.0]`. At ×2 resources the same bounds yielded 6–12. For a fixed amount, set both bounds equal and disable both scaling options as in the coin example.

## Replace a trophy with a player-only reward

This separate example removes the original trophy roll and adds a new row using a Mermaids item. If combining examples, use a different free index for the second addition.

```ini
[Siren.4]
Enable = false

[Siren.100]
PrefabName = TrophySirenTail
AmountMin = 2
AmountMax = 2
ChanceToDrop = 100
ScaleByLevel = false
DisableResourceModifierScaling = true
ConditionKilledByEntityType = Player
```

## Verify and undo

Run `dropthat:reload` in the solo console or restart the server and reconnect. Kill a fresh Siren. With CLLC, check the [loot mode](cllc.md#keep-mermaids-quantity-rules) first. The first example should give one Siren Necklace and seven coins without a bloodbag under vanilla scaling. The second should give two tails on a player kill. Check the ground and inventory. Restore the backup and reload to undo the changes. If another mod edits drops, check the result with just Mermaids and Drop That first.

## Other loot mods

We tested the coin example with Drop That 3.1.7 and each of the following mods separately on Valheim 1.0.32 with BepInExPack 5.4.2360. All three combinations removed bloodbags. These results cover the default settings of the other mod. Custom rules targeting the same row can change the outcome.

| Additional mod | No stars | One star |
| --- | --- | --- |
| WackysDatabase 2.6.14 | 7 coins, 1 necklace | 7 coins, 1 necklace |
| Epic Loot 0.16.4 | 7 coins, 1 necklace | 7 coins, 1 necklace |
| CLLC 5.0.7 | 7 coins, 1 necklace | 14 coins, 2 necklaces |
