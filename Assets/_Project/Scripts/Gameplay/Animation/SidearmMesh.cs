using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Temporary side profiles in millimetres, centred on the palm. Forward is local +Z.</summary>
    internal sealed class SidearmMesh
    {
        private const float Metres = 0.001f;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _indices = new List<int>();

        public static Mesh Pistol()
        {
            var shape = new SidearmMesh();
            shape.Extrude(34, (-40, 35), (156, 35), (156, 62), (149, 68), (-35, 68), (-40, 62));
            shape.Extrude(30, (-27, 16), (119, 16), (139, 35), (-27, 35));
            shape.Extrude(34, (-48, -77), (-5, -77), (26, 19), (-24, 19));
            shape.Extrude(38, (-50, -83), (-4, -83), (-3, -77), (-48, -77));
            shape.Extrude(13, (8, -16), (59, -16), (59, -10), (8, -10));
            shape.Extrude(13, (53, -11), (59, -11), (66, 16), (59, 16));
            shape.Extrude(9, (26, -5), (32, -5), (39, 16), (30, 16));
            shape.Extrude(7, (132, 68), (142, 68), (142, 75), (136, 75));
            shape.Extrude(21, (-28, 68), (-15, 68), (-19, 75), (-28, 75));
            return shape.Build("Sidearm");
        }

        public static Mesh Knife()
        {
            var shape = new SidearmMesh();
            shape.Extrude(28, (-75, -15), (53, -15), (53, 15), (-75, 15));
            shape.Extrude(26, (51, -34), (61, -32), (61, 27), (51, 29));
            shape.Extrude(7, (61, -19), (173, -19), (212, -9), (264, 15), (61, 15));
            return shape.Build("Field knife");
        }

        // Convex outline, counter-clockwise in the forward/up plane. Duplicate edges for hard normals.
        private void Extrude(float width, params (float Forward, float Up)[] outline)
        {
            Vector3 Corner(int index, float side)
            {
                var point = outline[index % outline.Length];
                return new Vector3(side * width * 0.5f, point.Up, point.Forward) * Metres;
            }

            for (int i = 0; i < outline.Length; i++)
            {
                Triangle(Corner(i, -1), Corner(i, 1), Corner(i + 1, 1));
                Triangle(Corner(i, -1), Corner(i + 1, 1), Corner(i + 1, -1));
                if (i > 0 && i < outline.Length - 1)
                {
                    Triangle(Corner(0, -1), Corner(i, -1), Corner(i + 1, -1));
                    Triangle(Corner(0, 1), Corner(i + 1, 1), Corner(i, 1));
                }
            }
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int start = _vertices.Count;
            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
        }

        private Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetTriangles(_indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
