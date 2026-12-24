using BepInEx.Configuration;
using BepInEx.Logging;

namespace Siren
{
    internal static class ConfigMigration
    {
        // Move unbound entries before BepInEx saves the first new binding. Explicit new keys win.
        internal static void ImportLegacy(ConfigFile file, ManualLogSource log)
        {
            var oldPath = System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "Odin_Sons.Siren.cfg");
            if (System.IO.File.Exists(file.ConfigFilePath) || !System.IO.File.Exists(oldPath))
                return;
            System.IO.File.Copy(oldPath, file.ConfigFilePath);
            file.Reload();
            log.LogInfo("Imported Odin_Sons.Siren.cfg. The original file is unchanged.");
        }

        internal static void Migrate(ConfigFile file, ManualLogSource log)
        {
            if (
                !(
                    HarmonyLib
                        .AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")
                        ?.GetValue(file)
                    is System.Collections.Generic.IDictionary<ConfigDefinition, string> entries
                )
            )
            {
                log.LogWarning("Cannot migrate legacy Siren settings on this BepInEx version.");
                return;
            }
            foreach (var old in new System.Collections.Generic.List<ConfigDefinition>(entries.Keys))
            {
                if (
                    old.Section == Settings.Section && old.Key == Settings.Key("Wail", "MaxLeeches")
                    || old.Section == "Wail" && old.Key == "MaxLeeches"
                )
                {
                    var cap = new ConfigDefinition(
                        Settings.Section,
                        Settings.Key("Wail", "MaxCreatures")
                    );
                    if (!entries.ContainsKey(cap))
                        entries[cap] = entries[old];
                    entries.Remove(old);
                    continue;
                }
                switch (old.Section)
                {
                    case "Audio":
                    case "Encounter":
                    case "Song":
                    case "Grab":
                    case "Net":
                    case "Kiss":
                    case "Flank":
                    case "Rock":
                    case "Snatch":
                    case "Tail":
                    case "Wail":
                        break;
                    default:
                        continue;
                }
                var next = new ConfigDefinition(
                    Settings.Section,
                    Settings.Key(old.Section, old.Key)
                );
                if (!entries.ContainsKey(next))
                    entries[next] = entries[old];
                entries.Remove(old);
            }
        }
    }
}
