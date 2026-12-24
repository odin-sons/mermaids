using System.Collections.Generic;
using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren
    {
        void Summon(List<Character> nearby, Player prey)
        {
            float radius = Settings.CallRange.Value;
            if (!Settings.SpawnLeeches.Value)
                return;
            foreach (var entry in Settings.Roster.Counts)
            {
                int remaining = Settings.MaxLeeches.Value - nearby.Count;
                if (remaining <= 0)
                    break;
                if (nearby.Exists(c => Settings.Roster.Matches(c.name, entry.Key)))
                    continue;
                int count = Rules.Reinforcements(true, 0, remaining, radius, entry.Value);
                if (count == 0)
                    continue;
                var prefab = ZNetScene.instance.GetPrefab(entry.Key);
                if (
                    !prefab
                    || prefab.name != entry.Key
                    || !prefab.TryGetComponent<Character>(out var creature)
                    || creature is Player
                    || creature.m_boss
                    || prefab.TryGetComponent<Siren>(out _)
                    || !prefab.GetComponent<MonsterAI>()
                    || !prefab.GetComponent<ZNetView>()
                )
                {
                    Plugin.Log.LogWarning(
                        "Skipped missing or unsuitable summon prefab: " + entry.Key
                    );
                    continue;
                }
                SpawnGroup(nearby, prey, prefab, nearby.Count + count, radius);
            }
        }

        void SpawnGroup(
            List<Character> nearby,
            Player prey,
            GameObject prefab,
            int limit,
            float radius
        )
        {
            var origin = prey.transform.position;
            var toward = Flat(transform.position - origin).normalized;
            if (toward.sqrMagnitude < .5f)
                toward = Vector3.forward;
            float offset = Random.Range(-35f, 35f);
            for (int i = 0; i < 18 && nearby.Count < limit; i++)
            {
                var point =
                    origin
                    + Quaternion.Euler(0, offset + i * 137.5f, 0) * toward * Random.Range(10f, 16f);
                point.y = ZoneSystem.instance.m_waterLevel - .65f;
                if (
                    (point - transform.position).sqrMagnitude > radius * radius
                    || DepthBlocked(point, origin)
                    || EffectArea.IsPointInsideArea(point, EffectArea.Type.PlayerBase, 2)
                )
                    continue;
                bool clear = true;
                foreach (var player in Player.GetAllPlayers())
                    if (player && Flat(point - player.transform.position).sqrMagnitude < 81)
                        clear = false;
                foreach (var ship in Ship.Instances)
                    if (
                        ship is Ship vessel
                        && vessel
                        && Flat(point - vessel.transform.position).sqrMagnitude < 64
                    )
                        clear = false;
                if (!clear)
                    continue;
                var obj = Instantiate(prefab, point, Quaternion.LookRotation(Flat(origin - point)));
                var v = obj.GetComponent<ZNetView>();
                if (!v || !v.IsValid())
                {
                    Destroy(obj);
                    continue;
                }
                if (!v.IsOwner())
                {
                    ZNetScene.instance.Destroy(obj);
                    continue;
                }
                nearby.Add(obj.GetComponent<Character>());
            }
        }

        static bool DepthBlocked(Vector3 point, Vector3 origin)
        {
            for (int j = 0; j < 8; j++)
                if (WaterHabitat.Depth(Vector3.Lerp(point, origin, j / 8f)) < 1.6f)
                    return true;
            return false;
        }

        bool Escort(ZDO z, long now, Player target)
        {
            if (
                !Settings.Wail.Value
                || z.GetZDOID(NetworkState.Prey) != target.GetZDOID()
                || !Rules.ActiveWindow(
                    now - z.GetLong(NetworkState.Call),
                    Rules.EscortTime(Settings.CallDelay.Value)
                )
            )
                return false;
            int count = Mathf.Min(z.GetInt(NetworkState.Count), Settings.MaxLeeches.Value);
            for (int i = 0; i < count; i++)
            {
                var obj = ZNetScene.instance.FindInstance(z.GetZDOID(NetworkState.Leech + i));
                if (
                    !obj
                    || !obj.TryGetComponent<Character>(out var c)
                    || c.IsDead()
                    || c.IsTamed()
                    || (obj.transform.position - target.transform.position).sqrMagnitude > 20 * 20
                )
                    continue;
                var ai = c.GetBaseAI();
                if (ai && ai.GetTargetCreature() == target)
                    return true;
            }
            return false;
        }

        void KeepAway(Vector3 toward, float distance, long now, Player focus = null)
        {
            if (focus && distance >= 3.2f && distance < 12 && State(View.GetZDO()) == ActionId.Swim)
            {
                lureFocus = focus.GetZDOID();
                body.SetLookDir(toward);
            }
            Weave(toward, distance, now);
        }

        void Weave(Vector3 toward, float distance, long now)
        {
            var tangent = Vector3.Cross(Vector3.up, toward);
            float side = (now / 3600) % 2 == 0 ? 1 : -1;
            float drift = Mathf.Sin((now % 9600) * .0006544985f);
            float feint = Rules.Feint(now);
            var dir = (
                tangent * side * (.94f + .23f * drift - .52f * feint)
                + toward * Mathf.Clamp((distance - 7 + .72f * drift + 3.8f * feint) * .7f, -1, 1)
            ).normalized;
            // Look around both sides of shoals instead of stopping at the first dry sample.
            float best = float.NegativeInfinity;
            Vector3 choice = -toward;
            bool shallows =
                distance >= 3.2f && distance < 10 && WaterHabitat.Depth(transform.position) < 3.5f;
            for (int i = 0; i < 12; i++)
            {
                var step = Quaternion.Euler(0, i * 30, 0) * dir;
                float depth = WaterHabitat.Depth(transform.position + step * 1.65f);
                float score = Vector3.Dot(dir, step) + Mathf.Min(2.2f, depth) * .55f;
                if (shallows)
                    score += .52f * Mathf.Min(4, WaterHabitat.Depth(transform.position + step * 5));
                if (depth < 1.12f)
                    score -= 4;
                if (
                    Blocked(
                        transform.position + Vector3.up,
                        transform.position + Vector3.up + step * 1.35f
                    )
                )
                    score -= 5;
                if (distance < 3.2f)
                    score -= Vector3.Dot(toward, step) * 1.6f;
                if (score > best)
                {
                    choice = step;
                    best = score;
                }
            }
            body.SetMoveDir(choice);
        }

        bool Intercept(Player p, float range)
        {
            var velocity = Flat(p.GetVelocity());
            if (range < 2 || range > 12 || velocity.sqrMagnitude < .16f)
                return false;
            Ship closest = null;
            float best = 15;
            foreach (var item in Ship.Instances)
            {
                if (!(item is Ship ship) || !ship || !ship.m_floatCollider)
                    continue;
                var delta = Flat(ship.transform.position - p.transform.position);
                if (
                    delta.magnitude >= best
                    || Vector3.Dot(delta.normalized, velocity.normalized) < .48f
                )
                    continue;
                best = delta.magnitude;
                closest = ship;
            }
            if (!closest)
                return false;
            var point = p.transform.position + velocity.normalized * Mathf.Min(2.4f, best * .48f);
            var toward = Flat(point - transform.position);
            if (
                toward.sqrMagnitude < .25f
                || WaterHabitat.Depth(transform.position + toward.normalized * 1.1f) < 1.2f
            )
                return false;
            body.m_swimSpeed = Settings.Speed.Value * 1.28f;
            body.SetMoveDir(toward.normalized);
            return true;
        }

        // Commit to one crossing direction. Turning the camera cannot drag the destination around.
        bool CrossUnder(ZDO z, Player foe, long hit, long elapsed, float range, Vector3 forward)
        {
            if (
                elapsed < 260
                && z.GetLong(NetworkState.Cross) != hit
                && range < 4.8f
                && Vector3.Dot(Flat(transform.position - foe.transform.position), forward) > 0
                && WaterHabitat.Depth(foe.transform.position) > Submerged(foe) + 3.5f
            )
            {
                z.Set(NetworkState.Cross, hit);
                z.Set(NetworkState.Axis, forward);
            }
            if (z.GetLong(NetworkState.Cross) != hit || elapsed > 3600)
                return false;
            var axis = z.GetVec3(NetworkState.Axis, forward);
            var dest = foe.transform.position - axis * 2.7f;
            float depth = Submerged(foe) + 2.6f;
            if (
                WaterHabitat.Depth(dest) < depth + .5f
                || WaterHabitat.Depth(transform.position) < depth + .5f
                || WaterHabitat.Depth(Vector3.Lerp(transform.position, dest, .5f)) < depth + .5f
            )
                return false;
            var delta = Flat(dest - transform.position);
            bool rise = delta.magnitude < 1.1f || elapsed > 2650;
            body.m_swimDepth = rise ? Rules.WaterDepth : Mathf.Min(depth, Submerged(body) + .3f);
            body.m_swimSpeed = Settings.Speed.Value * 1.8f;
            if (delta.sqrMagnitude > .04f)
                body.SetLookDir(delta.normalized);
            body.SetMoveDir(
                rise ? Vector3.zero : delta.normalized * (Submerged(body) < depth - .65f ? .18f : 1)
            );
            if (rise && Submerged(body) <= Submerged(foe) + .8f)
            {
                z.Set(NetworkState.Cross, 0L);
                body.m_swimSpeed = Settings.Speed.Value;
                return false;
            }
            return true;
        }
    }
}
