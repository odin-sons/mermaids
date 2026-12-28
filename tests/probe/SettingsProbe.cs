using System;
using System.Collections;
using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

internal static class SettingsProbe
{
    internal static void Verify(string expected)
    {
        var plugin = Chainloader.PluginInfos["Odin_Sons.Mermaids"].Instance;
        var assembly = plugin.GetType().Assembly;
        var provider = AccessTools.Property(assembly.GetType("Siren.Settings"), "Provider").GetValue(null);
        if (provider.ToString() != expected)
            throw new Exception($"Expected {expected}, got {provider}");

        var ss = assembly.GetType("ServerSync.ConfigSync");
        var active = Harmony.GetAllPatchedMethods().Any(m =>
            Harmony.GetPatchInfo(m).Postfixes.Any(p =>
                p.PatchMethod.DeclaringType.DeclaringType == ss));
        if (active != (expected == "ServerSync"))
            throw new Exception("Unexpected ServerSync patch state");

        var type = expected == "ServerSync" ? ss :
            AccessTools.TypeByName("ConditionalConfigSync.ConditionalConfigSync");
        var contexts = (IEnumerable)AccessTools.Field(type, "configSyncs").GetValue(null);
        var sync = contexts.Cast<object>().Single(c =>
            (string)AccessTools.Field(type, "Name").GetValue(c) == "Odin_Sons.Mermaids");
        VerifyAdmission(type, sync);
        var entries = (IEnumerable)AccessTools.Field(type, "allConfigs").GetValue(sync);
        var registered = entries.Cast<object>().Select(e =>
            (ConfigEntryBase)AccessTools.Property(e.GetType(), "BaseConfig").GetValue(e)).ToArray();
        foreach (var pair in plugin.Config)
        {
            bool synced = pair.Key.Key == "Lock Configuration" ||
                (pair.Key.Section == "Siren" && !pair.Key.Key.StartsWith("Audio - "));
            if (registered.Count(e => e == pair.Value) != (synced ? 1 : 0))
                throw new Exception("Unexpected registration for " + pair.Key.Key);
        }

        RoundTrip(sync, registered, type != ss);
    }

    // Ask the actual provider which checks fail for a peer with no handshake.
    static void VerifyAdmission(Type provider, object sync)
    {
        var type = provider.Assembly.GetType(provider.Namespace + ".VersionCheck");
        var checks = (IEnumerable)AccessTools.Field(type, "versionChecks").GetValue(null);
        var context = AccessTools.Field(type, provider.Namespace == "ServerSync" ? "ConfigSync" : "configSync");
        var check = checks.Cast<object>().Single(c => context.GetValue(c) == sync);
        AccessTools.Method(type, "Initialize").Invoke(check, null);
        using var rpc = new ZRpc(new VersionProbe());
        var failed = (Array)AccessTools.Method(type, "GetFailedServer").Invoke(null, new object[] { rpc });
        if (failed.Cast<object>().Contains(check) || !(bool)AccessTools.Method(type, "IsVersionOk").Invoke(check, null))
            throw new Exception("Provider independently rejects missing optional handshake");
        UnityEngine.Debug.Log(provider.Namespace + " permits missing Mermaids handshake in both roles");
    }

    static void Switch(object sync, ConfigEntry<bool> song, byte[] ss, byte[] ccs,
        Action reset, Func<bool> locked, byte[] update)
    {
        var type = sync.GetType();
        var radius = (ConfigEntry<float>)song.ConfigFile["Siren", "Song - Radius"];
        var audio = (ConfigEntry<int>)song.ConfigFile["Siren", "Audio - Siren Song"];
        float ccsRadius = radius.Value;
        int originalAudio = audio.Value;
        var tag = song.Description.Tags.Single(t => t.GetType().DeclaringType?.FullName == "Siren.Settings");
        bool Locked() => locked() || (bool?)AccessTools.Property(tag.GetType(), "ReadOnly").GetValue(tag) == true;
        var receive = (Action<ZRpc, ZPackage>)AccessTools.Method(type, "RPC_FromServerConfigSync")
            .CreateDelegate(typeof(Action<ZRpc, ZPackage>), sync);
        radius.Value = 11;
        foreach (bool useSS in new[] { true, false, true, false })
        {
            string name = useSS ? "ServerSync" : "ConditionalConfigSync";
            AccessTools.Method(type, "set_InitialSyncDone").Invoke(sync, new object[] { false });
            AccessTools.Method(type, "set_IsSourceOfTruth").Invoke(sync, new object[] { false });
            var check = AccessTools.Field(type, "versionCheck").GetValue(sync);
            AccessTools.Method(check.GetType(), "Initialize").Invoke(check, null);
            VersionProbe.Join(name, useSS ? ss : ccs, receive, () =>
            {
                if (!useSS)
                    return;
                if (!song.Value || !locked() || radius.Value != 11)
                    throw new Exception("SS wrote before CCS released the client");
                AccessTools.Method(check.GetType(), "ResolveMissingOptionalServer").Invoke(check, null);
                if (locked())
                    throw new Exception("CCS did not release client settings");
            }, rpc =>
            {
                if (song.Value || !Locked() || radius.Value != (useSS ? 23 : ccsRadius))
                    throw new Exception("Wrong active rules for " + name + " radius=" + radius.Value);
                song.Value = true;
                audio.Value = originalAudio - 1;
                if (song.Value || !bool.Parse(song.GetSerializedValue()) || audio.Value != originalAudio - 1)
                    throw new Exception("Lock, persistence or audio failed for " + name);
                song.ConfigFile.Reload();
                if (song.Value || !Locked())
                    throw new Exception("Reload changed server settings");
            }, update: useSS ? update : null, updated: () =>
            {
                if (!song.Value || !Locked())
                    throw new Exception("SS update missed on CCS client");
            });
            reset();
            if (!song.Value || Locked() || radius.Value != 11 || audio.Value != originalAudio - 1)
                throw new Exception("Local restore failed after " + name);
            audio.Value = originalAudio;
            UnityEngine.Debug.Log("Provider switch passed: " + name + " -> solo");
        }
        radius.Value = ccsRadius;
    }

    static byte[] Compressed(byte[] data)
    {
        using var buffer = new System.IO.MemoryStream();
        using (var stream = new System.IO.Compression.DeflateStream(buffer, System.IO.Compression.CompressionLevel.Optimal, true))
            stream.Write(data, 0, data.Length);
        var packet = new ZPackage();
        packet.Write((byte)4);
        packet.Write(buffer.ToArray());
        return packet.GetArray();
    }

    static void MeasureUpdates(Type type, object sync, byte[] bytes)
    {
        var receive = (Action<ZRpc, ZPackage>)AccessTools.Method(type, "RPC_FromServerConfigSync")
            .CreateDelegate(typeof(Action<ZRpc, ZPackage>), sync);
        var clock = new System.Diagnostics.Stopwatch();
        for (int batch = 0; batch <= 5; batch++)
        {
            clock.Restart();
            for (int i = 0; i < 50; i++)
                receive(null, new ZPackage(bytes));
            clock.Stop();
            if (batch > 0)
                UnityEngine.Debug.Log("timing4 " + (clock.Elapsed.TotalMilliseconds / 50).ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    // Supply the same exemption metadata that ServerSync sends to an administrator.
    static Array AdminEntry(Type provider)
    {
        var type = AccessTools.Inner(provider, "PackageEntry");
        var entry = Activator.CreateInstance(type, true);
        AccessTools.Field(type, "section").SetValue(entry, "Internal");
        AccessTools.Field(type, "key").SetValue(entry, "lockexempt");
        AccessTools.Field(type, "type").SetValue(entry, typeof(bool));
        AccessTools.Field(type, "value").SetValue(entry, true);
        var entries = Array.CreateInstance(type, 1);
        entries.SetValue(entry, 0);
        return entries;
    }

    // Use the bundled library's serializer and disconnect hook in a disposable process.
    static void RoundTrip(object sync, ConfigEntryBase[] entries, bool ccs)
    {
        var type = sync.GetType();
        var song = (ConfigEntry<bool>)entries.Single(e => e.Definition.Key == "Song - Enabled");
        if (song.Value)
            throw new Exception("Set Song - Enabled = false for the sync probe");
        ZPackage Snapshot(ConfigEntryBase[] subset, bool partial = false, bool admin = false) =>
            (ZPackage)AccessTools.Method(type, "ConfigsToPackage")
            .Invoke(ccs ? sync : null, ccs
                ? new object[] { subset, null, null, partial, true, true, true }
                : new object[] { subset, null, admin ? AdminEntry(type) : null, partial });
        var packet = Snapshot(entries);
        var incomplete = Snapshot(entries.Where(e => e != song).ToArray());
        var administrator = ccs ? null : Snapshot(entries, admin: true);
        var sample = Environment.GetEnvironmentVariable("MERMAIDS_PROBE_SNAPSHOT");
        if (!ccs && !string.IsNullOrEmpty(sample))
            System.IO.File.WriteAllBytes(sample, packet.GetArray());
        var locking = (ConfigEntry<bool>)entries.Single(e => e.Definition.Key == "Lock Configuration");
        ZPackage unlocked = null;
        if (!ccs)
        {
            locking.Value = false;
            unlocked = Snapshot(entries);
            locking.Value = true;
        }
        byte[] update = null;
        if (!ccs)
        {
            song.Value = true;
            var edit = Snapshot(new ConfigEntryBase[] { song }, true).GetArray();
            song.Value = false;
            update = VersionProbe.VerifyEdits(sync, song, edit);
            if (!string.IsNullOrEmpty(sample))
                System.IO.File.WriteAllBytes(sample + ".delta", update);
        }
        var server = AccessTools.Field(type, "isServer");
        void Reset()
        {
            if (ccs)
                AccessTools.Method(type, "ResetConfigsFromServer").Invoke(sync, new object[] { null });
            else
                AccessTools.Method(type.GetNestedType("ResetConfigsOnShutdown",
                    System.Reflection.BindingFlags.NonPublic), "Postfix").Invoke(null, null);
        }
        var tag = song.Description.Tags.Single(t => t.GetType().Namespace == type.Namespace
            && t.GetType().Name == "ConfigurationManagerAttributes");
        bool Locked() => (bool)AccessTools.Field(tag.GetType(), "ReadOnly").GetValue(tag);
        server.SetValue(null, false);
        try
        {
            if (ccs)
            {
                // Simulate a newly connected CCS client receiving no server handshake.
                AccessTools.Method(type, "set_InitialSyncDone").Invoke(sync, new object[] { false });
                var owner = AccessTools.Property(type, "IsSourceOfTruth");
                AccessTools.Method(type, "set_IsSourceOfTruth").Invoke(sync, new object[] { false });
                var check = AccessTools.Field(type, "versionCheck").GetValue(sync);
                AccessTools.Method(check.GetType(), "ResolveMissingOptionalServer").Invoke(check, null);
                if (!(bool)owner.GetValue(sync) || Locked())
                    throw new Exception("CCS did not restore local control without a server handshake");
            }
            song.Value = true;
            void ExpectRejection(string reason, byte[] bytes)
            {
                var name = ccs ? "ConditionalConfigSync" : "ServerSync";
                var receive = (Action<ZRpc, ZPackage>)AccessTools.Method(type, "RPC_FromServerConfigSync")
                    .CreateDelegate(typeof(Action<ZRpc, ZPackage>), sync);
                VersionProbe.Join(name, bytes, ccs ? receive : null, () => { }, _ => { }, expectRejection: true);
                Reset();
                song.ConfigFile.Reload();
                if (!song.Value || Locked())
                    throw new Exception("Rejected snapshot leaked settings: " + reason);
                UnityEngine.Debug.Log($"Rejected snapshot: {name} {reason}");
            }
            ExpectRejection("missing", null);
            ExpectRejection("incomplete", incomplete.GetArray());
            if (!ccs)
            {
                ExpectRejection("decompressed size", Compressed(new byte[128 * 1024 + 1]));
                ExpectRejection("oversized", new byte[128 * 1024 + 1]);
                ExpectRejection("trailing bytes", packet.GetArray().Concat(new byte[] { 0 }).ToArray());
                ExpectRejection("duplicate", Snapshot(entries.Concat(new[] { song }).ToArray()).GetArray());
                ExpectRejection("truncated", packet.GetArray().Take(8).ToArray());
                ExpectRejection("partial", Snapshot(entries, true).GetArray());
            }
            if (ccs && !string.IsNullOrEmpty(sample))
                Switch(sync, song, System.IO.File.ReadAllBytes(sample), packet.GetArray(), Reset, Locked, System.IO.File.ReadAllBytes(sample + ".delta"));
            var sessions = ccs ? new[] { packet, packet } : new[] { packet, unlocked, administrator, packet };
            foreach (var snapshot in sessions)
            {
                bool expectLock = snapshot == packet;
                song.Value = true;
                song.ConfigFile.Save();
                void VerifyActive()
                {
                    if (song.Value || Locked() != expectLock)
                        throw new Exception("Server song override or lock failed");
                    if (!ccs && locking.Value != (snapshot != unlocked))
                        throw new Exception("Server lock setting changed with administrator status");
                    if (expectLock)
                    {
                        song.Value = true;
                        if (song.Value)
                            throw new Exception("Locked edit accepted");
                    }
                    song.ConfigFile.Save();
                    if (!bool.Parse(song.GetSerializedValue()))
                        throw new Exception("Server value serialized");
                    song.ConfigFile.Reload();
                    if (song.Value)
                        throw new Exception("Server override lost on reload");
                }
                if (ccs)
                {
                    AccessTools.Method(type, "RPC_FromServerConfigSync")
                        .Invoke(sync, new object[] { null, new ZPackage(snapshot.GetArray()) });
                    VerifyActive();
                }
                else
                    VersionProbe.Join("ServerSync", snapshot == unlocked ? Compressed(snapshot.GetArray()) : snapshot.GetArray(), null, () =>
                    {
                        if (!song.Value)
                            throw new Exception("SS applied settings before PeerInfo");
                    }, rpc =>
                    {
                        VerifyActive();
                        if (snapshot == administrator && Environment.GetEnvironmentVariable("MERMAIDS_PROBE_TIMING") == "1")
                            MeasureUpdates(type, sync, Snapshot(new ConfigEntryBase[] { song }, true).GetArray());
                    }, update: update, updated: () =>
                    {
                        if (!song.Value || Locked() != expectLock)
                            throw new Exception("SS live update failed");
                    });
                Reset();
                if (!song.Value || Locked())
                    throw new Exception("Solo state not restored");
                song.ConfigFile.Reload();
                if (!song.Value)
                    throw new Exception("Solo file overwritten");
                UnityEngine.Debug.Log($"Settings round trip passed: {type.Namespace} locked={expectLock} admin={snapshot == administrator}");
            }
        }
        finally
        {
            Reset();
            song.Value = false;
            server.SetValue(null, true);
        }
    }
}
