using UnityEngine;

namespace Siren
{
    internal static class TargetSelection
    {
        internal static Player Select(ZDO state, Vector3 origin, out float nearest)
        {
            Player target = null;
            const float range = 39;
            nearest = range;
            bool inWater = false;
            foreach (var p in Player.GetAllPlayers())
            {
                if (!Siren.Eligible(p) || p.IsRiding())
                    continue;
                var d = p.transform.position - origin;
                if (Mathf.Abs(d.y) > 14)
                    continue;
                float distance = Siren.Flat(d).magnitude;
                if (distance >= range || !SirenAI.MayTarget(state, p))
                    continue;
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
