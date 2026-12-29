using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// The plants on buildings: flower boxes, trailing plants and the balcony planter. They are thousands of small
    /// triangles that only read when the camera is close, so on houses they are drawn at full detail only and drop
    /// out at the first Mesh LOD step. Other models (wildflowers, the fountain's splash) use the same slot names but
    /// keep them, since there they are the whole model.
    /// </summary>
    public static class HousePlants
    {
        private static readonly string[] BuildingPrefixes = { "RowHouse", "RowRuin", "CornerHouseRuin" };
        private const int FullDetailLevel = 0;
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        private static readonly HashSet<string> PlantSlots = new HashSet<string>
        {
            "PlantPink", "PlantRed", "Flower", "FlowerRed", "FlowerPink", "FlowerWhite", "Leaf"
        };

        private static readonly HashSet<string> Buildings = new HashSet<string>
        {
            "House1", "CornerHouse", "Townhouse", "DetachedHome", "Farmhouse", "Workshop", "Church", "School", "Tavern", "MarketHall"
        };

        public static bool IsBuilding(string assetPath)
        {
            string modelName = Path.GetFileNameWithoutExtension(assetPath);
            return Buildings.Contains(modelName) || Array.Exists(BuildingPrefixes, prefix => modelName.StartsWith(prefix, StringComparison.Ordinal));
        }

        /// <summary>Empties the plant sub-meshes' coarser levels; returns how many sub-meshes changed.</summary>
        public static int DropBelowFullDetail(Mesh mesh, Material[] slots)
        {
            if (mesh.lodCount <= 1)
            {
                return 0;
            }

            int dropped = 0;
            var levels = new List<MeshLodRange>();
            for (int submesh = 0; submesh < mesh.subMeshCount && submesh < slots.Length; submesh++)
            {
                if (!IsPlant(slots[submesh]))
                {
                    continue;
                }

                mesh.GetLods(levels, submesh);
                EmptyCoarseLevels(levels);
                mesh.SetLods(levels, submesh, KeepBounds);
                dropped++;
            }

            return dropped;
        }

        private static bool IsPlant(Material slot)
        {
            return slot != null && IsPlant(slot.name);
        }

        internal static bool IsPlant(string slotName)
        {
            return slotName != null && PlantSlots.Contains(slotName);
        }

        private static void EmptyCoarseLevels(List<MeshLodRange> levels)
        {
            uint start = levels[FullDetailLevel].indexStart;
            for (int level = FullDetailLevel + 1; level < levels.Count; level++)
            {
                levels[level] = new MeshLodRange(start, 0);
            }
        }
    }
}
