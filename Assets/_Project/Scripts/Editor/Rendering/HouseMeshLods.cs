using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Rendering;
using Stilargo.Editor.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// A house's Mesh LODs: the further away, the more of what doesn't show from outside is left out
    /// (<see cref="OutsideFaces"/>). Two to three quarters of a house lies inside its walls, under its tiles or behind its
    /// mouldings. Unity's own simplifier merges faces instead, and on our kitbashed houses, where every wall stands alone,
    /// it dropped the walls: from some 120 m only the windows were left.
    /// </summary>
    public static class HouseMeshLods
    {
        /// <summary>What still shows at each lighter level, in metres; each is twice the one before.</summary>
        private static readonly float[] SmallestShownMetres = { 0.02f, 0.04f, 0.08f, 0.16f, 0.32f };

        private const int CornersPerTriangle = 3;
        private const float LevelsPerDoubling = 1f;
        private const int FirstLighter = 1;
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        // Seen through, so they hide nothing, and few triangles; a lit window that turns dark is seen from any distance.
        private static readonly HashSet<string> Panes = new HashSet<string> { "Glass", "LampGlow" };

        /// <summary>Gives a freshly imported house its levels.</summary>
        /// <param name="slotNames">The material names, one per sub-mesh.</param>
        public static void Generate(Mesh mesh, IReadOnlyList<string> slotNames)
        {
            int[][] full = Enumerable.Range(0, mesh.subMeshCount).Select(part => mesh.GetTriangles(part)).ToArray();
            int[] solidParts = Enumerable.Range(0, full.Length).Where(part => part >= slotNames.Count || IsSolid(slotNames[part])).ToArray();
            OutsideFaces outside = slotNames.Any(IsRoomSheet) ? OutsideFaces.OfOpenHouse : OutsideFaces.OfClosedHouse;
            int[] solid = solidParts.SelectMany(part => full[part]).ToArray();
            Vector3[] vertices = mesh.vertices;
            List<bool[]> shownPerLevel = SmallestShownMetres.Select(metres => outside.Find(vertices, solid, mesh.bounds, metres)).ToList();

            var lighter = new List<int[]>[full.Length];
            int first = 0;
            foreach (int part in solidParts)
            {
                int start = first;
                lighter[part] = shownPerLevel.Select(isShown => Shown(full[part], triangle => isShown[start + triangle])).ToList();
                first += full[part].Length / CornersPerTriangle;
            }

            Write(mesh, full, lighter);
            mesh.lodSelectionCurve = CurveFor(mesh.bounds);
        }

        private static bool IsSolid(string slotName)
        {
            return !Panes.Contains(slotName) && !HousePlants.IsPlant(slotName) && !WildPlants.IsOvergrowth(slotName);
        }

        // Only a ruin has its rooms on a sheet of their own: they lie open.
        private static bool IsRoomSheet(string slotName)
        {
            return slotName != null && slotName.EndsWith(BakedBuildingLooks.InsideSheetSuffix, StringComparison.Ordinal);
        }

        private static int[] Shown(int[] corners, Func<int, bool> isShown)
        {
            return Enumerable.Range(0, corners.Length / CornersPerTriangle).Where(isShown)
                .SelectMany(triangle => corners.Skip(triangle * CornersPerTriangle).Take(CornersPerTriangle)).ToArray();
        }

        // A part without lighter levels shows in full at each of them.
        private static void Write(Mesh mesh, int[][] full, List<int[]>[] lighter)
        {
            var indices = new List<int>();
            var parts = new SubMeshDescriptor[full.Length];
            var levels = new List<MeshLodRange>[full.Length];
            for (int part = 0; part < full.Length; part++)
            {
                int start = indices.Count;
                indices.AddRange(full[part]);
                var all = new MeshLodRange(0, (uint)full[part].Length);
                levels[part] = new List<MeshLodRange> { all };
                for (int level = 0; level < SmallestShownMetres.Length; level++)
                {
                    if (lighter[part] == null)
                    {
                        levels[part].Add(all);
                        continue;
                    }

                    levels[part].Add(new MeshLodRange((uint)(indices.Count - start), (uint)lighter[part][level].Length));
                    indices.AddRange(lighter[part][level]);
                }

                parts[part] = new SubMeshDescriptor(start, indices.Count - start);
            }

            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count, KeepBounds);
            mesh.SetSubMeshes(parts, KeepBounds);
            mesh.lodCount = SmallestShownMetres.Length + 1;
            for (int part = 0; part < parts.Length; part++)
            {
                mesh.SetLods(levels[part], part, KeepBounds);
            }
        }

        // Unity picks a level by the error it may have as a share of the model's size on screen. Ours start where the
        // smallest thing they show is one rendered pixel, at the error every graphics preset allows.
        private static Mesh.LodSelectionCurve CurveFor(Bounds bounds)
        {
            float errorShare = SmallestShownMetres[0] * MeshDetail.DefaultErrorPixels / (2f * bounds.extents.magnitude);
            return new Mesh.LodSelectionCurve(LevelsPerDoubling, FirstLighter - (LevelsPerDoubling * Mathf.Log(errorShare, 2f)));
        }
    }
}
