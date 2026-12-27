using HarmonyLib;
using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren
    {
        internal readonly ParryTracker Parry = new ParryTracker();

        // Only the defending client consumes stamina. The normal perfect block sends
        // RPC_Stagger to the attacker owner. Suppress the launch during the round trip.
        internal bool GuardSnatch(Player p, ZDO data, long stamp, Ship ship)
        {
            return Parry.TryBlock(body, p, stamp, -SnatchOut(data, ship), Age(data));
        }

        internal void CheckNetGuard(Player p, ZDO data)
        {
            long age = Age(data);
            if (
                !Rules.GuardContact(age, data.GetBool(NetworkState.Caught))
                || data.GetZDOID(NetworkState.Target) != p.GetZDOID()
                || Aboard(p)
                || p.IsAttached()
                || p.IsRiding()
                || Escaped(p, data)
            )
                return;
            var aim = data.GetVec3(NetworkState.Aim, p.GetCenterPoint());
            if (
                !Rules.NetCatch(Flat(aim - p.GetCenterPoint()).magnitude, p.IsDodgeInvincible())
                || NetBlocked(data, p)
            )
                return;
            if (
                p.IsBlocking()
                && Parry.TryBlock(
                    body,
                    p,
                    data.GetLong(NetworkState.Start),
                    Flat(p.transform.position - transform.position).normalized
                )
            )
                BreakNet(p, data, Parry.Parried);
        }

        void BreakNet(Player p, ZDO data, bool guard)
        {
            var mine = p.GetComponent<ZNetView>().GetZDO();
            mine.Set(NetworkState.EscapedFrom, body.GetZDOID());
            Plugin.Log.LogDebug($"Net escape parry={guard} ageMs={Age(data)}");
            if (Diagnostics.Enabled)
                Diagnostics.Write(
                    $"Net escape actor={body.GetZDOID()} parried={guard} ageMs={Age(data)}"
                );
            mine.Set(NetworkState.NetGuard, guard);
            mine.Set(NetworkState.Escape, data.GetLong(NetworkState.Start));
        }

        static readonly AccessTools.FieldRef<Humanoid, Attack> CurrentAttack =
            AccessTools.FieldRefAccess<Humanoid, Attack>("m_currentAttack");
        Attack previousSwing;
        long observedCast = -1;

        // Track the windup during flight so a swing on the catch frame is recognized.
        // StartAttack creates a new Attack instance for each successful swing, including combos.
        void CheckNetCut(ZDO z, Player p)
        {
            if (
                !p
                || z.GetZDOID(NetworkState.Target) != p.GetZDOID()
                || !Rules.ActiveWindow(Age(z), Rules.NetEnd)
                || Escaped(p, z)
            )
                return;
            long cast = z.GetLong(NetworkState.Start);
            var swing = CurrentAttack(p);
            bool fresh = observedCast == cast && swing != previousSwing;
            previousSwing = swing;
            observedCast = cast;
            if (
                !z.GetBool(NetworkState.Caught)
                || !fresh
                || swing == null
                || swing.IsDone()
                || swing.m_attackType
                    is not (Attack.AttackType.Horizontal or Attack.AttackType.Vertical)
            )
                return;
            var weapon = swing.GetWeapon();
            if (weapon == null)
                return;
            var damage = weapon.GetDamage();
            if (
                !Rules.CutsNet(
                    damage.m_slash,
                    damage.m_pierce,
                    damage.m_chop,
                    damage.m_pickaxe,
                    damage.m_lightning
                )
            )
                return;
            BreakNet(p, z, false);
            if (damage.m_lightning <= 0)
                return;
            // Only the electric component travels back. Valheim applies weakness on the receiver.
            var arc = new HitData
            {
                m_point = body.GetCenterPoint(),
                m_dir = (transform.position - p.transform.position).normalized,
                m_hitType = HitData.HitType.PlayerHit,
                m_blockable = false,
                m_dodgeable = false,
            };
            arc.m_damage.m_lightning = damage.m_lightning;
            arc.SetAttacker(p);
            body.Damage(arc);
        }

        internal bool Recoil()
        {
            if (!View || !View.IsValid() || !View.IsOwner())
                return false;
            var z = View.GetZDO();
            if (
                State(z) != ActionId.Snatch
                && State(z) != ActionId.Tail
                && State(z) != ActionId.Swipe
            )
                return false;
            z.Set(NetworkState.Hit, 0L);
            z.Set(NetworkState.Recover, Plugin.Now + Rules.StunDuration + 200);
            Begin(z, ActionId.Stunned);
            return true;
        }

        long parted;

        internal void Part(Player p, ZDO data)
        {
            long stamp = data.GetLong(NetworkState.Part);
            if (
                stamp <= parted
                || !Rules.ActiveWindow(Plugin.Now - stamp, 351)
                || !Swimmer(p)
                || data.GetZDOID(NetworkState.Target) != p.GetZDOID()
            )
                return;
            parted = stamp;
            StartSurge(
                p,
                new HitData
                {
                    m_dir = data.GetVec3(NetworkState.PartDir, Vector3.zero),
                    m_pushForce = 3,
                }
            );
        }

        static Player pushed;
        static Vector3 direction;
        static float power,
            started;

        internal void StartSurge(Player p, HitData hit)
        {
            if (!Swimmer(p) || hit.m_dir.sqrMagnitude < .01f)
                return;
            pushed = p;
            started = Time.time;
            power = hit.m_pushForce;
            direction = Flat(hit.m_dir).normalized;
        }

        internal static void ApplySurge(Player p, float dt)
        {
            if (!p || pushed != p)
                return;
            float speed = Rules.Surge(power, Time.time - started);
            if (speed <= 0 || !Swimmer(p) || dt <= 0 || Motion.HeldBy)
            {
                pushed = null;
                return;
            }
            var rb = p.GetComponent<Rigidbody>();
            if (!rb || rb.isKinematic)
                return;
            var next = rb.linearVelocity + rb.GetAccumulatedForce(dt) * (dt / rb.mass);
            float extra = speed - Vector3.Dot(next, direction);
            if (extra > 0)
                rb.AddForce(direction * extra, ForceMode.VelocityChange);
        }
    }
}
