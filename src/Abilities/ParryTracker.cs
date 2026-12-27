using HarmonyLib;
using UnityEngine;

namespace Siren
{
    internal sealed class ParryTracker
    {
        static readonly System.Func<Humanoid, HitData, Character, bool> Block =
            AccessTools.MethodDelegate<System.Func<Humanoid, HitData, Character, bool>>(
                AccessTools.Method(typeof(Humanoid), "BlockAttack")
            );
        long tested = -1;
        bool blocked;

        internal bool Parried { get; private set; }

        internal int StaggerEvents { get; private set; }

        internal void RecordStagger() => StaggerEvents++;

        internal bool TryBlock(
            Character body,
            Player p,
            long stamp,
            Vector3 incoming,
            long gripAge = -1
        )
        {
            // Contact lasts several physics ticks. Charge the defender once per attack.
            if (tested == stamp)
                return blocked;
            tested = stamp;
            blocked = Parried = false;
            if (!p.IsBlocking())
                return false;

            // BlockAttack returns true even when the guard breaks. Only a successful
            // block clears the incoming effect. This contact never goes to Damage.
            var hit = new HitData
            {
                m_point = p.GetCenterPoint(),
                m_dir = incoming,
                m_blockable = true,
                m_ranged = gripAge < 0,
                m_statusEffectHash = "Mermaids_GuardContact".GetStableHashCode(),
            };
            hit.SetAttacker(body);
            hit.m_damage.m_blunt = 12;
            int before = StaggerEvents;
            bool handled = Block(p, hit, body);
            Parried = before != StaggerEvents;
            blocked = Parried || (handled && hit.m_statusEffectHash == 0);
            if (Diagnostics.Enabled)
                Diagnostics.Write(
                    $"Guard actor={body.GetZDOID()} attack={(gripAge >= 0 ? "Snatch" : "Net")} start={stamp} blocked={blocked} parried={Parried} stamina={p.GetStamina():F1}"
                );
            return blocked;
        }
    }
}
