using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Meshes of a few triangles for what is only ever a few pixels large.</summary>
    internal static class SmallShapes
    {
        /// <summary>A pointed leaf, folded along its middle so it catches the light while it turns; one metre long.</summary>
        public static Mesh Leaf()
        {
            return Build("Leaf", new[] { new Vector3(0f, 0f, -0.5f), new Vector3(0.3f, 0.1f, 0f), new Vector3(0f, 0f, 0.5f), new Vector3(-0.3f, 0.1f, 0f) }, new[] { 0, 2, 1, 0, 3, 2 });
        }

        /// <summary>A bird's right wing with half its body, hinged at the origin; one metre from body to tip.</summary>
        public static Mesh Wing()
        {
            var points = new[]
            {
                new Vector3(0f, 0f, 0.42f), new Vector3(0f, 0f, -0.5f), new Vector3(0.12f, 0f, 0.2f),
                new Vector3(0.12f, 0f, -0.18f), new Vector3(1f, 0f, -0.12f), new Vector3(0.55f, 0f, 0.16f)
            };
            return Build("Wing", points, new[] { 0, 2, 1, 2, 3, 1, 2, 5, 3, 5, 4, 3 });
        }

        // Both sides, as the camera may see either.
        private static Mesh Build(string shapeName, Vector3[] points, int[] triangles)
        {
            var vertices = new Vector3[points.Length * 2];
            var both = new int[triangles.Length * 2];
            for (int index = 0; index < points.Length; index++)
            {
                vertices[index] = points[index];
                vertices[index + points.Length] = points[index];
            }

            for (int index = 0; index < triangles.Length; index += 3)
            {
                both[index] = triangles[index];
                both[index + 1] = triangles[index + 1];
                both[index + 2] = triangles[index + 2];
                both[triangles.Length + index] = triangles[index] + points.Length;
                both[triangles.Length + index + 1] = triangles[index + 2] + points.Length;
                both[triangles.Length + index + 2] = triangles[index + 1] + points.Length;
            }

            var mesh = new Mesh { name = shapeName, vertices = vertices, triangles = both };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
