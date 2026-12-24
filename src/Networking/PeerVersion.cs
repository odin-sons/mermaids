namespace Siren
{
    internal sealed class PeerVersion
    {
        private bool received;
        private string remote;

        internal bool Receive(string version)
        {
            if (received)
                return false;
            received = true;
            remote = version;
            return true;
        }

        internal bool Matches(string local) => Rules.CanJoin(local, remote);
    }
}
