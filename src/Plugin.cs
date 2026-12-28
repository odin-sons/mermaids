using BepInEx;
using HarmonyLib;
using LocalizationManager;
using UnityEngine;

namespace Siren
{
    [BepInPlugin(Id, "Mermaids", "1.1.0")]
    [BepInDependency(
        "com.ValheimModding.YamlDotNetDetector",
        BepInDependency.DependencyFlags.SoftDependency
    )]
    [BepInDependency(
        ConditionalConfigSyncAPI.ConfigSync.PluginGuid,
        BepInDependency.DependencyFlags.SoftDependency
    )]
    [BepInDependency(
        "MainStreetGaming.BetterDiving",
        BepInDependency.DependencyFlags.SoftDependency
    )]
    [BepInDependency("VitByr.VBDiving", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("dzk.SwimmingReworked", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "Odin_Sons.Mermaids";
        internal const string Prefab = "Siren";
        internal static long Now => (long)(ZNet.instance.GetTimeSeconds() * 1000);
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static string ModVersion { get; private set; }
        Harmony harmony;

        void Update()
        {
            if (Player.m_localPlayer && ZNet.instance)
                Siren.SyncSupport(Player.m_localPlayer);
        }

        void Awake()
        {
            // This private source also receives messages from the config sync adapter.
            Log = new BepInEx.Logging.ManualLogSource("Mermaids");
            Log.LogEvent += ForwardLog;
            try
            {
                Initialize();
            }
            catch (System.Exception error)
            {
                Logger.LogFatal($"Siren initialization failed: {error}");
                Cleanup();
                throw;
            }
        }

        void ForwardLog(object sender, BepInEx.Logging.LogEventArgs entry)
        {
            if (
                Rules.LogAllowed(
                    Settings.Logging?.Value ?? true,
                    (int)(Settings.Verbosity?.Value ?? Settings.Threshold.Info),
                    (int)entry.Level
                )
            )
                Logger.Log(entry.Level, Rules.SingleLine(entry.Data?.ToString() ?? string.Empty));
        }

        void Initialize()
        {
            ModVersion = Info.Metadata.Version.ToString();
            ConfigMigration.ImportLegacy(Config, Log);
            Localizer.Load();
            Settings.BindLogging(Config);
            Settings.Bind(Config, Id, Info.Metadata.Version.ToString(), Log);
            Breath.Discover();
            Camera.onPreRender += Diagnostics.BeforeRender;
            Localization.OnLanguageChange += Localizer.Load;
            harmony = new Harmony(Id);
            HullGuard.Install();
            if (Settings.Provider == SyncProvider.ConditionalConfigSync)
                ServerSync.ConfigSync.InstallClientPersistence(harmony);
            harmony.PatchAll(typeof(ConnectionPatches));
            harmony.PatchAll(typeof(WorldPatches));
            harmony.PatchAll(typeof(CharacterPatches));
            harmony.PatchAll(typeof(CombatPatches));
            Log.LogMessage($"Mermaids {ModVersion} ready");
            if (Diagnostics.Enabled)
                Diagnostics.Write("Encounter diagnostics enabled");
            if (!Settings.Song.Value)
                Log.LogInfo("Song - Enabled is off. Shore and rail lures are disabled.");
            Log.LogInfo($"Tail reach configuredM={Settings.TailRange.Value:F2}");
        }

        void OnDestroy() => Cleanup();

        void Cleanup()
        {
            Camera.onPreRender -= Diagnostics.BeforeRender;
            Localization.OnLanguageChange -= Localizer.Load;
            HullGuard.Uninstall();
            ConnectionPatches.EndSession();
            harmony?.UnpatchSelf();
            SirenItems.Cleanup();
            if (Log != null)
                Log.LogEvent -= ForwardLog;
        }
    }
}
