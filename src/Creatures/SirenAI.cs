using HarmonyLib;
using UnityEngine;

namespace Siren
{
    // Valheim calls BaseAI.UpdateAI for ownership, alerts, timers and regeneration.
    // The Siren component selects abilities separately on the owning peer.
    internal sealed class SirenAI : MonsterAI
    {
        // Keep BaseAI timers and replication without running MonsterAI pathfinding
        // and weapon attacks in parallel with the Siren's aquatic state machine.
        static readonly System.Func<BaseAI, float, bool> UpdateBase =
            AccessTools.MethodDelegate<System.Func<BaseAI, float, bool>>(
                AccessTools.Method(typeof(BaseAI), nameof(UpdateAI)),
                null,
                false
            );

        public override bool UpdateAI(float dt) => UpdateBase(this, dt);

        internal static void ReplaceOnTemplate(GameObject prefab)
        {
            if (prefab.activeInHierarchy)
                throw new System.InvalidOperationException("The Siren template must be inactive");

            var neck = prefab.GetComponent<MonsterAI>();
            var brain = prefab.AddComponent<SirenAI>();
            brain.m_pathAgentType = neck.m_pathAgentType;
            brain.m_randomCircleInterval = neck.m_randomCircleInterval;
            brain.m_viewRange = neck.m_viewRange;
            brain.m_viewAngle = neck.m_viewAngle;
            brain.m_hearRange = neck.m_hearRange;
            brain.m_avoidWater = false;
            brain.m_canBeAlerted = true;
            brain.m_alertedEffects = new EffectList();
            // The clone must have exactly one BaseAI before Character.Awake runs.
            DestroyImmediate(neck);
        }

        internal void Circle(Vector3 point) => RandomMovementArroundPoint(.05f, point, 3.4f, false);

        internal void UpdateAwareness(Player player, bool attacking)
        {
            var state = m_nview.GetZDO();
            var id = player ? player.GetZDOID() : ZDOID.None;
            if (state.GetZDOID(NetworkState.Awareness) != id)
                state.Set(NetworkState.Awareness, id);
            if (HaveTarget() != (player != null))
                SetTargetInfo(id);
            if (IsAlerted() != attacking)
                SetAlerted(attacking);
        }

        public override Character GetTargetCreature()
        {
            if (!m_nview || !m_nview.IsValid())
                return null;

            // Ownership may change mid-attack before the new owner runs target selection.
            var state = m_nview.GetZDO();
            var key = TargetKey(state);
            var id = state.GetZDOID(key);
            return id == ZDOID.None ? null : Siren.FindPlayer(id);
        }

        static string TargetKey(ZDO state) =>
            Siren.State(state) switch
            {
                ActionId.Dive or ActionId.Haul or ActionId.Net or ActionId.Swipe or ActionId.Tail =>
                    NetworkState.Target,
                ActionId.Song when !state.GetBool(NetworkState.Ambush) => NetworkState.Target,
                ActionId.Snatch or ActionId.RailSong or ActionId.Rock => NetworkState.Rider,
                ActionId.Wail => NetworkState.Prey,
                _ => NetworkState.Awareness,
            };

        internal static bool AllowedAction(ZDO state)
        {
            if (!Passive)
                return true;
            var key = TargetKey(state);
            return key == NetworkState.Awareness
                || state.GetZDOID(key) == state.GetZDOID(NetworkState.Provoker);
        }

        internal static bool Passive => ZoneSystem.instance.GetGlobalKey(GlobalKeys.PassiveMobs);

        internal static bool MayTarget(ZDO state, Player player) =>
            !Passive
            || (
                player
                && player.GetZDOID() != ZDOID.None
                && state.GetZDOID(NetworkState.Provoker) == player.GetZDOID()
            );

        protected override void OnDamaged(float damage, Character attacker)
        {
            base.OnDamaged(damage, attacker);
            if (
                damage <= 0
                || attacker is not Player player
                || !m_nview.IsValid()
                || !m_nview.IsOwner()
                || !Passive
                || !Siren.Eligible(player)
            )
                return;
            var state = m_nview.GetZDO();
            var current = state.GetZDOID(NetworkState.Provoker);
            if (current != ZDOID.None && current != player.GetZDOID() && Siren.FindPlayer(current))
                return;
            state.Set(NetworkState.Provoker, player.GetZDOID());
            state.Set(NetworkState.LastSensed, Plugin.Now);
        }

        internal bool CanHunt(ZDO state)
        {
            var id = state.GetZDOID(NetworkState.Provoker);
            bool passive = Passive;
            if (!Rules.CanHunt(passive, id != ZDOID.None))
                return false;
            if (id == ZDOID.None)
                return true;
            var foe = passive ? Siren.FindPlayer(id) : null;
            if (foe)
            {
                long now = Plugin.Now;
                long elapsed = now - state.GetLong(NetworkState.LastSensed);
                bool sensed = CanHearTarget(foe) || CanSeeTarget(foe);
                if (sensed && (elapsed >= 1000 || elapsed < 0))
                    state.Set(NetworkState.LastSensed, now);
                if (Rules.RemembersAttacker(elapsed, sensed))
                    return true;
            }
            state.Set(NetworkState.Provoker, ZDOID.None);
            state.Set(NetworkState.Hit, 0L);
            return !passive;
        }
    }
}
