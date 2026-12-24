using System.Collections.Generic;
using UnityEngine;

namespace Siren
{
    internal static class CoastSearch
    {
        static readonly List<Vector3> Markers = new List<Vector3>();
        static float refresh;

        static void Scan()
        {
            if (Time.time < refresh)
                return;
            refresh = Time.time + 20;
            Markers.Clear();
            foreach (var s in Object.FindObjectsByType<CreatureSpawner>(FindObjectsSortMode.None))
                if (s.m_creaturePrefab && s.m_creaturePrefab.name.StartsWith("Abomination"))
                    Markers.Add(s.transform.position);
            foreach (var c in Character.GetAllCharacters())
                if (c && c.name.StartsWith("Abomination"))
                    Markers.Add(c.transform.position);
            foreach (var a in Object.FindObjectsByType<OfferingBowl>(FindObjectsSortMode.None))
                if (a.transform.position.y < ZoneSystem.instance.m_waterLevel)
                    Markers.Add(a.transform.position);
        }

        internal static bool Find(Vector3 origin, out Vector3 best)
        {
            Scan();
            best = default;
            float score = float.MaxValue;
            float phase = Random.Range(0f, 30f);
            // Search along depth transitions. Check the expensive open-water rays only for contenders.
            for (int i = 0; i < 24; i++)
            {
                var dir = Quaternion.Euler(0, phase + 15 * i, 0) * Vector3.forward;
                var prev = origin + dir * 11;
                float prior = WaterHabitat.Depth(prev);
                for (int r = 14; r <= 35; r += 3)
                {
                    Vector3 sample = origin + dir * r;
                    float d = WaterHabitat.Depth(sample);
                    Vector3 point = sample;
                    if ((prior - 1.6f) * (d - 1.6f) < 0)
                        point = Vector3.Lerp(prev, sample, Mathf.InverseLerp(prior, d, 1.6f));
                    prev = sample;
                    prior = d;
                    if (point == sample && !Rules.Shallow(d))
                        continue;
                    float depth = WaterHabitat.Depth(point);
                    if (!Rules.Shallow(depth))
                        continue;
                    point.y = ZoneSystem.instance.m_waterLevel;
                    float rank = Mathf.Abs(r - 16) + Mathf.Abs(depth - 1.6f) * 5;
                    foreach (var marker in Markers)
                        if ((point - marker).sqrMagnitude < 24 * 24)
                        {
                            rank -= 30;
                            break;
                        }
                    if (rank >= score || !WaterHabitat.WaterSite(point, true))
                        continue;
                    score = rank;
                    best = point;
                    best.y -= Mathf.Min(Rules.WaterDepth, depth - .08f);
                }
            }
            return score < float.MaxValue;
        }
    }
}
