using System.Collections.Concurrent;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Siren
{
    // Hull contacts constrain the character. They cannot accelerate or roll the ship.
    internal sealed class HullGuard : MonoBehaviour
    {
        internal bool Permanent;
        static readonly ConcurrentDictionary<int, int[]> Hulls =
            new ConcurrentDictionary<int, int[]>();
        readonly List<int> nearby = new List<int>();
        CapsuleCollider capsule;
        Rigidbody rb;
        int id;
        bool original;
        static readonly ConcurrentDictionary<int, byte> Sirens =
            new ConcurrentDictionary<int, byte>();
        static volatile int localBody;

        internal static void SetLocalBody(Player p) =>
            localBody = p.GetComponent<Rigidbody>().GetInstanceID();

        float expires,
            scan;

        internal static void Install()
        {
            Physics.ContactModifyEvent += Contacts;
            Physics.ContactModifyEventCCD += Contacts;
        }

        internal static void Uninstall()
        {
            Physics.ContactModifyEvent -= Contacts;
            Physics.ContactModifyEventCCD -= Contacts;
            Hulls.Clear();
            Sirens.Clear();
            localBody = 0;
        }

        // Unity may invoke contact modification on worker threads. Only read ID snapshots.
        static void Contacts(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
        {
            for (int i = 0; i < pairs.Length; i++)
            {
                var pair = pairs[i];
                int a = pair.bodyInstanceID,
                    b = pair.otherBodyInstanceID;
                if (
                    localBody != 0
                    && (
                        a == localBody && Sirens.ContainsKey(b)
                        || b == localBody && Sirens.ContainsKey(a)
                    )
                )
                {
                    for (int k = 0; k < pair.contactCount; k++)
                        if (System.Math.Abs(pair.GetNormal(k).y) > .1f)
                            pair.IgnoreContact(k);
                    continue;
                }
                bool first = Hulls.TryGetValue(a, out var ships);
                if (!first && !Hulls.TryGetValue(b, out ships))
                    continue;
                if (System.Array.IndexOf(ships, first ? b : a) < 0)
                    continue;
                bool swimmer = Sirens.ContainsKey(first ? a : b);
                var m = pair.massProperties;
                if (first)
                {
                    m.otherInverseMassScale = 0;
                    m.otherInverseInertiaScale = 0;
                }
                else
                {
                    m.inverseMassScale = 0;
                    m.inverseInertiaScale = 0;
                }
                pair.massProperties = m;
                if (swimmer)
                    continue;
                // Static deck friction otherwise eats the first small steps of the song.
                for (int k = 0; k < pair.contactCount; k++)
                {
                    pair.SetStaticFriction(k, 0f);
                    pair.SetDynamicFriction(k, 0f);
                }
            }
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            id = rb.GetInstanceID();
            capsule = GetComponent<CapsuleCollider>();
            original = capsule.hasModifiableContacts;
        }

        void OnDisable()
        {
            Sirens.TryRemove(id, out _);
            Hulls.TryRemove(id, out _);
            if (capsule)
                capsule.hasModifiableContacts = original;
            scan = 0;
        }

        internal void Protect(bool rescan = false)
        {
            expires = Time.time + .24f;
            if (!rescan && Time.time < scan)
                return;
            scan = Time.time + .2f;
            nearby.Clear();
            foreach (var item in Ship.Instances)
            {
                if (
                    item is Ship ship
                    && ship
                    && (ship.transform.position - transform.position).sqrMagnitude < 900
                )
                    nearby.Add(ship.GetComponent<Rigidbody>().GetInstanceID());
            }
            Hulls[id] = nearby.ToArray();
            if (Permanent)
                Sirens.TryAdd(id, 0);
            capsule.hasModifiableContacts = Permanent || original || nearby.Count > 0;
        }

        // Use the physical planks, not the ship's buoyancy volume, for head clearance.
        Siren singer;
        readonly List<Collider> solids = new List<Collider>();

        internal Vector3 Clearance(Ship ship, Vector3 position)
        {
            const float radius = .245f;
            if (!singer)
                singer = GetComponent<Siren>();
            Vector3 center = position + singer.HeadOffset();
            Vector3 change = Vector3.zero;
            var hull = ship.GetComponent<Rigidbody>();
            ship.GetComponentsInChildren(false, solids);
            for (int pass = 0; pass < 3; pass++)
            {
                bool touched = false;
                foreach (var c in solids)
                {
                    if (
                        !c
                        || c.isTrigger
                        || !c.enabled
                        || c.attachedRigidbody != hull
                        || c.bounds.SqrDistance(center + change) > .065f
                    )
                        continue;
                    Vector3 point = center + change;
                    Vector3 normal;
                    float depth;
                    if (c is MeshCollider mesh && !mesh.convex)
                        continue;
                    Vector3 diff = point - c.ClosestPoint(point);
                    float gap = diff.magnitude;
                    if (gap >= radius)
                        continue;
                    if (gap > .0001f)
                    {
                        normal = diff / gap;
                        depth = radius - gap;
                    }
                    else
                    {
                        // When the center is already inside, find an exit on the water side.
                        var outside = Siren.Flat(point - ship.transform.position).normalized;
                        if (outside.sqrMagnitude < .1f)
                            outside = ship.transform.right;
                        float low = 0,
                            high = 2 * c.bounds.extents.magnitude + 1;
                        for (int i = 0; i < 14; i++)
                        {
                            float mid = (low + high) * .5f;
                            Vector3 sample = point + outside * mid;
                            if ((sample - c.ClosestPoint(sample)).sqrMagnitude < radius * radius)
                                low = mid;
                            else
                                high = mid;
                        }
                        normal = outside;
                        depth = high;
                    }
                    change += normal * (depth + .004f);
                    touched = true;
                }
                if (!touched)
                    break;
            }
            return change;
        }

        Ship lastHull;
        float bank;

        Vector3 HullClearance(Ship ship, Vector3 position)
        {
            var box = ship.m_floatCollider;
            if (!box)
                return Vector3.zero;
            var frame = box.transform;
            var center = frame.TransformPoint(box.center);
            var along = Siren.Flat(frame.forward).normalized;
            var across = Vector3.Cross(Vector3.up, along);
            var relative = position - center;
            float x = Vector3.Dot(relative, across),
                z = Vector3.Dot(relative, along);
            float halfLength = box.size.z * .5f + capsule.radius;
            if (
                Mathf.Abs(z) > halfLength + .5f
                || Mathf.Abs(x) > box.size.x * .5f + 1
                || relative.y > 4
                || relative.y + capsule.center.y + capsule.height * .5f < -box.size.y * .5f - .65f
            )
                return Vector3.zero;
            bank = Rules.ApproachSide(x, lastHull == ship ? bank : 0);
            lastHull = ship;
            // The float box extends beyond the planks (Karve half-width 2 m,
            // rail 1.3 m). Leave room for the 0.48 m reach to a measured rail.
            float halfBeam = Rules.GuardBeam(box.size.x, capsule.radius);
            Rules.HullExit(x, z, halfBeam, halfLength, bank, out float dx, out float dz);
            var escape = across * dx + along * dz;
            // Keep the head's fine clearance from driving the root up onto the deck.
            var head = Siren.Flat(Clearance(ship, position + escape));
            var outside =
                escape.sqrMagnitude > .000001f ? escape.normalized
                : Mathf.Abs(z) - halfLength > Mathf.Abs(x) - halfBeam ? along * Mathf.Sign(z)
                : across * bank;
            return escape + outside * Mathf.Max(0, Vector3.Dot(head, outside));
        }

        void FixedUpdate()
        {
            if (!Permanent)
            {
                if (Time.time > expires)
                    Destroy(this);
                return;
            }
            Protect();
            var view = GetComponent<ZNetView>();
            if (rb.isKinematic || !view || !view.IsValid() || !view.IsOwner())
                return;
            if (!singer)
                singer = GetComponent<Siren>();
            if (singer.RestingOnDeck() || !ZNet.instance)
                return;
            var body = GetComponent<Character>();
            var drive = body.GetMoveDir();
            if (drive.sqrMagnitude < .0001f || Siren.Submerged(body) < .72f)
                return;
            // Only steer voluntary swimming. Leave gravity, knockback, deck contacts
            // and the physical position of a stranded Siren to the game.
            foreach (var item in Ship.Instances)
            {
                if (
                    !(item is Ship ship)
                    || !ship
                    || (ship.transform.position - rb.position).sqrMagnitude > 900
                )
                    continue;
                var offset = HullClearance(ship, rb.position + drive * .12f);
                if (offset.sqrMagnitude < .000001f)
                    continue;
                var outward = offset.normalized;
                float speed = Vector3.Dot(drive, outward);
                float hullSpeed = Vector3.Dot(
                    ship.GetComponent<Rigidbody>().GetPointVelocity(rb.position),
                    outward
                );
                drive +=
                    outward
                    * Rules.BrakeIntoHull(speed, hullSpeed / Mathf.Max(.1f, body.m_swimSpeed));
            }
            body.SetMoveDir(drive);
        }
    }
}
