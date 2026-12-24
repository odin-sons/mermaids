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
            Logging = file.Bind(
                section,
                "Enabled",
                true,
                Describe(
                    "Logging",
                    "Enabled",
                    "Enable Mermaids log messages on this client.",
                    null,
                    2
                )
            );
            Diagnostics = file.Bind(
                section,
                "Encounter diagnostics",
                false,
                Describe(
                    "Logging",
                    "Encounter diagnostics",
                    "Log ability timing, parries, pull speeds, camera water level and fog at Info level. Disable after testing.",
                    null,
                    0
                )
            );
            Verbosity = file.Bind(
                section,
                "Log level",
                Threshold.Info,
                Describe(
                    "Logging",
                    "Log level",
                    "Include this severity and higher. BepInEx listener filters still apply.",
                    null,
                    1
                )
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
            void Level(Cue cue, string key, int initial, string description)
            {
                var entry = sync.Bind(
                    file,
                    Section,
                    Key("Audio", key),
                    initial,
                    Describe(
                        "Audio",
                        key,
                        description + " Local volume in percent. Set to 0 to mute.",
                        new AcceptableValueRange<int>(0, 100)
                    ),
                    SyncMode.AlwaysClientControlled,
                    false
                );
                volumes[cue] = entry;
                entry.SettingChanged += (_, __) => VolumeRevision++;
            }
            Level(
                Cue.Song,
                "Siren Song",
                62,
                "Attraction song at the shore and at the ship's rail."
            );
            Level(Cue.Hum, "Shore Humming", 21, "Quiet humming while waiting in the shallows.");
            Level(
                Cue.Cry,
                "Interrupted Kiss",
                62,
                "Shriek when a grab is interrupted before the kiss."
            );
            UnderwaterKiss = sync.Bind(
                file,
                Section,
                Key("Audio", "Underwater Kiss"),
                true,
                Describe(
                    "Audio",
                    "Underwater Kiss",
                    "Play the underwater mix. Disable to rotate the five original kiss sounds."
                ),
                SyncMode.AlwaysClientControlled,
                false
            );
            Level(Cue.Kiss, "Tidal Kiss", 65, "Poisonous underwater kiss.");
            Level(Cue.Wail, "Leech Call", 74, "Call for reinforcements.");
            Level(Cue.Rock, "Ship Rocking", 62, "Effort and timber creaks while rocking a ship.");
            Level(Cue.Tail, "Tail Strike", 72, "Underwater tail sweep.");
            Level(Cue.Dive, "Swimmer Grab", 56, "Grabbing a swimmer and pulling them underwater.");
            Level(
                Cue.Snatch,
                "Sailor Snatch",
                63,
                "Lunging over the rail to pull a sailor overboard."
            );
            Level(Cue.NetCast, "Net Cast", 59, "The weighted net leaving the Siren's hands.");
            Level(Cue.NetCatch, "Net Catch", 64, "The net closing around the target.");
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
                Describe(
                    "General",
                    "Lock Configuration",
                    "Only the server and its admins may edit locked settings."
                )
            );
            const SyncMode policy = SyncMode.AlwaysServerControlled;
            ConfigEntry<bool> Toggle(string group, string text, string key = "Enabled") =>
                sync.Bind(file, Section, Key(group, key), true, Describe(group, key, text), policy);
            ConfigEntry<float> Number(
                string group,
                string key,
                float value,
                float min,
                float max,
                string text
            ) =>
                sync.Bind(
                    file,
                    Section,
                    Key(group, key),
                    value,
                    Describe(group, key, text, new AcceptableValueRange<float>(min, max)),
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
                Describe(
                    "Encounter",
                    "Biomes",
                    "Natural spawn biomes. Clear all to disable. Ocean permits open water even with ShoreAmbush enabled.",
                    null,
                    100
                ),
                policy
            );
            Faction = sync.Bind(
                file,
                Section,
                Key("Encounter", "Faction"),
                Character.Faction.Undead,
                Describe(
                    "Encounter",
                    "Faction",
                    "Valheim faction for creature relations. The Siren still hunts players. Other factions may make leeches hostile.",
                    null,
                    99
                ),
                policy
            );
            Chance = Number(
                "Encounter",
                "ChancePercent",
                20,
                0,
                100,
                "Chance per 30 seconds in eligible waters."
            );
            Speed = Number(
                "Encounter",
                "SwimSpeed",
                2.1f,
                .4f,
                5,
                "Swimming speed in metres per second."
            );
            Shore = Toggle(
                "Encounter",
                "Wait in coastal shallows and sing before pursuing. Prefer nearby Abomination spawners and submerged altars.",
                "ShoreAmbush"
            );
            Song = Toggle(
                "Song",
                "Enable the four-second lure on shore and at the rail. Required for ship attraction."
            );
            RailSong = Toggle(
                "Song",
                "Reach for the rail and sing to the crew at close range.",
                "AtRail"
            );
            BreakGrip = Toggle(
                "Rock",
                "Dislodge the helmsman and loosen handholds during hard rolls.",
                "BreakGrip"
            );
            ShipSong = Toggle(
                "Song",
                "Attract boats during shore songs and slow them during rail holds. Sails are unaffected.",
                "ShipAttraction"
            );
            Drift = Number(
                "Song",
                "DriftSpeed",
                .85f,
                0,
                2,
                "Target lateral or stationary drift in metres per second."
            );
            Brake = Number(
                "Song",
                "Brake",
                .45f,
                0,
                .8f,
                "Maximum braking acceleration near the singer and during rail holds."
            );
            Net = Toggle(
                "Net",
                "Cast a parryable net at stalled or fleeing targets in the shallows. Slash, pierce, chop, pickaxe or lightning damage cuts the net."
            );
            SongRadius = Number("Song", "Radius", 18, 4, 36, "Hearing range in metres.");
            Pull = Number(
                "Song",
                "PullSpeed",
                3.9f,
                .1f,
                7,
                "Maximum horizontal pull in metres per second."
            );
            SongDelay = Number("Song", "Cooldown", 18, 5, 120, "Seconds between songs.");
            ShoreGrab = Toggle(
                "Grab",
                "Catch a nearby player while stranded on a bank and drag them toward water.",
                "ShoreGrab"
            );
            Grab = Toggle("Grab", "Drag a swimmer underwater. Required for the kiss.");
            GrabDelay = Number("Grab", "Cooldown", 4.5f, 1, 90, "Seconds after release.");
            Resistance = Number(
                "Grab",
                "ResistanceSeconds",
                1.8f,
                .5f,
                3.8f,
                "Continuous effort to escape. Legacy values above 2.15 seconds scale to 60 percent, capped at 2.15."
            );
            Interrupt = Toggle(
                "Grab",
                "Play a shriek on interruption before the kiss.",
                "InterruptShriek"
            );
            Kiss = Toggle("Kiss", "Kiss a submerged captive once.");
            Turn = Toggle(
                "Kiss",
                "Turn the captive body toward the Siren while leaving the camera free.",
                "LockYaw"
            );
            Poison = Number("Kiss", "Poison", 23, 0, 100, "Poison damage per kiss.");
            Drain = Toggle("Kiss", "Drain oxygen or stamina on contact.", "DrainResource");
            Oxygen = Number(
                "Kiss",
                "OxygenPercent",
                18,
                0,
                100,
                "Percentage of maximum air lost on contact with a supported diving mod."
            );
            Stamina = Number(
                "Kiss",
                "Stamina",
                25,
                0,
                150,
                "Stamina cost if no supported oxygen provider is available."
            );
            Flank = Toggle("Flank", "Circle a player after being hit and try a rear grab.");
            FlankDuration = Number(
                "Flank",
                "Duration",
                8.2f,
                2,
                20,
                "Maximum pursuit time in seconds."
            );
            Rock = Toggle("Rock", "Push and pull an occupied ship at close range.");
            Slip = Number(
                "Rock",
                "SlideSpeed",
                2.4f,
                0,
                5,
                "Maximum downhill speed for standing passengers during a strong roll."
            );
            RockAngle = Number(
                "Rock",
                "RollDegrees",
                20,
                3,
                25,
                "Target roll amplitude. The controller brakes near the limit."
            );
            RockDamage = Number(
                "Rock",
                "DamagePerCycle",
                8,
                0,
                60,
                "Blunt hull damage per full push and pull. Three cycles."
            );
            RockDelay = Number("Rock", "Cooldown", 26, 8, 180, "Seconds between attempts.");
            Snatch = Toggle("Snatch", "Reach for an unbraced sailor near the gunwale.");
            EdgeDistance = Number(
                "Snatch",
                "EdgeDistance",
                .78f,
                .15f,
                1.25f,
                "Maximum distance inside the hull edge in metres."
            );
            EdgeSpeed = Number(
                "Snatch",
                "PullSpeed",
                4.2f,
                1,
                7,
                "Peak horizontal pull in metres per second."
            );
            EdgeDelay = Number("Snatch", "Cooldown", 8, 3, 60, "Seconds between attempts.");
            Tail = Toggle("Tail", "Sweep nearby swimmers with the tail.");
            TailDamage = Number("Tail", "Damage", 19, 0, 100, "Blunt damage, before armor.");
            TailForce = Number(
                "Tail",
                "Push",
                12,
                0,
                40,
                "Tail knockback. The native swimming impulse uses three times this value."
            );
            TailRange = Number(
                "Tail",
                "Radius",
                Rules.TailLimit,
                1,
                6,
                "Maximum sweep distance in metres. Values above 1.85 are capped at physical reach."
            );
            TailDelay = Number("Tail", "Cooldown", 10, 2, 90, "Seconds between sweeps.");
            SummonList = sync.Bind(
                file,
                Section,
                Key("Wail", "Prefabs"),
                "Leech:3",
                Describe(
                    "Wail",
                    "Prefabs",
                    "Comma-separated Prefab:count entries, e.g. Leech:3, Serpent:1. One to twelve per type. Clear to disable calls."
                ),
                policy
            );
            void ReadRoster() =>
                Roster = Summons.Parse(
                    SummonList.Value,
                    item => log.LogWarning("Ignored invalid or duplicate summon entry: " + item)
                );
            ReadRoster();
            SummonList.SettingChanged += (_, __) => ReadRoster();
            Wail = Toggle("Wail", "Call configured creatures into combat.");
            OffensiveCall = Toggle(
                "Wail",
                "Call against swimmers even at full health.",
                "OffensiveCall"
            );
            SpawnLeeches = Toggle(
                "Wail",
                "Spawn missing creature types in distant water with their normal loot and persistence.",
                "SpawnIfMissing"
            );
            HealthThreshold = Number(
                "Wail",
                "HealthPercent",
                35,
                1,
                100,
                "Allow an emergency call at or below this health percentage."
            );
            CallRange = Number("Wail", "Radius", 30, 3, 60, "Creature search radius in metres.");
            CallDelay = Number("Wail", "Cooldown", 45, 5, 240, "Seconds between calls.");
            MaxLeeches = sync.Bind(
                file,
                Section,
                Key("Wail", "MaxCreatures"),
                4,
                Describe(
                    "Wail",
                    "MaxCreatures",
                    "Total creatures per call, including wild creatures.",
                    new AcceptableValueRange<int>(1, 12)
                ),
                policy
            );
            BindVolumes(file);
            log.LogInfo("ConditionalConfigSync active: " + sync.IsActive);
        }
    }
}
