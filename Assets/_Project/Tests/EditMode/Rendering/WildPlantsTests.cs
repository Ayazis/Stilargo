using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class WildPlantsTests
    {
        // Each sub-mesh: two triangles of full detail, then one triangle as its coarse level.
        private const uint FullDetailIndices = 6;
        private const uint CoarseIndices = 3;
        private const int SubMeshIndices = (int)(FullDetailIndices + CoarseIndices);

        private Mesh _mesh;

        [TearDown]
        public void DestroyMesh()
        {
            Object.DestroyImmediate(_mesh);
        }

        [TestCase("WeedGrass", true)]
        [TestCase("WeedFern", true)]
        [TestCase("WeedBramble", true)]
        [TestCase("IvyLeaf", true)]
        [TestCase("IvyStem", true)]
        [TestCase("Grass", false)]
        [TestCase("LeafCard", false)]
        [TestCase("PlantPink", false)]
        [TestCase(null, false)]
        public void IsWildPlant_KnowsTheWeedSlots(string slot, bool isWildPlant)
        {
            Assert.AreEqual(isWildPlant, WildPlants.IsWildPlant(slot));
        }

        [Test]
        public void KeepFullDetail_PointsTheWeedsCoarseLevelsAtTheirFullDetail()
        {
            _mesh = MeshWithTwoLevels();

            int kept = WildPlants.KeepFullDetail(_mesh, new[] { "WeedGrass", "House1RuinBaked" });

            Assert.AreEqual(1, kept);
            MeshLodRange weedCoarse = LevelsOf(0)[1];
            Assert.AreEqual(0u, weedCoarse.indexStart);
            Assert.AreEqual(FullDetailIndices, weedCoarse.indexCount);
        }

        [Test]
        public void KeepFullDetail_LeavesTheBuildingsLevelsAlone()
        {
            _mesh = MeshWithTwoLevels();

            WildPlants.KeepFullDetail(_mesh, new[] { "WeedFern", "House1RuinBaked" });

            MeshLodRange buildingCoarse = LevelsOf(1)[1];
            Assert.AreEqual(FullDetailIndices, buildingCoarse.indexStart);
            Assert.AreEqual(CoarseIndices, buildingCoarse.indexCount);
        }

        [Test]
        public void KeepFullDetail_ChangesNothingWithoutCoarserLevels()
        {
            _mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up }, triangles = new[] { 0, 1, 2 } };

            Assert.AreEqual(0, WildPlants.KeepFullDetail(_mesh, new[] { "WeedGrass" }));
        }

        [Test]
        public void KeepFullDetail_ThinsTheIvyCardsLevelByLevel()
        {
            _mesh = IvyCards(10, 3);

            WildPlants.KeepFullDetail(_mesh, new[] { "IvyLeaf" });

            List<MeshLodRange> levels = LevelsOf(0);
            Assert.AreEqual(60u, levels[0].indexCount);
            Assert.AreEqual(42u, levels[1].indexCount, "7 of 10 cards, 6 indices each");
            Assert.AreEqual(30u, levels[2].indexCount, "5 of 10 cards");
            Assert.AreEqual(0u, levels[1].indexStart);
        }

        [Test]
        public void KeepFullDetail_KeepsEveryIvyTriangleAtFullDetail()
        {
            _mesh = IvyCards(10, 3);
            var before = new HashSet<int>(_mesh.GetIndices(0));

            WildPlants.KeepFullDetail(_mesh, new[] { "IvyLeaf" });

            CollectionAssert.AreEquivalent(before, new HashSet<int>(_mesh.GetIndices(submesh: 0, applyBaseVertex: false, meshLod: 0)));
        }

        // Cards of two triangles each, every level drawing all of them.
        private static Mesh IvyCards(int cards, int levels)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int card = 0; card < cards; card++)
            {
                int first = vertices.Count;
                vertices.AddRange(new[] { new Vector3(card, 0, 0), new Vector3(card + 1, 0, 0), new Vector3(card + 1, 1, 0), new Vector3(card, 1, 0) });
                indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Count));
            mesh.lodCount = levels;
            var ranges = new List<MeshLodRange>();
            for (int level = 0; level < levels; level++)
            {
                ranges.Add(new MeshLodRange(0, (uint)indices.Count));
            }

            mesh.SetLods(ranges, 0, MeshUpdateFlags.Default);
            return mesh;
        }

        private List<MeshLodRange> LevelsOf(int submesh)
        {
            var levels = new List<MeshLodRange>();
            _mesh.GetLods(levels, submesh);
            return levels;
        }

        private static Mesh MeshWithTwoLevels()
        {
            var mesh = new Mesh();
            mesh.SetVertices(new List<Vector3> { Vector3.zero, Vector3.right, Vector3.up, Vector3.one });
            int[] oneSubMesh = { 0, 1, 2, 0, 2, 3, 0, 1, 2 };
            var indices = new List<int>(oneSubMesh);
            indices.AddRange(oneSubMesh);
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count);
            mesh.subMeshCount = 2;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, SubMeshIndices));
            mesh.SetSubMesh(1, new SubMeshDescriptor(SubMeshIndices, SubMeshIndices));
            mesh.lodCount = 2;
            var levels = new List<MeshLodRange> { new MeshLodRange(0, FullDetailIndices), new MeshLodRange(FullDetailIndices, CoarseIndices) };
            mesh.SetLods(levels, 0, MeshUpdateFlags.Default);
            mesh.SetLods(levels, 1, MeshUpdateFlags.Default);
            return mesh;
        }
    }
}
