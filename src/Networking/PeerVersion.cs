namespace Siren
{
    internal enum SyncProvider
    {
        ServerSync,
        ConditionalConfigSync,
    }

    internal sealed class PeerVersion(bool server)
    {
        private bool received;
        private string remote;
        internal SyncProvider? RemoteProvider { get; private set; }

        internal static string Hello(string version, SyncProvider provider) => version + "|" + provider;

        // Never render arbitrary markup or control characters received from a peer.
        internal static string DependencyNotice(string id, string minimum)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 80 || !System.Version.TryParse(minimum, out var version))
                return null;
            if (version.Major == 0 && version.Minor == 0 && version.Build <= 0 && version.Revision <= 0)
                return null;
            foreach (char c in id)
                if (!char.IsLetterOrDigit(c) && c != '.' && c != '-' && c != '_')
                    return null;
            return id + " ≥ " + version;
        }

        internal bool Receive(string hello)
        {
            if (received)
                return false;
            received = true;
            int separator = hello?.IndexOf('|') ?? -1;
            remote = separator < 0 ? hello : hello.Substring(0, separator);
            RemoteProvider = separator < 0 ? null : hello.Substring(separator + 1) switch
            {
                nameof(SyncProvider.ServerSync) => SyncProvider.ServerSync,
                nameof(SyncProvider.ConditionalConfigSync) => SyncProvider.ConditionalConfigSync,
                _ => null,
            };
            return true;
        }

        internal bool Matches(string local) => Rules.CanJoin(local, remote);

        internal bool NeedsCcs(string version, SyncProvider local) =>
            !server && Matches(version) && local == SyncProvider.ServerSync
            && RemoteProvider == SyncProvider.ConditionalConfigSync;

        internal bool AcceptsProvider(SyncProvider local) =>
            RemoteProvider.HasValue
            && (RemoteProvider == local || (server ? local : RemoteProvider.Value) == SyncProvider.ServerSync);
    }
}
