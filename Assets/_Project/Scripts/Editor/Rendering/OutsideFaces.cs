using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Finds the triangles of a model that can be seen from outside, by drawing it from all round into small depth
    /// pictures. The triangles that are in front somewhere are the ones that show; what is left lies inside walls, under
    /// roof tiles or behind something else, or is smaller than a pixel.
    /// </summary>
    internal sealed class OutsideFaces
    {
        private const int CornersPerTriangle = 3;
        private const int MostPixels = 1024;
        private const int NoTriangle = -1;
        private const float Middle = 0.5f;
        private const float FullTurnDegrees = 360f;

        // As the match camera and the sun may look, from the horizon to right above, and as the canal's mirror does, from
        // a little below.
        public static readonly OutsideFaces OfClosedHouse = new OutsideFaces(8, -20f, 0f, 20f, 50f);

        // Through a fallen roof or an empty window a room shows from some directions only, so it is looked at from more.
        public static readonly OutsideFaces OfOpenHouse = new OutsideFaces(16, -20f, 0f, 20f, 35f, 50f, 65f);

        private readonly Quaternion[] _views;

        private OutsideFaces(int turns, params float[] pitches)
        {
            _views = (from pitch in pitches
                from turn in Enumerable.Range(0, turns)
                select Quaternion.Euler(pitch, turn * (FullTurnDegrees / turns), 0f)).Append(Quaternion.Euler(90f, 0f, 0f)).ToArray();
        }

        /// <param name="corners">Three vertex numbers per triangle.</param>
        /// <param name="pixelMetres">How large something must be to show.</param>
        /// <returns>For each triangle whether it shows.</returns>
        public bool[] Find(Vector3[] vertices, int[] corners, Bounds bounds, float pixelMetres)
        {
            int triangles = corners.Length / CornersPerTriangle;
            float reach = bounds.extents.magnitude;
            float pixelsPerMetre = Mathf.Min(1f / pixelMetres, MostPixels / (2f * reach));
            int size = Mathf.Max(1, Mathf.CeilToInt(2f * reach * pixelsPerMetre));
            var isSeen = new bool[triangles];
            // Each view stands on its own: a house takes half a minute one view at a time.
            Parallel.ForEach(
                _views,
                () => new Onlooker(size, vertices.Length, triangles),
                (view, _, onlooker) =>
                {
                    onlooker.Look(Quaternion.Inverse(view), (vertices, corners), (bounds.center, reach, pixelsPerMetre));
                    return onlooker;
                },
                onlooker =>
                {
                    lock (isSeen)
                    {
                        onlooker.AddTo(isSeen);
                    }
                });
            return isSeen;
        }

        /// <summary>Looks at the model from one side after another and remembers every triangle it saw.</summary>
        private sealed class Onlooker
        {
            private readonly Picture _picture;
            private readonly Vector3[] _placed;
            private readonly bool[] _isSeen;

            public Onlooker(int pictureSize, int vertices, int triangles)
            {
                _picture = new Picture(pictureSize);
                _placed = new Vector3[vertices];
                _isSeen = new bool[triangles];
            }

            public void Look(Quaternion toPicture, (Vector3[] Vertices, int[] Corners) model, (Vector3 Centre, float Reach, float PixelsPerMetre) frame)
            {
                Vector3 corner = (toPicture * frame.Centre) - new Vector3(frame.Reach, frame.Reach, 0f);
                for (int vertex = 0; vertex < model.Vertices.Length; vertex++)
                {
                    Vector3 from = (toPicture * model.Vertices[vertex]) - corner;
                    _placed[vertex] = new Vector3(from.x * frame.PixelsPerMetre, from.y * frame.PixelsPerMetre, from.z);
                }

                _picture.Clear();
                for (int triangle = 0; triangle < _isSeen.Length; triangle++)
                {
                    int first = triangle * CornersPerTriangle;
                    _picture.Draw(triangle, _placed[model.Corners[first]], _placed[model.Corners[first + 1]], _placed[model.Corners[first + 2]]);
                }

                _picture.MarkSeen(_isSeen);
            }

            public void AddTo(bool[] isSeen)
            {
                for (int triangle = 0; triangle < isSeen.Length; triangle++)
                {
                    isSeen[triangle] |= _isSeen[triangle];
                }
            }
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
