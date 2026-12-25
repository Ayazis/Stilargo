using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Finds the triangles of a model that can be seen from outside, by drawing it from all round into small depth
    /// pictures. The triangles that are in front somewhere are the ones that show; what is left lies inside walls, under
    /// roof tiles or behind something else, or is smaller than a pixel.
    /// </summary>
    internal static class OutsideFaces
    {
        private const int CornersPerTriangle = 3;
        private const int MostPixels = 1024;
        private const int NoTriangle = -1;
        private const float Middle = 0.5f;

        // As the match camera and the sun may look, from the horizon to right above, and as the canal's mirror does, from
        // a little below.
        private static readonly Quaternion[] Views = (from pitch in new[] { -20f, 0f, 20f, 50f }
            from turn in Enumerable.Range(0, 8)
            select Quaternion.Euler(pitch, turn * 45f, 0f)).Append(Quaternion.Euler(90f, 0f, 0f)).ToArray();

        /// <param name="corners">Three vertex numbers per triangle.</param>
        /// <param name="pixelMetres">How large something must be to show.</param>
        /// <returns>For each triangle whether it shows.</returns>
        public static bool[] Find(Vector3[] vertices, int[] corners, Bounds bounds, float pixelMetres)
        {
            var isSeen = new bool[corners.Length / CornersPerTriangle];
            float reach = bounds.extents.magnitude;
            float pixelsPerMetre = Mathf.Min(1f / pixelMetres, MostPixels / (2f * reach));
            var picture = new Picture(Mathf.Max(1, Mathf.CeilToInt(2f * reach * pixelsPerMetre)));
            var placed = new Vector3[vertices.Length];
            foreach (Quaternion view in Views)
            {
                Quaternion toPicture = Quaternion.Inverse(view);
                Vector3 corner = (toPicture * bounds.center) - new Vector3(reach, reach, 0f);
                for (int vertex = 0; vertex < vertices.Length; vertex++)
                {
                    Vector3 from = (toPicture * vertices[vertex]) - corner;
                    placed[vertex] = new Vector3(from.x * pixelsPerMetre, from.y * pixelsPerMetre, from.z);
                }

                picture.Clear();
                for (int triangle = 0; triangle < isSeen.Length; triangle++)
                {
                    int first = triangle * CornersPerTriangle;
                    picture.Draw(triangle, placed[corners[first]], placed[corners[first + 1]], placed[corners[first + 2]]);
                }

                picture.MarkSeen(isSeen);
            }

            return isSeen;
        }

        /// <summary>A square picture without perspective: per pixel the nearest triangle and how deep it lies.</summary>
        private sealed class Picture
        {
            private readonly int _size;
            private readonly float[] _depths;
            private readonly int[] _triangles;

            public Picture(int size)
            {
                _size = size;
                _depths = new float[size * size];
                _triangles = new int[size * size];
            }

            public void Clear()
            {
                Array.Fill(_depths, float.PositiveInfinity);
                Array.Fill(_triangles, NoTriangle);
            }

            public void MarkSeen(bool[] isSeen)
            {
                foreach (int triangle in _triangles)
                {
                    if (triangle != NoTriangle)
                    {
                        isSeen[triangle] = true;
                    }
                }
            }

            // Every pixel whose middle lies in the triangle. x and y are pixels, z is the depth in metres.
            public void Draw(int triangle, Vector3 a, Vector3 b, Vector3 c)
            {
                float area = Cross(a, b, c.x, c.y);
                // Unity's front faces run clockwise; the others aren't drawn in the game either.
                if (area >= 0f)
                {
                    return;
                }

                int minX = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - Middle));
                int maxX = Mathf.Min(_size - 1, Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - Middle));
                int minY = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - Middle));
                int maxY = Mathf.Min(_size - 1, Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - Middle));
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float shareA = Cross(b, c, x + Middle, y + Middle) / area;
                        float shareB = Cross(c, a, x + Middle, y + Middle) / area;
                        float shareC = 1f - shareA - shareB;
                        if (shareA < 0f || shareB < 0f || shareC < 0f)
                        {
                            continue;
                        }

                        float depth = (a.z * shareA) + (b.z * shareB) + (c.z * shareC);
                        int pixel = (y * _size) + x;
                        if (depth < _depths[pixel])
                        {
                            _depths[pixel] = depth;
                            _triangles[pixel] = triangle;
                        }
                    }
                }
            }

            private static float Cross(Vector3 from, Vector3 to, float x, float y)
            {
                return ((to.x - from.x) * (y - from.y)) - ((to.y - from.y) * (x - from.x));
            }
        }
    }
}
