using System.Runtime.CompilerServices;
using HarmonyLib;

namespace Siren
{
    [HarmonyPatch]
    internal static class ConnectionPatches
    {
        private static ZRpc client;
        // Shutdown runs before the menu displays the connection error.
        private static bool needsCcs;
        private static readonly System.Collections.Generic.List<string> unclaimed = new();

        internal static void RecordUnclaimed(ZRpc rpc, string id, string minimum)
        {
            if (rpc != client || unclaimed.Count >= 6)
                return;
            var entry = PeerVersion.DependencyNotice(id, minimum);
            if (entry != null && !unclaimed.Contains(entry))
                unclaimed.Add(entry);
        }

        private static System.Collections.Generic.Queue<ZPackage> pending;
        private static int pendingBytes;
        private static ServerSync.ConfigSync.ClientSession session;
        private const string Hello = "Odin_Sons.Mermaids.Version";
        private static readonly ConditionalWeakTable<ZRpc, PeerVersion> Versions = new();

        // Send before the original queues ServerHandshake. The server replies on the
        // same ordered connection, ahead of the normal ClientHandshake response.
        [HarmonyPrefix, HarmonyPatch(typeof(ZNet), "OnNewConnection")]
        private static void Register(ZNet __instance, ZNetPeer __0) =>
            Attach(__0.m_rpc, __instance.IsServer());

        internal static void Attach(ZRpc connection, bool server)
        {
            if (!server)
            {
                EndSession();
                needsCcs = false;
                unclaimed.Clear();
                client = connection;
            }
            var peer = new PeerVersion(server);
            Versions.Add(connection, peer);
            connection.Register<string>(
                Hello,
                (rpc, version) =>
                {
                    if (!peer.Receive(version))
                        return;
                    if (client == rpc)
                        needsCcs = peer.NeedsCcs(Plugin.ModVersion, Settings.Provider);
                    if (peer.Matches(Plugin.ModVersion) && !peer.AcceptsProvider(Settings.Provider))
                        Plugin.Log.LogError(
                            $"Mermaids settings mismatch. Local {Settings.Provider}, remote {peer.RemoteProvider?.ToString() ?? "unknown"}. "
                            + "The client must support the settings provider required by the server."
                        );
                    if (!server && client == rpc && peer.Matches(Plugin.ModVersion)
                        && peer.RemoteProvider == SyncProvider.ServerSync)
                    {
                        // SS sends before PeerInfo. Both clients wait for the handshake so
                        // any optional CCS ownership has ended before the first write.
                        pending = new();
                        rpc.Register<ZPackage>(Plugin.Id + " ConfigSync", Receive);
                    }
                    if (server)
                        rpc.Invoke(Hello, PeerVersion.Hello(Plugin.ModVersion, Settings.Provider));
                }
            );
            if (!server)
                connection.Invoke(Hello, PeerVersion.Hello(Plugin.ModVersion, Settings.Provider));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FejdStartup), "ShowConnectError")]
        [HarmonyPriority(Priority.First)]
        private static void ExplainMissingCcs(FejdStartup __instance, ZNet.ConnectionStatus __0)
        {
            if (!needsCcs)
                return;
            needsCcs = false;
            var status = __0 == ZNet.ConnectionStatus.None ? ZNet.GetConnectionStatus() : __0;
            if (status != ZNet.ConnectionStatus.ErrorVersion || !__instance.m_connectionFailedPanel.activeSelf)
                return;

            var label = __instance.m_connectionFailedError;
            var vanilla = Localization.instance.Localize("$error_incompatibleversion");
            if (label.text.StartsWith(vanilla, System.StringComparison.Ordinal))
            {
                string message = Localization.instance.Localize("$mermaids_requires_ccs") + label.text.Substring(vanilla.Length);
                foreach (string entry in unclaimed)
                    message += "\n" + entry;
                label.text = message;
            }
        }

        private static void Receive(ZRpc rpc, ZPackage package)
        {
            if (rpc != client)
                return;
            if (session != null)
            {
                try
                {
                    session.Receive(package);
                }
                catch (System.Exception error)
                {
                    Plugin.Log.LogError(error);
                    RejectSession();
                }
            }
            else if (pending != null && pending.Count < 32
                && package.Size() <= ServerSync.ConfigSync.MaxSettingsBytes - pendingBytes)
            {
                pendingBytes += package.Size();
                pending.Enqueue(new ZPackage(package.GetArray()));
            }
            else
                RejectSession();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ZNet), "RPC_PeerInfo")]
        [HarmonyAfter(ConditionalConfigSyncAPI.ConfigSync.PluginGuid)]
        private static void AfterPeerInfo(ZRpc __0)
        {
            if (__0 != client || !Compatible(__0) || ZNet.GetConnectionStatus() != ZNet.ConnectionStatus.Connected)
                return;
            var provider = pending != null || session != null ? SyncProvider.ServerSync : Settings.Provider;
            try
            {
                if (pending != null)
                {
                    session = Settings.Sync.StartServerSyncClient(__0);
                    while (pending.Count > 0)
                        session.Receive(pending.Dequeue());
                    pending = null;
                }
                if (provider == SyncProvider.ServerSync ? session?.Complete != true : !Settings.Sync.HasConditionalSnapshot())
                {
                    RejectSession();
                    return;
                }
                Plugin.Log.LogInfo($"{provider} is active for settings synchronization on this connection.");
            }
            catch (System.Exception error)
            {
                Plugin.Log.LogError(error);
                RejectSession();
            }
        }

        private static void RejectSession()
        {
            Plugin.Log.LogError("Missing or invalid server settings. Disconnecting.");
            var socket = client?.GetSocket();
            EndSession();
            ZNet.SetExternalError(ZNet.ConnectionStatus.ErrorVersion);
            socket?.Close();
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ZNet), "Shutdown")]
        internal static void EndSession()
        {
            pendingBytes = 0;
            client = null;
            pending = null;
            session?.Dispose();
            session = null;
        }

        private static bool Compatible(ZRpc rpc) =>
            Versions.TryGetValue(rpc, out var peer)
            && peer.Matches(Plugin.ModVersion)
            && peer.AcceptsProvider(Settings.Provider);

        private static bool CheckVersion(ZRpc rpc)
        {
            if (Compatible(rpc))
                return true;
            if (Versions.TryGetValue(rpc, out var peer) && peer.Matches(Plugin.ModVersion))
                return false;
            Plugin.Log.LogError(
                $"Mermaids {Plugin.ModVersion} is required on both peers. Missing or incompatible version."
            );
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ZNet), "RPC_PeerInfo")]
        private static bool CheckPeer(ZNet __instance, ZRpc __0)
        {
            if (CheckVersion(__0))
                return true;
            if (__instance.IsServer())
                __0.Invoke("Error", (int)ZNet.ConnectionStatus.ErrorVersion);
            else
                ZNet.SetExternalError(ZNet.ConnectionStatus.ErrorVersion);
            return false;
        }
    }
}
