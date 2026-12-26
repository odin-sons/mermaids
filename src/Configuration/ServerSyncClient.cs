using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace ServerSync;

// Both clients use the same session. Only a CCS installation needs a temporary
// receiver without ServerSync's host and version patches.
internal partial class ConfigSync
{
    private static ClientSession session;

    internal static void InstallClientPersistence(Harmony harmony)
    {
        harmony.PatchAll(typeof(PreventSavingServerInfo));
        harmony.PatchAll(typeof(PreventConfigRereadChangingValues));
    }

    private ConfigSync(string name, string version)
    {
        Name = name;
        CurrentVersion = version;
        DisplayName = "Mermaids";
    }

    internal sealed class ClientSession : IDisposable
    {
        private sealed class Slot(ConfigEntryBase entry) : OwnConfigEntryBase
        {
            public override ConfigEntryBase BaseConfig => entry;
        }

        private readonly ConfigSync receiver;
        private readonly bool temporary;
        private readonly ConfigFile file;
        private readonly Dictionary<ConfigEntryBase, object> applied = new();
        internal readonly Dictionary<ConfigEntryBase, OwnConfigEntryBase> entries = new();
        internal readonly Action<ConfigEntryBase, bool?> SetReadOnly;
        private bool reverting;

        internal ClientSession(ConfigSync native, string guid, string version, IEnumerable<ConfigEntryBase> settings,
            ConfigEntry<bool> locking, Action<ConfigEntryBase, bool?> setReadOnly)
        {
            temporary = native == null;
            receiver = native ?? new ConfigSync(guid, version);
            file = locking.ConfigFile;
            if (temporary)
            {
                SetReadOnly = setReadOnly;
                foreach (var entry in settings)
                    receiver.allConfigs.Add(new Slot(entry));
                configSyncs.Add(receiver);
            }
            foreach (var slot in receiver.allConfigs)
                entries.Add(slot.BaseConfig, slot);
            receiver.lockedConfig = entries[locking];
            receiver.InitialSyncDone = false;
            lockExempt = false;
            session = this;
            file.SettingChanged += Changed;
        }

        internal void Receive(ZPackage packet)
        {
            if (session != this)
                return;
            receiver.RPC_FromServerConfigSync(null, packet);
        }

        internal void RememberValues()
        {
            foreach (var entry in entries.Keys)
                applied[entry] = entry.BoxedValue;
        }

        internal bool Complete => receiver.InitialSyncDone && receiver.configValueCache.Count == 0;

        private void Changed(object sender, SettingChangedEventArgs args)
        {
            var entry = args.ChangedSetting;
            if (ProcessingServerUpdate || reverting || !entries.TryGetValue(entry, out var data))
                return;
            if (isWritableConfig(data))
            {
                receiver.Broadcast(ZRoutedRpc.Everybody, entry);
                return;
            }
            reverting = true;
            try
            {
                entry.BoxedValue = applied[entry];
            }
            finally
            {
                reverting = false;
            }
        }

        public void Dispose()
        {
            if (session != this)
                return;
            file.SettingChanged -= Changed;
            try
            {
                receiver.resetConfigsFromServer();
            }
            finally
            {
                receiver.configValueCache.Clear();
                receiver.cacheExpirations.Clear();
                receiver.InitialSyncDone = false;
                receiver.IsSourceOfTruth = true;
                session = null;
                lockExempt = false;
                if (temporary)
                {
                    configSyncs.Remove(receiver);
                    foreach (var entry in entries.Keys)
                        SetReadOnly(entry, null);
                }
            }
        }
    }
}
