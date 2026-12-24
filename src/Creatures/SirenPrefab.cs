using System.Collections.Generic;
using UnityEngine;

namespace Siren
{
    internal static class SirenPrefab
    {
        internal static void Register(ZNetScene scene)
        {
            var list = scene.m_prefabs;
            if (list.Exists(x => x && x.name == Plugin.Prefab))
            {
                Plugin.Log.LogError("Prefab Siren already exists. Skipping registration.");
                return;
            }
            var source = list.Find(x => x && x.name == "Neck");
            if (!source)
            {
                Plugin.Log.LogError("Neck prefab missing");
                return;
            }
            var holder = new GameObject("SirenTemplate");
            holder.SetActive(false);
            holder.transform.SetParent(scene.transform, false);
            var prefab = Object.Instantiate(source, holder.transform, false);
            prefab.name = Plugin.Prefab;
            prefab.SetActive(true);
            var c = prefab.GetComponent<Character>();
            c.m_name = "$mermaids_siren";
            c.m_faction = Settings.Faction.Value;
            c.m_damageModifiers.m_lightning = HitData.DamageModifier.Weak;
            c.m_health = 180;
            c.m_swimDepth = Rules.WaterDepth;
            c.m_swimSpeed = Settings.Speed.Value;
            c.m_swimAcceleration = .06f;
            c.m_swimTurnSpeed = 150;
            c.m_speed = 1.5f;
            c.m_canSwim = true;
            c.m_staggerWhenBlocked = true;
            c.m_deathAnimation = false;
            var flash = list.Find(x => x && x.name == "vfx_creature_death");
            foreach (var effect in c.m_deathEffects.m_effectPrefabs)
            {
                if (!effect.m_prefab || !effect.m_prefab.TryGetComponent<Ragdoll>(out var ragdoll))
                    continue;
                foreach (var removal in ragdoll.m_removeEffect.m_effectPrefabs)
                    if (
                        removal.m_enabled
                        && removal.m_prefab
                        && removal.m_prefab.name.StartsWith("vfx_")
                    )
                    {
                        flash = removal.m_prefab;
                        break;
                    }
                if (flash)
                    break;
            }
            if (!flash)
                flash = list.Find(x => x && x.name == "vfx_corpse_destruction_small");
            if (!flash)
                foreach (var effect in c.m_deathEffects.m_effectPrefabs)
                    if (effect.m_prefab && effect.m_prefab.name.StartsWith("vfx_"))
                    {
                        flash = effect.m_prefab;
                        break;
                    }
            c.m_deathEffects = new EffectList();
            if (flash)
                c.m_deathEffects.m_effectPrefabs = new[]
                {
                    new EffectList.EffectData { m_prefab = flash, m_enabled = true },
                };
            c.m_waterEffects = new EffectList();
            var cap = prefab.GetComponent<CapsuleCollider>();
            cap.direction = 1;
            cap.center = new Vector3(0, 1.26f, 0);
            cap.height = 2.26f;
            cap.radius = .34f;
            var view = prefab.GetComponent<ZNetView>();
            view.m_persistent = false;
            var drops = prefab.GetComponent<CharacterDrop>();
            if (drops)
            {
                drops.m_drops = new List<CharacterDrop.Drop>();
                // Valheim uses an exclusive maximum for integer drop counts.
                void AddDrop(string name, int maximum, float chance = 1f, bool unique = false)
                {
                    var item = list.Find(x => x && x.name == name);
                    if (item)
                        drops.m_drops.Add(
                            new CharacterDrop.Drop
                            {
                                m_prefab = item,
                                m_amountMin = 1,
                                m_amountMax = maximum + 1,
                                m_chance = chance,
                                m_levelMultiplier = !unique,
                                m_dontScale = unique,
                            }
                        );
                    else
                        Plugin.Log.LogWarning($"Missing Siren drop {name}");
                }
                AddDrop("AmberPearl", 2);
                AddDrop("Bloodbag", 2);
                AddDrop("Ruby", 1, .25f);
                AddDrop("SilverNecklace", 1, .40f, true);
                AddDrop("TrophySirenTail", 1, .20f, true);
                AddDrop("SirenNecklace", 1, .08f, true);
            }
            foreach (var lod in prefab.GetComponentsInChildren<LODGroup>(true))
                lod.enabled = false;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                r.forceRenderingOff = true;
            SirenAI.ReplaceOnTemplate(prefab);
            prefab.AddComponent<Siren>();
            list.Add(prefab);
            Plugin.Log.LogInfo("Registered Siren");
        }
    }
}
