using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Lets a building switch to its first lighter model sooner. Unity rates that step by its worst spot, often a window
    /// pane that vanished, so houses kept their 55,000 to 220,000 triangles past 100 m and drew them again in every shadow
    /// cascade. With the panes kept at every level (<see cref="KeepSlots"/>) the step doesn't show from about 50 m.
    /// The coarser levels, where roofs change, still come where Unity put them.
    /// </summary>
    public static class HouseMeshLods
    {
        /// <summary>
        /// The first lighter level comes when the allowed error is this share of the building's size on screen: for a
        /// house of 22 m at about 50 m, at 4K on the High preset.
        /// </summary>
        public const float LighterFromErrorShare = 0.0085f;

        private const int FullDetail = 0;
        private const int FirstLighter = 1;
        private const int LeastLevels = 3;
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        // Panes are few triangles, but a lit window that turns dark is seen from any distance.
        private static readonly HashSet<string> KeptSlots = new HashSet<string> { "Glass", "LampGlow" };

        /// <summary>Draws window panes and lamp glass in full at every level; returns how many sub-meshes that are.</summary>
        public static int KeepPanes(Mesh mesh, IReadOnlyList<string> slotNames)
        {
            int kept = 0;
            var levels = new List<MeshLodRange>();
            for (int submesh = 0; submesh < mesh.subMeshCount && submesh < slotNames.Count; submesh++)
            {
                if (mesh.lodCount <= FirstLighter || !KeptSlots.Contains(slotNames[submesh]))
                {
                    continue;
                }

                mesh.GetLods(levels, submesh);
                for (int level = FirstLighter; level < levels.Count; level++)
                {
                    levels[level] = levels[FullDetail];
                }

                mesh.SetLods(levels, submesh, KeepBounds);
                kept++;
            }

            return kept;
        }

        /// <summary>
        /// Moves the first lighter level forward to <see cref="LighterFromErrorShare"/>, by spreading the same levels
        /// differently over the distance. False when the mesh is that light by then already.
        /// </summary>
        public static bool LightenSooner(Mesh mesh)
        {
            Mesh.LodSelectionCurve before = mesh.lodSelectionCurve;
            int last = mesh.lodCount - 1;
            if (mesh.lodCount < LeastLevels || !(before.lodSlope > 0f) || LevelAt(before, LighterFromErrorShare) >= FirstLighter)
            {
                return false;
            }

            float octaves = ((last - before.lodBias) / before.lodSlope) - Mathf.Log(LighterFromErrorShare, 2f);
            float slope = (last - FirstLighter) / octaves;
            var after = new Mesh.LodSelectionCurve(slope, FirstLighter - (slope * Mathf.Log(LighterFromErrorShare, 2f)));
            int[] sources = SourceLevels(before, after, last);
            var levels = new List<MeshLodRange>();
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                mesh.GetLods(levels, submesh);
                List<MeshLodRange> original = new List<MeshLodRange>(levels);
                for (int level = 0; level <= last; level++)
                {
                    levels[level] = original[sources[level]];
                }

                mesh.SetLods(levels, submesh, KeepBounds);
            }

            mesh.lodSelectionCurve = after;
            return true;
        }

        // Which of the old levels each new one shows: the one the old curve picked where the new level starts.
        private static int[] SourceLevels(Mesh.LodSelectionCurve before, Mesh.LodSelectionCurve after, int last)
        {
            var sources = new int[last + 1];
            for (int level = FirstLighter; level <= last; level++)
            {
                float share = Mathf.Pow(2f, (level - after.lodBias) / after.lodSlope);
                sources[level] = Math.Clamp(Mathf.FloorToInt(LevelAt(before, share)), FirstLighter, last);
            }

            return sources;
        }

        // Unity's own rule (ComputeMeshLODLevel in the render pipeline's InstanceCuller).
        private static float LevelAt(Mesh.LodSelectionCurve curve, float errorShare)
        {
            return (Mathf.Log(errorShare, 2f) * curve.lodSlope) + curve.lodBias;
        }
    }
}
