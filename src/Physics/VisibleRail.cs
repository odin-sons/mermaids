using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Siren
{
    // Hull colliders locate the side. Only a visible, lengthwise surface can support a palm.
    internal sealed class VisibleRail
    {
        static readonly ConditionalWeakTable<Ship, VisibleRail> profiles = new();
        readonly List<Surface> surfaces = new();
        readonly List<MeshRenderer> obstacles = new();

        readonly struct Surface
        {
            readonly MeshRenderer renderer;
            readonly Vector3 a, b, c;
            readonly float minZ, maxZ;

            internal Surface(MeshRenderer renderer, Vector3 a, Vector3 b, Vector3 c)
            {
                this.renderer = renderer;
                this.a = a;
                this.b = b;
                this.c = c;
                minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
            }

            internal void Slice(Vector3 guess, float side, ref Vector3 best)
            {
                if (guess.z < minZ || guess.z > maxZ || !renderer || !renderer.enabled
                    || !renderer.gameObject.activeInHierarchy)
                    return;
                Edge(a, b, guess, side, ref best);
                Edge(b, c, guess, side, ref best);
                Edge(c, a, guess, side, ref best);
            }

            static void Edge(Vector3 a, Vector3 b, Vector3 guess, float side, ref Vector3 best)
            {
                if ((a.z < guess.z) == (b.z < guess.z))
                    return;
                var point = Vector3.Lerp(a, b, (guess.z - a.z) / (b.z - a.z));
                if (Mathf.Abs(point.x - guess.x) > .25f || Mathf.Abs(point.y - guess.y) > .25f)
                    return;
                if (point.y > best.y || point.y == best.y && side * (point.x - best.x) > 0)
                    best = point;
            }
        }

        internal static VisibleRail For(Ship ship) => profiles.GetValue(ship, Create);

        static VisibleRail Create(Ship ship) => new VisibleRail(ship);

        VisibleRail(Ship ship)
        {
            foreach (var filter in ship.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.GetComponentInParent<Character>())
                    continue;
                var mesh = filter.sharedMesh;
                if (!mesh || !filter.TryGetComponent<MeshRenderer>(out var renderer)
                    || filter.name.IndexOf("watermask", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                var matrix = ship.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var size = mesh.bounds.size;
                float length = Mathf.Abs(matrix.m20 * size.x) + Mathf.Abs(matrix.m21 * size.y)
                    + Mathf.Abs(matrix.m22 * size.z);
                if (length < 2)
                {
                    obstacles.Add(renderer);
                    continue;
                }
                if (!mesh.isReadable || mesh.vertexCount > 100000)
                    continue;
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; ++i)
                    vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
                var faces = mesh.triangles;
                for (int i = 0; i + 2 < faces.Length; i += 3)
                {
                    var a = vertices[faces[i]];
                    var b = vertices[faces[i + 1]];
                    var c = vertices[faces[i + 2]];
                    var normal = Vector3.Cross(b - a, c - a);
                    if (normal.y > 0 && normal.y * normal.y >= .4f * normal.sqrMagnitude)
                        surfaces.Add(new Surface(renderer, a, b, c));
                }
            }
        }

        internal bool Locate(Vector3 guess, float side, out Vector3 point)
        {
            point = new Vector3(0, float.NegativeInfinity, 0);
            foreach (var surface in surfaces)
                surface.Slice(guess, side, ref point);
            return !float.IsNegativeInfinity(point.y);
        }

        internal bool Clear(Transform ship, Vector3 point, float side)
        {
            // Small fittings such as shields may have no physical collider.
            var start = ship.TransformPoint(point + Vector3.right * (side * .38f));
            var end = ship.TransformPoint(point - Vector3.right * (side * .08f));
            foreach (var renderer in obstacles)
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                var local = renderer.transform;
                var origin = local.InverseTransformPoint(start);
                var delta = local.InverseTransformPoint(end) - origin;
                var bounds = renderer.localBounds;
                var scale = local.lossyScale;
                if (scale.x == 0 || scale.y == 0 || scale.z == 0)
                    continue;
                // Reserve five centimetres around the palm in world space.
                bounds.Expand(
                    new Vector3(
                        .1f / Mathf.Abs(scale.x),
                        .1f / Mathf.Abs(scale.y),
                        .1f / Mathf.Abs(scale.z)
                    )
                );
                if (bounds.Contains(origin) || bounds.IntersectRay(new Ray(origin, delta), out float distance)
                    && distance <= delta.magnitude)
                    return false;
            }
            return true;
        }
    }
}
