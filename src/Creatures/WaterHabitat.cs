using UnityEngine;

namespace Siren
{
    internal static class WaterHabitat
    {
        internal static float Depth(Vector3 p)
        {
            if (!ZoneSystem.instance.GetGroundHeight(p, out float h))
                h = WorldGenerator.instance.GetHeight(p.x, p.z);
            return ZoneSystem.instance.m_waterLevel - h;
        }

        internal static bool CoastalHabitat(Vector3 point) =>
            Rules.CoastalHabitat(point.x, point.z, SampleDepth);

        internal static readonly int Obstacles = LayerMask.GetMask(
            "Default", "static_solid", "Default_small", "piece", "vehicle", "terrain"
        );

        static readonly System.Collections.Generic.List<Ladder> ladders = new();

        static bool NearbyShip(Vector3 point)
        {
            var ships = Ship.Instances;
            if (ships.Count == 0)
                return false;
            foreach (var item in ships)
            {
                if (item is not Ship ship || !ship || !ship.isActiveAndEnabled)
                    continue;
                ship.GetComponentsInChildren(false, ladders);
                foreach (var ladder in ladders)
                    if (ladder && ladder.isActiveAndEnabled && ladder.m_targetPos
                        && Rules.BoardingLadder(ladder.m_name, ladder.m_useDistance,
                            Siren.Flat(ladder.transform.position - point).sqrMagnitude))
                        return true;
            }
            return false;
        }

        sealed class Landing
        {
            internal Vector3 position;
            internal float expires;
            internal bool reachable;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Player, Landing>
            landings = new();

        // Both the attacking peer and the victim check forced movement.
        internal static bool CanPull(Player player)
        {
            if (!Siren.Swimmer(player))
                return true;
            var point = player.transform.position;
            var landing = landings.GetOrCreateValue(player);
            if (Time.time >= landing.expires || (point - landing.position).sqrMagnitude > 4)
            {
                landing.position = point;
                landing.expires = Time.time + .5f;
                landing.reachable = NearbyShip(point)
                    || Rules.HasShallows(point.x, point.z, SampleDepth);
            }
            return landing.reachable;
        }

        static float SampleDepth(float x, float z) => Depth(new Vector3(x, 0, z));
    }
}
