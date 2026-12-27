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

        static float SampleDepth(float x, float z) => Depth(new Vector3(x, 0, z));
    }
}
