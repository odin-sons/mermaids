using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using ConditionalConfigSyncAPI;

namespace Siren
{
    internal sealed class ConfigSynchronization
    {
        readonly ConfigSync conditional;
        readonly System.Collections.Generic.List<ConfigEntryBase> gameplay = new();
        ConfigEntry<bool> locking;
        readonly ServerSync.ConfigSync server;

        internal SyncProvider Provider { get; }

        internal ServerSync.ConfigSync.ClientSession StartServerSyncClient(ZRpc connection) =>
            new(connection, server, Plugin.Id, Plugin.ModVersion, gameplay, locking, Settings.SetReadOnly);

        // CCS is optional for clients joining SS. When the server announces CCS,
        // each AlwaysServerControlled entry must have a saved local fallback.
        internal bool HasConditionalSnapshot()
        {
            foreach (var entry in gameplay)
            {
                if (!HasFallback(entry))
                    return false;
            }
            return true;

            static bool HasFallback(ConfigEntryBase entry)
            {
                foreach (var tag in entry.Description.Tags)
                {
                    var type = tag?.GetType().BaseType;
                    if (type?.FullName == "ConditionalConfigSync.OwnConfigEntryBase")
                        return type.GetField("LocalBaseValue")?.GetValue(tag) != null;
                }
                return false;
            }
        }

        internal ConfigSynchronization(string guid, string version, ManualLogSource log)
        {
            // Mermaids checks the version and provider during its own handshake.
            conditional = new ConfigSync(guid, "Mermaids", version, version, modRequired: false, logger: log);
            if (conditional.TryActivate())
            {
                Provider = SyncProvider.ConditionalConfigSync;
                return;
            }

            Provider = SyncProvider.ServerSync;
            server = new ServerSync.ConfigSync(guid)
            {
                DisplayName = "Mermaids",
                CurrentVersion = version,
                MinimumRequiredVersion = version,
            };
        }

        internal ConfigEntry<T> Register<T>(ConfigEntry<T> entry)
        {
            if (Provider == SyncProvider.ConditionalConfigSync)
                RequireRegistration(conditional.RegisterConfigEntry(entry, SyncMode.AlwaysServerControlled), entry);
            else
                server.AddConfigEntry(entry).SynchronizedConfig = true;
            gameplay.Add(entry);
            return entry;
        }

        internal void RegisterLock(ConfigEntry<bool> entry)
        {
            if (Provider == SyncProvider.ConditionalConfigSync)
                RequireRegistration(conditional.RegisterLockingConfigEntry(entry), entry);
            else
                server.AddLockingConfigEntry(entry);
            locking = entry;
            gameplay.Add(entry);
        }

        // Switching providers after partial registration could give two owners to one key.
        static void RequireRegistration(bool registered, ConfigEntryBase entry)
        {
            if (!registered)
                throw new InvalidOperationException("CCS registration failed for " + entry.Definition.Key);
        }
    }
}
