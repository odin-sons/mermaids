using System.Collections.Generic;
using UnityEngine;

namespace Siren
{
    internal sealed partial class Siren
    {
        readonly List<Collider> deckParts = new List<Collider>();
        static readonly HarmonyLib.AccessTools.FieldRef<Player, string> Attachment =
            HarmonyLib.AccessTools.FieldRefAccess<Player, string>("m_attachAnimation");

        // The local attachment fields are not available to the remote AI owner.
        static int Support(Player p)
        {
            if (p.GetControlledShip())
                return 2;
            if (p.IsAttachedToShip())
            {
                string animation = Attachment(p);
                return animation == "attach_sitship" || animation == "attach_chair" ? 1 : 2;
            }
            if (p == Player.m_localPlayer)
                return 0;
            var view = p.GetComponent<ZNetView>();
            return view && view.IsValid() ? view.GetZDO().GetInt(NetworkState.Support) : 0;
        }

        internal static void SyncSupport(Player p)
        {
            var view = p.GetComponent<ZNetView>();
            if (!view || !view.IsValid() || !view.IsOwner())
                return;
            int value = Support(p);
            if (view.GetZDO().GetInt(NetworkState.Support) != value)
                view.GetZDO().Set(NetworkState.Support, value);
        }

        internal static bool Braced(Player p) => Support(p) == 2;

        static bool AtRail() => Settings.Song.Value && Settings.RailSong.Value;

        internal static bool Singing(ZDO z) =>
            State(z) == ActionId.Song && Settings.Song.Value
            || State(z) == ActionId.RailSong && AtRail();

        // Attachments are controlled by the player's peer, independently of ship ownership.
        void Unseat(Ship ship, long age, float roll)
        {
            var p = Player.m_localPlayer;
            if (
                !Settings.BreakGrip.Value
                || !Eligible(p)
                || !ship.IsPlayerInBoat(p)
                || !SirenAI.MayTarget(View.GetZDO(), p)
            )
                return;
            bool helm = p.GetControlledShip() == ship;
            if (!helm && (!p.IsAttachedToShip() || p.GetControlledShip()))
                return;
            if (!Rules.Dislodge(helm, age, roll))
                return;
            if (helm)
                p.StopDoodadControl();
            p.AttachStop();
        }

        internal bool RailPassenger(ZDO z, Player p)
        {
            var ship = RockTarget(z);
            return ship
                && ship.IsPlayerInBoat(p)
                && Flat(Station(ship, z) - transform.position).magnitude <= 1.4f;
        }

        static bool Secured(Player p) => p.IsAttached() || Support(p) > 0;

        // Test the deck along the actual pull direction. This covers the tapered ends too.
        bool Edge(Ship ship, Player p, out Vector3 direction)
        {
            var pos = p.transform.position;
            var delta = Flat(transform.position - pos);
            direction = delta.normalized;
            if (Secured(p))
                return RejectSnatch("secured", p);
            if (!Rules.Exposed(false, delta.magnitude))
                return RejectSnatch("out-of-reach", p);
            if (delta.sqrMagnitude < .04f)
                return RejectSnatch("too-close", p);
            if (!ship.IsPlayerInBoat(p))
                return RejectSnatch("not-aboard", p);
            var frame = ship.transform;
            var hull = ship.GetComponent<Rigidbody>();
            ship.GetComponentsInChildren(false, deckParts);
            bool Supported(Vector3 point)
            {
                var ray = new Ray(point + frame.up * 1.35f, -frame.up);
                foreach (var c in deckParts)
                    if (
                        c.enabled
                        && !c.isTrigger
                        && c.attachedRigidbody == hull
                        && c.Raycast(ray, out var contact, 2.1f)
                        && Vector3.Dot(contact.normal, frame.up) > .35f
                    )
                        return true;
                return false;
            }
            Vector3 step = Vector3.ProjectOnPlane(direction, frame.up).normalized;
            if (!Supported(pos))
                return RejectSnatch("no-footing", p);
            if (
                Supported(pos + step * Settings.EdgeDistance.Value)
                || Supported(pos + step * (Settings.EdgeDistance.Value + .22f))
            )
                return RejectSnatch("inside-deck", p);
            return true;
        }

        // Edge has already collected the ship colliders. Measure only the strip
        // between this sailor and the water, once per attempt, in ship space.
        Vector3 SnatchRail(Ship ship, Vector3 feet, Vector3 outward)
        {
            var frame = ship.transform;
            var hull = ship.GetComponent<Rigidbody>();
            var step = Vector3.ProjectOnPlane(outward, frame.up).normalized;
            var top = feet;
            float height = 0;
            for (float d = 0; d <= Settings.EdgeDistance.Value + .22f; d += .04f)
            {
                var ray = new Ray(feet + step * d + frame.up * 1.6f, -frame.up);
                foreach (var c in deckParts)
                {
                    if (
                        !c.enabled
                        || c.isTrigger
                        || c.attachedRigidbody != hull
                        || !c.Raycast(ray, out var hit, 1.6f - height)
                    )
                        continue;
                    height = 1.6f - hit.distance;
                    top = hit.point;
                }
            }
            return frame.InverseTransformPoint(top);
        }

        // Keep the hands and the pull aligned as the deck turns during a leap.
        internal static Vector3 SnatchOut(ZDO z, Ship ship)
        {
            var local = z.GetVec3(NetworkState.SnatchOut, Vector3.zero);
            var direction =
                ship && local.sqrMagnitude > .01f
                    ? ship.transform.TransformDirection(local)
                    : z.GetVec3(NetworkState.Out, Vector3.zero);
            return Flat(direction).normalized;
        }

        bool SnatchBlocked(Ship ship, Player p, Vector3 rail, Vector3 outward)
        {
            var high = ship.transform.TransformPoint(rail) + ship.transform.up * .58f;
            var outside = high + outward * .65f;
            var start = transform.position + Vector3.up * 1.6f;
            // Rise outside the hull, then reach over the gunwale at shoulder level.
            var rise = new Vector3(start.x, Mathf.Max(start.y, outside.y), start.z);
            return Blocked(start, rise)
                || Blocked(rise, outside)
                || Blocked(outside, high)
                || Blocked(high, p.GetCenterPoint());
        }

        bool TrySnatch(ZDO z, Ship ship, long now)
        {
            if (!Settings.Snatch.Value)
                return RejectSnatch("disabled");
            if (!ship)
                return RejectSnatch("missing-ship");
            if (now < z.GetLong(NetworkState.YankNext))
                return RejectSnatch("cooldown");
            foreach (var p in Player.GetAllPlayers())
            {
                if (!Eligible(p) || !SirenAI.MayTarget(z, p))
                {
                    RejectSnatch("ineligible", p);
                    continue;
                }
                if (!Edge(ship, p, out var direction))
                    continue;
                var rail = SnatchRail(ship, p.transform.position, direction);
                if (SnatchBlocked(ship, p, rail, direction))
                {
                    RejectSnatch("obstruction", p);
                    continue;
                }
                z.Set(NetworkState.Hull, ship.GetComponent<ZNetView>().GetZDO().m_uid);
                z.Set(NetworkState.Rider, p.GetZDOID());
                z.Set(NetworkState.Out, direction);
                z.Set(NetworkState.SnatchOut, ship.transform.InverseTransformDirection(direction));
                z.Set(NetworkState.SnatchRail, rail);
                z.Set(NetworkState.YankTime, now);
                z.Set(NetworkState.YankNext, now + Delay(Settings.EdgeDelay.Value));
                z.Set(NetworkState.Ambush, false);
                z.Set(NetworkState.Hit, 0L);
                transform.rotation = Quaternion.LookRotation(-direction);
                body.SetLookDir(-direction);
                Begin(z, ActionId.Snatch);
                return true;
            }
            return false;
        }

        void SnatchTick(ZDO z, long age)
        {
            var p = FindPlayer(z.GetZDOID(NetworkState.Rider));
            var ship = RockTarget(z);
            string cancel =
                !Settings.Snatch.Value ? "disabled"
                : !p ? "missing-rider"
                : !ship ? "missing-ship"
                : Secured(p) ? "secured"
                : Flat(p.transform.position - transform.position).sqrMagnitude > 16 ? "out-of-range"
                : age < Rules.SnatchContact && !Edge(ship, p, out _) ? "left-edge"
                : age <= Rules.SnatchContact
                && SnatchBlocked(
                    ship,
                    p,
                    z.GetVec3(NetworkState.SnatchRail, Vector3.zero),
                    SnatchOut(z, ship)
                )
                    ? "obstruction"
                : null;
            if (cancel != null)
            {
                if (Diagnostics.Enabled)
                    Diagnostics.Write(
                        $"Snatch cancelled actor={body.GetZDOID()} reason={cancel} ageMs={age}"
                    );
                Begin(z, ActionId.Swim);
                return;
            }
            if (age >= Rules.SnatchContact && Swimmer(p))
            {
                var delta = Flat(p.transform.position - transform.position);
                if (
                    Settings.Grab.Value
                    && Plugin.Now >= z.GetLong(NetworkState.Dive)
                    && delta.magnitude <= Rules.Reach
                    && WaterHabitat.Depth(p.transform.position) > 3.15f
                )
                    Grab(z, p, delta.sqrMagnitude > .01f ? delta.normalized : transform.forward);
                else
                    Begin(z, ActionId.Swim);
                return;
            }
            if (age >= Rules.SnatchDuration)
            {
                Begin(z, ActionId.Swim);
                return;
            }
            if (age < Rules.SnatchContact && Rowing(ship))
            {
                MatchOars(ship, true);
                var contact = ship.transform.TransformPoint(
                    z.GetVec3(NetworkState.SnatchRail, Vector3.zero)
                );
                FollowRail(ship, contact + SnatchOut(z, ship) * .55f, false);
            }
            else
                body.SetMoveDir(Vector3.zero);
        }

        internal Ship PullShip(ZDO z, Player p, bool launched)
        {
            if (z.GetZDOID(NetworkState.Rider) != p.GetZDOID())
                return null;
            string reason =
                !Settings.Snatch.Value ? "disabled"
                : Secured(p) ? "secured"
                : Submerged(p) > .35f ? "submerged"
                : Flat(p.transform.position - transform.position).sqrMagnitude > (launched ? 16 : 7)
                    ? "lost-range"
                : null;
            if (reason != null)
            {
                RejectSnatch(reason, p);
                return null;
            }
            var ship = RockTarget(z);
            if (
                !launched
                && ship
                && SnatchBlocked(
                    ship,
                    p,
                    z.GetVec3(NetworkState.SnatchRail, Vector3.zero),
                    SnatchOut(z, ship)
                )
            )
            {
                RejectSnatch("obstruction", p);
                return null;
            }
            if (launched || ship && ship.IsPlayerInBoat(p) && p.GetStandingOnShip() == ship)
                return ship;
            if (Diagnostics.Enabled && Age(z) >= Rules.SnatchContact)
                RejectSnatch("lost-deck-contact", p);
            return null;
        }

        internal long launchStart = -1,
            launchAge;
        internal float launchHeight;

        void Track(Player p)
        {
            body.m_swimDepth = Rules.Follow(
                Submerged(body),
                Submerged(p),
                WaterHabitat.Depth(transform.position)
            );
        }

        bool WaterAttack(ZDO z, Player p, float distance, long now, bool allowGrab)
        {
            if (!Swimmer(p) || now < z.GetLong(NetworkState.Recover))
                return false;
            float diff = Mathf.Abs(p.transform.position.y - transform.position.y);
            bool grab =
                allowGrab
                && Settings.Grab.Value
                && distance <= Rules.Reach
                && diff < 1.6f
                && !ContactBlocked(p)
                && now >= z.GetLong(NetworkState.Dive)
                && WaterHabitat.Depth(p.transform.position) > 3.15f
                && WaterHabitat.CanPull(p);
            float reach = Settings.TailRange.Value;
            bool tail =
                diff <= 1.05f
                && now >= z.GetLong(NetworkState.NoTail)
                && Settings.Tail.Value
                && now >= z.GetLong(NetworkState.TailNext)
                && (p.transform.position - transform.position).sqrMagnitude <= reach * reach
                && !Blocked(body.GetCenterPoint(), p.GetCenterPoint());
            var previous = (ActionId)z.GetInt(NetworkState.LastWater);
            var attack = Rules.Duel(grab, tail, previous);
            if (attack == ActionId.Swim)
                return false;
            if (attack == ActionId.Tail)
            {
                attack = Rules.Counter(distance, diff, UnityEngine.Random.value);
                if (attack == ActionId.Evade)
                {
                    var side = Vector3.Cross(
                        Vector3.up,
                        Flat(p.transform.position - transform.position).normalized
                    );
                    if (UnityEngine.Random.value < .5f)
                        side = -side;
                    for (int i = 0; i < 2; i++, side = -side)
                    {
                        var dest = transform.position + side * 2;
                        if (
                            side.sqrMagnitude < .5f
                            || WaterHabitat.Depth(dest) < 1.6f
                            || Blocked(body.GetCenterPoint(), body.GetCenterPoint() + side * 2)
                        )
                            continue;
                        z.Set(NetworkState.Evade, side);
                        z.Set(NetworkState.Recover, now + 1100);
                        z.Set(NetworkState.Ambush, false);
                        Begin(z, ActionId.Evade);
                        return true;
                    }
                    attack = ActionId.Tail;
                }
            }
            z.Set(NetworkState.LastWater, (int)attack);
            z.Set(NetworkState.Hit, 0L);
            z.Set(NetworkState.Ambush, false);
            var toward = Flat(p.transform.position - transform.position).normalized;
            if (toward.sqrMagnitude < .01f)
                toward = transform.forward;
            if (attack == ActionId.Dive)
                Grab(z, p, toward);
            else
            {
                transform.rotation = Quaternion.LookRotation(toward);
                body.SetLookDir(toward);
                z.Set(NetworkState.Target, p.GetZDOID());
                z.Set(NetworkState.SweepDir, toward);
                z.Set(NetworkState.Swept, false);
                z.Set(NetworkState.TailNext, now + Delay(Settings.TailDelay.Value));
                z.Set(NetworkState.Recover, now + 2000);
                if (attack == ActionId.Swipe)
                    Plugin.Log.LogInfo(
                        $"Poison swipe start actor={body.GetZDOID()} rangeM={distance:F2} verticalM={diff:F2}"
                    );
                if (attack == ActionId.Tail)
                    z.Set(
                        NetworkState.WindupRange,
                        Vector3.Distance(p.transform.position, transform.position)
                    );
                Begin(z, attack);
                Track(p);
            }
            return true;
        }
    }
}
