using UnityEngine;

namespace Siren
{
    internal sealed class SirenSpawner
    {
        private float scan;

        internal void Update()
        {
            if (Player.m_localPlayer && ZNet.instance)
                Siren.SyncSupport(Player.m_localPlayer);
            if (
                WorldGenerator.instance == null
                || !ZNetScene.instance
                || !ZNet.instance
                || !ZoneSystem.instance
                || Time.time < scan
            )
                return;
            scan = Time.time + 2;
            var prefab = ZNetScene.instance.GetPrefab(Plugin.Prefab);
            if (
                !prefab
                || !prefab.GetComponent<Siren>()
                || Settings.Chance.Value <= 0
                || Settings.Biomes.Value == 0
            )
                return;
            foreach (var p in Player.GetAllPlayers())
            {
                if (!Siren.Eligible(p))
                    continue;
                var view = p.GetComponent<ZNetView>();
                if (!view || !view.IsValid() || !view.IsOwner())
                    continue;
                var pos = p.transform.position;
                if (Mathf.Abs(pos.y - ZoneSystem.instance.m_waterLevel) > 12)
                    continue;
                var z = view.GetZDO();
                long now = Plugin.Now;
                if (z.GetLong(NetworkState.Next) > now || Siren.Near(pos, 95))
                    continue;
                // One nearby player rolls for the group, even when they share a deck.
                bool leader = true;
                foreach (var q in Player.GetAllPlayers())
                    if (
                        q != p
                        && Siren.Eligible(q)
                        && (q.transform.position - pos).sqrMagnitude < 55 * 55
                        && q.GetPlayerID() < p.GetPlayerID()
                    )
                    {
                        leader = false;
                        break;
                    }
                if (!leader)
                    continue;
                z.Set(NetworkState.Next, now + Rules.Attempt);
                if (Random.value * 100 > Settings.Chance.Value)
                    continue;
                bool ambush = Settings.Shore.Value;
                if (
                    ambush
                    && (Settings.Biomes.Value & ~Settings.SpawnBiomes.Ocean) != 0
                    && CoastSearch.Find(pos, out var spot)
                )
                {
                    if (Siren.Near(spot, 95))
                        continue;
                    var actor = Object.Instantiate(
                        prefab,
                        spot,
                        Quaternion.LookRotation(Siren.Flat(pos - spot))
                    );
                    var data = actor.GetComponent<ZNetView>().GetZDO();
                    NetworkState.SetAction(data, ActionId.Wait, now);
                    data.Set(NetworkState.Ambush, true);
                    z.Set(NetworkState.Next, now + Rules.Cooldown);
                    Plugin.Log.LogInfo("Siren waiting at depth " + WaterHabitat.Depth(spot));
                    continue;
                }
                if (ambush && !Settings.Allows(Heightmap.Biome.Ocean))
                    continue;
                float angle = Random.Range(0f, 360f);
                for (int i = 0; i < 32; i++)
                {
                    var dir = Quaternion.Euler(0, angle + i * 137.508f, 0) * Vector3.forward;
                    Vector3 point = pos + dir * (13f + i % 8 * 3.35f);
                    point.y = ZoneSystem.instance.m_waterLevel - Rules.WaterDepth;
                    if (ambush && WorldGenerator.instance.GetBiome(point) != Heightmap.Biome.Ocean)
                        continue;
                    if (!WaterHabitat.Habitat(point) || Siren.Near(point, 95))
                        continue;
                    z.Set(NetworkState.Next, now + Rules.Cooldown);
                    Object.Instantiate(prefab, point, Quaternion.LookRotation(-dir));
                    Plugin.Log.LogInfo(
                        "Siren appeared in " + WorldGenerator.instance.GetBiome(point)
                    );
                    break;
                }
            }
        }
    }
}
