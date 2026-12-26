using System;
using System.Collections.Generic;
using HarmonyLib;

// Exercise the real Valheim RPC serializer without opening sockets or joining a world.
internal sealed class VersionProbe : ISocket
{
    private readonly Queue<ZPackage> incoming = new();
    private VersionProbe other;
    private bool closed;

    internal static void Join(string provider, byte[] snapshot, Action<ZRpc, ZPackage> ccsReceiver,
        Action beforePeerInfo, Action<ZRpc> afterPeerInfo, bool expectRejection = false)
    {
        var client = new VersionProbe();
        var server = new VersionProbe { other = client };
        client.other = server;
        using var a = new ZRpc(client);
        using var b = new ZRpc(server);
        var mod = BepInEx.Bootstrap.Chainloader.PluginInfos["Odin_Sons.Mermaids"].Metadata;
        AccessTools.Method("Siren.ConnectionPatches:Attach").Invoke(null, new object[] { a, false });
        if (ccsReceiver != null)
            a.Register<ZPackage>(mod.GUID + " ConditionalConfigSync", ccsReceiver);
        b.Invoke(mod.GUID + ".Version", mod.Version + "|" + provider);
        string method = provider == "ServerSync" ? " ConfigSync" : " ConditionalConfigSync";
        if (snapshot != null)
            b.Invoke(mod.GUID + method, new ZPackage(snapshot));
        a.Update(.01f);
        if (!(bool)AccessTools.Method("Siren.ConnectionPatches:Compatible").Invoke(null, new object[] { a }))
            throw new Exception("Handshake failed for " + provider);
        beforePeerInfo();
        AccessTools.Method("Siren.ConnectionPatches:AfterPeerInfo").Invoke(null, new object[] { a });
        if (client.closed != expectRejection)
            throw new Exception($"Unexpected connection state for {provider}: closed={client.closed}");
        if (expectRejection)
            ZNet.SetExternalError(ZNet.ConnectionStatus.None);
        afterPeerInfo(a);
        AccessTools.Method("Siren.ConnectionPatches:EndSession").Invoke(null, null);
    }

    internal static void Verify()
    {
        var client = new VersionProbe();
        var server = new VersionProbe();
        client.other = server;
        server.other = client;
        using var a = new ZRpc(client);
        using var b = new ZRpc(server);
        var attach = AccessTools.Method("Siren.ConnectionPatches:Attach");
        var compatible = AccessTools.Method("Siren.ConnectionPatches:Compatible");
        attach.Invoke(null, new object[] { b, true });
        attach.Invoke(null, new object[] { a, false });
        if ((bool)compatible.Invoke(null, new object[] { b }))
            throw new Exception("Unverified peer accepted");
        b.Update(.01f);
        a.Update(.01f);
        if (
            !(bool)compatible.Invoke(null, new object[] { a })
            || !(bool)compatible.Invoke(null, new object[] { b })
        )
            throw new Exception("Mermaids handshake failed");

        var mod = BepInEx.Bootstrap.Chainloader.PluginInfos["Odin_Sons.Mermaids"].Metadata;
        var provider = AccessTools.Property(AccessTools.TypeByName("Siren.Settings"), "Provider").GetValue(null).ToString();
        foreach (bool host in new[] { true, false })
        foreach (var remote in new[] { "ConditionalConfigSync", "ServerSync", "Local", "Unknown", "" })
        {
            using var peer = new ZRpc(server);
            attach.Invoke(null, new object[] { peer, host });
            string hello = mod.Version + (remote.Length == 0 ? "" : "|" + remote);
            a.Invoke("Odin_Sons.Mermaids.Version", hello);
            peer.Update(.01f);
            bool allowed = (remote == "ServerSync" || remote == "ConditionalConfigSync") && (remote == provider || (host ? provider : remote) == "ServerSync");
            if ((bool)compatible.Invoke(null, new object[] { peer }) != allowed)
                throw new Exception($"Provider mismatch check failed for {provider} and {remote}");
            client.incoming.Clear();
        }

        using var unverified = new ZRpc(server);
        attach.Invoke(null, new object[] { unverified, true });
        a.Invoke("Odin_Sons.Mermaids.Version", "0.0.0");
        unverified.Update(.01f);
        if (client.incoming.Count == 0)
            throw new Exception("Test version was never processed");
        if ((bool)compatible.Invoke(null, new object[] { unverified }))
            throw new Exception("Wrong version accepted");
    }

    public bool IsConnected() => !closed;

    public void Send(ZPackage packet) => other.incoming.Enqueue(new ZPackage(packet.GetArray()));

    public ZPackage Recv() => incoming.Count > 0 ? incoming.Dequeue() : null;

    public bool GotNewData() => incoming.Count > 0;

    public int GetSendQueueSize() => 0;

    public int GetCurrentSendRate() => 0;

    public bool IsHost() => false;

    public void Dispose() => incoming.Clear();

    public void Close()
    {
        closed = true;
        Dispose();
    }

    public string GetEndPointString() => "fixture";

    public string GetHostName() => "fixture";

    public void GetAndResetStats(out int sent, out int received) => sent = received = 0;

    public void GetConnectionQuality(
        out float local,
        out float remote,
        out int ping,
        out float outgoing,
        out float incomingRate
    )
    {
        local = remote = 1;
        ping = 0;
        outgoing = incomingRate = 0;
    }

    public ISocket Accept() => null;

    public int GetHostPort() => 0;

    public bool Flush() => true;

    public void VersionMatch() { }
}
