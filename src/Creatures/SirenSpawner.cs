using System;
using UnityEngine;

namespace Siren
{
    internal static class SirenSpawner
    {
        internal static GameObject Prefab { get; private set; }
        static ZNetScene owner;
        static SpawnSystemList list;
        static SpawnSystem.SpawnData rule;

        internal static void Register(ZNetScene scene, GameObject prefab)
        {
            if (owner == scene)
                return;
            var zone = scene.m_prefabs.Find(item => item && item.name == "_ZoneCtrl");
            if (!zone || !zone.TryGetComponent<SpawnSystem>(out var system)
                || system.m_spawnLists.Count == 0 || !system.m_spawnLists[0])
            {
                Plugin.Log.LogError("Missing world spawn list. Natural Siren spawns are unavailable.");
                return;
            }

            owner = scene;
            Prefab = prefab;
            list = system.m_spawnLists[0];
            rule = new SpawnSystem.SpawnData
            {
                m_name = "Mermaids_Swamp",
                m_prefab = prefab,
                m_spawnInterval = 30,
                m_maxSpawned = 1,
                m_spawnDistance = 95,
                m_spawnRadiusMin = 12,
                m_spawnRadiusMax = 30,
                m_maxAltitude = -Rules.SpawnDepth,
                m_groundOffset = .5f,
                m_maxLevel = 1,
            };
            ApplyBiomes(null, EventArgs.Empty);
            list.m_spawners.Add(rule);
            Settings.Chance.SettingChanged += ApplyDefaults;
            Settings.Biomes.SettingChanged += ApplyBiomes;
        }

        static void ApplyBiomes(object sender, EventArgs args)
        {
            // Only update our own entry. External replacement rules belong to their author.
            rule.m_biome = (Heightmap.Biome)(int)Settings.Biomes.Value;
            rule.m_minAltitude = Rules.MinimumSpawnAltitude(
                (rule.m_biome & Heightmap.Biome.Ocean) != 0
            );
            ApplyDefaults(sender, args);
        }

        static void ApplyDefaults(object sender, EventArgs args)
        {
            rule.m_spawnChance = Settings.Chance.Value;
            rule.m_enabled = rule.m_biome != 0 && rule.m_spawnChance > 0;
        }

        internal static void Remove(ZNetScene scene)
        {
            if (owner != scene)
                return;
            Settings.Chance.SettingChanged -= ApplyDefaults;
            Settings.Biomes.SettingChanged -= ApplyBiomes;
            if (list)
                list.m_spawners.Remove(rule);
            owner = null;
            Prefab = null;
            rule = null;
            list = null;
        }
    }
}
