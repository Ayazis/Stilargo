using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// The leaves of a tree with two sets of cards in one sub-mesh (<c>Tools/Art/build_trees.py</c>): twigs with
    /// natural-sized leaves for close by, and fewer, larger cards of whole boughs for a distance. The vertex colours' blue
    /// tells them apart. Each Mesh LOD shows one set: all twigs, then a share of them, then only the boughs. The Mesh LOD
    /// simplifier would collapse the lone cards first, so the levels are set here. The colours stay on the mesh: red and
    /// green drive the flutter (<c>Art/Shaders/LeafFlutter.hlsl</c>).
    /// </summary>
    public static class TreeCards
    {
        public const string PlaneSlot = "PlaneLeafCard";
        public const string AshSlot = "AshLeafCard";
        public const string BirchSlot = "BirchLeafCard";

        private const int FullDetailLevel = 0;
        private const int ThinnedTwigsLevel = 1;
        private const float TwigsKeptWhenThinned = 0.6f;
        private const byte BoughBlueThreshold = 128;
        private const uint CardOrderHash = 2654435761u;
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        private static readonly HashSet<string> Slots = new HashSet<string> { PlaneSlot, AshSlot, BirchSlot };

        public static bool IsTreeCards(string slotName)
        {
            return slotName != null && Slots.Contains(slotName);
        }

        /// <summary>
        /// Gives the tree-card sub-meshes (by <paramref name="slotNames"/>, one per sub-mesh) their set per level; returns
        /// how many sub-meshes changed. Throws when the mesh lacks coarser levels or one of the sets.
        /// </summary>
        public static int ShowOneSetPerLevel(Mesh mesh, IReadOnlyList<string> slotNames)
        {
            int changed = 0;
            for (int submesh = 0; submesh < mesh.subMeshCount && submesh < slotNames.Count; submesh++)
            {
                if (IsTreeCards(slotNames[submesh]))
                {
                    SetLevels(mesh, submesh);
                    changed++;
                }
            }

            return changed;
        }

        private static void SetLevels(Mesh mesh, int submesh)
        {
            if (mesh.lodCount <= ThinnedTwigsLevel + 1)
            {
                throw new InvalidOperationException($"Tree '{mesh.name}' has {mesh.lodCount} Mesh LODs; its bough cards need at least {ThinnedTwigsLevel + 2}.");
            }

            (uint thinnedTwigs, uint twigs, uint total) = TwigsFirst(mesh, submesh);
            var levels = new List<MeshLodRange>();
            mesh.GetLods(levels, submesh);
            uint start = levels[FullDetailLevel].indexStart;
            for (int level = FullDetailLevel; level < levels.Count; level++)
            {
                levels[level] = level > ThinnedTwigsLevel
                    ? new MeshLodRange(start + twigs, total - twigs)
                    : new MeshLodRange(start, level == ThinnedTwigsLevel ? thinnedTwigs : twigs);
            }

            mesh.SetLods(levels, submesh, KeepBounds);
        }

        // Reorders the sub-mesh card by card: the twigs in a fixed shuffled order, so the first share is an even spread, then
        // the boughs. Returns the index counts of the thinned twigs, all twigs and everything.
        private static (uint ThinnedTwigs, uint Twigs, uint Total) TwigsFirst(Mesh mesh, int submesh)
        {
            Color32[] colours = mesh.colors32;
            int baseVertex = (int)mesh.GetBaseVertex(submesh);
            int[] indices = mesh.GetIndices(submesh: submesh, applyBaseVertex: false, meshLod: FullDetailLevel);
            bool IsBough(List<int> card)
            {
                return colours.Length > 0 && colours[indices[card[0] * CardIslands.CornersPerTriangle] + baseVertex].b >= BoughBlueThreshold;
            }

            ILookup<bool, List<int>> cards = CardIslands.In(indices).ToLookup(IsBough);
            List<List<int>> twigs = cards[false].OrderBy(card => unchecked((uint)card[0] * CardOrderHash)).ToList();
            List<List<int>> boughs = cards[true].ToList();
            if (twigs.Count == 0 || boughs.Count == 0)
            {
                throw new InvalidOperationException($"Tree '{mesh.name}' needs twig and bough cards, but has {twigs.Count} and {boughs.Count}.");
            }

            int[] reordered = twigs.Concat(boughs).SelectMany(card => card).SelectMany(triangle => CornersOf(indices, triangle)).ToArray();
            mesh.SetIndices(reordered, MeshTopology.Triangles, submesh, calculateBounds: false, baseVertex: baseVertex, meshLod: FullDetailLevel);
            int thinned = Math.Max(1, (int)Math.Round(TwigsKeptWhenThinned * twigs.Count));
            return (IndexCount(twigs.Take(thinned)), IndexCount(twigs), (uint)reordered.Length);
        }

        private static IEnumerable<int> CornersOf(int[] indices, int triangle)
        {
            return new ArraySegment<int>(indices, triangle * CardIslands.CornersPerTriangle, CardIslands.CornersPerTriangle);
        }

        private static uint IndexCount(IEnumerable<List<int>> cards)
        {
            return (uint)(cards.Sum(card => card.Count) * CardIslands.CornersPerTriangle);
        }
    }
}
