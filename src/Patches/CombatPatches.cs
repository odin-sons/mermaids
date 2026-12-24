using HarmonyLib;
using UnityEngine;

namespace Siren
{
    [HarmonyPatch]
    internal static class CombatPatches
    {
        [HarmonyPatch(typeof(Character), "RPC_Stagger"), HarmonyPrefix]
        static bool ReactToParry(Character __instance) =>
            !__instance.TryGetComponent<Siren>(out var s) || !s.Recoil();

        [HarmonyPatch(typeof(Character), nameof(Character.Stagger)), HarmonyPrefix]
        static void CountStagger(Character __instance)
        {
            if (__instance.TryGetComponent<Siren>(out var s))
                s.Parry.RecordStagger();
        }

        [HarmonyPatch(typeof(Character), nameof(Character.IsStaggering)), HarmonyPostfix]
        static void StunWindow(Character __instance, ref bool __result)
        {
            if (
                __result
                || !__instance.TryGetComponent<Siren>(out var s)
                || !s.View
                || !s.View.IsValid()
                || !ZNet.instance
            )
                return;
            var z = s.View.GetZDO();
            __result = Siren.State(z) == ActionId.Stunned && Siren.Age(z) < Rules.StunDuration;
        }

        [HarmonyPatch(typeof(Humanoid), "BlockAttack"), HarmonyPrefix]
        static void BeforeBlock(Humanoid __instance, Character __1, out int? __state)
        {
            __state = null;
            if (__instance == Player.m_localPlayer && __1 && __1.TryGetComponent<Siren>(out var s))
                __state = s.Parry.StaggerEvents;
        }

        [HarmonyPatch(typeof(Humanoid), "BlockAttack"), HarmonyPostfix]
        static void AfterBlock(HitData __0, Character __1, int? __state)
        {
            if (
                __state.HasValue
                && __1
                && __1.TryGetComponent<Siren>(out var s)
                && __state.Value != s.Parry.StaggerEvents
            )
                __0.m_pushForce = 0;
        }
    }
}
