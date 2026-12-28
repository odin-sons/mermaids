using HarmonyLib;

namespace Siren
{
    [HarmonyPatch]
    internal static class WorldPatches
    {
        [HarmonyPatch(typeof(ZNetScene), "OnDestroy"), HarmonyPrefix]
        static void Unregister(ZNetScene __instance) => SirenSpawner.Remove(__instance);

        [HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood"), HarmonyPostfix]
        static void CheckWater(SpawnSystem.SpawnData __0, ref UnityEngine.Vector3 __1, ref bool __result)
        {
            if (__result && __0.m_prefab && __0.m_prefab == SirenSpawner.Prefab)
                __result = WaterHabitat.CoastalHabitat(__1);
        }

        [HarmonyPatch(typeof(ObjectDB), "UpdateRegisters"), HarmonyPrefix]
        static void RegisterItems(ObjectDB __instance)
        {
            SirenItems.Register(__instance.m_items, __instance);
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake"), HarmonyPrefix]
        static void Register(ZNetScene __instance)
        {
            SirenItems.Register(__instance.m_prefabs);
            SirenPrefab.Register(__instance);
        }
    }
}
