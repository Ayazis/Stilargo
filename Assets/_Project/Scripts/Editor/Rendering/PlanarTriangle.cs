using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>A triangle laid flat into its plane's own 2D coordinates, to test whether two coplanar faces overlap.</summary>
    public readonly struct PlanarTriangle
    {
        private const int CornerCount = 3;

        // Above this the normal is close to vertical, so the plane's axes are built from another reference.
        private const float MostlyVertical = 0.9f;

        private readonly Vector2 _a;
        private readonly Vector2 _b;
        private readonly Vector2 _c;

        public PlanarTriangle(Vector2 a, Vector2 b, Vector2 c)
        {
            _a = a;
            _b = b;
            _c = c;
            MinX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
            MaxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            MinY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
            MaxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
        }

        public float MinX { get; }

        public float MaxX { get; }

        public float MinY { get; }

        public float MaxY { get; }

        /// <summary>Lays a triangle into the plane with the given normal.</summary>
        public static PlanarTriangle InPlane(Vector3 normal, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 reference = Mathf.Abs(normal.y) < MostlyVertical ? Vector3.up : Vector3.right;
            Vector3 u = Vector3.Cross(normal, reference).normalized;
            Vector3 v = Vector3.Cross(normal, u);
            return new PlanarTriangle(Flatten(a, u, v), Flatten(b, u, v), Flatten(c, u, v));
        }

        /// <summary>
        /// True when the triangles share area by more than <paramref name="toleranceMetres"/> across: faces that only
        /// touch along an edge, like bricks beside their joints, do not overlap.
        /// </summary>
        public bool Overlaps(PlanarTriangle other, float toleranceMetres)
        {
            return !HasSeparatingEdge(this, other, toleranceMetres) && !HasSeparatingEdge(other, this, toleranceMetres);
        }

        private static Vector2 Flatten(Vector3 point, Vector3 u, Vector3 v)
        {
            return new Vector2(Vector3.Dot(point, u), Vector3.Dot(point, v));
        }

        private static bool HasSeparatingEdge(PlanarTriangle edges, PlanarTriangle other, float tolerance)
        {
            for (int i = 0; i < CornerCount; i++)
            {
                Vector2 edge = edges.Corner((i + 1) % CornerCount) - edges.Corner(i);
                Vector2 axis = new Vector2(-edge.y, edge.x);
                float length = axis.magnitude;
                if (length <= 0f)
                {
                    continue;
                }

                axis /= length;
                edges.Project(axis, out float minA, out float maxA);
                other.Project(axis, out float minB, out float maxB);
                if (maxA <= minB + tolerance || maxB <= minA + tolerance)
                {
                    return true;
                }
            }

            return false;
        }

        private Vector2 Corner(int index)
        {
            return index == 0 ? _a : index == 1 ? _b : _c;
        }

        private void Project(Vector2 axis, out float min, out float max)
        {
            float a = Vector2.Dot(_a, axis);
            float b = Vector2.Dot(_b, axis);
            float c = Vector2.Dot(_c, axis);
            min = Mathf.Min(a, Mathf.Min(b, c));
            max = Mathf.Max(a, Mathf.Max(b, c));
        }
    }
}
