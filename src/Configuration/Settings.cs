using BepInEx.Configuration;
using BepInEx.Logging;
using ConditionalConfigSyncAPI;

namespace Siren
{
    internal static partial class Settings
    {
        // Only individual biome bits are exposed as checkboxes.
        [System.Flags]
        internal enum SpawnBiomes
        {
            Meadows = (int)Heightmap.Biome.Meadows,
            BlackForest = (int)Heightmap.Biome.BlackForest,
            Swamp = (int)Heightmap.Biome.Swamp,
            Mountain = (int)Heightmap.Biome.Mountain,
            Plains = (int)Heightmap.Biome.Plains,
            Mistlands = (int)Heightmap.Biome.Mistlands,
            AshLands = (int)Heightmap.Biome.AshLands,
            DeepNorth = (int)Heightmap.Biome.DeepNorth,
            Ocean = (int)Heightmap.Biome.Ocean,
        }

        internal static ConfigEntry<SpawnBiomes> Biomes;
        internal static ConfigEntry<Character.Faction> Faction;

        internal static bool Allows(Heightmap.Biome biome) =>
            (Biomes.Value & (SpawnBiomes)(int)biome) != 0;

        internal const string Section = "Siren";

        internal static string Key(string group, string key) => group + " - " + key;

        internal enum Threshold
        {
            Fatal = 1,
            Error = 2,
            Warning = 4,
            Message = 8,
            Info = 16,
            Debug = 32,
        }

        internal static ConfigEntry<bool> Logging,
            Diagnostics;
        internal static ConfigEntry<Threshold> Verbosity;

        internal static void BindLogging(ConfigFile file)
        {
            const string section = "1 - Logging";
            Logging = file.Bind(section, "Enabled", true, Describe("Logging", "Enabled", null, 2));
            Diagnostics = file.Bind(
                section,
                "Encounter diagnostics",
                false,
                Describe("Logging", "Encounter diagnostics", null, 0)
            );
            Verbosity = file.Bind(
                section,
                "Log level",
                Threshold.Info,
                Describe("Logging", "Log level", null, 1)
            );
        }

        internal static ConfigEntry<bool> ShoreGrab;
        internal static ConfigEntry<bool> Net;
        internal static ConfigEntry<bool> OffensiveCall;
        internal static ConfigEntry<bool> SpawnLeeches;
        internal static ConfigEntry<bool> Song;
        internal static ConfigEntry<bool> Grab;
        internal static ConfigEntry<bool> Kiss;
        internal static ConfigEntry<bool> Turn;
        internal static ConfigEntry<bool> Interrupt;
        internal static ConfigEntry<bool> Flank;
        internal static ConfigEntry<bool> Rock;
        internal static ConfigEntry<bool> Tail;
        internal static ConfigEntry<bool> Wail;
        internal static ConfigEntry<bool> Shore;
        internal static ConfigEntry<bool> Drain;
        internal static ConfigEntry<bool> ShipSong;
        internal static ConfigEntry<bool> Snatch;
        internal static ConfigEntry<bool> RailSong;
        internal static ConfigEntry<bool> BreakGrip;
        internal static ConfigEntry<float> EdgeDistance;
        internal static ConfigEntry<float> EdgeSpeed;
        internal static ConfigEntry<float> EdgeDelay;
        internal static ConfigEntry<float> Drift;
        internal static ConfigEntry<float> Brake;
        internal static ConfigEntry<float> Chance;
        internal static ConfigEntry<float> Speed;
        internal static ConfigEntry<float> Poison;
        internal static ConfigEntry<float> SongRadius;
        internal static ConfigEntry<float> Pull;
        internal static ConfigEntry<float> SongDelay;
        internal static ConfigEntry<float> GrabDelay;
        internal static ConfigEntry<float> Oxygen;
        internal static ConfigEntry<float> Stamina;
        internal static ConfigEntry<float> Slip;
        internal static ConfigEntry<float> RockAngle;
        internal static ConfigEntry<float> RockDamage;
        internal static ConfigEntry<float> RockDelay;
        internal static ConfigEntry<float> TailDamage;
        internal static ConfigEntry<float> TailForce;
        internal static ConfigEntry<float> TailRange;
        internal static ConfigEntry<float> TailDelay;
        internal static ConfigEntry<float> HealthThreshold;
        internal static ConfigEntry<float> CallRange;
        internal static ConfigEntry<float> CallDelay;
        internal static ConfigEntry<float> FlankDuration;
        internal static ConfigEntry<float> Resistance;
        internal static ConfigEntry<int> MaxLeeches;
        internal static ConfigEntry<string> SummonList;
        internal static Summons Roster;
        internal static ConfigEntry<bool> UnderwaterKiss;
        static readonly System.Collections.Generic.Dictionary<Cue, ConfigEntry<int>> volumes =
            new System.Collections.Generic.Dictionary<Cue, ConfigEntry<int>>();

        internal static float Volume(Cue cue) => volumes[cue].Value / 100f;

        internal static int VolumeRevision { get; private set; }

        static void BindVolumes(ConfigFile file)
        {
            void Level(Cue cue, string key, int initial)
            {
                var entry = sync.Bind(
                    file,
                    Section,
                    Key("Audio", key),
                    initial,
                    Describe("Audio", key, new AcceptableValueRange<int>(0, 100)),
                    SyncMode.AlwaysClientControlled,
                    false
                );
                volumes[cue] = entry;
                entry.SettingChanged += (_, __) => VolumeRevision++;
            }
            Level(Cue.Song, "Siren Song", 62);
            Level(Cue.Hum, "Shore Humming", 21);
            Level(Cue.Cry, "Interrupted Kiss", 62);
            UnderwaterKiss = sync.Bind(
                file,
                Section,
                Key("Audio", "Underwater Kiss"),
                true,
                Describe("Audio", "Underwater Kiss"),
                SyncMode.AlwaysClientControlled,
                false
            );
            Level(Cue.Kiss, "Tidal Kiss", 65);
            Level(Cue.Wail, "Leech Call", 74);
            Level(Cue.Rock, "Ship Rocking", 62);
            Level(Cue.Tail, "Tail Strike", 72);
            Level(Cue.Dive, "Swimmer Grab", 56);
            Level(Cue.Snatch, "Sailor Snatch", 63);
            Level(Cue.NetCast, "Net Cast", 59);
            Level(Cue.NetCatch, "Net Catch", 64);
        }

        static ConfigSync sync;

        internal static void Bind(ConfigFile file, string guid, string version, ManualLogSource log)
        {
            ConfigMigration.Migrate(file, log);
            sync = new ConfigSync(
                guid,
                "Mermaids",
                version,
                version,
                modRequired: true,
                logger: log
            );
            sync.BindLocking(
                file,
                "General",
                "Lock Configuration",
                true,
                Describe("General", "Lock Configuration")
            );
            const SyncMode policy = SyncMode.AlwaysServerControlled;
            ConfigEntry<bool> Toggle(string group, string key = "Enabled") =>
                sync.Bind(file, Section, Key(group, key), true, Describe(group, key), policy);
            ConfigEntry<float> Number(
                string group,
                string key,
                float value,
                float min,
                float max
            ) =>
                sync.Bind(
                    file,
                    Section,
                    Key(group, key),
                    value,
                    Describe(group, key, new AcceptableValueRange<float>(min, max)),
                    policy
                );

#if OCEAN_DEFAULT
            const SpawnBiomes defaults =
                SpawnBiomes.Swamp | SpawnBiomes.Mistlands | SpawnBiomes.Ocean;
#else
            const SpawnBiomes defaults = SpawnBiomes.Swamp | SpawnBiomes.Mistlands;
#endif
            Biomes = sync.Bind(
                file,
                Section,
                Key("Encounter", "Biomes"),
                defaults,
                Describe("Encounter", "Biomes", null, 100),
                policy
            );
            Faction = sync.Bind(
                file,
                Section,
                Key("Encounter", "Faction"),
                Character.Faction.Undead,
                Describe("Encounter", "Faction", null, 99),
                policy
            );
            Chance = Number("Encounter", "ChancePercent", 20, 0, 100);
            Speed = Number("Encounter", "SwimSpeed", 2.1f, .4f, 5);
            Shore = Toggle("Encounter", "ShoreAmbush");
            Song = Toggle("Song");
            RailSong = Toggle("Song", "AtRail");
            BreakGrip = Toggle("Rock", "BreakGrip");
            ShipSong = Toggle("Song", "ShipAttraction");
            Drift = Number("Song", "DriftSpeed", .85f, 0, 2);
            Brake = Number("Song", "Brake", .45f, 0, .8f);
            Net = Toggle("Net");
            SongRadius = Number("Song", "Radius", 18, 4, 36);
            Pull = Number("Song", "PullSpeed", 3.9f, .1f, 7);
            SongDelay = Number("Song", "Cooldown", 18, 5, 120);
            ShoreGrab = Toggle("Grab", "ShoreGrab");
            Grab = Toggle("Grab");
            GrabDelay = Number("Grab", "Cooldown", 4.5f, 1, 90);
            Resistance = Number("Grab", "ResistanceSeconds", 1.8f, .5f, 3.8f);
            Interrupt = Toggle("Grab", "InterruptShriek");
            Kiss = Toggle("Kiss");
            Turn = Toggle("Kiss", "LockYaw");
            Poison = Number("Kiss", "Poison", 23, 0, 100);
            Drain = Toggle("Kiss", "DrainResource");
            Oxygen = Number("Kiss", "OxygenPercent", 18, 0, 100);
            Stamina = Number("Kiss", "Stamina", 25, 0, 150);
            Flank = Toggle("Flank");
            FlankDuration = Number("Flank", "Duration", 8.2f, 2, 20);
            Rock = Toggle("Rock");
            Slip = Number("Rock", "SlideSpeed", 2.4f, 0, 5);
            RockAngle = Number("Rock", "RollDegrees", 20, 3, 25);
            RockDamage = Number("Rock", "DamagePerCycle", 8, 0, 60);
            RockDelay = Number("Rock", "Cooldown", 26, 8, 180);
            Snatch = Toggle("Snatch");
            EdgeDistance = Number("Snatch", "EdgeDistance", .78f, .15f, 1.25f);
            EdgeSpeed = Number("Snatch", "PullSpeed", 4.2f, 1, 7);
            EdgeDelay = Number("Snatch", "Cooldown", 8, 3, 60);
            Tail = Toggle("Tail");
            TailDamage = Number("Tail", "Damage", 19, 0, 100);
            TailForce = Number("Tail", "Push", 12, 0, 40);
            TailRange = Number("Tail", "Radius", Rules.DefaultTailRadius, 1, 6);
            TailDelay = Number("Tail", "Cooldown", 10, 2, 90);
            SummonList = sync.Bind(
                file,
                Section,
                Key("Wail", "Prefabs"),
                "Leech:3",
                Describe("Wail", "Prefabs"),
                policy
            );
            void ReadRoster() =>
                Roster = Summons.Parse(
                    SummonList.Value,
                    item => log.LogWarning("Ignored invalid or duplicate summon entry: " + item)
                );
            ReadRoster();
            SummonList.SettingChanged += (_, __) => ReadRoster();
            Wail = Toggle("Wail");
            OffensiveCall = Toggle("Wail", "OffensiveCall");
            SpawnLeeches = Toggle("Wail", "SpawnIfMissing");
            HealthThreshold = Number("Wail", "HealthPercent", 35, 1, 100);
            CallRange = Number("Wail", "Radius", 30, 3, 60);
            CallDelay = Number("Wail", "Cooldown", 45, 5, 240);
            MaxLeeches = sync.Bind(
                file,
                Section,
                Key("Wail", "MaxCreatures"),
                4,
                Describe("Wail", "MaxCreatures", new AcceptableValueRange<int>(1, 12)),
                policy
            );
            BindVolumes(file);
            log.LogInfo("ConditionalConfigSync active: " + sync.IsActive);
        }
    }
}
