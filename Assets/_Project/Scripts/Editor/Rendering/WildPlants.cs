using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// The plants on a ruin: its weeds (<c>Tools/Art/kit/weeds.py</c>), clumps of grass blades, fern fronds and bramble canes, and its
    /// ivy (<c>Tools/Art/kit/ivy.py</c>), sprig cards on old stems. A ruin's overgrowth must read from the RTS camera as
    /// well as up close, and the Mesh LOD simplifier would collapse the lone cards first, so their sub-meshes keep full
    /// detail at every level. They are not part of the building either, so its footprint is measured without them.
    /// </summary>
    public static class WildPlants
    {
        // Names of their own: the wildflower clump's "Grass" slot is a prop's and keeps its ordinary levels.
        public const string GrassSlot = "WeedGrass";
        public const string FernSlot = "WeedFern";
        public const string BrambleSlot = "WeedBramble";
        public const string IvyLeafSlot = "IvyLeaf";
        public const string IvyStemSlot = "IvyStem";

        private const int FullDetailLevel = 0;

        // Ivy covers walls in thousands of sprig cards; from further away a share of them is enough, spread evenly: this
        // share of the cards is kept at each coarser level (the last share for any level beyond).
        private static readonly float[] IvyCardsKeptPerLevel = { 0.7f, 0.45f, 0.3f };
        private const int TrianglesIndexCount = 3;
        private const uint CardOrderHash = 2654435761u;
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        private static readonly HashSet<string> Slots = new HashSet<string> { GrassSlot, FernSlot, BrambleSlot, IvyLeafSlot, IvyStemSlot };

        public static bool IsWildPlant(string slotName)
        {
            return slotName != null && Slots.Contains(slotName);
        }

        /// <summary>
        /// Points every coarser level of the wild-plant sub-meshes (by <paramref name="slotNames"/>, one per sub-mesh)
        /// back at their full detail, or for the ivy's leaf cards at an even share of them, fewer each level; returns
        /// how many sub-meshes changed.
        /// </summary>
        public static int KeepFullDetail(Mesh mesh, IReadOnlyList<string> slotNames)
        {
            if (mesh.lodCount <= 1)
            {
                return 0;
            }

            int kept = 0;
            var levels = new List<MeshLodRange>();
            for (int submesh = 0; submesh < mesh.subMeshCount && submesh < slotNames.Count; submesh++)
            {
                if (!IsWildPlant(slotNames[submesh]))
                {
                    continue;
                }

                mesh.GetLods(levels, submesh);
                IReadOnlyList<uint> cardEnds = slotNames[submesh] == IvyLeafSlot
                    ? OrderByCard(mesh, submesh)
                    : new[] { levels[FullDetailLevel].indexCount };
                for (int level = FullDetailLevel + 1; level < levels.Count; level++)
                {
                    levels[level] = new MeshLodRange(levels[FullDetailLevel].indexStart, CountKept(cardEnds, level));
                }

                mesh.SetLods(levels, submesh, KeepBounds);
                kept++;
            }

            return kept;
        }

        // Reorders the sub-mesh's full-detail triangles card by card (cards: triangles sharing corners), in a fixed
        // shuffled order, so the first cards of it are an even spread over the whole; returns the index count after each.
        private static IReadOnlyList<uint> OrderByCard(Mesh mesh, int submesh)
        {
            int baseVertex = (int)mesh.GetBaseVertex(submesh);
            int[] indices = mesh.GetIndices(submesh: submesh, applyBaseVertex: false, meshLod: FullDetailLevel);
            List<List<int>> cards = Cards(indices).OrderBy(card => unchecked((uint)card[0] * CardOrderHash)).ToList();
            var reordered = new List<int>(indices.Length);
            var ends = new List<uint>(cards.Count);
            foreach (List<int> card in cards)
            {
                foreach (int triangle in card)
                {
                    reordered.AddRange(new ArraySegment<int>(indices, triangle * TrianglesIndexCount, TrianglesIndexCount));
                }

                ends.Add((uint)reordered.Count);
            }

            mesh.SetIndices(reordered.ToArray(), MeshTopology.Triangles, submesh, calculateBounds: false, baseVertex: baseVertex,
                meshLod: FullDetailLevel);
            return ends;
        }

        // The triangles of each card: those joined through shared corners.
        private static IEnumerable<List<int>> Cards(int[] indices)
        {
            int triangles = indices.Length / TrianglesIndexCount;
            var parent = Enumerable.Range(0, triangles).ToArray();
            var firstTriangleOf = new Dictionary<int, int>();
            for (int triangle = 0; triangle < triangles; triangle++)
            {
                for (int corner = 0; corner < TrianglesIndexCount; corner++)
                {
                    int vertex = indices[(triangle * TrianglesIndexCount) + corner];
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

        // How many indices a level keeps: all of them for plants that aren't thinned (one end), else its share of cards.
        private static uint CountKept(IReadOnlyList<uint> cardEnds, int level)
        {
            if (cardEnds.Count == 1)
            {
                return cardEnds[0];
            }

            float share = IvyCardsKeptPerLevel[Math.Min(level, IvyCardsKeptPerLevel.Length) - 1];
            int cards = Math.Max(1, (int)Math.Ceiling(share * cardEnds.Count));
            return cardEnds[cards - 1];
        }
    }
}
