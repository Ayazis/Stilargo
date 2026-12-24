using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.LookContest
{
    /// <summary>Turns the exported triangle lists into Unity meshes.</summary>
    public static class ContestMeshes
    {
        private const float RingInnerMetres = 0.515f;
        private const float RingOuterMetres = 0.545f;
        private const int RingSegments = 64;

        public static Mesh Create(ContestMesh source)
        {
            int count = source.positions.Length / 3;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = Mirrored(source.positions, i);
                normals[i] = Mirrored(source.normals, i);
            }

            var mesh = new Mesh { name = source.material, indexFormat = IndexFormat.UInt32, vertices = vertices, normals = normals };
            if (source.uvs.Length > 0)
            {
                mesh.uv = Uvs(source.uvs);
            }

            if (source.colors.Length > 0)
            {
                mesh.colors = Colours(source.colors);
            }

            mesh.triangles = TurnedAround(count);
            if (source.uvs.Length > 0)
            {
                mesh.RecalculateTangents();
            }

            return mesh;
        }

        /// <summary>The flat ring under the selected soldier.</summary>
        public static Mesh CreateRing()
        {
            var vertices = new Vector3[RingSegments * 2];
            var triangles = new int[RingSegments * 6];
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * 2f * Mathf.PI / RingSegments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = direction * RingInnerMetres;
                vertices[(i * 2) + 1] = direction * RingOuterMetres;
                int next = (i + 1) % RingSegments * 2;
                int[] quad = { i * 2, next, (i * 2) + 1, (i * 2) + 1, next, next + 1 };
                quad.CopyTo(triangles, i * 6);
            }

            var mesh = new Mesh { name = "Ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Vector3 Mirrored(float[] values, int index)
        {
            return new Vector3(-values[index * 3], values[(index * 3) + 1], values[(index * 3) + 2]);
        }

        private static Vector2[] Uvs(float[] values)
        {
            var uvs = new Vector2[values.Length / 2];
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = new Vector2(values[i * 2], values[(i * 2) + 1]);
            }

            return uvs;
        }

        private static Color[] Colours(float[] values)
        {
            var colours = new Color[values.Length / 3];
            for (int i = 0; i < colours.Length; i++)
            {
                colours[i] = new Color(values[i * 3], values[(i * 3) + 1], values[(i * 3) + 2]);
            }

            return colours;
        }

        private static int[] TurnedAround(int vertexCount)
        {
            var triangles = new int[vertexCount];
            for (int i = 0; i < vertexCount; i += 3)
            {
                triangles[i] = i;
                triangles[i + 1] = i + 2;
                triangles[i + 2] = i + 1;
            }

            return triangles;
        }
    }
}
