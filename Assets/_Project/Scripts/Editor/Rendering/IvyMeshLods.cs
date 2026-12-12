using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// The Mesh LOD levels of a ruin's ivy, which skips Unity's generator: a mesh of loose cards may get only one level
    /// there, and then nothing thins. Instead it takes its house's level count and selection curve, every level at full
    /// detail for <see cref="WildPlants"/> to thin.
    /// </summary>
    public static class IvyMeshLods
    {
        public static void ShareLevels(Mesh ivy, Mesh house)
        {
            var fullDetail = new List<MeshLodRange>();
            var levels = new List<MeshLodRange>[ivy.subMeshCount];
            for (int submesh = 0; submesh < ivy.subMeshCount; submesh++)
            {
                ivy.GetLods(fullDetail, submesh);
                levels[submesh] = new List<MeshLodRange>();
                for (int level = 0; level < house.lodCount; level++)
                {
                    levels[submesh].Add(fullDetail[0]);
                }
            }

            ivy.lodCount = house.lodCount;
            ivy.lodSelectionCurve = house.lodSelectionCurve;
            for (int submesh = 0; submesh < ivy.subMeshCount; submesh++)
            {
                ivy.SetLods(levels[submesh], submesh, MeshUpdateFlags.DontRecalculateBounds);
            }
        }
    }
}
