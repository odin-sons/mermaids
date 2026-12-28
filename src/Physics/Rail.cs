using UnityEngine;

namespace Siren
{
    internal static class Rail
    {
        // Find the upper edge of the continuous outer hull, ignoring trigger volumes.
        internal static Vector3 Out(Transform frame, Vector3 left, Vector3 right, float side) =>
            Mathf.Abs(right.x - left.x) > .3f
                ? -frame.forward * Mathf.Sign(right.x - left.x)
                : frame.right * side;

        // Check both hands against the local wave before committing to a rock.
        internal static bool WithinReach(Ship ship, Vector3 left, Vector3 right)
        {
            bool Reachable(Vector3 local)
            {
                var point = ship.transform.TransformPoint(local);
                float y = point.y;
                point.y = ZoneSystem.instance.m_waterLevel;
                float water = Floating.GetLiquidLevel(point, 1f, LiquidType.Water);
                // A server can lack a loaded water volume at the hull.
                return Rules.ReachableGrip(y - (water <= -10000f ? point.y : water));
            }
            return Reachable(left) && Reachable(right);
        }

        internal static bool Find(
            Ship ship,
            Vector3 from,
            out Vector3 left,
            out Vector3 right,
            out float side
        )
        {
            var frame = ship.transform;
            var box = ship.m_floatCollider;
            var center = box.transform.TransformPoint(box.center);
            center -= frame.up * Vector3.Dot(center - frame.position, frame.up);
            var local = frame.InverseTransformDirection(from - center);
            side = local.x < 0 ? -1 : 1;
            var outward = frame.right * side;
            var along = frame.forward * side;
            var hull = ship.GetComponent<Rigidbody>();
            var parts = ship.GetComponentsInChildren<Collider>();
            float width = box.size.x * .5f;
            float mid = local.z * side;
            var model = VisibleRail.For(ship);
            float bank = side;
            bool Trace(float z, out Vector3 result)
            {
                result = default;
                float high = -1;
                float closest = float.PositiveInfinity;
                Vector3 start = center + along * z + outward * (width + 1);
                float limit = 1 + width * .84f;
                for (float h = -.35f; h < 2.1f; h += .025f)
                {
                    var ray = new Ray(start + frame.up * h, -outward);
                    float best = limit;
                    Vector3 candidate = default;
                    foreach (var c in parts)
                    {
                        if (
                            !c.enabled
                            || c.isTrigger
                            || c.attachedRigidbody != hull
                            || !c.Raycast(ray, out var hit, best)
                        )
                            continue;
                        best = hit.distance;
                        candidate = hit.point;
                    }
                    // A deck or cabin behind the hull is not a handhold. Keep scanning
                    // across gaps so a raised gunwale cannot be mistaken for empty air.
                    if (best >= limit)
                        continue;
                    closest = Mathf.Min(closest, best);
                    if (Rules.OnOuterRail(best - closest))
                    {
                        high = h;
                        result = candidate;
                    }
                }
                if (high < 0)
                    return false;
                var top = new Ray(result + frame.up * .08f - outward * .025f, -frame.up);
                float min = .13f;
                bool ok = false;
                foreach (var c in parts)
                    if (
                        c.enabled
                        && !c.isTrigger
                        && c.attachedRigidbody == hull
                        && c.Raycast(top, out var hit, min)
                        && Vector3.Dot(hit.normal, frame.up) > .5f
                    )
                    {
                        result = hit.point;
                        min = hit.distance;
                        ok = true;
                    }
                return ok && model.Locate(frame.InverseTransformPoint(result), bank, out result)
                    && model.Clear(frame, result, bank);
            }
            bool Pair(float center, out Vector3 a, out Vector3 b)
            {
                b = default;
                return Trace(center - .21f, out a)
                    && Trace(center + .21f, out b)
                    && Mathf.Abs(a.y - b.y) < .12f
                    && (a - b).sqrMagnitude < .21f;
            }
            float extent = Rules.RailLimit(box.size.z);
            mid = Mathf.Clamp(mid, -extent, extent);
            if (Pair(mid, out left, out right))
                return true;
            // Look on both sides of a blocked grip without moving the Siren across the ship.
            for (int step = 1; step <= 3; step++)
            {
                float offset = step * .32f;
                if (mid - offset >= -extent && Pair(mid - offset, out left, out right))
                    return true;
                if (mid + offset <= extent && Pair(mid + offset, out left, out right))
                    return true;
            }
            return false;
        }
    }
}
