using HarmonyLib;
using UnityEngine;

namespace Siren
{
    [HarmonyPatch]
    internal static class CharacterPatches
    {
        // Ground detection can read collision reports independently of solver impulses.
        [HarmonyPatch(typeof(Character), "OnCollisionStay"), HarmonyPrefix]
        static bool GroundContact(Character __instance, Collision __0)
        {
            if (Siren.Active.Count == 0 || __instance != Player.m_localPlayer)
                return true;
            var other = __0.rigidbody;
            return !other || !other.TryGetComponent<Siren>(out _);
        }

        [
            HarmonyPatch(typeof(Character), "UpdateMotion"),
            HarmonyPrefix,
            HarmonyPriority(Priority.First)
        ]
        static void Prepare(
            Character __instance,
            float __0,
            ref Rigidbody ___m_lastGroundBody,
            ref Rigidbody ___m_lastAttachBody,
            out Motion __state
        )
        {
            __state = default;
            if (Siren.Active.Count == 0)
                return;
            if (__instance == Player.m_localPlayer && Siren.Active.Count > 0)
            {
                HullGuard.SetLocalBody(Player.m_localPlayer);
                __state = Motion.Start(Player.m_localPlayer, __0, ref ___m_lastGroundBody);
                if (__state.Singing)
                    ___m_lastAttachBody = null;
            }
            else if (
                (___m_lastGroundBody || ___m_lastAttachBody)
                && __instance.TryGetComponent<Siren>(out var s)
                && !s.RestingOnDeck()
            )
            {
                if (___m_lastGroundBody && ___m_lastGroundBody.TryGetComponent<Ship>(out _))
                    ___m_lastGroundBody = null;
                if (___m_lastAttachBody && ___m_lastAttachBody.TryGetComponent<Ship>(out _))
                    ___m_lastAttachBody = null;
            }
        }

        [
            HarmonyPatch(typeof(Character), "UpdateMotion"),
            HarmonyPostfix,
            HarmonyPriority(Priority.Last)
        ]
        static void Apply(
            Character __instance,
            float __0,
            Motion __state,
            ref Rigidbody ___m_lastGroundBody
        )
        {
            __state.Finish(ref ___m_lastGroundBody);
            if (__instance == Player.m_localPlayer)
                Siren.ApplySurge(Player.m_localPlayer, __0);
        }
    }
}
