using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Editor.Rendering
{
    /// <summary>Finds the separate cards in a sub-mesh: the triangles joined to each other through shared corners.</summary>
    internal static class CardIslands
    {
        public const int CornersPerTriangle = 3;

        /// <summary>Each card's triangle numbers, in the order the cards first appear in <paramref name="indices"/>.</summary>
        public static IEnumerable<List<int>> In(int[] indices)
        {
            int triangles = indices.Length / CornersPerTriangle;
            var parent = Enumerable.Range(0, triangles).ToArray();
            var firstTriangleOf = new Dictionary<int, int>();
            for (int triangle = 0; triangle < triangles; triangle++)
            {
                for (int corner = 0; corner < CornersPerTriangle; corner++)
                {
                    int vertex = indices[(triangle * CornersPerTriangle) + corner];
                    if (firstTriangleOf.TryGetValue(vertex, out int other))
                    {
                        parent[Root(parent, triangle)] = Root(parent, other);
                    }
                    else
                    {
                        firstTriangleOf[vertex] = triangle;
                    }
                }
            }

            return Enumerable.Range(0, triangles).GroupBy(triangle => Root(parent, triangle)).Select(group => group.ToList());
        }

        private static int Root(int[] parent, int triangle)
        {
            while (parent[triangle] != triangle)
            {
                parent[triangle] = parent[parent[triangle]];
                triangle = parent[triangle];
            }

            return triangle;
        }
    }
}
