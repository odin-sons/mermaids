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
            // Finish wiring the inactive template before any network or AI Awake runs.
            var holder = new GameObject("SirenTemplate");
            holder.SetActive(false);
            holder.transform.SetParent(scene.transform, false);
            var prefab = new GameObject(Plugin.Prefab);
            prefab.transform.SetParent(holder.transform, false);
            prefab.layer = LayerMask.NameToLayer("character");
            AddPhysics(prefab);
            var view = prefab.AddComponent<ZNetView>();
            view.m_type = ZDO.ObjectType.Prioritized;
            var sync = prefab.AddComponent<ZSyncTransform>();
            sync.m_syncBodyVelocity = true;
            sync.m_characterParentSync = true;

            // Character expects a Visual child. Rig animates the Mermaids mesh independently.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(prefab.transform, false);
            visual.AddComponent<Animator>().logWarnings = false;
            visual.AddComponent<CharacterAnimEvent>();
            prefab.AddComponent<ZSyncAnimation>();
            var c = prefab.AddComponent<Humanoid>();
            var eye = new GameObject("Eye").transform;
            eye.SetParent(prefab.transform, false);
            eye.localPosition = new Vector3(0, 1.94f, .55f);
            c.m_eye = eye;
            c.m_defaultItems = System.Array.Empty<GameObject>();
            c.m_randomWeapon = System.Array.Empty<GameObject>();
            c.m_randomArmor = System.Array.Empty<GameObject>();
            c.m_randomShield = System.Array.Empty<GameObject>();
            c.m_randomSets = System.Array.Empty<Humanoid.ItemSet>();
            c.m_randomItems = System.Array.Empty<Humanoid.RandomItem>();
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
            var flash = list.Find(x => x && x.name == "vfx_corpse_destruction_small");
            if (flash)
                c.m_deathEffects.m_effectPrefabs = new[]
                {
                    new EffectList.EffectData { m_prefab = flash, m_enabled = true },
                };
            AddDrops(prefab.AddComponent<CharacterDrop>(), list);
            var brain = prefab.AddComponent<SirenAI>();
            brain.m_avoidWater = false;
            brain.m_canBeAlerted = true;
            prefab.AddComponent<Siren>();
            list.Add(prefab);
            SirenSpawner.Register(scene, prefab);
            Plugin.Log.LogInfo("Registered Siren");
        }

        static void AddPhysics(GameObject prefab)
        {
            var cap = prefab.AddComponent<CapsuleCollider>();
            cap.direction = 1;
            cap.center = new Vector3(0, 1.26f, 0);
            cap.height = 2.26f;
            cap.radius = .34f;
            var body = prefab.AddComponent<Rigidbody>();
            body.mass = 70;
            body.constraints = RigidbodyConstraints.FreezeRotation;
        }

        static void AddDrops(CharacterDrop drops, List<GameObject> list)
        {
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
    }
}
