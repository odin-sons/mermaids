# Mermaids

[![CI](https://github.com/odin-sons/mermaids/actions/workflows/ci.yml/badge.svg)](https://github.com/odin-sons/mermaids/actions/workflows/ci.yml)
[![Publish](https://github.com/odin-sons/mermaids/actions/workflows/publish.yml/badge.svg)](https://github.com/odin-sons/mermaids/actions/workflows/publish.yml)
[![VirusTotal](https://img.shields.io/badge/VirusTotal-scanned_every_release-blue?logo=virustotal)](https://github.com/odin-sons/mermaids/releases/latest)

<details name="mermaids-language" open>
<summary>English</summary>

**Mermaids** adds the **Siren** to Valheim. She attacks swimmers and ship crews and can drag players underwater. The mod supports solo and multiplayer games, with English and Russian text.

[![Watch the Mermaids trailer on YouTube (38 seconds, English and Russian audio)](media/trailer-en.jpg)](https://www.youtube.com/watch?v=znh6Jxjg8kw)

### Encounters

Look for Sirens in shallow water with access to the open sea in the Swamp and Mistlands. They can also sing from the side of a moving boat. Lightning deals 1.5× damage by default.

- **Song** draws players toward the Siren. Taking the helm or holding fast protects you from the song.
- **Ship attacks** include rocking the hull and pulling exposed players overboard. Face the Siren and raise a parry-capable weapon or shield just before her hands reach you. A strong roll can break a player's grip.
- **Close combat** includes tail strikes, poison attacks and grabs. Hold jump for 1.8 seconds or swim away to escape an underwater grab.
- **Nets** can be parried. Once caught, start a melee swing with a cutting, piercing or lightning weapon to escape. Area attacks do not cut the net. Lightning damage travels back to the Siren.
- **Loot** at the default resource rate includes 1–2 amber pearls, 1–2 bloodbags and a 25% chance of a ruby. A silver necklace (40%) is a separate valuable.
- **Reinforcements.** By default, the Siren directs up to four nearby leeches to attack the player. If none are available, she summons up to three.

### Siren rewards

All three drops roll independently. Their chances and quantities do not scale with stars or world resource rates by default.

| Item | Chance | Use |
| --- | ---: | --- |
| Siren Tail | 20% | Trophy for an item stand |
| Siren Necklace | 8% | Trinket. Doubles your base drying rate. At full adrenaline, Second Wind restores 35 stamina if Wet. The meter also resets when dry. Heat bonuses are additive. Rain and immersion still refresh Wet. |

### Installation

1. Install [BepInExPack for Valheim](https://github.com/AzumattDev/BepInEx) and [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/) on the server and each client. Mod managers install both dependencies automatically. For a manual installation, copy the contents of the YamlDotNet package’s `plugins` folder into `BepInEx/plugins/`.
2. Install **Mermaids** through your mod manager or copy `Mermaids.dll` to `BepInEx/plugins/`. In multiplayer, the server and every client must run the same Mermaids version. The check runs before world entry even without ConditionalConfigSync.
3. Start the game or server once to create `BepInEx/config/Odin_Sons.Mermaids.cfg`.

With passive enemies enabled, the Siren retaliates against her attacker and loses track after 30 seconds without seeing or hearing them. Rocking still affects the entire ship.

### Translations

Mermaids follows the language selected in Valheim. English and Russian are included in the DLL, including setting names and tooltips in Configuration Manager. The keys and comments in the generated `.cfg` stay in English.

To add a language, copy the [English template](https://github.com/odin-sons/mermaids/blob/main/src/translations/English.yml) to `BepInEx/config/Mermaids.German.yml`, replacing `German` with the language name used by Valheim. Keep the keys unchanged, translate the values and restart the game. Each player can use a different file.

For a partial override, include just the lines you want to change. Missing keys use the bundled translation for your language and then English. For example, this single line in `Mermaids.English.yml` renames the creature.

```yaml
mermaids_siren: "Sea Siren"
```

### Configuration

Edit the `[Siren]` section of the config file while the game or server is stopped. The same settings are available under **Mermaids → Siren** in a configuration manager.

| Setting | Default | Effect |
| --- | --- | --- |
| `Encounter - Biomes` | `Swamp, Mistlands` | Biomes where Sirens can spawn. `Ocean` enables open water spawns. |
| `Encounter - ChancePercent` | `20` | Spawn chance (%) every 30 seconds in eligible waters. Set to `0` to disable natural spawns. |
| `Song - Enabled` | `true` | Enables shore, combat and rail songs, including the pull on boats. Braking during rocking depends on `Song - ShipAttraction` alone. |
| `Song - Radius` | `18` | Song range in metres. |
| `Rock - Enabled` | `true` | Set to `false` to disable ship rocking. |
| `Tail - Push` | `12` | Higher values push swimmers farther away. Set to `0` to keep damage without knockback. |
| `Tail - Radius` | `1.85` | Strike range in metres. Above 1.85 m, hits can reach beyond the visible tail. |
| `Wail - Prefabs` | `Leech:3` | Creature names and counts, for example `Leech:3, Serpent:1`. |
| `Wail - MaxCreatures` | `4` | Limit per call, including nearby wild creatures. |

The file also contains faction, damage, cooldown and individual attack settings. Audio levels are local to each player. Set a volume to `0` to mute that sound.

To restrict encounters to the open sea, set `Encounter - Biomes = Ocean`. Biome changes affect future spawns. Keep the default `Undead` faction if you want leeches to stay neutral toward the Siren.

A completed kiss poisons the player and drains 25 stamina or 18% of maximum breath with a supported diving mod. Set `Kiss - DrainResource = false` to disable the resource cost.

### Optional integrations

- [ConditionalConfigSync](https://github.com/shudnal/ConditionalConfigSync) (shudnal) lets the server control gameplay settings. Install it on the server and every client and keep **Lock Configuration** enabled. Without it, match gameplay settings manually.
- Use [BetterDiving](https://github.com/humansandbag/Valheim-Better-Diving-Mod) (HumanSandbag, MainStreetGaming), **VBDiving** (VitByr) or **SwimmingReworked** (Dzk) for oxygen loss during the Siren's kiss. Without a diving mod, the kiss drains stamina.

### Removal

Back up the world and characters, leave the water, save and exit. Remove the mod from the server and all clients. Test a copy of the world first. Summoned creatures can persist, so keep any mods that provide them installed. An in-game uninstall and reload test is pending.

### Contact

[Mermaids on GitHub](https://github.com/odin-sons/mermaids) · [GPL-3.0-or-later](https://github.com/odin-sons/mermaids/blob/HEAD/LICENSE.md)

The author uses **fogrew** on all social platforms. For detailed logs, set `Log level = Debug` under `[1 - Logging]` and enable Debug in the BepInEx disk log. For a timestamped combat and camera trace, enable `Encounter diagnostics` at Info level in the same section. This local option defaults to off. Disable it after testing. For bug reports, include the mod version, steps to reproduce the issue and the relevant lines from `BepInEx/LogOutput.log`.

</details>

<details name="mermaids-language">
<summary>Русский</summary>

**Mermaids** добавляет в Valheim нового водного противника — **сирену**. Она атакует пловцов и экипажи кораблей и может утащить игрока под воду. Мод поддерживает одиночную и сетевую игру. Языки интерфейса — русский и английский.

[![Смотреть трейлер Mermaids на YouTube (38 секунд, русская и английская озвучка)](media/trailer-ru.jpg)](https://www.youtube.com/watch?v=znh6Jxjg8kw)

### Механики

Ищите сирен на мелководье с выходом в открытое море на Болотах и в Туманных землях. Сирена также может петь, ухватившись за борт движущегося судна. По умолчанию она получает в 1,5 раза больше урона от молний.

- **Пение** притягивает игроков к сирене. Пение не действует на тех, кто держится за поручень или управляет кораблём.
- **Атаки на корабль.** Сирена раскачивает судно и стаскивает игроков за борт. Чтобы парировать захват, повернитесь к сирене и поднимите щит или оружие с возможностью парирования перед самым касанием её рук. При сильном крене игрок может потерять опору.
- **Ближний бой.** Сирена бьёт хвостом, отравляет и хватает игроков. Чтобы вырваться из подводного захвата, удерживайте кнопку прыжка 1,8 секунды или плывите от сирены.
- **Сеть** можно парировать. Если вас поймали, начните обычный взмах оружием с режущим, колющим или электрическим уроном. Атаки по площади сеть не режут. Урон молнией передаётся по тросу обратно сирене.
- **Добыча** при обычном количестве ресурсов — 1–2 янтарные жемчужины, 1–2 мешочка с кровью и рубин с вероятностью 25%. Отдельно может выпасть серебряное колье (40%) для продажи.
- **Призыв существ.** По умолчанию сирена направляет на игрока до четырёх пиявок поблизости. Если их рядом нет, она призывает до трёх новых.

### Награды за сирену

Шанс каждого предмета рассчитывается отдельно. По умолчанию звёзды и множитель ресурсов мира не влияют на количество и вероятность выпадения этих трёх предметов.

| Предмет | Шанс | Применение |
| --- | ---: | --- |
| Хвост сирены | 20% | Трофей для стойки |
| Ожерелье сирены | 8% | Оберег. Удваивает базовую скорость высыхания. При полной шкале адреналина «Второе дыхание» восстанавливает 35 выносливости в состоянии «Мокрый». Шкала сбрасывается и у сухого игрока. Бонус от тепла прибавляется отдельно. Дождь и погружение по-прежнему обновляют состояние «Мокрый». |

### Установка

1. Установите [BepInExPack for Valheim](https://github.com/AzumattDev/BepInEx) и [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/) на сервер и все клиенты. При ручной установке скопируйте содержимое папки `plugins` из пакета YamlDotNet в `BepInEx/plugins/`.
2. Установите **Mermaids** через менеджер модов или скопируйте `Mermaids.dll` в `BepInEx/plugins/`. Для сетевой игры версии Mermaids на сервере и у всех игроков должны совпадать. Проверка выполняется до входа в мир даже без ConditionalConfigSync.
3. Запустите игру или сервер один раз. Мод создаст файл `BepInEx/config/Odin_Sons.Mermaids.cfg`.

В мирах с пассивными врагами сирена отвечает напавшему на неё игроку. Если она не видит и не слышит его 30 секунд, то прекращает преследование. Раскачивание по-прежнему действует на весь корабль.

### Настройка

Закройте игру или остановите сервер и отредактируйте раздел `[Siren]` в файле конфигурации. В менеджере настроек эти параметры находятся в разделе **Mermaids → Сирена**.

| Параметр | По умолчанию | Назначение |
| --- | --- | --- |
| `Encounter - Biomes` | `Swamp, Mistlands` | Биомы появления сирены. `Ocean` разрешает появление в открытом море. |
| `Encounter - ChancePercent` | `20` | Шанс появления в процентах. Проверка проходит каждые 30 секунд при подходящих условиях. Значение `0` отключает естественное появление. |
| `Song - Enabled` | `true` | Включает пение на берегу, в бою и у борта, включая притягивание кораблей. Торможение при раскачивании регулирует отдельно `Song - ShipAttraction`. |
| `Song - Radius` | `18` | Радиус действия пения в метрах. |
| `Rock - Enabled` | `true` | Значение `false` отключает раскачивание корабля. |
| `Tail - Push` | `12` | Чем больше значение, тем дальше удар отбрасывает пловца. При `0` остаётся только урон. |
| `Tail - Radius` | `1.85` | Дальность удара в метрах. При значениях выше 1,85 м хвост может задеть пловца за пределами анимации. |
| `Wail - Prefabs` | `Leech:3` | Имена и количество существ, например `Leech:3, Serpent:1`. |
| `Wail - MaxCreatures` | `4` | Предел за один призыв с учётом диких существ поблизости. |

Также можно выбрать фракцию, настроить урон и интервалы между атаками, отключить отдельные способности. Громкость каждый игрок настраивает у себя. Значение `0` отключает соответствующий звук.

Чтобы сирены появлялись только в океане, задайте `Encounter - Biomes = Ocean`. Изменение действует на новые появления. Оставьте фракцию `Undead`, чтобы пиявки сохраняли нейтралитет к сирене.

Если сирена успевает поцеловать игрока, она отравляет его и отнимает 25 единиц выносливости или 18% максимального запаса воздуха при наличии совместимого мода. Параметр `Kiss - DrainResource = false` отключает расход выносливости и воздуха.

### Совместимость с другими модами

- [ConditionalConfigSync](https://github.com/shudnal/ConditionalConfigSync) (shudnal) позволяет управлять игровыми настройками с сервера. Установите его на сервере и у всех игроков и оставьте **Lock Configuration** включённым. Без него настройки нужно согласовать вручную.
- С одним из модов [BetterDiving](https://github.com/humansandbag/Valheim-Better-Diving-Mod) (HumanSandbag, MainStreetGaming), **VBDiving** (VitByr) или **SwimmingReworked** (Dzk) поцелуй сирены расходует кислород. Без мода на погружение расходуется выносливость.

### Удаление

Сделайте резервную копию мира и персонажей, выйдите из воды, сохраните игру и закройте её. Удалите мод с сервера и у всех игроков. Сначала проверьте загрузку копии мира. Призванные существа могут остаться, поэтому сохраните моды, которые их добавляют. Загрузка мира после удаления мода ещё не проверена в игре.

### Связь с автором

[Mermaids на GitHub](https://github.com/odin-sons/mermaids) · [GPL-3.0-or-later](https://github.com/odin-sons/mermaids/blob/HEAD/LICENSE.md)

Ник автора во всех соцсетях — **fogrew**. Также можно написать в [Discord OdinSons](https://discord.gg/eTteBxWcfu).

Для подробного журнала задайте `Log level = Debug` в разделе `[1 - Logging]` и включите запись Debug в файл в настройках BepInEx. Для записи боя, положения камеры и тумана с отметками времени включите `Encounter diagnostics` в том же разделе на уровне Info. Эта локальная настройка по умолчанию выключена. Отключите её после проверки. Если нашли ошибку, укажите версию мода, шаги для воспроизведения и приложите соответствующие строки из `BepInEx/LogOutput.log`.

</details>
