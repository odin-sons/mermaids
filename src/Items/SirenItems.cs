using System.Collections.Generic;
using UnityEngine;

namespace Siren
{
    internal static class SirenItems
    {
        static readonly string[] Names = { "TrophySirenTail", "SirenNecklace" };
        static readonly GameObject[] Items = new GameObject[Names.Length];
        static GameObject holder;
        static SirenNecklace effect;
        static SecondWind secondWind;

        // ObjectDB and ZNetScene can initialize in either order. Both must see the same prefabs.
        internal static void Register(List<GameObject> list, ObjectDB db = null)
        {
            if (!list.Exists(item => item && item.name == "TrophyNeck"))
                return;
            if (!holder)
            {
                holder = new GameObject("MermaidsItems");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                effect = ScriptableObject.CreateInstance<SirenNecklace>();
                effect.name = "Mermaids_SirenNecklace";
                effect.m_name = "$mermaids_drying_name";
                effect.m_tooltip = "$mermaids_drying";
                secondWind = ScriptableObject.CreateInstance<SecondWind>();
                secondWind.name = "Mermaids_SecondWind";
                secondWind.m_name = "$mermaids_secondwind";
                secondWind.m_tooltip = "$mermaids_secondwind_desc";
                try
                {
                    RewardModels.Load();
                }
                catch (System.Exception error)
                {
                    Plugin.Log.LogWarning($"Using vanilla visuals for unloaded rewards: {error}");
                }
            }
            for (int i = 0; i < Names.Length; i++)
            {
                var name = Names[i];
                var existing = list.Find(o => o && o.name == name);
                if (existing)
                {
                    if (existing != Items[i])
                        Plugin.Log.LogError($"Item name collision: {name}");
                    continue;
                }
                if (!Items[i])
                {
                    bool necklace = name == "SirenNecklace";
                    var source = list.Find(o =>
                        o && o.name == (necklace ? "SilverNecklace" : "TrophyNeck")
                    );
                    if (!source)
                        continue;
                    var item = Object.Instantiate(source, holder.transform, false);
                    item.name = name;
                    item.SetActive(true);
                    var data = item.GetComponent<ItemDrop>().m_itemData;
                    data.m_dropPrefab = item;
                    var shared = data.m_shared;
                    shared.m_name = "$mermaids_" + name.ToLowerInvariant();
                    shared.m_description = shared.m_name + "_desc";
                    shared.m_itemType = necklace
                        ? ItemDrop.ItemData.ItemType.Trinket
                        : ItemDrop.ItemData.ItemType.Trophy;
                    shared.m_weight = necklace ? .5f : 2f;
                    shared.m_maxStackSize = necklace ? 1 : 20;
                    shared.m_value = 0;
                    shared.m_equipStatusEffect = necklace ? effect : null;
                    if (necklace)
                    {
                        shared.m_maxAdrenaline = 10f;
                        shared.m_fullAdrenalineSE = secondWind;
                    }
                    RewardModels.Apply(item, i, shared);
                    Items[i] = item;
                }
                list.Add(Items[i]);
            }
            if (db && Items[0])
            {
                int row = 0;
                foreach (var item in list)
                {
                    if (!item || item == Items[0] || !item.TryGetComponent<ItemDrop>(out var drop))
                        continue;
                    var shared = drop.m_itemData.m_shared;
                    if (shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy)
                        row = Mathf.Max(row, shared.m_trophyPos.y + 1);
                }
                Items[0].GetComponent<ItemDrop>().m_itemData.m_shared.m_trophyPos = new Vector2Int(
                    0,
                    row
                );
            }
            if (db && !db.GetStatusEffect(effect.NameHash()))
                db.m_StatusEffects.Add(effect);
            if (db && !db.GetStatusEffect(secondWind.NameHash()))
                db.m_StatusEffects.Add(secondWind);
        }

        internal static void Cleanup()
        {
            if (holder)
                Object.Destroy(holder);
            if (effect)
                Object.Destroy(effect);
            if (secondWind)
                Object.Destroy(secondWind);
            RewardModels.Cleanup();
        }
    }
}
