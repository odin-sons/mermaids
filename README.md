# Mermaids

[![CI](https://github.com/odin-sons/mermaids/actions/workflows/ci.yml/badge.svg)](https://github.com/odin-sons/mermaids/actions/workflows/ci.yml)
[![Publish](https://github.com/odin-sons/mermaids/actions/workflows/publish.yml/badge.svg)](https://github.com/odin-sons/mermaids/actions/workflows/publish.yml)
[![VirusTotal](https://img.shields.io/badge/VirusTotal-scanned_every_release-blue?logo=virustotal)](https://github.com/odin-sons/mermaids/releases/latest)

<details name="mermaids-language" open>
<summary>English</summary>

**Mermaids** adds the **Siren** to Valheim. She attacks swimmers and ship crews and can drag players underwater.

[![Watch the Mermaids trailer on YouTube (38 seconds, English and Russian audio)](media/trailer-en.jpg)](https://www.youtube.com/watch?v=znh6Jxjg8kw)

### Encounters

Look for Sirens along Swamp shores with access to deep water. They can lure you from the shallows or pull you off a low rock or platform. Without nearby shallows or a ship ladder, swimmers can still be attacked, but Sirens cannot pull them closer or drag them underwater. They can also sing from the side of a moving boat. Lightning deals 1.5× damage by default.

- **Song** draws players toward the Siren. Taking the helm or holding fast protects you from the song.
- **Ship attacks** include rocking the hull and pulling exposed players overboard. Face the Siren and block the grab. A parry also stuns her. A strong roll can break a player's grip.
- **Close combat** includes tail strikes, poison attacks and grabs. Hold jump for 1.8 seconds or swim away to escape an underwater grab.
- **Nets** can be blocked or parried. Once caught, start a melee swing with a cutting, piercing or lightning weapon to escape. Area attacks do not cut the net. Lightning damage travels back to the Siren.
- **Loot** at the default resource rate includes 1–2 amber pearls, 1–2 bloodbags and a 25% chance of a ruby. A silver necklace (40%) is a separate valuable.
- **Reinforcements.** By default, the Siren directs up to four nearby leeches to attack the player. If none are available, she summons up to three.

### Siren rewards

Each row rolls separately. These are the defaults for an unstarred Siren at the standard resource rate. **Scaling** means stars and world resource rates can affect the drop.

| Prefab ID | Amount | Chance | Scaling |
| --- | ---: | ---: | --- |
| `AmberPearl` | 1–2 | 100% | Yes |
| `Bloodbag` | 1–2 | 100% | Yes |
| `Ruby` | 1 | 25% | Yes |
| `SilverNecklace` | 1 | 40% | No |
| `TrophySirenTail` | 1 | 20% | No |
| `SirenNecklace` | 1 | 8% | No |

**Siren Tail** is a trophy for an item stand. **Siren Necklace** is a trinket that doubles your base drying rate. Heat bonuses are additive. Rain and immersion still refresh Wet. At full adrenaline, Second Wind restores 35 stamina if Wet. The meter also resets when dry.

### Installation

1. Install [BepInExPack for Valheim](https://github.com/AzumattDev/BepInEx) and [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/) on the server and each client. Mod managers install both dependencies automatically. For a manual installation, copy the contents of the YamlDotNet package’s `plugins` folder into `BepInEx/plugins/`.
2. Install **Mermaids** through your mod manager or copy `Mermaids.dll` to `BepInEx/plugins/`. In multiplayer, the server and every client must run the same Mermaids version. The check runs before world entry even without ConditionalConfigSync.
3. Start the game or server once to create `BepInEx/config/Odin_Sons.Mermaids.cfg`.

With passive enemies enabled, the Siren retaliates against her attacker and loses track after 30 seconds without seeing or hearing them. Rocking still affects the entire ship.

### Translations

Mermaids uses your Valheim language for in-game text and Configuration Manager settings and tooltips.

<details>
<summary>Supported languages (24)</summary>

- [English](https://github.com/odin-sons/mermaids/blob/main/src/translations/English.yml) (original)
- [Русский](https://github.com/odin-sons/mermaids/blob/main/src/translations/Russian.yml) (original)
- [Čeština](https://github.com/odin-sons/mermaids/blob/main/src/translations/Czech.yml) (AI-assisted)
- [Dansk](https://github.com/odin-sons/mermaids/blob/main/src/translations/Danish.yml) (AI-assisted)
- [Deutsch](https://github.com/odin-sons/mermaids/blob/main/src/translations/German.yml) (AI-assisted)
- [Español](https://github.com/odin-sons/mermaids/blob/main/src/translations/Spanish.yml) (AI-assisted)
- [Français](https://github.com/odin-sons/mermaids/blob/main/src/translations/French.yml) (AI-assisted)
- [Italiano](https://github.com/odin-sons/mermaids/blob/main/src/translations/Italian.yml) (AI-assisted)
- [Magyar](https://github.com/odin-sons/mermaids/blob/main/src/translations/Hungarian.yml) (AI-assisted)
- [Nederlands](https://github.com/odin-sons/mermaids/blob/main/src/translations/Dutch.yml) (AI-assisted)
- [Norsk bokmål](https://github.com/odin-sons/mermaids/blob/main/src/translations/Norwegian.yml) (AI-assisted)
- [Polski](https://github.com/odin-sons/mermaids/blob/main/src/translations/Polish.yml) (AI-assisted)
- [Português do Brasil](https://github.com/odin-sons/mermaids/blob/main/src/translations/Portuguese_Brazilian.yml) (AI-assisted)
- [Português de Portugal](https://github.com/odin-sons/mermaids/blob/main/src/translations/Portuguese_European.yml) (AI-assisted)
- [Suomi](https://github.com/odin-sons/mermaids/blob/main/src/translations/Finnish.yml) (AI-assisted)
- [Svenska](https://github.com/odin-sons/mermaids/blob/main/src/translations/Swedish.yml) (AI-assisted)
- [Türkçe](https://github.com/odin-sons/mermaids/blob/main/src/translations/Turkish.yml) (AI-assisted)
- [Ελληνικά](https://github.com/odin-sons/mermaids/blob/main/src/translations/Greek.yml) (AI-assisted)
- [Українська](https://github.com/odin-sons/mermaids/blob/main/src/translations/Ukrainian.yml) (AI-assisted)
- [ไทย](https://github.com/odin-sons/mermaids/blob/main/src/translations/Thai.yml) (AI-assisted)
- [한국어](https://github.com/odin-sons/mermaids/blob/main/src/translations/Korean.yml) (AI-assisted)
- [简体中文](https://github.com/odin-sons/mermaids/blob/main/src/translations/Chinese.yml) (AI-assisted)
- [繁體中文](https://github.com/odin-sons/mermaids/blob/main/src/translations/Chinese_Trad.yml) (AI-assisted)
- [日本語](https://github.com/odin-sons/mermaids/blob/main/src/translations/Japanese.yml) (AI-assisted)

Valheim uses one Spanish translation for Spain and Latin America.

</details>

**Can you review a translation in your language?** Check whether the wording sounds natural and matches the terms Valheim uses. Even one item name or tooltip helps.

[Send a correction, share a review or add a language](https://github.com/odin-sons/mermaids/issues/new?template=translation.yml) or message **fogrew** directly. You can write in your own language and paste the text or a screenshot. No YAML editing is required.

#### Custom translations

Create `BepInEx/config/Mermaids.<Language>.yml` to change a few lines or replace an entire translation. The keys and comments in the generated `.cfg` stay in English.

For a full translation or a new language, copy the [English template](https://github.com/odin-sons/mermaids/blob/main/src/translations/English.yml) to `BepInEx/config/Mermaids.Romanian.yml`, replacing `Romanian` with the language name used by Valheim. Keep the keys unchanged, translate the values and restart the game. Each player can use a different file.

For a partial override, include just the lines you want to change and restart the game. Missing keys use the bundled translation for your language and then English. For example, this single line in `Mermaids.English.yml` renames the creature.

```yaml
mermaids_siren: "Sea Siren"
```

### Configuration

Edit the `[Siren]` section of the config file while the game or server is stopped. The same settings are available under **Mermaids → Siren** in a configuration manager.

| Setting | Default | Effect |
| --- | --- | --- |
| `Encounter - Biomes` | `Swamp` | Spawn biomes. Sirens need water 2–12 m deep within 48 m of land. |
| `Encounter - ChancePercent` | `20` | Spawn chance (%) every 30 seconds in eligible waters. Set to `0` to disable natural spawns. |
| `Song - Enabled` | `true` | Enables shore, combat and rail songs, including the pull on boats. Braking during rocking depends on `Song - ShipAttraction` alone. |
| `Song - Radius` | `18` | Song range in metres. |
| `Rock - Enabled` | `true` | Roll builds over successive pulls on ships up to 2,000 kg and 8 m wide. Both palms need an unobstructed visible edge within 1.15 m above the water. |
| `Tail - Push` | `12` | Higher values push swimmers farther away. Set to `0` to keep damage without knockback. |
| `Tail - Radius` | `1.85` | Strike range in metres. Above 1.85 m, hits can reach beyond the visible tail. |
| `Wail - Prefabs` | `Leech:3` | Use exact prefab names, e.g. `Leech:3, Serpent:1`. In Valheim's console, type `spawn Lee` and press Tab to complete the name without running the command. |
| `Wail - SpawnIfMissing` | `true` | Checks each entry separately. With `Leech:3`, even one nearby leech prevents new leeches from spawning. |
| `Wail - MaxCreatures` | `4` | Limit per call, including nearby wild creatures. |

The file also contains faction, damage, cooldown and individual attack settings. Audio levels are local to each player. Set a volume to `0` to mute that sound.

For Ocean islands, set `Encounter - Biomes = Ocean`. The spawn point itself must be in the Ocean biome. Biome changes affect future spawns. Keep the default `Undead` faction if you want leeches to stay neutral toward the Siren.

A completed kiss poisons the player and drains 25 stamina or 18% of maximum breath with a supported diving mod. Set `Kiss - DrainResource = false` to disable the resource cost.

### Server settings

Mermaids includes [ServerSync](https://github.com/blaxxun-boop/ServerSync). No separate installation is needed. Active [ConditionalConfigSync](https://github.com/shudnal/ConditionalConfigSync) (CCS 1.0.10+) takes priority. We recommend CCS for Hexium modpacks that support it.

To disable Siren song for everyone, edit the server config and restart.

```ini
[General]
Lock Configuration = true

[Siren]
Song - Enabled = false
```

Clients follow the server on each connection. A client with CCS can join a ServerSync server without disabling CCS or restarting Valheim. A CCS server requires CCS on every client. Leaving restores local gameplay settings. Audio, language and diagnostics stay local throughout.

[Server guide](https://github.com/odin-sons/mermaids/blob/HEAD/docs/server-guide.md) · Prefab IDs, console commands, encounter settings and spawn conditions.

### Optional integrations

- [Drop That](https://thunderstore.io/c/valheim/p/ASharpPen/Drop_That/) edits the six rows above, numbered `[Siren.0]` through `[Siren.5]`. To remove the Siren Necklace, set `Enable = false` under `[Siren.5]`. A zero chance can still drop the item. [Drop That examples](https://github.com/odin-sons/mermaids/blob/HEAD/docs/integrations/drop-that.md).
- [Creature Level and Loot Control](https://valheim.hexium.gg/mods/Smoothbrain/CreatureLevelAndLootControl) can multiply rare drops on starred creatures, including necklaces. Check the [loot mode](https://github.com/odin-sons/mermaids/blob/HEAD/docs/integrations/cllc.md#keep-mermaids-quantity-rules) before tuning quantities.
- [Epic Loot](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/) 0.16.4 automatically assigned a separate loot table to the Siren in our tests. Check for an existing entry before adding a patch. [Reward chances](https://github.com/odin-sons/mermaids/blob/HEAD/docs/integrations/epic-loot.md).
- Use [BetterDiving](https://github.com/humansandbag/Valheim-Better-Diving-Mod) (HumanSandbag, MainStreetGaming), **VBDiving** (VitByr) or **SwimmingReworked** (Dzk) for oxygen loss during the Siren's kiss. Without a diving mod, the kiss drains stamina.

### Removal

Back up the world and characters, leave the water, save and exit. Remove the mod from the server and all clients. Test a copy of the world first. Summoned creatures can persist, so keep any mods that provide them installed. An in-game uninstall and reload test is pending.

### Contact

[Mermaids on GitHub](https://github.com/odin-sons/mermaids) · [GPL-3.0-or-later](https://github.com/odin-sons/mermaids/blob/HEAD/LICENSE.md)

The author uses **fogrew** on all social platforms. For detailed logs, set `Log level = Debug` under `[1 - Logging]` and enable Debug in the BepInEx disk log. For a timestamped combat and camera trace, enable `Encounter diagnostics` at Info level in the same section. This local option defaults to off. Disable it after testing. For bug reports, include the mod version, steps to reproduce the issue and the relevant lines from `BepInEx/LogOutput.log`.

</details>

<details name="mermaids-language">
<summary>Русский</summary>

**Mermaids** добавляет в Valheim нового водного противника — **сирену**. Она атакует пловцов и экипажи кораблей и может утащить игрока под воду.

[![Смотреть трейлер Mermaids на YouTube (38 секунд, русская и английская озвучка)](media/trailer-ru.jpg)](https://www.youtube.com/watch?v=znh6Jxjg8kw)

### Механики

Ищите сирен у болотистых берегов с выходом к глубокой воде. Сирена может заманить вас с мелководья или стащить с низкого камня или платформы. Если рядом с пловцом нет мелководья или корабельной лестницы, сирена всё ещё может атаковать, но не может притянуть его к себе или утащить под воду. Сирена также может петь, ухватившись за борт движущегося судна. По умолчанию она получает в 1,5 раза больше урона от молний.

- **Пение** притягивает игроков к сирене. Пение не действует на тех, кто держится за поручень или управляет кораблём.
- **Атаки на корабль.** Сирена раскачивает судно и стаскивает игроков за борт. Повернитесь к сирене и заблокируйте захват. Парирование также оглушит её. При сильном крене игрок может потерять опору.
- **Ближний бой.** Сирена бьёт хвостом, отравляет и хватает игроков. Чтобы вырваться из подводного захвата, удерживайте кнопку прыжка 1,8 секунды или плывите от сирены.
- **Сеть** можно заблокировать или парировать. Если вас поймали, начните обычный взмах оружием с режущим, колющим или электрическим уроном. Атаки по площади сеть не режут. Урон молнией передаётся по тросу обратно сирене.
- **Добыча** при обычном количестве ресурсов — 1–2 янтарные жемчужины, 1–2 мешочка с кровью и рубин с вероятностью 25%. Отдельно может выпасть серебряное колье (40%) для продажи.
- **Призыв существ.** По умолчанию сирена направляет на игрока до четырёх пиявок поблизости. Если их рядом нет, она призывает до трёх новых.

### Награды за сирену

Игра рассчитывает каждую строку отдельно. В таблице приведены значения для сирены без звёзд при обычном количестве ресурсов в мире. В последнем столбце указано, влияют ли на добычу звёзды и множитель ресурсов.

| ID предмета | Количество | Шанс | Масштабирование |
| --- | ---: | ---: | --- |
| `AmberPearl` | 1–2 | 100% | Да |
| `Bloodbag` | 1–2 | 100% | Да |
| `Ruby` | 1 | 25% | Да |
| `SilverNecklace` | 1 | 40% | Нет |
| `TrophySirenTail` | 1 | 20% | Нет |
| `SirenNecklace` | 1 | 8% | Нет |

**Хвост сирены** — трофей для стойки. **Ожерелье сирены** — оберег, удваивающий базовую скорость высыхания. Бонус от тепла прибавляется отдельно. Дождь и погружение по-прежнему обновляют состояние «Мокрый». При полной шкале адреналина «Второе дыхание» восстанавливает 35 выносливости в состоянии «Мокрый». Шкала сбрасывается и у сухого игрока.

### Установка

1. Установите [BepInExPack for Valheim](https://github.com/AzumattDev/BepInEx) и [ValheimModding-YamlDotNet](https://thunderstore.io/c/valheim/p/ValheimModding/YamlDotNet/) на сервер и все клиенты. При ручной установке скопируйте содержимое папки `plugins` из пакета YamlDotNet в `BepInEx/plugins/`.
2. Установите **Mermaids** через менеджер модов или скопируйте `Mermaids.dll` в `BepInEx/plugins/`. Для сетевой игры версии Mermaids на сервере и у всех игроков должны совпадать. Проверка выполняется до входа в мир даже без ConditionalConfigSync.
3. Запустите игру или сервер один раз. Мод создаст файл `BepInEx/config/Odin_Sons.Mermaids.cfg`.

В мирах с пассивными врагами сирена отвечает напавшему на неё игроку. Если она не видит и не слышит его 30 секунд, то прекращает преследование. Раскачивание по-прежнему действует на весь корабль.

### Настройка

Закройте игру или остановите сервер и отредактируйте раздел `[Siren]` в файле конфигурации. В менеджере настроек эти параметры находятся в разделе **Mermaids → Сирена**.

| Параметр | По умолчанию | Назначение |
| --- | --- | --- |
| `Encounter - Biomes` | `Swamp` | Биомы появления сирены. Нужна глубина 2–12 м и суша в пределах 48 м. |
| `Encounter - ChancePercent` | `20` | Шанс появления в процентах. Проверка проходит каждые 30 секунд при подходящих условиях. Значение `0` отключает естественное появление. |
| `Song - Enabled` | `true` | Включает пение на берегу, в бою и у борта, включая притягивание кораблей. Торможение при раскачивании регулирует отдельно `Song - ShipAttraction`. |
| `Song - Radius` | `18` | Радиус действия пения в метрах. |
| `Rock - Enabled` | `true` | Сирена постепенно раскачивает суда массой до 2 000 кг и шириной до 8 м, если обеим ладоням доступен открытый край борта не выше 1,15 м над водой. |
| `Tail - Push` | `12` | Чем больше значение, тем дальше удар отбрасывает пловца. При `0` остаётся только урон. |
| `Tail - Radius` | `1.85` | Дальность удара в метрах. При значениях выше 1,85 м хвост может задеть пловца за пределами анимации. |
| `Wail - Prefabs` | `Leech:3` | Точные имена префабов, например `Leech:3, Serpent:1`. Для автодополнения в консоли Valheim наберите `spawn Lee` и нажмите Tab, не нажимая Enter. |
| `Wail - SpawnIfMissing` | `true` | Каждая запись проверяется отдельно. При `Leech:3` достаточно одной пиявки рядом, чтобы новые пиявки не появились. |
| `Wail - MaxCreatures` | `4` | Предел за один призыв с учётом диких существ поблизости. |

Также можно выбрать фракцию, настроить урон и интервалы между атаками, отключить отдельные способности. Громкость каждый игрок настраивает у себя. Значение `0` отключает соответствующий звук.

Для встреч у океанических островов задайте `Encounter - Biomes = Ocean`. Сама точка появления должна находиться в биоме «Океан». Изменение действует на новые появления. Оставьте фракцию `Undead`, чтобы пиявки сохраняли нейтралитет к сирене.

Если сирена успевает поцеловать игрока, она отравляет его и отнимает 25 единиц выносливости или 18% максимального запаса воздуха при наличии совместимого мода. Параметр `Kiss - DrainResource = false` отключает расход выносливости и воздуха.

### Настройки сервера

ServerSync встроен в Mermaids. Если на сервере и у всех игроков активен [ConditionalConfigSync](https://github.com/shudnal/ConditionalConfigSync) (CCS 1.0.10+), он получает приоритет. Для сборок Hexium рекомендуем CCS, если он доступен.

Чтобы отключить пение сирен для всех, в файле сервера задайте `Lock Configuration = true` в разделе `[General]` и `Song - Enabled = false` в разделе `[Siren]`. Перезапустите сервер. Звук, язык и диагностика остаются локальными.

Клиент выбирает механизм сервера при каждом подключении. С установленным CCS можно заходить на серверы с ServerSync без отключения CCS и перезапуска Valheim. Для входа на сервер с CCS он нужен и на клиенте. После выхода восстанавливаются локальные игровые настройки.

[Руководство для администраторов на английском](https://github.com/odin-sons/mermaids/blob/HEAD/docs/server-guide.md) · ID префабов, консольные команды, настройка встреч и условия появления сирен.

### Совместимость с другими модами

- [Drop That](https://thunderstore.io/c/valheim/p/ASharpPen/Drop_That/) позволяет менять шесть строк таблицы выше, от `[Siren.0]` до `[Siren.5]`. Чтобы убрать ожерелье сирены, задайте `Enable = false` в разделе `[Siren.5]`. При нулевом шансе предмет всё равно может выпасть. [Примеры Drop That](https://github.com/odin-sons/mermaids/blob/HEAD/docs/integrations/drop-that.md).
- [Creature Level and Loot Control](https://valheim.hexium.gg/mods/Smoothbrain/CreatureLevelAndLootControl) может увеличивать количество редких предметов у звёздных сирен, в том числе ожерелий. Перед настройкой проверьте [режим добычи](https://github.com/odin-sons/mermaids/blob/HEAD/docs/integrations/cllc.md#keep-mermaids-quantity-rules).
- [Epic Loot](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/) 0.16.4 в наших тестах автоматически назначил сирене отдельную таблицу добычи. Перед добавлением патча проверьте, есть ли уже запись для сирены. [Шансы наград](https://github.com/odin-sons/mermaids/blob/HEAD/docs/integrations/epic-loot.md).
- С одним из модов [BetterDiving](https://github.com/humansandbag/Valheim-Better-Diving-Mod) (HumanSandbag, MainStreetGaming), **VBDiving** (VitByr) или **SwimmingReworked** (Dzk) поцелуй сирены расходует кислород. Без мода на погружение расходуется выносливость.

### Удаление

Сделайте резервную копию мира и персонажей, выйдите из воды, сохраните игру и закройте её. Удалите мод с сервера и у всех игроков. Сначала проверьте загрузку копии мира. Призванные существа могут остаться, поэтому сохраните моды, которые их добавляют. Загрузка мира после удаления мода ещё не проверена в игре.

### Связь с автором

[Mermaids на GitHub](https://github.com/odin-sons/mermaids) · [GPL-3.0-or-later](https://github.com/odin-sons/mermaids/blob/HEAD/LICENSE.md)

Ник автора во всех соцсетях — **fogrew**. Также можно написать в [Discord OdinSons](https://discord.gg/eTteBxWcfu).

Для подробного журнала задайте `Log level = Debug` в разделе `[1 - Logging]` и включите запись Debug в файл в настройках BepInEx. Для записи боя, положения камеры и тумана с отметками времени включите `Encounter diagnostics` в том же разделе на уровне Info. Эта локальная настройка по умолчанию выключена. Отключите её после проверки. Если нашли ошибку, укажите версию мода, шаги для воспроизведения и приложите соответствующие строки из `BepInEx/LogOutput.log`.

</details>
