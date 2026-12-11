using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// The plants on a ruin: its weeds (<c>Tools/Art/kit/weeds.py</c>), clumps of grass blades, fern fronds and bramble canes, and its
    /// ivy (<c>Tools/Art/kit/ivy.py</c>), cards on old trunks. Every house in town will carry them and the RTS camera shows
    /// dozens at once, mostly from afar, so each coarser Mesh LOD keeps a smaller share of the cards: the ones the Blender
    /// build ranks first (a vertex colour's red, the keep: the outline of broken tops, heads and rubble before the mats on
    /// the walls, floor tufts last; a weed's green and blue keep its clump's cards together). The walls' bake carries the
    /// ivy painted in, so the walls stay covered where the cards go. The trunks are dropped past the first coarser level.
    /// The Mesh LOD simplifier would collapse the lone cards first, so these sub-meshes get their levels here, and the
    /// keep colours are cleared once read. The plants are not part of the building either, so its footprint is measured
    /// without them.
    /// </summary>
    public static class WildPlants
    {
        // Names of their own: the wildflower clump's "Grass" slot is a prop's and keeps its ordinary levels.
        public const string GrassSlot = "WeedGrass";
        public const string FernSlot = "WeedFern";
        public const string BrambleSlot = "WeedBramble";
        public const string IvyLeafSlot = "IvyLeaf";
        public const string IvyStemSlot = "IvyStem";

        // The ivy's leaf mass (Tools/Art/kit/ivy_mass.py) is an opaque shell, not cards: the Mesh LOD simplifier gives it
        // its levels like any surface. It still spills onto the pavement, so it is left out of the footprint too.
        public const string IvyMassSlot = "IvyMass";

        private const int FullDetailLevel = 0;

        // The share of a slot's cards each coarser level keeps (the last share for any level beyond).
        private static readonly float[] IvyCardsKeptPerLevel = { 0.65f, 0.4f, 0.25f, 0.15f };
        private static readonly float[] WeedsKeptPerLevel = { 0.6f, 0.35f, 0.2f, 0.1f };
        private static readonly float[] TrunksKeptPerLevel = { 1f, 0f };

        private const int TrianglesIndexCount = 3;
        private const int ShareDigits = 3;
        private const uint CardOrderHash = 2654435761u;
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        private static readonly Dictionary<string, float[]> KeptPerLevel = new Dictionary<string, float[]>
        {
            { GrassSlot, WeedsKeptPerLevel },
            { FernSlot, WeedsKeptPerLevel },
            { BrambleSlot, WeedsKeptPerLevel },
            { IvyLeafSlot, IvyCardsKeptPerLevel },
            { IvyStemSlot, TrunksKeptPerLevel },
        };

        public static bool IsWildPlant(string slotName)
        {
            return slotName != null && KeptPerLevel.ContainsKey(slotName);
        }

        /// <summary>Whether <paramref name="slotName"/> is growth on the building, not the building: left out of its footprint.</summary>
        public static bool IsOvergrowth(string slotName)
        {
            return IsWildPlant(slotName) || slotName == IvyMassSlot;
        }

        /// <summary>
        /// Points every coarser level of the wild-plant sub-meshes (by <paramref name="slotNames"/>, one per sub-mesh) at
        /// a share of their full detail, the first-ranked cards, fewer each level; returns how many sub-meshes changed.
        /// </summary>
        public static int ThinWithDistance(Mesh mesh, IReadOnlyList<string> slotNames)
        {
            if (mesh.lodCount <= 1)
            {
                return 0;
            }

            Color32[] keeps = mesh.colors32;
            int thinned = 0;
            var levels = new List<MeshLodRange>();
            for (int submesh = 0; submesh < mesh.subMeshCount && submesh < slotNames.Count; submesh++)
            {
                if (!IsWildPlant(slotNames[submesh]))
                {
                    continue;
                }

                mesh.GetLods(levels, submesh);
                IReadOnlyList<uint> cardEnds = OrderByKeep(mesh, submesh, keeps);
                float[] shares = KeptPerLevel[slotNames[submesh]];
                for (int level = FullDetailLevel + 1; level < levels.Count; level++)
                {
                    levels[level] = new MeshLodRange(levels[FullDetailLevel].indexStart, CountKept(cardEnds, shares, level));
                }

                mesh.SetLods(levels, submesh, KeepBounds);
                thinned++;
            }

            if (thinned > 0 && keeps.Length > 0)
            {
                mesh.SetColors(new List<Color32>());
            }

            return thinned;
        }

        // Reorders the sub-mesh's full-detail triangles card by card (cards: triangles sharing corners), the highest keep
        // first, a clump's cards together, otherwise in a fixed shuffled order so any first share is an even spread;
        // returns the index count after each card.
        private static IReadOnlyList<uint> OrderByKeep(Mesh mesh, int submesh, Color32[] keeps)
        {
            int baseVertex = (int)mesh.GetBaseVertex(submesh);
            int[] indices = mesh.GetIndices(submesh: submesh, applyBaseVertex: false, meshLod: FullDetailLevel);
            Color32 KeepOf(List<int> card)
            {
                return keeps.Length == 0 ? default : keeps[indices[card[0] * TrianglesIndexCount] + baseVertex];
            }

            List<List<int>> cards = Cards(indices)
                .OrderByDescending(card => KeepOf(card).r)
                .ThenBy(card => KeepOf(card).g)
                .ThenBy(card => KeepOf(card).b)
                .ThenBy(card => unchecked((uint)card[0] * CardOrderHash))
                .ToList();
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

        // How many indices a level keeps: its share of the cards, none for a share of 0. The share is a float (0.4f * 10
        // is 4.0000001), so it is rounded before rounding up.
        private static uint CountKept(IReadOnlyList<uint> cardEnds, float[] shares, int level)
        {
            float share = shares[Math.Min(level, shares.Length) - 1];
            int cards = (int)Math.Ceiling(Math.Round((double)share * cardEnds.Count, ShareDigits));
            return cards == 0 ? 0u : cardEnds[cards - 1];
        }
    }
}
