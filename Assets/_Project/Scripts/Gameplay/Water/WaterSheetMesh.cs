using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Water
{
    /// <summary>A flat, level sheet with enough corners for waves to lift, its middle at the origin.</summary>
    internal static class WaterSheetMesh
    {
        private const float CornerSpacingMetres = 0.3f;

        // Waves lift corners in the shader, which culling does not know about.
        private const float HighestWaveMetres = 0.6f;
        private const int CornersPerCell = 6;

        public static Mesh Create(float width, float depth)
        {
            int columns = Mathf.Max(1, Mathf.CeilToInt(width / CornerSpacingMetres));
            int rows = Mathf.Max(1, Mathf.CeilToInt(depth / CornerSpacingMetres));
            var mesh = new Mesh { name = "Water sheet", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = Corners((width, depth), columns, rows);
            mesh.triangles = Triangles(columns, rows);
            mesh.RecalculateNormals();
            mesh.tangents = Tangents(mesh.vertexCount);
            mesh.uv = new Vector2[mesh.vertexCount];
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(width, HighestWaveMetres * 2f, depth));
            return mesh;
        }

        private static Vector3[] Corners((float Width, float Depth) size, int columns, int rows)
        {
            var corners = new Vector3[(columns + 1) * (rows + 1)];
            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    float x = (((float)column / columns) - 0.5f) * size.Width;
                    float z = (((float)row / rows) - 0.5f) * size.Depth;
                    corners[(row * (columns + 1)) + column] = new Vector3(x, 0f, z);
                }
            }

            return corners;
        }

        private static int[] Triangles(int columns, int rows)
        {
            var triangles = new int[columns * rows * CornersPerCell];
            int next = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int corner = (row * (columns + 1)) + column;
                    int above = corner + columns + 1;
                    triangles[next++] = corner;
                    triangles[next++] = above;
                    triangles[next++] = corner + 1;
                    triangles[next++] = corner + 1;
                    triangles[next++] = above;
                    triangles[next++] = above + 1;
                }
            }

            return triangles;
        }

        private static Vector4[] Tangents(int count)
        {
            var tangents = new Vector4[count];
            System.Array.Fill(tangents, new Vector4(1f, 0f, 0f, 1f));
            return tangents;
        }
    }
}
