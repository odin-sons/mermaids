using BepInEx.Configuration;

namespace Siren
{
    internal static partial class Settings
    {
        static ConfigDescription Describe(
            string group,
            string key,
            string text,
            AcceptableValueBase range = null,
            int? order = null
        ) =>
            new ConfigDescription(
                text,
                range,
                new ConfigurationManagerAttributes(group, key, order)
            );

        sealed class ConfigurationManagerAttributes
        {
            readonly string group,
                key;
            public int? Order { get; }

            public ConfigurationManagerAttributes(string group, string key, int? order)
            {
                this.group = group;
                this.key = key;
                Order = order;
            }

            static bool Russian =>
                Localization.instance != null
                && Localization.instance.GetSelectedLanguage() == "Russian";
            public string Category =>
                !Russian
                    ? null
                    : group switch
                    {
                        "Logging" => "1 - Журнал",
                        "General" => "Общие",
                        _ => "Сирена",
                    };
            public string DispName => Russian ? Label(group, key) : null;
            public string Description => Russian ? Hint(group, key) : null;
        }

        static string Label(string group, string key)
        {
            string prefix = group switch
            {
                "Encounter" => "Встреча",
                "Audio" => "Звук",
                "Song" => "Пение",
                "Grab" => "Захват",
                "Kiss" => "Поцелуй",
                "Flank" => "Обход",
                "Net" => "Сеть",
                "Rock" => "Раскачивание",
                "Snatch" => "Рывок с борта",
                "Tail" => "Хвост",
                "Wail" => "Призыв",
                _ => "",
            };
            string label = key switch
            {
                "Enabled" => "Включить",
                "Log level" => "Уровень журнала",
                "Encounter diagnostics" => "Диагностика боя и камеры",
                "Lock Configuration" => "Блокировка настроек",
                "Biomes" => "Биомы",
                "Faction" => "Фракция",
                "ChancePercent" => "Шанс, %",
                "SwimSpeed" => "Скорость плавания",
                "ShoreAmbush" => "Засада на мелководье",
                "AtRail" => "У борта",
                "ShipAttraction" => "Притяжение лодок",
                "DriftSpeed" => "Скорость сноса",
                "Brake" => "Торможение",
                "Radius" => "Радиус, м",
                "PullSpeed" => "Скорость притяжения",
                "Cooldown" => "Перезарядка, с",
                "ShoreGrab" => "С берега",
                "ResistanceSeconds" => "Время сопротивления, с",
                "InterruptShriek" => "Крик при срыве",
                "LockYaw" => "Разворот жертвы",
                "Poison" => "Урон ядом",
                "DrainResource" => "Расход ресурса",
                "OxygenPercent" => "Потеря воздуха, %",
                "Stamina" => "Потеря выносливости",
                "Duration" => "Длительность, с",
                "BreakGrip" => "Срыв с опоры",
                "SlideSpeed" => "Скорость скольжения",
                "RollDegrees" => "Угол крена",
                "DamagePerCycle" => "Урон за цикл",
                "EdgeDistance" => "Отступ от борта, м",
                "Damage" => "Урон",
                "Push" => "Отталкивание",
                "OffensiveCall" => "В бою",
                "SpawnIfMissing" => "Создавать недостающие виды",
                "HealthPercent" => "Порог здоровья, %",
                "Prefabs" => "Существа и количество",
                "MaxCreatures" => "Общий предел",
                "Siren Song" => "Пение",
                "Shore Humming" => "Напевание у берега",
                "Interrupted Kiss" => "Срыв поцелуя",
                "Underwater Kiss" => "Подводная обработка",
                "Tidal Kiss" => "Поцелуй",
                "Leech Call" => "Призыв",
                "Ship Rocking" => "Раскачивание",
                "Tail Strike" => "Удар хвостом",
                "Swimmer Grab" => "Захват пловца",
                "Sailor Snatch" => "Захват с корабля",
                "Net Cast" => "Бросок сети",
                "Net Catch" => "Захлопывание сети",
                _ => key,
            };
            return prefix.Length == 0 ? label : prefix + " - " + label;
        }

        static string Hint(string group, string key) =>
            key switch
            {
                "Biomes" =>
                    "Отметьте биомы появления. Ocean разрешает встречи в открытом море. Снимите все отметки для отключения.",
                "Faction" =>
                    "Фракция определяет отношение других существ. Пиявки нейтральны к Undead. Сирена продолжает охоту на игроков.",
                "Prefabs" =>
                    "Имена префабов и количество через запятую. Например, Leech:3, Serpent:1. От 1 до 12 каждого вида. Пустая строка отключает призыв.",
                "MaxCreatures" => "Общий предел за один призыв с учётом диких существ.",
                "SpawnIfMissing" =>
                    "Если рядом нет существ указанного вида, они появятся вдалеке. Сохранение и добыча зависят от вида.",
                "ChancePercent" => "Вероятность появления за одну попытку каждые 30 секунд.",
                "ShoreAmbush" => "Засада у берега имеет приоритет перед открытым морем.",
                "Enabled" when group == "Logging" =>
                    "Отключает или включает все сообщения Mermaids на этом клиенте.",
                "Enabled" when group == "Song" =>
                    "Включает четырёхсекундное притягивание песней на берегу и у борта. Требуется и для притягивания кораблей.",
                "Encounter diagnostics" =>
                    "На уровне Info записывает атаки, парирование, скорость притяжения, уровень воды у камеры и туман. Отключите после теста.",
                "Log level" =>
                    "Записывать события выбранного уровня и более важные. Учитываются фильтры BepInEx.",
                "Lock Configuration" =>
                    "Изменять защищённые параметры смогут только сервер и администраторы.",
                "Underwater Kiss" => "Отключите для воспроизведения исходных вариантов.",
                "LockYaw" => "Повернуть персонажа к сирене, сохраняя управление камерой.",
                "DrainResource" => "При поцелуе расходуется воздух или выносливость.",
                "OffensiveCall" => "Призывать помощников против пловцов даже при полном здоровье.",
                "BreakGrip" => "Срывать моряков с опор при сильном крене.",
                "Push" when group == "Tail" =>
                    "Сила отталкивания хвостом. В воде игра получает утроенное значение.",
                "Radius" when group == "Tail" =>
                    "Фактическая дальность ограничена длиной хвоста до 1,85 м.",
                "ResistanceSeconds" =>
                    "Удерживайте прыжок или двигайтесь от сирены, чтобы вырваться. Предел 2,15 с.",
                "ShoreGrab" => "Утащить игрока с берега в воду.",
                "ShipAttraction" => "Притягивать лодки пением и замедлять их у борта.",
                _ when group == "Audio" =>
                    "Громкость в процентах на этом клиенте. Ноль отключает звук.",
                _ => Label(group, key),
            };
    }
}
