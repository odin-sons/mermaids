using HarmonyLib;

namespace Siren
{
    [HarmonyPatch]
    internal static class WorldPatches
    {
        [HarmonyPatch(typeof(ObjectDB), "UpdateRegisters"), HarmonyPrefix]
        static void RegisterItems(ObjectDB __instance)
        {
            SirenLocalization.Refresh();
            SirenItems.Register(__instance.m_items, __instance);
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake"), HarmonyPrefix]
        static void Register(ZNetScene __instance)
        {
            SirenLocalization.Refresh();
            SirenItems.Register(__instance.m_prefabs);
            SirenPrefab.Register(__instance);
        }
    }
}
