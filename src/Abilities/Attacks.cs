using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren
    {
        static long Delay(float seconds) => (long)(seconds * 1000);

        static readonly System.Action<MonsterAI, Character> SetPrey =
            AccessTools.MethodDelegate<System.Action<MonsterAI, Character>>(
                AccessTools.Method(typeof(MonsterAI), "SetTarget")
            );
        static readonly AccessTools.FieldRef<MonsterAI, Character> Prey =
            AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

        static bool Callable(Character c) =>
            c
            && !c.IsPlayer()
            && !c.IsBoss()
            && !c.TryGetComponent<Siren>(out _)
            && c.GetBaseAI() is MonsterAI
            && Settings.Roster.Contains(c.name);

        internal static Player FindPlayer(ZDOID id)
        {
            foreach (var p in Player.GetAllPlayers())
                if (Eligible(p) && p.GetZDOID() == id)
                    return p;
            return null;
        }

        internal static bool Swimmer(Player p) =>
            Eligible(p)
            && !p.IsRiding()
            && !Aboard(p)
            && !p.IsAttached()
            && (p.IsSwimming() || Submerged(p) > 1f)
            && Submerged(p) > .35f;

        void Call(ZDO z, Player target)
        {
            var nearby = new List<Character>();
            foreach (var c in Character.GetAllCharacters())
                if (
                    Callable(c)
                    && !c.IsDead()
                    && !c.IsTamed()
                    && (c.transform.position - transform.position).sqrMagnitude
                        <= Settings.CallRange.Value * Settings.CallRange.Value
                )
                    nearby.Add(c);
            if (Swimmer(target))
                Summon(nearby, target);
            float Range(Character c) => (c.transform.position - transform.position).sqrMagnitude;
            nearby.Sort((a, b) => Range(a).CompareTo(Range(b)));
            int count = Mathf.Min(nearby.Count, Settings.MaxLeeches.Value);
            for (int i = 0; i < count; i++)
                z.Set(NetworkState.Leech + i, nearby[i].GetZDOID());
            Plugin.Log.LogDebug($"Wail nearby={nearby.Count} selected={count}");
            z.Set(NetworkState.Count, count);
            z.Set(NetworkState.Hit, 0L);
            z.Set(NetworkState.Ambush, false);
            z.Set(NetworkState.Prey, target.GetZDOID());
            z.Set(NetworkState.Call, Plugin.Now);
            z.Set(NetworkState.WailNext, Plugin.Now + Delay(Settings.CallDelay.Value));
            body.m_swimDepth = Mathf.Max(Rules.WaterDepth, Submerged(body));
            Begin(z, ActionId.Wail);
        }

        long heard;
        int responded,
            marked;

        void HearCall(ZDO z)
        {
            long call = z.GetLong(NetworkState.Call);
            if (!Settings.Wail.Value || !Rules.Fresh(call, 0, Plugin.Now))
                return;
            var target = FindPlayer(z.GetZDOID(NetworkState.Prey));
            if (!target || !SirenAI.MayTarget(z, target))
                return;
            if (heard != call)
            {
                heard = call;
                responded = marked = 0;
            }
            int n = Mathf.Clamp(z.GetInt(NetworkState.Count), 0, Settings.MaxLeeches.Value);
            for (int i = 0; i < n; i++)
            {
                if ((responded & (1 << i)) != 0)
                    continue;
                var obj = ZNetScene.instance.FindInstance(z.GetZDOID(NetworkState.Leech + i));
                if (
                    !obj
                    || !obj.TryGetComponent<MonsterAI>(out var brain)
                    || !obj.TryGetComponent<Character>(out var leech)
                    || !Callable(leech)
                    || leech.IsDead()
                    || leech.IsTamed()
                    || (obj.transform.position - transform.position).magnitude
                        > Settings.CallRange.Value + 2
                )
                    continue;
                if (rig && (marked & (1 << i)) == 0)
                {
                    rig.Mark(obj.transform);
                    marked |= 1 << i;
                }
                // A peer may acquire the creature after seeing the visual cue.
                var view = obj.GetComponent<ZNetView>();
                if (!view || !view.IsValid() || !Rules.CanRespond(i, responded, view.IsOwner()))
                    continue;
                responded |= 1 << i;
                brain.Alert();
                // Vanilla SetTarget only accepts a new target when its slot is empty.
                if (brain.GetTargetCreature() != target)
                {
                    Prey(brain) = null;
                    SetPrey(brain, target);
                }
            }
        }

        void Sweep(ZDO z, long age)
        {
            if (!Settings.Tail.Value || age >= 1500)
            {
                Begin(z, ActionId.Swim);
                return;
            }
            var victim = FindPlayer(z.GetZDOID(NetworkState.Target));
            if (victim && Swimmer(victim))
                Track(victim);
            if (
                age < Rules.TailImpact
                || age > Rules.TailImpact + 410
                || z.GetBool(NetworkState.Swept)
            )
                return;
            z.Set(NetworkState.Swept, true);
            if (!victim)
                Plugin.Log.LogInfo("Tail sweep target unavailable at impact");
            foreach (var player in Player.GetAllPlayers())
            {
                if (
                    !player
                    || !SirenAI.MayTarget(z, player)
                    || player != victim && !Swimmer(player)
                )
                    continue;
                var delta = player.transform.position - transform.position;
                float alignment = Vector3.Dot(
                    Flat(delta).normalized,
                    z.GetVec3(NetworkState.SweepDir, transform.forward)
                );
                float limit = Settings.TailRange.Value;
                bool contact =
                    Swimmer(player)
                    && Rules.TailContact(delta.magnitude, limit, alignment, delta.y)
                    && !Blocked(body.GetCenterPoint(), player.GetCenterPoint());
                if (player == victim)
                {
                    float windup = z.GetFloat(NetworkState.WindupRange);
                    Plugin.Log.LogInfo(
                        $"Tail sweep actor={body.GetZDOID()} startM={windup:F2} impactM={delta.magnitude:F2} verticalM={delta.y:F2} limitM={limit:F2} alignment={alignment:F2} contact={contact}"
                    );
                }
                if (!contact)
                    continue;
                var hit = new HitData
                {
                    m_point = player.GetCenterPoint(),
                    m_dir = Flat(delta).normalized,
                    m_pushForce = Rules.TailPush(Settings.TailForce.Value),
                    m_blockable = true,
                    m_dodgeable = true,
                };
                hit.m_damage.m_blunt = Settings.TailDamage.Value;
                hit.SetAttacker(body);
                player.Damage(hit);
            }
        }

        void Swipe(ZDO z, long age)
        {
            if (!Settings.Tail.Value || age >= 900)
            {
                Begin(z, ActionId.Swim);
                return;
            }
            var p = FindPlayer(z.GetZDOID(NetworkState.Target));
            if (p && Swimmer(p))
                Track(p);
            if (age < 370 || age > 560 || z.GetBool(NetworkState.Swept))
                return;
            z.Set(NetworkState.Swept, true);
            if (!p || !Swimmer(p))
            {
                Plugin.Log.LogInfo(
                    $"Poison swipe actor={body.GetZDOID()} contact=False target unavailable"
                );
                return;
            }
            var delta = p.transform.position - transform.position;
            bool contact =
                delta.sqrMagnitude <= 1.65f * 1.65f
                && Vector3.Dot(
                    Flat(delta).normalized,
                    z.GetVec3(NetworkState.SweepDir, transform.forward)
                ) >= .45f
                && !ContactBlocked(p)
                && !p.IsDodgeInvincible();
            Plugin.Log.LogInfo(
                $"Poison swipe actor={body.GetZDOID()} impactM={delta.magnitude:F2} contact={contact}"
            );
            if (!contact)
                return;
            z.Set(NetworkState.SwipeContact, z.GetLong(NetworkState.Start));
            var hit = new HitData
            {
                m_point = p.GetCenterPoint(),
                m_dir = delta.normalized,
                m_pushForce = 0,
                m_blockable = true,
                m_dodgeable = true,
            };
            hit.m_damage.m_poison = Settings.TailDamage.Value;
            hit.SetAttacker(body);
            p.Damage(hit);
        }

        static Ship Vessel(Player p)
        {
            var ship = p.GetStandingOnShip();
            if (!ship)
                ship = p.GetControlledShip();
            if (ship)
                return ship;
            foreach (var item in Ship.Instances)
                if (item is Ship vessel && vessel && vessel.IsPlayerInBoat(p))
                    return vessel;
            return null;
        }

        internal static bool CanRock(Ship ship)
        {
            if (
                !Settings.Rock.Value
                || !ship
                || !ship.m_floatCollider
                || !ship.TryGetComponent<Rigidbody>(out var hull)
            )
                return false;
            var box = ship.m_floatCollider;
            float beam = box.transform.TransformVector(Vector3.right * box.size.x).magnitude;
            return Rules.CanRock(hull.mass, beam);
        }

        Ship RockTarget(ZDO z)
        {
            var obj = ZNetScene.instance.FindInstance(z.GetZDOID(NetworkState.Hull));
            return obj ? obj.GetComponent<Ship>() : null;
        }

        float HullDistance(Ship ship, out Vector3 toHull)
        {
            var box = ship.m_floatCollider;
            var point = box.transform.InverseTransformPoint(transform.position) - box.center;
            var half = box.size * .5f;
            point.x = Mathf.Clamp(point.x, -half.x, half.x);
            point.z = Mathf.Clamp(point.z, -half.z, half.z);
            point.y = 0;
            toHull = Flat(box.transform.TransformPoint(point + box.center) - transform.position);
            return toHull.magnitude;
        }

        static Vector3 Stand(Ship ship, Vector3 left, Vector3 right, float side) =>
            ship.transform.TransformPoint((left + right) * .5f)
            + Flat(Rail.Out(ship.transform, left, right, side)).normalized * .48f;

        static Vector3 Station(Ship ship, ZDO z) =>
            Stand(
                ship,
                z.GetVec3(NetworkState.Left, Vector3.zero),
                z.GetVec3(NetworkState.Right, Vector3.zero),
                z.GetFloat(NetworkState.Bank, 1)
            );

        long outsideSince = -1;

        void RockTick(ZDO z, long age)
        {
            var ship = RockTarget(z);
            bool song = State(z) == ActionId.RailSong;
            if (
                (
                    song
                        ? !AtRail() || age >= Rules.SongDurationMs
                        : !CanRock(ship) || age >= Rules.RockDuration
                ) || !ship
            )
            {
                Begin(z, ActionId.Swim);
                return;
            }
            var station = Station(ship, z);
            float gap = Flat(station - transform.position).magnitude;
            bool aboard = ship.IsPlayerInBoat(z.GetZDOID(NetworkState.Rider));
            if (gap <= .88f)
                outsideSince = -1;
            else if (outsideSince < 0)
                outsideSince = age;
            if (!aboard || Rules.RailLost(gap, age - outsideSince))
            {
                Plugin.Log.LogInfo(
                    $"Rail release action={State(z)} ageMs={age} aboard={aboard} gap={gap:F2}"
                );
                Begin(z, ActionId.Swim);
                return;
            }
            if (!song && age > 650 && TrySnatch(z, ship, Plugin.Now))
                return;
            foreach (var p in Player.GetAllPlayers())
                if (
                    SirenAI.MayTarget(z, p)
                    && Swimmer(p)
                    && Flat(p.transform.position - transform.position).sqrMagnitude < 25
                )
                {
                    Begin(z, ActionId.Swim);
                    Track(p);
                    WaterAttack(
                        z,
                        p,
                        Flat(p.transform.position - transform.position).magnitude,
                        Plugin.Now,
                        true
                    );
                    return;
                }
            Vector3 dir = Flat(
                -Rail.Out(
                    ship.transform,
                    z.GetVec3(NetworkState.Left, Vector3.zero),
                    z.GetVec3(NetworkState.Right, Vector3.zero),
                    z.GetFloat(NetworkState.Bank, 1)
                )
            ).normalized;
            body.SetLookDir(dir);
            transform.rotation = Quaternion.LookRotation(dir);
            if (Rowing(ship))
                MatchOars(ship, true);
            FollowRail(ship, station, false);
        }

        // Unity stores the principal moments in a rotated body-local frame.
        static float InverseInertia(Rigidbody hull, Vector3 axis)
        {
            var local = Quaternion.Inverse(hull.rotation * hull.inertiaTensorRotation) * axis;
            var inertia = hull.inertiaTensor;
            return (inertia.x > 0 ? local.x * local.x / inertia.x : 0)
                + (inertia.y > 0 ? local.y * local.y / inertia.y : 0)
                + (inertia.z > 0 ? local.z * local.z / inertia.z : 0);
        }

        // Only the hull owner applies grip drag and roll torque.
        void FixedUpdate()
        {
            if (!View || !View.IsValid() || !ZNet.instance)
                return;
            var z = View.GetZDO();
            if (State(z) == ActionId.Stranded)
            {
                if (View.IsOwner())
                    DriveToWater(z);
                return;
            }
            if (State(z) == ActionId.Haul && z.GetBool(NetworkState.BankHaul))
            {
                DriveBankHaul(z);
                return;
            }
            if (State(z) == ActionId.Song && z.GetBool(NetworkState.Ambush))
            {
                if (!SirenAI.Passive)
                    Current(Age(z));
                return;
            }
            bool rail = State(z) == ActionId.RailSong;
            if (rail ? !AtRail() : !Settings.Rock.Value || State(z) != ActionId.Rock)
                return;
            long age = Age(z);
            long duration = rail ? Rules.SongDurationMs : Rules.RockDuration;
            if (age < 0 || age >= duration)
                return;
            var ship = RockTarget(z);
            if (
                !ship
                || (!rail && !CanRock(ship))
                || !ship.IsPlayerInBoat(z.GetZDOID(NetworkState.Rider))
                || Flat(Station(ship, z) - transform.position).magnitude > .88f
            )
                return;
            var view = ship.GetComponent<ZNetView>();
            if (!view || !view.IsValid())
                return;
            var hull = ship.GetComponent<Rigidbody>();
            if (!hull)
                return;
            if (view.IsOwner())
                ResistHull(ship, hull, age, duration);
            if (rail)
                return;
            var axis = ship.m_floatCollider.transform.forward;
            var up = Vector3.ProjectOnPlane(Vector3.up, axis);
            if (up.sqrMagnitude < .8f || Vector3.Dot(ship.transform.up, Vector3.up) < .72f)
                return;
            float roll = Vector3.SignedAngle(up, ship.m_floatCollider.transform.up, axis);
            Unseat(ship, age, roll);
            if (!view.IsOwner() || hull.isKinematic)
                return;
            float rate = Vector3.Dot(hull.angularVelocity, axis);
            float side = z.GetFloat(NetworkState.Bank, 1);
            var grip = ship.transform.TransformPoint(
                (z.GetVec3(NetworkState.Left, Vector3.zero)
                    + z.GetVec3(NetworkState.Right, Vector3.zero)) * .5f
            );
            float lever = Mathf.Abs(Vector3.Dot(grip - hull.worldCenterOfMass, ship.transform.right));
            float torque = Rules.RollTorque(
                age, roll, rate, Settings.RockAngle.Value, side, InverseInertia(hull, axis), lever
            );
            hull.AddTorque(axis * torque, ForceMode.Force);
            int cycle = (int)(age / 2000);
            long stamp = z.GetLong(NetworkState.Start) + cycle;
            var data = view.GetZDO();
            if (
                age % 2000 < 550
                || data.GetLong(NetworkState.LastRock) >= stamp
                || Settings.RockDamage.Value <= 0
            )
                return;
            data.Set(NetworkState.LastRock, stamp);
            var hit = new HitData
            {
                m_point = transform.position + Vector3.up * Rules.WaterDepth,
                m_dir = Vector3.down,
            };
            hit.SetAttacker(body);
            hit.m_damage.m_blunt = Settings.RockDamage.Value;
            ship.GetComponent<IDestructible>()?.Damage(hit);
        }

        Ship lastShip;
        bool hasContact;
        Ship approachShip;
        float approachSide;

        Ship pursuit;
        long rushingUntil,
            retryRush;
        float rushBank;

        static bool Rowing(Ship ship) =>
            ship.GetSpeedSetting() == Ship.Speed.Slow || ship.GetSpeedSetting() == Ship.Speed.Back;

        void MatchOars(Ship ship, bool holding)
        {
            float speed = Flat(ship.GetComponent<Rigidbody>().linearVelocity).magnitude;
            body.m_swimSpeed = Rules.PursuitSpeed(Settings.Speed.Value, speed, holding);
            body.m_swimAcceleration = .21f;
        }

        bool PursueOars(Ship ship, long now, float gap)
        {
            var box = ship.m_floatCollider;
            var frame = box.transform;
            var local = frame.InverseTransformPoint(transform.position) - box.center;
            if (pursuit != ship)
            {
                pursuit = ship;
                retryRush = rushingUntil = 0;
            }
            if (now < retryRush)
            {
                var off = Flat(frame.right * rushBank).normalized;
                KeepAway(-off, 2, now);
                return true;
            }
            if (rushingUntil == 0)
            {
                rushingUntil = now + Rules.RushTime;
                rushBank = Rules.ApproachSide(local.x, approachShip == ship ? approachSide : 0);
            }
            if (now >= rushingUntil)
            {
                rushingUntil = 0;
                retryRush = now + Rules.RushRest;
                KeepAway(-Flat(frame.right * rushBank).normalized, 2, now);
                return true;
            }
            MatchOars(ship, false);
            approachShip = ship;
            approachSide = rushBank;
            if (gap <= 1.25f && Mathf.Abs(local.z) <= Rules.RailLimit(box.size.z) + .18f)
                return false;
            // Keep the chosen side through the turn around the stern. Follow a point in hull space.
            float beam = box.size.x * .5f;
            float aimZ = Mathf.Clamp(
                local.z,
                -Rules.RailLimit(box.size.z),
                Rules.RailLimit(box.size.z)
            );
            if (local.x * rushBank < beam && Mathf.Abs(local.z) > box.size.z * .5f)
                aimZ = local.z;
            var aim = frame.TransformPoint(
                box.center + new Vector3(rushBank * (beam + .25f), local.y, aimZ)
            );
            if (
                WaterHabitat.Depth(
                    transform.position
                        + Vector3.ClampMagnitude(Flat(aim - transform.position), 1.2f)
                ) < 1.1f
            )
            {
                rushingUntil = 0;
                retryRush = now + Rules.RushRest;
                KeepAway(Flat(ship.transform.position - transform.position).normalized, 2, now);
                return true;
            }
            FollowRail(ship, aim, true);
            return true;
        }

        void FollowRail(Ship ship, Vector3 target, bool faceTravel)
        {
            var delta = Flat(target - transform.position);
            var velocity = Flat(ship.GetComponent<Rigidbody>().GetPointVelocity(target));
            var drive = Vector3.ClampMagnitude((delta * 4 + velocity) / body.m_swimSpeed, 1);
            body.SetMoveDir(drive);
            if (faceTravel && drive.sqrMagnitude > .001f)
                body.SetLookDir(drive.normalized);
        }

        bool RoundHull(Ship ship)
        {
            var box = ship.m_floatCollider;
            var frame = box.transform;
            var local = frame.InverseTransformPoint(transform.position) - box.center;
            var size = box.size;
            approachSide = Rules.ApproachSide(local.x, approachShip == ship ? approachSide : 0);
            approachShip = ship;
            if (
                !Rules.RoundEnd(
                    local.x,
                    local.z,
                    size.x,
                    size.z,
                    approachSide,
                    out float x,
                    out float z
                )
            )
                return false;
            FollowRail(ship, frame.TransformPoint(box.center + new Vector3(x, local.y, z)), true);
            return true;
        }

        Vector3 lastPoint,
            leftContact,
            rightContact;
        float lastSide,
            refresh;

        bool Contact(Ship ship, out Vector3 left, out Vector3 right, out float side)
        {
            var point = ship.transform.InverseTransformPoint(transform.position);
            if (lastShip == ship && Time.time < refresh && (point - lastPoint).sqrMagnitude < .09f)
            {
                left = leftContact;
                right = rightContact;
                side = lastSide;
                return hasContact;
            }
            hasContact = Rail.Find(ship, transform.position, out left, out right, out side);
            lastShip = ship;
            lastPoint = point;
            refresh = Time.time + .35f;
            leftContact = left;
            rightContact = right;
            lastSide = side;
            return hasContact;
        }

        // Follow successive corners outside the float box between rail attacks.
        Ship circling;
        int patrolTurn = 1;
        float retryPatrol;

        void Patrol(Ship ship)
        {
            var box = ship.m_floatCollider;
            var frame = box.transform;
            var local = frame.InverseTransformPoint(transform.position) - box.center;
            if (circling != ship)
            {
                circling = ship;
                patrolTurn = 1;
                retryPatrol = 0;
            }
            bool Clear(int turn, out Vector3 goal)
            {
                Rules.PatrolPoint(
                    local.x,
                    local.z,
                    box.size.x,
                    box.size.z,
                    turn,
                    out float x,
                    out float z
                );
                goal = frame.TransformPoint(box.center + new Vector3(x, local.y, z));
                var step = Vector3.ClampMagnitude(Flat(goal - transform.position), 1.6f);
                return WaterHabitat.Depth(transform.position + step) > 1.1f;
            }
            if (!Clear(patrolTurn, out var target))
            {
                if (Time.time < retryPatrol || !Clear(-patrolTurn, out target))
                {
                    body.SetMoveDir(Vector3.zero);
                    return;
                }
                patrolTurn = -patrolTurn;
                retryPatrol = Time.time + 1;
            }
            FollowRail(ship, target, true);
        }

        bool Special(ZDO z, Player p, long now)
        {
            if (Aboard(p) && (Settings.Rock.Value || Settings.Snatch.Value || AtRail()))
            {
                var ship = Vessel(p);
                if (!ship || !ship.m_floatCollider)
                    return false;
                bool canRock = CanRock(ship);
                if (!canRock && !Settings.Snatch.Value && !AtRail())
                    return false;
                float gap = HullDistance(ship, out _);
                bool row = Rowing(ship) && gap <= 9;
                if (
                    row
                    && (
                        !z.GetBool(NetworkState.Ambush)
                        || gap <= 1.25f
                        || z.GetLong(NetworkState.Song) > 0
                        || !SingingSite(z, transform.position)
                    )
                )
                {
                    z.Set(NetworkState.Ambush, false);
                    if (State(z) == ActionId.Wait)
                        Begin(z, ActionId.Swim);
                    if (PursueOars(ship, now, gap))
                        return true;
                }
                else
                    pursuit = null;
                if (gap <= (circling == ship ? 2.5f : 1.25f))
                {
                    if (TrySnatch(z, ship, now))
                    {
                        circling = null;
                        pursuit = null;
                        return true;
                    }
                    if (z.GetBool(NetworkState.Ambush))
                        z.Set(NetworkState.Ambush, false);
                    if (State(z) == ActionId.Wait)
                        Begin(z, ActionId.Swim);
                    bool ready = canRock && now >= z.GetLong(NetworkState.RockNext);
                    bool sing =
                        AtRail()
                        && now >= z.GetLong(NetworkState.Song)
                        && (
                            !ready
                            || !z.GetBool(NetworkState.LastRailSong)
                                && (Secured(p) || z.GetLong(NetworkState.RockNext) > 0)
                        );
                    if (!canRock && !sing)
                        return false;
                    if (!ready && !sing && Settings.Flank.Value)
                    {
                        Patrol(ship);
                        return true;
                    }
                    circling = null;
                    if (RoundHull(ship))
                        return true;
                    if (!Contact(ship, out var left, out var right, out var side))
                    {
                        var box = ship.m_floatCollider;
                        var fallback =
                            box.center + Vector3.right * (approachSide * (box.size.x * .5f + .38f));
                        FollowRail(ship, box.transform.TransformPoint(fallback), true);
                        return true;
                    }
                    if (ready && !sing && !Rail.WithinReach(ship, left, right))
                    {
                        if (!AtRail() || now < z.GetLong(NetworkState.Song))
                            return false;
                        sing = true;
                    }
                    var target = Stand(ship, left, right, side);
                    var toRail = Flat(target - transform.position);
                    if (toRail.magnitude > .48f || !ready && !sing)
                    {
                        FollowRail(ship, target, toRail.magnitude > .48f);
                        return true;
                    }
                    pursuit = null;
                    z.Set(NetworkState.LastRailSong, sing);
                    z.Set(NetworkState.Left, left);
                    z.Set(NetworkState.Right, right);
                    z.Set(NetworkState.Hull, ship.GetComponent<ZNetView>().GetZDO().m_uid);
                    z.Set(NetworkState.Rider, p.GetZDOID());
                    z.Set(NetworkState.Bank, side);
                    if (sing)
                    {
                        z.Set(NetworkState.Song, now + Delay(Settings.SongDelay.Value));
                        Begin(z, ActionId.RailSong);
                        return true;
                    }
                    z.Set(NetworkState.RockNext, now + Delay(Settings.RockDelay.Value));
                    Begin(z, ActionId.Rock);
                    return true;
                }
                RejectSnatch("outside-hull-approach", p);
            }
            return false;
        }
    }
}
