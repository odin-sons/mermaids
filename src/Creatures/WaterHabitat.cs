using UnityEngine;

namespace Siren
{
    internal static class WaterHabitat
    {
        internal static float Depth(Vector3 p)
        {
            float h;
            if (!ZoneSystem.instance.GetGroundHeight(p, out h))
                h = WorldGenerator.instance.GetHeight(p.x, p.z);
            return ZoneSystem.instance.m_waterLevel - h;
        }

        internal static bool Habitat(Vector3 point) => WaterSite(point, false);

        internal static bool WaterSite(Vector3 point, bool shallow)
        {
            var biome = WorldGenerator.instance.GetBiome(point);
            if (!Settings.Allows(biome))
                return false;
            bool ocean = biome == Heightmap.Biome.Ocean;
            if (ocean && shallow)
                return false;
            float depth = Depth(point);
            if (shallow ? !Rules.Shallow(depth) : depth < 3.25f)
                return false;
            int open = 0;
            bool shore = false;
            for (int i = 0; i < 12; i++)
            {
                var ray = Quaternion.Euler(0, i * 30, 0) * Vector3.forward;
                bool deep = true;
                for (int r = 4; r <= 60; r += 4)
                {
                    Vector3 sample = point + ray * r;
                    float d = Depth(sample);
                    if (d <= .12f)
                    {
                        if (ocean || Settings.Allows(WorldGenerator.instance.GetBiome(sample)))
                            shore = true;
                        break;
                    }
                    if (d < 1.05f)
                        deep = false;
                    if (r == 36 && deep)
                        open++;
                }
            }
            return (ocean || shore) && open >= 3;
        }
    }
}
