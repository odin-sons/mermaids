using System.Runtime.CompilerServices;
using HarmonyLib;

namespace Siren
{
    [HarmonyPatch]
    internal static class ConnectionPatches
    {
        private const string Hello = "Odin_Sons.Mermaids.Version";
        private static readonly ConditionalWeakTable<ZRpc, PeerVersion> Versions = new();

        // Send before the original queues ServerHandshake. The server replies on the
        // same ordered connection, ahead of the normal ClientHandshake response.
        [HarmonyPrefix, HarmonyPatch(typeof(ZNet), "OnNewConnection")]
        private static void Register(ZNet __instance, ZNetPeer __0) =>
            Attach(__0.m_rpc, __instance.IsServer());

        internal static void Attach(ZRpc connection, bool server)
        {
            var peer = new PeerVersion();
            Versions.Add(connection, peer);
            connection.Register<string>(
                Hello,
                (rpc, version) =>
                {
                    if (peer.Receive(version) && server)
                        rpc.Invoke(Hello, Plugin.ModVersion);
                }
            );
            if (!server)
                connection.Invoke(Hello, Plugin.ModVersion);
        }

        private static bool Compatible(ZRpc rpc) =>
            Versions.TryGetValue(rpc, out var peer) && peer.Matches(Plugin.ModVersion);

        private static bool CheckVersion(ZRpc rpc)
        {
            if (Compatible(rpc))
                return true;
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
