using System;
using System.Collections.Generic;
using HarmonyLib;

// Exercise the real Valheim RPC serializer without opening sockets or joining a world.
internal sealed class VersionProbe : ISocket
{
    private readonly Queue<ZPackage> incoming = new();
    private VersionProbe other;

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

        using var unverified = new ZRpc(server);
        attach.Invoke(null, new object[] { unverified, true });
        a.Invoke("Odin_Sons.Mermaids.Version", "0.0.0");
        unverified.Update(.01f);
        if (client.incoming.Count == 0)
            throw new Exception("Test version was never processed");
        if ((bool)compatible.Invoke(null, new object[] { unverified }))
            throw new Exception("Wrong version accepted");
    }

    public bool IsConnected() => true;

    public void Send(ZPackage packet) => other.incoming.Enqueue(new ZPackage(packet.GetArray()));

    public ZPackage Recv() => incoming.Count > 0 ? incoming.Dequeue() : null;

    public bool GotNewData() => incoming.Count > 0;

    public int GetSendQueueSize() => 0;

    public int GetCurrentSendRate() => 0;

    public bool IsHost() => false;

    public void Dispose() => incoming.Clear();

    public void Close() => Dispose();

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
