using UnityEngine;

namespace Siren
{
    internal struct Motion
    {
        Rigidbody rb,
            deck;
        Vector3 velocity;
        float step;
        bool vertical,
            towing;
        internal bool Singing => rb && !vertical && !towing;
        Player victim;
        Quaternion facing;
        static Siren captor;
        internal static Siren HeldBy;

        internal static bool FacingLocked(Player p)
        {
            if (
                !Settings.Grab.Value
                || !Settings.Turn.Value
                || !captor
                || !captor.isActiveAndEnabled
                || !captor.View
                || !captor.View.IsValid()
                || !ZNet.instance
                || !Siren.Eligible(p)
                || p.IsAttached()
                || Siren.Aboard(p)
            )
                return false;
            var z = captor.View.GetZDO();
            return SirenAI.MayTarget(z, p)
                && Siren.State(z) == ActionId.Dive
                && Rules.Face(Siren.Age(z))
                && z.GetZDOID(NetworkState.Target) == p.GetZDOID()
                && !captor.Escaped(p, z)
                && Siren.Flat(captor.transform.position - p.transform.position).sqrMagnitude
                    < 3.8f * 3.8f
                && WaterHabitat.CanPull(p);
        }

        internal static Motion Start(Player p, float dt, ref Rigidbody ground)
        {
            captor = null;
            HeldBy = null;
            if (!Siren.Eligible(p) || p.IsRiding() || !ZNet.instance || dt <= 0)
                return default;
            Siren singer = null;
            float best = 0;
            bool dive = false;
            Vector3 tow = Vector3.zero;
            foreach (var s in Siren.Active)
            {
                if (!s || !s.View || !s.View.IsValid())
                    continue;
                var data = s.View.GetZDO();
                if (!SirenAI.MayTarget(data, p))
                    continue;
                var action = Siren.State(data);
                if (action == ActionId.Swim)
                {
                    s.Part(p, data);
                    continue;
                }
                if (action == ActionId.Net || action == ActionId.Haul)
                {
                    if (data.GetZDOID(NetworkState.Target) != p.GetZDOID() || !WaterHabitat.CanPull(p))
                        continue;
                    if (action == ActionId.Net)
                        s.CheckNetGuard(p, data);
                    if (!s.NetPull(p, data, out tow))
                        continue;
                    singer = s;
                    break;
                }
                if (action == ActionId.Snatch)
                {
                    long age = Siren.Age(data);
                    long stamp = data.GetLong(NetworkState.Start);
                    bool launched = s.launchStart == stamp;
                    var grabbedShip = s.PullShip(data, p, launched);
                    float yank = Rules.Yank(age, Settings.EdgeSpeed.Value);
                    if (!grabbedShip || yank <= 0 || (!launched && age > Rules.SnatchContact + 350))
                        continue;
                    if (s.GuardSnatch(p, data, stamp, grabbedShip))
                        continue;
                    if (!p.TryGetComponent<HullGuard>(out var safety))
                        safety = p.gameObject.AddComponent<HullGuard>();
                    safety.Protect();
                    var deckBody = grabbedShip.GetComponent<Rigidbody>();
                    var rider = p.GetComponent<Rigidbody>();
                    var rail = grabbedShip.transform.TransformPoint(
                        data.GetVec3(NetworkState.SnatchRail, Vector3.zero)
                    );
                    var drift = deckBody.GetPointVelocity(p.transform.position);
                    if (!launched)
                    {
                        s.launchStart = stamp;
                        s.launchAge = age;
                        s.launchHeight = Rules.LaunchSpeed(
                            rail.y - p.transform.position.y,
                            Physics.gravity.y
                        );
                    }
                    float elapsed = (age - s.launchAge) * .001f;
                    float outward = Mathf.Max(
                        yank,
                        Settings.EdgeSpeed.Value
                            * .36f
                            * Rules.Smooth((Rules.SnatchDuration - age) / 290f)
                    );
                    drift += Siren.SnatchOut(data, grabbedShip) * outward;
                    drift.y += Mathf.Max(-4, s.launchHeight + Physics.gravity.y * elapsed);
                    var previous = ground;
                    ground = null;
                    return new Motion
                    {
                        rb = rider,
                        deck = previous,
                        velocity = drift,
                        vertical = true,
                        step = dt,
                    };
                }
                if (action == ActionId.Dive)
                {
                    if (!Settings.Grab.Value || data.GetZDOID(NetworkState.Target) != p.GetZDOID())
                        continue;
                    long age = Siren.Age(data);
                    if (
                        age >= 0
                        && age < Rules.Release
                        && Siren.Flat(s.transform.position - p.transform.position).sqrMagnitude < 3.8f * 3.8f
                        && !s.ContactBlocked(p)
                        && !Siren.Aboard(p)
                        && !s.Escaped(p, data)
                        && WaterHabitat.CanPull(p)
                    )
                    {
                        singer = s;
                        dive = true;
                        break;
                    }
                    continue;
                }
                if (!Settings.Song.Value || !Siren.Singing(data))
                    continue;
                if (Siren.Braced(p) || s.Escaped(p, data))
                {
                    if (Diagnostics.Enabled)
                        s.TraceNoPull(p, Siren.Braced(p) ? "braced" : "escaped");
                    continue;
                }
                if (
                    action == ActionId.Song
                    && !data.GetBool(NetworkState.Ambush)
                    && (
                        Siren.Aboard(p)
                        || p.IsAttached()
                        || data.GetZDOID(NetworkState.Target) != p.GetZDOID()
                    )
                )
                {
                    s.TraceNoPull(p, "not-target");
                    continue;
                }
                if (action == ActionId.RailSong && !s.RailPassenger(data, p))
                {
                    s.TraceNoPull(p, "not-rail-passenger");
                    continue;
                }
                var d = s.transform.position - p.transform.position;
                float range = Siren.Flat(d).magnitude;
                if (action == ActionId.RailSong)
                    range = Mathf.Max(range, 3.2f);
                float speed = Rules.Song(
                    Siren.Age(data),
                    range,
                    d.y + Rules.WaterDepth,
                    Settings.SongRadius.Value,
                    Settings.Pull.Value
                );
                if (speed <= best)
                {
                    s.TraceNoPull(p, speed > 0 ? "stronger-song" : "zero-force");
                    continue;
                }
                if (!WaterHabitat.CanPull(p))
                    continue;
                best = speed;
                singer = s;
            }
            if (!singer)
            {
                if (
                    !Settings.Rock.Value
                    || Settings.Slip.Value <= 0
                    || !ground
                    || !p.IsOnGround()
                    || p.IsAttached()
                    || p.GetControlledShip()
                    || !ground.TryGetComponent<Ship>(out var vessel)
                    || !Siren.CanRock(vessel)
                )
                    return default;
                foreach (var s in Siren.Active)
                {
                    if (!s || !s.View || !s.View.IsValid())
                        continue;
                    var state = s.View.GetZDO();
                    if (
                        Siren.State(state) != ActionId.Rock
                        || Siren.Age(state) < 0
                        || Siren.Age(state) >= Rules.RockDuration
                        || state.GetZDOID(NetworkState.Hull)
                            != vessel.GetComponent<ZNetView>().GetZDO().m_uid
                        || !vessel.IsPlayerInBoat(state.GetZDOID(NetworkState.Rider))
                    )
                        continue;
                    var right = vessel.m_floatCollider.transform.right;
                    float slide = Rules.Slide(right.y, Settings.Slip.Value);
                    if (slide == 0)
                        return default;
                    if (!p.TryGetComponent<HullGuard>(out var protection))
                        protection = p.gameObject.AddComponent<HullGuard>();
                    protection.Protect();
                    var drift =
                        Siren.Flat(right).normalized * slide
                        + Siren.Flat(ground.GetPointVelocity(p.transform.position));
                    var deckBody = ground;
                    ground = null;
                    return new Motion
                    {
                        rb = p.GetComponent<Rigidbody>(),
                        deck = deckBody,
                        velocity = drift,
                    };
                }
                return default;
            }
            var body = p.GetComponent<Rigidbody>();
            if (!body || body.isKinematic)
                return default;
            var z = singer.View.GetZDO();
            long start = z.GetLong(NetworkState.Start);
            var ship = ground ? ground.GetComponent<Ship>() : null;
            bool aboard = Siren.Aboard(p) || (p == Player.m_localPlayer && Ship.GetLocalShip());
            if (p.IsAttached() && !aboard)
                return default;
            if (start != singer.LocalStart)
            {
                singer.LocalStart = start;
                singer.Resistance = 0;
                singer.OnDeck = aboard;
            }
            var delta = Siren.Flat(singer.transform.position - p.transform.position);
            bool net = tow.sqrMagnitude > 0;
            if (dive || net && Siren.State(z) == ActionId.Haul)
            {
                if (dive)
                    HeldBy = singer;
                var input = p.GetMoveDir();
                bool fight =
                    Vector3.Dot(input, net ? tow.normalized : delta.normalized) < -.18f
                    || (
                        p == Player.m_localPlayer
                        && (ZInput.GetButton("Jump") || ZInput.GetButton("JoyJump"))
                    );
                float threshold = Rules.ResistanceTime(Settings.Resistance.Value);
                singer.Resistance = Rules.InputTime(singer.Resistance, fight, dt, threshold);
                if (singer.Resistance >= threshold - .0005f)
                {
                    var mine = p.GetComponent<ZNetView>().GetZDO();
                    mine.Set(NetworkState.EscapedFrom, singer.GetComponent<Character>().GetZDOID());
                    mine.Set(NetworkState.Escape, start);
                    return default;
                }
            }
            if (net)
                return new Motion
                {
                    rb = body,
                    velocity = tow,
                    step = dt,
                    towing = true,
                };
            if (
                dive
                && Settings.Turn.Value
                && Rules.Face(Siren.Age(z))
                && delta.sqrMagnitude > .0025f
            )
                captor = singer;
            bool detach = p.IsAttached() || p.GetControlledShip();
            if (aboard && detach && !Siren.Braced(p))
                p.AttachStop();
            if (aboard || singer.OnDeck || ship)
            {
                if (!p.TryGetComponent<HullGuard>(out var guard))
                    guard = p.gameObject.AddComponent<HullGuard>();
                guard.Protect(detach);
            }
            Vector3 next;
            if (dive)
            {
                var current = body.linearVelocity;
                var intent =
                    delta.normalized * Mathf.Clamp((delta.magnitude - .9f) * 2, -.55f, 1.35f);
                bool repel = z.GetBool(NetworkState.Spent) && Siren.Age(z) >= 2700;
                if (repel)
                    intent = -delta.normalized * 3.1f;
                next = Vector3.MoveTowards(Siren.Flat(current), intent, dt * (repel ? 18 : 5.5f));
                float verticalSpeed = Rules.TowVertical(
                    Siren.Submerged(p),
                    z.GetFloat(NetworkState.Depth, Rules.GripDepth)
                );
                next.y = Mathf.MoveTowards(current.y, verticalSpeed, dt * 5.4f);
            }
            else
            {
                // Valheim computes ground and swim velocities from input each step.
                // Add the song to that result. Never cancel the player's queued motion.
                bool supported = p.IsOnGround();
                next = delta.normalized * best;
                if (supported && ship)
                    next += Siren.Flat(ground.GetPointVelocity(body.position));
                if (!supported && !p.IsSwimming())
                    next = Vector3.zero;
                singer.TracePull(
                    p,
                    body,
                    ship ? ground : null,
                    delta.normalized,
                    best,
                    supported || p.IsSwimming() ? best : 0
                );
            }
            // UpdateWalking transfers the opposite movement impulse to m_lastGroundBody.
            // Suppress that path only for the affected passenger during this movement step.
            if (ship)
                ground = null;
            return new Motion
            {
                rb = body,
                deck = ship ? ship.GetComponent<Rigidbody>() : null,
                velocity = next,
                step = dt,
                vertical = dive,
                victim = captor ? p : null,
                facing = captor
                    ? Quaternion.RotateTowards(
                        p.transform.rotation,
                        Quaternion.LookRotation(delta),
                        540f * dt
                    )
                    : Quaternion.identity,
            };
        }

        internal void Finish(ref Rigidbody ground)
        {
            if (deck)
                ground = deck;
            if (!rb || rb.isKinematic)
                return;
            if (towing)
            {
                var axis = velocity.normalized;
                var projected = rb.linearVelocity + rb.GetAccumulatedForce(step) * (step / rb.mass);
                float missing = velocity.magnitude - Vector3.Dot(projected, axis);
                if (missing > 0)
                    rb.AddForce(
                        axis * Mathf.Min(missing, velocity.magnitude + 1.6f),
                        ForceMode.VelocityChange
                    );
                return;
            }
            if (!vertical)
            {
                rb.AddForce(velocity, ForceMode.VelocityChange);
                return;
            }
            if (victim && FacingLocked(victim))
            {
                var rotation = facing;
                var eye = victim.m_eye.rotation;
                victim.transform.rotation = rotation;
                victim.m_eye.rotation = eye;
            }
            var predicted = rb.linearVelocity + rb.GetAccumulatedForce(step) * (step / rb.mass);
            if (rb.useGravity)
                predicted += Physics.gravity * step;
            Vector3 correction = velocity - predicted;
            rb.AddForce(correction, ForceMode.VelocityChange);
        }
    }
}
