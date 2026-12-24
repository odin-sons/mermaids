using UnityEngine;

namespace Siren
{
    internal static class TargetSelection
    {
        internal static Player Select(ZDO state, Vector3 origin, out float nearest)
        {
            Player target = null;
            nearest = 39;
            bool inWater = false;
            foreach (var p in Player.GetAllPlayers())
            {
                if (!Siren.Eligible(p) || p.IsRiding() || !SirenAI.MayTarget(state, p))
                    continue;
                var d = p.transform.position - origin;
                if (Mathf.Abs(d.y) > 14)
                    continue;
                float distance = Siren.Flat(d).magnitude;
                bool close = distance < 5 && Siren.Swimmer(p);
                if (close && !inWater || close == inWater && distance < nearest)
                {
                    target = p;
                    nearest = distance;
                    inWater = close;
                }
            }
            return target;
        }
    }
}
