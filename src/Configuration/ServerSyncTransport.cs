using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;

namespace ServerSync;

internal partial class ConfigSync
{
    // Mermaids snapshots are about 6 KiB. Keep even compressed frames below
    // ServerSync's 250,000-byte fragmentation threshold. Never queue fragments.
    internal const int MaxSettingsBytes = 128 * 1024;

    private void ReceiveEdit(ZNetPeer peer, ZRpc source, ZPackage packet)
    {
        if (!isServer || !peer.IsReady() || peer.m_rpc != source)
            return;
        try
        {
            var host = source.GetSocket()?.GetHostName();
            if (string.IsNullOrWhiteSpace(host))
                throw new InvalidDataException("Missing peer identity.");
            var list = (SyncedList)AccessTools.Field(typeof(ZNet), "m_adminList").GetValue(ZNet.instance);
            var contains = AccessTools.DeclaredMethod(typeof(ZNet), "ListContainsId");
            bool admin = contains == null ? list.Contains(host)
                : (bool)contains.Invoke(ZNet.instance, new object[] { list, host });
            ApplyEdit(source, packet, admin);
        }
        catch (Exception error)
        {
            UnityEngine.Debug.LogWarning("Rejected Mermaids settings request: " + error.GetType().Name);
            source.GetSocket()?.Close();
        }
    }

    private void ApplyEdit(ZRpc source, ZPackage packet, bool admin)
    {
        var edit = ReadSettings(packet, request: true).values.Single();
        var entry = edit.Key.BaseConfig;
        if ((!admin && (IsLocked || edit.Key == lockedConfig)) || Equals(entry.BoxedValue, edit.Value))
        {
            // Permissions may have changed since the client's last admin refresh.
            source.Invoke(Name + " ConfigSync", ConfigsToPackage(new[] { entry }));
            return;
        }
        // The native SettingChanged handler broadcasts the committed value to
        // every ready peer, including the editor, via direct server RPCs.
        entry.BoxedValue = edit.Value;
    }

    private static ZPackage Unpack(ZPackage packet)
    {
        int length = packet.ReadInt();
        if (length <= 0 || length != packet.Size() - packet.GetPos())
            throw new InvalidDataException("Invalid compressed settings length.");
        using var input = new MemoryStream(packet.GetArray(), packet.GetPos(), length);
        using var stream = new DeflateStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        var buffer = new byte[4096];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + read > MaxSettingsBytes)
                throw new InvalidDataException("Settings exceed the decompression limit.");
            output.Write(buffer, 0, read);
        }
        return new ZPackage(output.ToArray());
    }

    private (Dictionary<OwnConfigEntryBase, object> values, bool partial, bool? exemption)
        ReadSettings(ZPackage packet, bool request)
    {
        if (packet.Size() > MaxSettingsBytes)
            throw new InvalidDataException("Settings exceed the packet limit.");
        byte flags = packet.ReadByte();
        if (!request && flags == COMPRESSED_CONFIG)
        {
            packet = Unpack(packet);
            flags = packet.ReadByte();
        }
        int count = packet.ReadInt();
        if (flags > PARTIAL_CONFIGS || count < 1 || count > allConfigs.Count + 2
            || (request && (count != 1 || flags != PARTIAL_CONFIGS)))
            throw new InvalidDataException("Invalid settings header.");

        var entries = allConfigs.Where(c => c.SynchronizedConfig).ToDictionary(c => c.BaseConfig.Definition);
        var values = new Dictionary<OwnConfigEntryBase, object>();
        bool? exemption = null;
        bool version = false;
        for (int i = 0; i < count; ++i)
        {
            string section = packet.ReadString();
            string key = packet.ReadString();
            string type = packet.ReadString();
            if (!request && section == "Internal")
            {
                if (key == "lockexempt" && exemption == null && type == GetZPackageTypeString(typeof(bool)))
                    exemption = packet.ReadBool();
                else if (key == "serverversion" && !version && type == GetZPackageTypeString(typeof(string))
                    && packet.ReadString() == CurrentVersion)
                    version = true;
                else
                    throw new InvalidDataException("Invalid server metadata.");
                continue;
            }

            if (!entries.TryGetValue(new ConfigDefinition(section, key), out var slot)
                || type != GetZPackageTypeString(configType(slot.BaseConfig)))
                throw new InvalidDataException("Unknown setting or unexpected type.");
            var entry = slot.BaseConfig;
            var value = ReadValueWithTypeFromZPackage(packet, configType(entry));
            if (entry.SettingType.IsEnum)
            {
                value = Enum.ToObject(entry.SettingType, value);
                if (!ValidEnum(entry.SettingType, value))
                    throw new InvalidDataException("Invalid enum value.");
            }
            // Leave room for the rest of the snapshot when changing the roster.
            if (request && value is string roster && System.Text.Encoding.UTF8.GetByteCount(roster) > MaxSettingsBytes / 2)
                throw new InvalidDataException("Setting exceeds the edit limit.");
            if (value is float f && (float.IsNaN(f) || float.IsInfinity(f))
                || entry.Description.AcceptableValues?.IsValid(value) == false)
                throw new InvalidDataException("Invalid setting value.");
            values.Add(slot, value);
        }
        if (packet.GetPos() != packet.Size())
            throw new InvalidDataException("Unexpected settings data.");
        return (values, flags == PARTIAL_CONFIGS, exemption);
    }

    private static bool ValidEnum(Type type, object value)
    {
        if (!type.IsDefined(typeof(FlagsAttribute), false))
            return Enum.IsDefined(type, value);
        int bits = Convert.ToInt32(value);
        foreach (var flag in Enum.GetValues(type))
            bits &= ~Convert.ToInt32(flag);
        return bits == 0;
    }

    private static void ApplySettings(Dictionary<OwnConfigEntryBase, object> values)
    {
        if (values.Count == 0)
            return;
        // Server overrides are session-only. Saving here would rewrite the
        // player's unchanged local settings on every incoming update.
        var file = values.First().Key.BaseConfig.ConfigFile;
        using (new SaveScope(file))
        {
            foreach (var pair in values)
            {
                pair.Key.LocalBaseValue ??= pair.Key.BaseConfig.BoxedValue;
                pair.Key.BaseConfig.BoxedValue = pair.Value;
            }
        }
    }

    private readonly struct SaveScope : IDisposable
    {
        private readonly ConfigFile file;
        private readonly bool original;

        internal SaveScope(ConfigFile file)
        {
            this.file = file;
            original = file?.SaveOnConfigSet == true;
            if (file != null)
                file.SaveOnConfigSet = false;
        }

        public void Dispose()
        {
            if (file != null)
                file.SaveOnConfigSet = original;
        }
    }
}
