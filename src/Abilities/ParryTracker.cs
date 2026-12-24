using HarmonyLib;
using UnityEngine;

namespace Siren
{
    internal sealed class ParryTracker
    {
        static readonly AccessTools.FieldRef<Humanoid, float> GuardAge = AccessTools.FieldRefAccess<
            Humanoid,
            float
        >("m_blockTimer");
        static readonly System.Func<Humanoid, ItemDrop.ItemData> Blocker =
            AccessTools.MethodDelegate<System.Func<Humanoid, ItemDrop.ItemData>>(
                AccessTools.Method(typeof(Humanoid), "GetCurrentBlocker")
            );
        static readonly System.Func<Humanoid, HitData, Character, bool> Block =
            AccessTools.MethodDelegate<System.Func<Humanoid, HitData, Character, bool>>(
                AccessTools.Method(typeof(Humanoid), "BlockAttack")
            );
        long tested = -1,
            parried = -1;

        internal int StaggerEvents { get; private set; }

        internal void RecordStagger() => StaggerEvents++;

        internal bool PerfectBlock(
            Character body,
            Player p,
            long stamp,
            Vector3 incoming,
            long gripAge = -1
        )
        {
            if (tested == stamp)
                return parried == stamp;
            tested = stamp;
            bool blocking = p.IsBlocking();
            var item = blocking ? Blocker(p) : null;
            float timer = GuardAge(p);
            float bonus = item?.m_shared.m_timedBlockBonus ?? 0;
            float facing = Vector3.Dot(p.transform.forward, -incoming);
            if (Diagnostics.Enabled)
                Diagnostics.Write(
                    $"Guard actor={body.GetZDOID()} attack={(gripAge >= 0 ? "Snatch" : "Net")} start={stamp} ageMs={Plugin.Now - stamp} blocking={blocking} guardMs={timer * 1000:F0} bonus={bonus:F2} facing={facing:F2} stamina={p.GetStamina():F1}"
                );
            else if (gripAge >= 0)
                Plugin.Log.LogInfo(
                    $"Snatch contact ageMs={gripAge} blocking={blocking} guardMs={timer * 1000:F0} bonus={bonus:F2} facing={facing:F2} stamina={p.GetStamina():F1}"
                );
            if (!blocking || !Rules.TimedGuard(timer, bonus))
            {
                if (Diagnostics.Enabled)
                {
                    string reason =
                        !blocking ? "not-blocking"
                        : bonus <= 1 ? "no-parry-bonus"
                        : "outside-window";
                    Diagnostics.Write(
                        $"Guard result actor={body.GetZDOID()} start={stamp} parried=False reason={reason}"
                    );
                }
                return false;
            }
            var hit = new HitData
            {
                m_point = p.GetCenterPoint(),
                m_dir = incoming,
                m_blockable = true,
            };
            hit.SetAttacker(body);
            hit.m_damage.m_blunt = 12;
            // A probe of block strength, never applied as damage to the sailor.
            int before = StaggerEvents;
            Block(p, hit, body);
            if (Diagnostics.Enabled)
                Diagnostics.Write(
                    $"Guard result actor={body.GetZDOID()} start={stamp} parried={before != StaggerEvents}"
                );
            else if (gripAge >= 0)
                Plugin.Log.LogInfo($"Snatch parried={before != StaggerEvents}");
            if (before == StaggerEvents)
                return false;
            parried = stamp;
            return true;
        }
    }
}
