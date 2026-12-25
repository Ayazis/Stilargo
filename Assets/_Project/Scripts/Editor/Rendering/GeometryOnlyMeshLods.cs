using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Mesh LODs for models whose faces all meet at hard edges (every face has its own vertices, as on kitbashed
    /// houses): Unity's generator will not simplify across such seams and stops at full detail. This generates the
    /// levels on a copy that keeps only positions and the same vertex numbering, then gives the real mesh those levels.
    /// The coarser triangles still use the mesh's own vertices; as each face is its own patch of vertices, they stay
    /// within one face and keep its normal and UVs. Full detail is left as imported.
    /// </summary>
    public static class GeometryOnlyMeshLods
    {
        private const MeshUpdateFlags KeepBounds = MeshUpdateFlags.DontRecalculateBounds;

        /// <summary>False when the mesh is not made of triangles or even the copy cannot be simplified.</summary>
        public static bool TryGenerate(Mesh mesh, MeshLodUtility.LodGenerationFlags flags, int maximumLod)
        {
            if (!IsTriangleMesh(mesh))
            {
                return false;
            }

            Mesh copy = GeometryCopy(mesh);
            try
            {
                MeshLodUtility.GenerateMeshLods(copy, flags, maximumLod);
                if (copy.lodCount <= 1)
                {
                    return false;
                }

                TakeLodsFrom(copy, mesh);
                return true;
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        /// <summary>
        /// Gives the mesh coarse levels made from <paramref name="earlierGeometry"/>, a <see cref="GeometryCopy"/> taken
        /// before its faces were changed (same vertex numbering), while full detail stays the mesh's own faces. For when
        /// the generator gives up on the changed mesh.
        /// </summary>
        public static bool TryGenerateCoarseFrom(Mesh mesh, Mesh earlierGeometry, MeshLodUtility.LodGenerationFlags flags, int maximumLod)
        {
            if (!IsTriangleMesh(mesh) || earlierGeometry.subMeshCount != mesh.subMeshCount)
            {
                return false;
            }

            MeshLodUtility.GenerateMeshLods(earlierGeometry, flags, maximumLod);
            if (earlierGeometry.lodCount <= 1)
            {
                return false;
            }

            CombineLods(mesh, earlierGeometry);
            return true;
        }

        /// <summary>Positions and triangles only, with the mesh's vertex numbering.</summary>
        public static Mesh GeometryCopy(Mesh mesh)
        {
            var copy = new Mesh { indexFormat = IndexFormat.UInt32, vertices = mesh.vertices, subMeshCount = mesh.subMeshCount };
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                copy.SetTriangles(mesh.GetTriangles(submesh), submesh);
            }

            return copy;
        }

        private static bool IsTriangleMesh(Mesh mesh)
        {
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) != MeshTopology.Triangles)
                {
                    return false;
                }
            }

            return true;
        }

        // The copy holds, per sub-mesh, full detail followed by each coarser level in one index range.
        private static void TakeLodsFrom(Mesh copy, Mesh mesh)
        {
            using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(copy))
            {
                NativeArray<int> indices = data[0].GetIndexData<int>();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
                mesh.SetIndexBufferData(indices, 0, 0, indices.Length, KeepBounds);
            }

            // A new index buffer can leave the mesh with fewer sub-meshes than it had.
            mesh.subMeshCount = copy.subMeshCount;
            for (int submesh = 0; submesh < copy.subMeshCount; submesh++)
            {
                mesh.SetSubMesh(submesh, copy.GetSubMesh(submesh), KeepBounds);
            }

            mesh.lodCount = copy.lodCount;
            var ranges = new List<MeshLodRange>();
            for (int submesh = 0; submesh < copy.subMeshCount; submesh++)
            {
                copy.GetLods(ranges, submesh);
                mesh.SetLods(ranges, submesh, KeepBounds);
            }

            mesh.lodSelectionCurve = copy.lodSelectionCurve;
        }

        // Per sub-mesh: the mesh's own faces as full detail, then the earlier geometry's coarse levels after them.
        private static void CombineLods(Mesh mesh, Mesh earlierGeometry)
        {
            int[][] fullDetail = new int[mesh.subMeshCount][];
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                fullDetail[submesh] = mesh.GetTriangles(submesh);
            }

            var indices = new List<int>();
            var starts = new int[mesh.subMeshCount];
            var levels = new List<MeshLodRange>[mesh.subMeshCount];
            using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(earlierGeometry))
            {
                NativeArray<int> earlierIndices = data[0].GetIndexData<int>();
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    starts[submesh] = indices.Count;
                    indices.AddRange(fullDetail[submesh]);
                    levels[submesh] = CoarseLevelsAfter(earlierGeometry, submesh, earlierIndices, indices, fullDetail[submesh].Length);
                }
            }

            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count, KeepBounds);
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                int count = (submesh + 1 < mesh.subMeshCount ? starts[submesh + 1] : indices.Count) - starts[submesh];
                mesh.SetSubMesh(submesh, new SubMeshDescriptor(starts[submesh], count, MeshTopology.Triangles));
            }

            mesh.lodCount = earlierGeometry.lodCount;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                mesh.SetLods(levels[submesh], submesh, KeepBounds);
            }

            mesh.lodSelectionCurve = earlierGeometry.lodSelectionCurve;
        }

        // Appends the earlier geometry's levels 1 and up for this sub-mesh; returns every level's range, relative to
        // the sub-mesh's start, with full detail as level 0.
        private static List<MeshLodRange> CoarseLevelsAfter(Mesh earlierGeometry, int submesh, NativeArray<int> earlierIndices, List<int> indices, int fullDetailCount)
        {
            var earlierLevels = new List<MeshLodRange>();
            earlierGeometry.GetLods(earlierLevels, submesh);
            int earlierStart = earlierGeometry.GetSubMesh(submesh).indexStart;
            var levels = new List<MeshLodRange> { new MeshLodRange(0, (uint)fullDetailCount) };
            int coarseCount = 0;
            for (int level = 1; level < earlierLevels.Count; level++)
            {
                MeshLodRange earlier = earlierLevels[level];
                levels.Add(new MeshLodRange((uint)(fullDetailCount + coarseCount), earlier.indexCount));
                for (int i = 0; i < earlier.indexCount; i++)
                {
                    indices.Add(earlierIndices[earlierStart + (int)earlier.indexStart + i]);
                }

                coarseCount += (int)earlier.indexCount;
            }

            return levels;
        }
    }
}
