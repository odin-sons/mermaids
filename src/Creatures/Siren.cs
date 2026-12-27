using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren : MonoBehaviour
    {
        internal static readonly List<Siren> Active = new List<Siren>();
        internal ZNetView View;
        Character body;
        Rig rig;
        float think;
        ZDOID lureFocus;
        SirenAI ai;

        void Awareness(Player target, bool attacking) => ai.UpdateAwareness(target, attacking);

        internal long LocalStart = -1;
        internal float Resistance;
        internal bool OnDeck;

        internal Vector3 HeadOffset()
        {
            var state = State(View.GetZDO());
            // A hand anchored to the deck also moves the rendered head. Feeding it
            // back into hull clearance pushes the body away on every physics tick.
            if (rig && state != ActionId.Dive && !Rules.HullRelativePose(state))
                return rig.HeadOffset();
            if (state == ActionId.Swim)
                return transform.forward * .55f + Vector3.up * 1.94f;
            return Vector3.up * 2.22f + transform.forward * .09f;
        }

        void Awake()
        {
            View = GetComponent<ZNetView>();
            body = GetComponent<Character>();
            ai = GetComponent<SirenAI>();
            body.m_faction = Settings.Faction.Value;
            Settings.Faction.SettingChanged += UpdateFaction;
            body.m_onDamaged += Damaged;
            Active.Add(this);
            gameObject.AddComponent<HullGuard>().Permanent = true;
        }

        void Start()
        {
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                rig = gameObject.AddComponent<Rig>();
        }

        void UpdateFaction(object sender, System.EventArgs args)
        {
            if (body)
                body.m_faction = Settings.Faction.Value;
        }

        void OnDestroy()
        {
            Settings.Faction.SettingChanged -= UpdateFaction;
            if (body)
                body.m_onDamaged -= Damaged;
            if (Diagnostics.Enabled && tracedStart >= 0)
                Diagnostics.Write(
                    $"End actor={tracedActor} action={tracedAction} start={tracedStart} reason=destroyed"
                );
            Active.Remove(this);
        }

        internal static bool Eligible(Player p) =>
            p
            && !p.IsDead()
            && !p.IsTeleporting()
            && !p.InCutscene()
            && !p.InIntro()
            && !p.InGhostMode()
            && !p.IsDebugFlying();

        internal static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v;
        }

        internal static ActionId State(ZDO z) => (ActionId)z.GetInt(NetworkState.State);

        internal static long Age(ZDO z) => Plugin.Now - z.GetLong(NetworkState.Start);

        internal static float Water(Character c)
        {
            float sea = ZoneSystem.instance.m_waterLevel,
                level = c.GetLiquidLevel();
            return Mathf.Abs(level - sea) < 6 ? level : sea;
        }

        internal static float Submerged(Character c) => Water(c) - c.transform.position.y;

        internal static bool Aboard(Player p) =>
            p.IsAttachedToShip()
            || p.GetStandingOnShip()
            || p.GetControlledShip()
            || p.InNumShipVolumes > 0 && Submerged(p) < .2f;

        void Begin(ZDO z, ActionId id)
        {
            if (id == ActionId.Song || id == ActionId.RailSong)
                Plugin.Log.LogInfo($"Siren lure action={id} actor={body.GetZDOID()}");
            if (State(z) != id)
                Plugin.Log.LogDebug(
                    $"State actor={body.GetZDOID()} {State(z)} -> {id} previousMs={Age(z)}"
                );
            if (id == ActionId.Death || id == ActionId.Stranded)
                Awareness(null, false);
            else if (id != ActionId.Wait && id != ActionId.Swim && ai && !ai.IsAlerted())
                ai.Alert();
            outsideSince = -1;
            if (
                id == ActionId.Swim
                && (State(z) == ActionId.Wail || State(z) == ActionId.Tail)
                && z.GetLong(NetworkState.Hit) > 0
            )
                z.Set(NetworkState.Hit, Plugin.Now);
            NetworkState.SetAction(z, id, Plugin.Now);
            TraceAction(z);
            body.SetMoveDir(Vector3.zero);
            if (
                id != ActionId.Dive
                && id != ActionId.Swipe
                && id != ActionId.Evade
                && id != ActionId.Tail
                && id != ActionId.Swim
                && id != ActionId.Wail
                && id != ActionId.Stunned
            )
                body.m_swimDepth = Rules.WaterDepth;
        }

        void Release(ZDO z, bool interrupted = false)
        {
            if (
                Settings.Interrupt.Value
                && Rules.Cry(
                    State(z) == ActionId.Dive,
                    z.GetBool(NetworkState.Spent),
                    Age(z),
                    interrupted
                )
            )
                z.Set(NetworkState.Cry, Plugin.Now);
            if (State(z) == ActionId.Dive && z.GetBool(NetworkState.Spent))
            {
                z.Set(NetworkState.Retreat, Plugin.Now + 3200);
                z.Set(NetworkState.Hit, 0L);
            }
            z.Set(NetworkState.Recover, Plugin.Now + 420);
            z.Set(NetworkState.Dive, Plugin.Now + Delay(Settings.GrabDelay.Value));
            z.Set(
                NetworkState.Song,
                System.Math.Max(
                    z.GetLong(NetworkState.Song),
                    Plugin.Now + Delay(Settings.GrabDelay.Value)
                )
            );
            Begin(z, ActionId.Swim);
        }

        void Damaged(float amount, Character source)
        {
            if (amount <= 0 || !source || !View || !View.IsValid() || !View.IsOwner())
                return;
            var z = View.GetZDO();
            z.Set(NetworkState.Ambush, false);
            if (State(z) == ActionId.Dive || Singing(z))
                Release(z, true);
            else if (
                State(z) == ActionId.Haul
                || State(z) == ActionId.Rock
                || State(z) == ActionId.Snatch
                || State(z) == ActionId.Wait
            )
                Begin(z, ActionId.Swim);
            if (State(z) == ActionId.Net)
                return;
            if (
                Settings.Flank.Value
                && z.GetLong(NetworkState.Hit) == 0
                && source is Player attacker
                && Eligible(attacker)
                && SirenAI.MayTarget(z, attacker)
                && body.GetHealth() > 0
            )
            {
                z.Set(NetworkState.Foe, attacker.GetZDOID());
                z.Set(NetworkState.Hit, Plugin.Now);
            }
        }

        void Update()
        {
            if (!Settings.Logging.Value || Settings.Verbosity.Value != Settings.Threshold.Debug)
            {
                UpdateSiren();
                return;
            }
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            UpdateSiren();
            long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
            totalTicks += ticks;
            peakTicks = System.Math.Max(peakTicks, ticks);
            samples++;
            if (Time.unscaledTime < nextReport)
                return;
            if (samples > 1)
            {
                double scale = 1000d / System.Diagnostics.Stopwatch.Frequency;
                Plugin.Log.LogDebug(
                    $"Siren.Update instance={GetInstanceID()} active={Active.Count} samples={samples} meanMs={totalTicks * scale / samples:F4} maxMs={peakTicks * scale:F4}"
                );
            }
            samples = 0;
            totalTicks = peakTicks = 0;
            nextReport = Time.unscaledTime + 30;
        }

        float nextReport;
        long totalTicks,
            peakTicks;
        int samples;

        void UpdateSiren()
        {
            if (!View || !View.IsValid() || !ZNet.instance)
                return;
            var z = View.GetZDO();
            TraceAction(z);
            ReceiveTug(z);
            var action = State(z);
            long started = z.GetLong(NetworkState.Start);
            long elapsed = Plugin.Now - started;
            if (action == ActionId.Net)
                CheckNetCut(z, Player.m_localPlayer);
            else
                previousSwing = null;
            bool bankHaul = action == ActionId.Haul && z.GetBool(NetworkState.BankHaul);
            SetRestingShape(action == ActionId.Stranded || (bankHaul && !body.IsSwimming()));
            DrainVictim(z);
            HearCall(z);
            // A passenger and the hull may be simulated by different peers.
            // Keep replicated character colliders from pushing a locally owned ship.
            if (
                (
                    Settings.Song.Value
                    && Singing(z)
                    && (action == ActionId.RailSong || z.GetBool(NetworkState.Ambush))
                    && elapsed >= 200
                    && elapsed <= 4100
                )
                || action == ActionId.Snatch
            )
            {
                foreach (var p in Player.GetAllPlayers())
                {
                    if (
                        !p
                        || p == Player.m_localPlayer
                        || !SirenAI.MayTarget(z, p)
                        || !Eligible(p)
                        || (Singing(z) && Braced(p))
                    )
                        continue;
                    if (action == ActionId.Snatch && p.GetZDOID() != z.GetZDOID(NetworkState.Rider))
                        continue;
                    var diff = p.transform.position - transform.position;
                    if (
                        Flat(diff).sqrMagnitude
                            > Settings.SongRadius.Value * Settings.SongRadius.Value
                        || Mathf.Abs(diff.y - Rules.WaterDepth) > 6
                    )
                        continue;
                    if (!p.TryGetComponent<HullGuard>(out var guard))
                        guard = p.gameObject.AddComponent<HullGuard>();
                    guard.Protect();
                }
            }
            if (rig && (action == ActionId.Rock || action == ActionId.RailSong))
            {
                var ship = RockTarget(z);
                rig.rail = ship ? ship.transform : null;
                rig.leftGrip = z.GetVec3(NetworkState.Left, Vector3.zero);
                rig.rightGrip = z.GetVec3(NetworkState.Right, Vector3.zero);
                rig.bank = z.GetFloat(NetworkState.Bank, 1);
            }
            if (rig && action == ActionId.Snatch)
            {
                var ship = RockTarget(z);
                var rider = FindPlayer(z.GetZDOID(NetworkState.Rider));
                rig.SetSnatch(
                    ship,
                    rider,
                    SnatchOut(z, ship),
                    z.GetVec3(NetworkState.SnatchRail, Vector3.zero)
                );
            }
            if (rig)
            {
                var focus = z.GetZDOID(NetworkState.LureFocus);
                rig.lureTarget =
                    action == ActionId.Swim && focus != ZDOID.None ? FindPlayer(focus) : null;
                rig.swipeTarget =
                    action == ActionId.Swipe ? FindPlayer(z.GetZDOID(NetworkState.Target)) : null;
                rig.swipeContact =
                    action == ActionId.Swipe && z.GetLong(NetworkState.SwipeContact, -1) == started;
                rig.bankHaul = bankHaul;
                rig.captive =
                    action == ActionId.Dive || action == ActionId.Haul
                        ? FindPlayer(z.GetZDOID(NetworkState.Target))
                        : null;
                rig.netTarget =
                    action == ActionId.Net ? FindPlayer(z.GetZDOID(NetworkState.Target)) : null;
                if (rig.netTarget && Escaped(rig.netTarget, z))
                    rig.netTarget = null;
                if (rig.netTarget)
                {
                    rig.netAim = z.GetVec3(NetworkState.Aim, rig.netTarget.GetCenterPoint());
                    rig.netOrigin = z.GetVec3(NetworkState.Origin, CastOrigin(rig.netAim));
                }
                rig.caught = action == ActionId.Net && z.GetBool(NetworkState.Caught);
                rig.actionStart = started;
                rig.Sample(
                    action,
                    Mathf.Max(0, elapsed * .001f),
                    z.GetLong(NetworkState.Kiss),
                    z.GetLong(NetworkState.Cry)
                );
            }
            if (!View.IsOwner() || Time.time < think || body.GetHealth() <= 0)
                return;
            think = Time.time + .05f;
            lureFocus = ZDOID.None;
            Tick(z);
            if (lureFocus != z.GetZDOID(NetworkState.LureFocus))
                z.Set(NetworkState.LureFocus, lureFocus);
        }

        internal bool Escaped(Player p, ZDO z)
        {
            var pv = p.GetComponent<ZNetView>();
            if (!pv || !pv.IsValid())
                return true;
            var data = pv.GetZDO();
            return data.GetLong(NetworkState.Escape, -1) == z.GetLong(NetworkState.Start)
                && data.GetZDOID(NetworkState.EscapedFrom) == body.GetZDOID();
        }

        void Dive(ZDO z, long age)
        {
            var id = z.GetZDOID(NetworkState.Target);
            Player victim = null;
            foreach (var p in Player.GetAllPlayers())
                if (Eligible(p) && p.GetZDOID() == id)
                {
                    victim = p;
                    break;
                }
            if (victim && (victim.IsRiding() || victim.IsAttached() || !SirenAI.MayTarget(z, victim)
                || !WaterHabitat.CanPull(victim)))
            {
                Release(z);
                return;
            }
            if (victim && Escaped(victim, z))
            {
                Release(z, true);
                return;
            }
            if (!victim || age >= Rules.Release || Aboard(victim) || Submerged(victim) < .15f)
            {
                Release(z);
                return;
            }
            Vector3 delta = Flat(victim.transform.position - transform.position);
            float distance = delta.magnitude;
            if (
                distance > 3.7f
                || ContactBlocked(victim)
                || WaterHabitat.Depth(victim.transform.position) < 2.65f
            )
            {
                Release(z);
                return;
            }
            body.m_swimDepth = Rules.Follow(
                Submerged(body),
                Submerged(victim),
                WaterHabitat.Depth(transform.position)
            );
            if (distance > .05f)
            {
                body.SetLookDir(delta.normalized);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(delta),
                    14
                );
            }
            body.SetMoveDir(distance > 1.15f ? delta.normalized * .43f : Vector3.zero);
            if (
                !Settings.Kiss.Value
                || !Rules.CanKiss(
                    age,
                    z.GetBool(NetworkState.Spent),
                    distance,
                    Submerged(victim),
                    Submerged(body)
                )
            )
                return;
            z.Set(NetworkState.Spent, true);
            z.Set(NetworkState.Kiss, Plugin.Now);
            if (Diagnostics.Enabled)
                Diagnostics.Write($"Kiss actor={body.GetZDOID()} depthM={Submerged(victim):F2}");
            Plugin.Log.LogDebug(
                $"Kiss depthM={Submerged(victim):F2} sirenDepthM={Submerged(body):F2} swimSetpointM={victim.m_swimDepth:F2} eyeRelativeM={victim.GetEyePoint().y - Water(victim):F2}"
            );
            var hit = new HitData
            {
                m_point = victim.GetCenterPoint(),
                m_dir = delta.normalized,
                m_pushForce = 0,
                m_blockable = false,
                m_dodgeable = true,
            };
            hit.m_damage.m_poison = Settings.Poison.Value;
            hit.SetAttacker(body);
            victim.Damage(hit);
        }

        // The native circle chooses a side. Continue that arc in deep water,
        // where the land navigation mesh may not contain a path.
        bool Flank(ZDO z, long now)
        {
            long hit = z.GetLong(NetworkState.Hit);
            if (hit <= 0)
                return false;
            long elapsed = now - hit;
            Player foe = null;
            var id = z.GetZDOID(NetworkState.Foe);
            foreach (var p in Player.GetAllPlayers())
                if (Eligible(p) && p.GetZDOID() == id)
                {
                    foe = p;
                    break;
                }
            Vector3 offset = foe ? Flat(transform.position - foe.transform.position) : Vector3.zero;
            float range = offset.magnitude;
            if (
                !Settings.Flank.Value
                || !foe
                || !Rules.Maneuver(elapsed, range, Delay(Settings.FlankDuration.Value))
                || Mathf.Abs(foe.transform.position.y - transform.position.y) > 8
            )
            {
                z.Set(NetworkState.Hit, 0L);
                return false;
            }
            var forward = Flat(foe.transform.forward).normalized;
            var radial = range > .05f ? offset / range : forward;
            float dot = Vector3.Dot(radial, forward);
            bool rear = Rules.Behind(dot);
            if (Aboard(foe))
            {
                z.Set(NetworkState.Hit, 0L);
                return false;
            }
            if (Swimmer(foe) && CrossUnder(z, foe, hit, elapsed, range, forward))
                return true;
            if (Swimmer(foe))
                Track(foe);
            bool escort = Escort(z, now, foe);
            if (elapsed >= Rules.CircleTime && WaterAttack(z, foe, range, now, rear && !escort))
                return true;
            if (escort)
            {
                KeepAway(-radial, range, now, foe);
                return true;
            }
            Vector3 tangent = Vector3.Cross(Vector3.up, radial);
            float sign = z.GetFloat(NetworkState.Side, 1);
            if (elapsed < Rules.CircleTime && ai && Pathfinding.instance)
            {
                ai.Circle(foe.transform.position);
                var native = Flat(body.GetMoveDir());
                if (
                    native.sqrMagnitude > .01f
                    && WaterHabitat.Depth(transform.position + native.normalized) > 1.15f
                )
                {
                    float turn = Vector3.Dot(native, tangent);
                    if (Mathf.Abs(turn) > .1f)
                        z.Set(NetworkState.Side, Mathf.Sign(turn));
                    return true;
                }
            }
            Vector3 dir = Rules.Approach(elapsed, dot, range)
                ? -offset - forward * (rear ? 1.1f : 0)
                : tangent * sign + radial * Mathf.Clamp((3.1f - range) * .95f, -1, 1.3f);
            dir = dir.normalized;
            if (WaterHabitat.Depth(transform.position + dir * 1.1f) <= 1.15f)
            {
                dir = -tangent * sign;
                z.Set(NetworkState.Side, -sign);
                if (WaterHabitat.Depth(transform.position + dir * 1.1f) <= 1.15f)
                    dir = Vector3.zero;
            }
            if (dir.sqrMagnitude > .01f)
                body.SetLookDir(dir);
            if (dir.sqrMagnitude < .01f)
                KeepAway(-radial, range, now, foe);
            else
                body.SetMoveDir(dir);
            return true;
        }

        void Grab(ZDO z, Player target, Vector3 dir)
        {
            if (ContactBlocked(target) || !WaterHabitat.CanPull(target))
            {
                Begin(z, ActionId.Swim);
                return;
            }
            transform.rotation = Quaternion.LookRotation(dir);
            body.SetLookDir(dir);
            z.Set(NetworkState.Target, target.GetZDOID());
            z.Set(NetworkState.Spent, false);
            z.Set(
                NetworkState.Depth,
                Mathf.Min(
                    WaterHabitat.Depth(target.transform.position) - .55f,
                    Mathf.Max(Rules.GripDepth, Submerged(target))
                )
            );
            Begin(z, ActionId.Dive);
        }

        CapsuleCollider shape;
        bool lowShape;
        Vector3 uprightCenter;
        float uprightHeight;

        void SetRestingShape(bool low)
        {
            if (lowShape == low)
                return;
            if (!shape)
            {
                shape = GetComponent<CapsuleCollider>();
                uprightCenter = shape.center;
                uprightHeight = shape.height;
            }
            lowShape = low;
            shape.height = low ? Mathf.Max(.78f, 2 * shape.radius) : uprightHeight;
            shape.center = uprightCenter - Vector3.up * ((uprightHeight - shape.height) * .5f);
        }

        static readonly AccessTools.FieldRef<Character, Vector3> FloorNormal =
            AccessTools.FieldRefAccess<Character, Vector3>("m_lastGroundNormal");

        bool HasSupport() =>
            body
            && body.IsOnGround()
            && body.GetLastGroundCollider()
            && FloorNormal(body).y >= .55f;

        internal bool RestingOnDeck()
        {
            if (!HasSupport())
                return false;
            var floor = body.GetLastGroundCollider();
            return floor
                && floor.attachedRigidbody
                && floor.attachedRigidbody.TryGetComponent<Ship>(out _);
        }

        Vector3 flopDir,
            lastKickPoint;
        int stuckKicks;
        float shoreCheck;

        static bool OnBank(Player player)
        {
            if (!player || player.IsAttached() || player.IsRiding() || Aboard(player))
                return false;
            var feet = player.transform.position;
            if (!Rules.BankHeight(feet.y - ZoneSystem.instance.m_waterLevel))
                return false;
            if (player.IsOnGround() && player.GetLastGroundCollider())
                return true;
            // Remote characters may not simulate ground contacts on the AI owner.
            return player != Player.m_localPlayer
                && Physics.Raycast(feet + Vector3.up * .15f, Vector3.down, out var hit, .35f,
                    WaterHabitat.Obstacles, QueryTriggerInteraction.Ignore)
                && hit.normal.y >= .55f
                && !hit.collider.GetComponentInParent<Ship>();
        }

        bool BankGrab(ZDO z)
        {
            if (!Settings.ShoreGrab.Value || !Settings.Grab.Value || Time.time < shoreCheck)
                return false;
            shoreCheck = Time.time + .22f;
            foreach (var p in Player.GetAllPlayers())
            {
                if (
                    !Eligible(p)
                    || !SirenAI.MayTarget(z, p)
                    || p.IsRiding()
                    || p.IsAttached()
                    || Aboard(p)
                    || p.IsDodgeInvincible()
                )
                    continue;
                var delta = p.transform.position - transform.position;
                if (
                    Mathf.Abs(delta.y) < 1.25f
                    && TryHaul(z, p, Flat(delta).magnitude, Plugin.Now, true)
                )
                    return true;
            }
            return false;
        }

        float airborneUntil;
        long lastKick = -1;

        long shoreKickCast = -1;

        Vector3 waterGoal;
        bool seekingWater;
        float lastShoreDepth,
            lastKickTime;
        readonly long[] avoidUntil = new long[16];

        float WaterRoute(Vector3 origin, Vector3 dir, Vector3 previous, out Vector3 goal)
        {
            goal = origin;
            float depth = WaterHabitat.Depth(origin);
            float best = float.NegativeInfinity;
            float firstGain = 0;
            float heading = Vector3.Dot(previous, dir);
            float prior = depth;
            for (int metres = 1; metres <= 20; metres++)
            {
                float next = WaterHabitat.Depth(origin + dir * metres);
                if (prior - next > .65f)
                    break;
                prior = next;
                if (metres <= 3)
                    firstGain += (next - depth) / 3;
                float score = Rules.ReturnScore(next, metres, firstGain, heading);
                if (score > best)
                {
                    best = score;
                    goal = origin + dir * metres;
                }
                if (next >= Rules.WaterDepth + .2f)
                    break;
            }
            return best;
        }

        // Maintain horizontal thrust through the kick despite ground friction and water drag.
        void DriveToWater(ZDO z)
        {
            if (
                shoreKickCast != z.GetLong(NetworkState.Start)
                || !body
                || body.IsDead()
                || flopDir.sqrMagnitude < .5f
                || Submerged(body) >= Rules.WaterDepth
            )
                return;
            long clock = Rules.BeachClock(Age(z), shoreKickCast);
            int pulse = Rules.Kick(clock);
            if (pulse == 0 || lastKick != clock / 3800 * 2 + pulse || RestingOnDeck())
                return;
            var rb = body.GetComponent<Rigidbody>();
            if (!rb || rb.isKinematic)
                return;
            float dt = Time.fixedDeltaTime;
            var predicted = rb.linearVelocity + rb.GetAccumulatedForce(dt) * (dt / rb.mass);
            float missing = (3.85f + .2f * stuckKicks) - Vector3.Dot(predicted, flopDir);
            if (missing > 0)
                rb.AddForce(flopDir * Mathf.Min(38 * dt, missing), ForceMode.VelocityChange);
        }

        void Flounder(ZDO z, bool deck)
        {
            long age = Rules.BeachClock(Age(z), z.GetLong(NetworkState.Start));
            int pulse = Rules.Kick(age);
            if (pulse == 0)
            {
                body.SetMoveDir(Vector3.zero);
                return;
            }
            long stamp = age / 3800 * 2 + pulse;
            if (stamp != lastKick)
            {
                var origin = transform.position;
                float depth = WaterHabitat.Depth(origin);
                float travelled = 0,
                    progress = 0,
                    speed = 0;
                if (deck || lastKick < 0 || shoreKickCast != z.GetLong(NetworkState.Start))
                {
                    seekingWater = false;
                    System.Array.Clear(avoidUntil, 0, avoidUntil.Length);
                    stuckKicks = 0;
                }
                else if (seekingWater)
                {
                    float before = Flat(waterGoal - lastKickPoint).magnitude;
                    float after = Flat(waterGoal - origin).magnitude;
                    travelled = Flat(origin - lastKickPoint).magnitude;
                    speed = travelled / Mathf.Max(.01f, Time.time - lastKickTime);
                    progress = before - after;
                    stuckKicks = Rules.ShoreProgress(before, after, depth - lastShoreDepth)
                        ? 0
                        : Mathf.Min(4, stuckKicks + 1);
                    if (stuckKicks >= 2)
                    {
                        // Reject the failed heading and its neighbours for three strokes.
                        int failed = Mathf.RoundToInt(
                            Mathf.Atan2(flopDir.x, flopDir.z) * Mathf.Rad2Deg / 22.5f
                        );
                        for (int k = -1; k <= 1; k++)
                            avoidUntil[(failed + k + 16) % 16] = stamp + 3;
                    }
                    if (after < .6f || stuckKicks >= 4)
                        seekingWater = false;
                }
                lastKickTime = Time.time;
                lastShoreDepth = depth;
                var previousDir = lastKick < 0 ? Vector3.zero : flopDir;
                shoreKickCast = deck ? -1 : z.GetLong(NetworkState.Start);
                lastKick = stamp;
                float best = float.NegativeInfinity;
                flopDir = Vector3.zero;
                var goalDir = Flat(waterGoal - origin).normalized;
                var floor = body.GetLastGroundCollider();
                var ship = deck ? floor.attachedRigidbody : null;
                var outward = ship
                    ? Flat(origin - ship.worldCenterOfMass).normalized
                    : Vector3.zero;
                for (int i = 0; i < 16; i++)
                {
                    var dir = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                    if (!deck && stamp < avoidUntil[i])
                        continue;
                    Vector3 candidate = origin;
                    float score =
                        ship
                            ? Vector3.Dot(dir, outward)
                                + .6f * Mathf.Abs(Vector3.Dot(dir, ship.transform.right))
                        : seekingWater
                            ? 8 * Vector3.Dot(dir, goalDir)
                                + Mathf.Clamp(WaterHabitat.Depth(origin + dir) - depth, -1, 1)
                        : WaterRoute(origin, dir, previousDir, out candidate);
                    if (
                        Blocked(origin + Vector3.up * .45f, origin + Vector3.up * .45f + dir * .85f)
                    )
                    {
                        if (!deck)
                            continue;
                        score -= 6;
                    }
                    if (stuckKicks >= 2)
                        score -= Mathf.Max(0, Vector3.Dot(dir, previousDir)) * stuckKicks;
                    foreach (var p in Player.GetAllPlayers())
                        if (
                            Eligible(p)
                            && (p.transform.position - origin - dir).sqrMagnitude < 1.1f
                        )
                            score -= 4;
                    if (score > best)
                    {
                        best = score;
                        flopDir = dir;
                        if (!deck && !seekingWater)
                            waterGoal = candidate;
                    }
                }
                seekingWater = !deck && flopDir != Vector3.zero;
                if (!deck && Diagnostics.Enabled)
                    Diagnostics.Write(
                        $"Return actor={body.GetZDOID()} stuck={stuckKicks} depthM={depth:F2} direction={flopDir} goal={waterGoal} movedM={travelled:F2} avgMps={speed:F2} progressM={progress:F2} delta={Flat(origin - lastKickPoint)}"
                    );
                lastKickPoint = origin;
                if (flopDir == Vector3.zero)
                {
                    body.SetMoveDir(Vector3.zero);
                    return;
                }
                var rb = body.GetComponent<Rigidbody>();
                if (rb && !rb.isKinematic)
                    rb.AddForce(
                        (
                            Vector3.up * (pulse == 1 ? 2.15f : 1.85f)
                            + flopDir * (2.45f + .35f * stuckKicks)
                        ) * UnityEngine.Random.Range(.91f, 1.1f),
                        ForceMode.VelocityChange
                    );
                airborneUntil = Time.time + .5f;
            }
            body.SetMoveDir(flopDir * (pulse == 1 ? 1 : .75f));
        }

        bool CheckStranding(ZDO z, ActionId state, bool canHunt)
        {
            bool resting = state == ActionId.Stranded;
            bool deck = RestingOnDeck();
            if (!deck && state == ActionId.Haul && z.GetBool(NetworkState.BankHaul))
                return false;
            bool ground = HasSupport();
            if (
                resting
                && !ground
                && Time.time < airborneUntil
                && Submerged(body) < Rules.WaterDepth
            )
                return true;
            if (Rules.Stranded(resting, ground, deck, Submerged(body)))
            {
                if (!resting)
                {
                    z.Set(NetworkState.Hit, 0L);
                    lastKick = -1;
                    Begin(z, ActionId.Stranded);
                }
                if (!deck && canHunt && BankGrab(z))
                    return true;
                Flounder(z, deck);
                return true;
            }
            if (!resting)
                return false;
            if (Diagnostics.Enabled)
                Diagnostics.Write(
                    $"ReturnEnd actor={body.GetZDOID()} grounded={ground} swimming={body.IsSwimming()} depthM={Submerged(body):F2}"
                );
            Begin(z, z.GetBool(NetworkState.Ambush) ? ActionId.Wait : ActionId.Swim);
            return true;
        }

        void Tick(ZDO z)
        {
            long now = Plugin.Now,
                age = Age(z);
            ActionId state = State(z);
            body.m_swimAcceleration = .06f;
            if (state == ActionId.Death)
                return;
            bool canHunt = ai.CanHunt(z);
            if (CheckStranding(z, state, canHunt))
                return;
            if (!canHunt || !SirenAI.AllowedAction(z))
            {
                if (state != ActionId.Wait && state != ActionId.Swim && state != ActionId.Stranded)
                    Begin(z, ActionId.Swim);
                Awareness(null, false);
                body.SetMoveDir(Vector3.zero);
                return;
            }
            body.m_swimSpeed = Settings.Speed.Value;
            if (state == ActionId.Net || state == ActionId.Haul)
            {
                Tow(z, age);
                return;
            }
            if (state == ActionId.Stunned)
            {
                if (age >= Rules.StunDuration)
                    Begin(z, ActionId.Swim);
                return;
            }
            if (state == ActionId.Dive)
            {
                if (Settings.Grab.Value)
                    Dive(z, age);
                else
                    Release(z);
                return;
            }
            if (state == ActionId.Snatch)
            {
                SnatchTick(z, age);
                return;
            }
            if (state == ActionId.Rock || state == ActionId.RailSong)
            {
                RockTick(z, age);
                return;
            }
            if (state == ActionId.Evade)
            {
                var side = z.GetVec3(NetworkState.Evade, Vector3.zero);
                if (age >= 650 || WaterHabitat.Depth(transform.position + side * .65f) < 1.25f)
                {
                    Begin(z, ActionId.Swim);
                    return;
                }
                body.m_swimSpeed = Mathf.Max(body.m_swimSpeed, 4f);
                body.SetMoveDir(side);
                return;
            }
            if (state == ActionId.Swipe)
            {
                Swipe(z, age);
                return;
            }
            if (state == ActionId.Tail)
            {
                Sweep(z, age);
                return;
            }
            if (state == ActionId.Wail)
            {
                if (Settings.Wail.Value && age < 2100)
                    return;
                Begin(z, ActionId.Swim);
            }
            body.m_swimDepth = Rules.WaterDepth;
            if (state == ActionId.Song)
            {
                body.SetMoveDir(Vector3.zero);
                if (
                    age < 4000
                    && (
                        z.GetBool(NetworkState.Ambush)
                            ? SingingSite(z, transform.position)
                            : Settings.Song.Value
                    )
                )
                {
                    bool combat = !z.GetBool(NetworkState.Ambush);
                    bool crowded = combat && !FindPlayer(z.GetZDOID(NetworkState.Target));
                    foreach (var player in Player.GetAllPlayers())
                        if (
                            Eligible(player)
                            && !Aboard(player)
                            && Flat(player.transform.position - transform.position).sqrMagnitude
                                < (combat ? 4 : 9)
                        )
                        {
                            if (combat && player.GetZDOID() == z.GetZDOID(NetworkState.Target))
                                z.Set(
                                    NetworkState.Song,
                                    z.GetLong(NetworkState.Song)
                                        + Delay(Settings.SongDelay.Value * .55f)
                                );
                            crowded = true;
                            break;
                        }
                    if (!crowded)
                        return;
                    z.Set(NetworkState.Ambush, false);
                }
                Begin(z, ActionId.Swim);
            }

            var target = TargetSelection.Select(z, transform.position, out float nearest);
            if (!target)
            {
                if (z.GetBool(NetworkState.Ambush))
                    z.Set(NetworkState.Ambush, false);
                if (State(z) == ActionId.Wait)
                    Begin(z, ActionId.Swim);
                Awareness(null, false);
                body.SetMoveDir(Vector3.zero);
                return;
            }
            Vector3 dir = Flat(target.transform.position - transform.position).normalized;
            if (dir.sqrMagnitude < .01f)
                dir = transform.forward;
            body.SetLookDir(dir);

            bool waiting = SingingSite(z, transform.position);
            if (z.GetBool(NetworkState.Ambush) && !waiting)
                z.Set(NetworkState.Ambush, false);
            if (
                !waiting
                && state == ActionId.Swim
                && Settings.Shore.Value
                && Settings.Song.Value
                && nearest >= 3.2f
                && nearest <= Settings.SongRadius.Value
                && !Aboard(target)
                && !target.IsAttached()
                && (Submerged(target) <= .08f || OnBank(target))
                && now >= z.GetLong(NetworkState.Song)
                && now >= z.GetLong(NetworkState.Recover)
                && now >= z.GetLong(NetworkState.Retreat)
                && now >= z.GetLong(NetworkState.Finish)
                && LureSite(transform.position, target)
                && !Blocked(transform.position + Vector3.up * 1.6f, target.GetCenterPoint())
            )
            {
                z.Set(NetworkState.Ambush, true);
                waiting = true;
            }
            if (
                waiting
                && !Aboard(target)
                && !OnBank(target)
                && Submerged(target) > .08f
                && (
                    nearest <= Settings.TailRange.Value
                    || z.GetLong(NetworkState.Song) > 0 && nearest <= Settings.SongRadius.Value
                )
            )
            {
                z.Set(NetworkState.Ambush, false);
                waiting = false;
            }
            if (!waiting && State(z) == ActionId.Wait)
                Begin(z, ActionId.Swim);
            Awareness(target, !waiting);
            bool swimming = Swimmer(target);
            bool exposed = !Aboard(target) && !target.IsAttached();
            if (
                swimming
                && Settings.Grab.Value
                && now < z.GetLong(NetworkState.Finish)
                && WaterHabitat.CanPull(target)
                && target.GetZDOID() == z.GetZDOID(NetworkState.Target)
                && WaterHabitat.Depth(target.transform.position) > 3.15f
                && !Blocked(transform.position + Vector3.up * 1.5f, target.GetCenterPoint())
            )
            {
                if (nearest <= Rules.Reach && now >= z.GetLong(NetworkState.Dive))
                {
                    z.Set(NetworkState.Finish, 0L);
                    Grab(z, target, dir);
                    return;
                }
                Track(target);
                body.SetMoveDir(dir);
                return;
            }
            if (
                swimming
                && z.GetLong(NetworkState.Hit) > 0
                && z.GetLong(NetworkState.Cross) == z.GetLong(NetworkState.Hit)
                && Flank(z, now)
            )
                return;
            if (exposed && nearest < 3.2f)
            {
                if (waiting)
                {
                    waiting = false;
                    z.Set(NetworkState.Ambush, false);
                    Begin(z, ActionId.Swim);
                    Awareness(target, true);
                }
                bool ready = now >= z.GetLong(NetworkState.Retreat);
                if (ready && Settings.ShoreGrab.Value && TryHaul(z, target, nearest, now, true))
                    return;
                bool overboard =
                    z.GetZDOID(NetworkState.Rider) == target.GetZDOID()
                    && now - z.GetLong(NetworkState.YankTime) < 2400;
                if (ready && TryHaul(z, target, nearest, now))
                    return;
                if (
                    ready
                    && swimming
                    && WaterAttack(z, target, nearest, now, overboard || !Escort(z, now, target))
                )
                    return;
                if (
                    swimming
                    && nearest > Rules.Reach
                    && Settings.Grab.Value
                    && now >= z.GetLong(NetworkState.Dive)
                    && now >= z.GetLong(NetworkState.Recover)
                    && now >= z.GetLong(NetworkState.Retreat)
                    && !Escort(z, now, target)
                    && WaterHabitat.Depth(target.transform.position) > 3.15f
                )
                {
                    Track(target);
                    body.SetMoveDir(dir);
                    return;
                }
                KeepAway(dir, nearest, now, target);
                return;
            }
            if (!waiting && exposed && now < z.GetLong(NetworkState.Retreat))
            {
                KeepAway(dir, nearest, now, target);
                return;
            }
            if (!waiting && exposed && Lure(z, target, nearest, now, dir))
                return;
            if (
                !waiting
                && Settings.Wail.Value
                && Settings.Roster.Counts.Count > 0
                && now >= z.GetLong(NetworkState.WailNext)
                && (
                    Rules.OffensiveRange(
                        Settings.OffensiveCall.Value,
                        swimming,
                        nearest,
                        Settings.CallRange.Value
                    )
                    || body.GetHealth()
                        <= body.GetMaxHealth() * Settings.HealthThreshold.Value * .01f
                )
            )
            {
                Call(z, target);
                return;
            }
            if (
                !waiting
                && swimming
                && Settings.Flank.Value
                && z.GetLong(NetworkState.Hit) == 0
                && now >= z.GetLong(NetworkState.CrossNext)
                && nearest >= 2.2f
                && nearest < 4.8f
                && Vector3.Dot(-dir, Flat(target.transform.forward).normalized) > 0
                && WaterHabitat.Depth(target.transform.position) > Submerged(target) + 3.5f
            )
            {
                z.Set(NetworkState.Foe, target.GetZDOID());
                z.Set(NetworkState.Hit, now);
                z.Set(NetworkState.CrossNext, now + 12500);
            }
            if (
                !waiting
                && exposed
                && nearest < 11
                && (!swimming || WaterHabitat.Depth(target.transform.position) <= 3.15f)
            )
            {
                if (swimming && WaterAttack(z, target, nearest, now, false))
                    return;
                KeepAway(dir, nearest, now, target);
                return;
            }
            if (Flank(z, now))
                return;
            if (Special(z, target, now))
                return;
            if (!waiting && Swimmer(target))
            {
                Track(target);
                bool escort = Escort(z, now, target);
                if (WaterAttack(z, target, nearest, now, !escort))
                    return;
                if (Settings.Flank.Value && Intercept(target, nearest))
                    return;
                if (escort || now < z.GetLong(NetworkState.Dive) || !Settings.Grab.Value)
                {
                    KeepAway(dir, nearest, now, target);
                    return;
                }
            }
            if (
                waiting
                && nearest <= Settings.SongRadius.Value
                && now >= z.GetLong(NetworkState.Song)
                && SingingSite(z, transform.position)
            )
            {
                transform.rotation = Quaternion.LookRotation(dir);
                z.Set(NetworkState.Song, now + Delay(Settings.SongDelay.Value));
                Begin(z, ActionId.Song);
                return;
            }
            if (waiting)
            {
                if (State(z) != ActionId.Wait)
                    Begin(z, ActionId.Wait);
                body.SetMoveDir(Vector3.zero);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(dir),
                    9
                );
                return;
            }
            bool chase =
                nearest > (Aboard(target) ? .72f : 1.35f)
                && WaterHabitat.Depth(transform.position + dir * 1.1f) > 1.15f;
            if (!chase && exposed)
                KeepAway(dir, nearest, now, target);
            else
                body.SetMoveDir(chase ? dir : Vector3.zero);
        }
    }
}
