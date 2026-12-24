using System.Collections.Generic;
using System.Linq;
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

        [TestCase("PlantGrowth", true, TestName = "Remains_KeepTheirPlantsAtADistance")]
        [TestCase("PlantPink", false, TestName = "HouseFlowers_KeepTheirOrdinaryLevels")]
        [TestCase("RustedMetal", false, TestName = "OtherSlots_AreNoPlants")]
        public void IsWildPlant_KnowsTheSlot(string slotName, bool isPlant)
        {
            Assert.AreEqual(isPlant, WildPlants.IsWildPlant(slotName));
        }

        [TestCase("WeedGrass", true)]
        [TestCase("WeedFern", true)]
        [TestCase("WeedBramble", true)]
        [TestCase("IvyLeaf", true)]
        [TestCase("IvyStem", true)]
        [TestCase("IvyMass", false)]
        [TestCase("Grass", false)]
        [TestCase("LeafCard", false)]
        [TestCase("PlantPink", false)]
        [TestCase(null, false)]
        public void IsWildPlant_KnowsTheWeedSlots(string slot, bool isWildPlant)
        {
            Assert.AreEqual(isWildPlant, WildPlants.IsWildPlant(slot));
        }

        [TestCase("IvyMass", true)]
        [TestCase("IvyLeaf", true)]
        [TestCase("WeedGrass", true)]
        [TestCase("PlantPink", false)]
        [TestCase(null, false)]
        public void IsOvergrowth_KnowsThePlantsAndTheIvyMass(string slot, bool isOvergrowth)
        {
            Assert.AreEqual(isOvergrowth, WildPlants.IsOvergrowth(slot));
        }

        [Test]
        public void ThinWithDistance_ThinsTheWeedsLevelByLevel()
        {
            _mesh = Cards(10, 3, null);

            int thinned = WildPlants.ThinWithDistance(_mesh, new[] { "WeedGrass" });

            Assert.AreEqual(1, thinned);
            List<MeshLodRange> levels = LevelsOf(0);
            Assert.AreEqual(60u, levels[0].indexCount);
            Assert.AreEqual(36u, levels[1].indexCount, "6 of 10 cards, 6 indices each");
            Assert.AreEqual(24u, levels[2].indexCount, "4 of 10 cards");
        }

        [Test]
        public void ThinWithDistance_LeavesTheBuildingsLevelsAlone()
        {
            _mesh = MeshWithTwoLevels();

            WildPlants.ThinWithDistance(_mesh, new[] { "WeedFern", "House1RuinBaked" });

            MeshLodRange buildingCoarse = LevelsOf(1)[1];
            Assert.AreEqual(FullDetailIndices, buildingCoarse.indexStart);
            Assert.AreEqual(CoarseIndices, buildingCoarse.indexCount);
        }

        [Test]
        public void ThinWithDistance_ChangesNothingWithoutCoarserLevels()
        {
            _mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up }, triangles = new[] { 0, 1, 2 } };

            Assert.AreEqual(0, WildPlants.ThinWithDistance(_mesh, new[] { "WeedGrass" }));
        }

        [Test]
        public void ThinWithDistance_ThinsTheIvyCardsLevelByLevel()
        {
            _mesh = Cards(10, 3, null);

            WildPlants.ThinWithDistance(_mesh, new[] { "IvyLeaf" });

            List<MeshLodRange> levels = LevelsOf(0);
            Assert.AreEqual(60u, levels[0].indexCount);
            Assert.AreEqual(42u, levels[1].indexCount, "7 of 10 cards, 6 indices each");
            Assert.AreEqual(24u, levels[2].indexCount, "4 of 10 cards");
            Assert.AreEqual(0u, levels[1].indexStart);
        }

        [Test]
        public void ThinWithDistance_KeepsEveryTriangleAtFullDetail()
        {
            _mesh = Cards(10, 3, null);
            var before = new HashSet<int>(_mesh.GetIndices(0));

            WildPlants.ThinWithDistance(_mesh, new[] { "IvyLeaf" });

            CollectionAssert.AreEquivalent(before, new HashSet<int>(_mesh.GetIndices(submesh: 0, applyBaseVertex: false, meshLod: 0)));
        }

        [Test]
        public void ThinWithDistance_KeepsTheHighestRankedCardsLongest()
        {
            // Card k's corners are vertices 4k..4k+3; ranks 0.2, 1, 0.5, 0.8: the farthest level (15 %) keeps one card,
            // the second (40 %) two.
            _mesh = Cards(4, 5, new byte[] { 51, 255, 128, 204 });

            WildPlants.ThinWithDistance(_mesh, new[] { "IvyLeaf" });

            Assert.AreEqual(new[] { 1 }, CardsAt(4));
            CollectionAssert.AreEquivalent(new[] { 1, 3 }, CardsAt(2));
        }

        [Test]
        public void ThinWithDistance_DropsTheTrunksPastTheFirstCoarserLevel()
        {
            _mesh = Cards(4, 3, null);

            WildPlants.ThinWithDistance(_mesh, new[] { "IvyStem" });

            List<MeshLodRange> levels = LevelsOf(0);
            Assert.AreEqual(24u, levels[1].indexCount);
            Assert.AreEqual(0u, levels[2].indexCount);
        }

        [Test]
        public void ThinWithDistance_ClearsTheKeepColoursOnceRead()
        {
            _mesh = Cards(4, 3, new byte[] { 51, 255, 128, 204 });

            WildPlants.ThinWithDistance(_mesh, new[] { "WeedGrass" });

            Assert.AreEqual(0, _mesh.colors32.Length);
        }

        // Cards of two triangles each in a row (card k's corners are vertices 4k..4k+3), every level drawing all of them;
        // keeps: each card's rank as its vertex colours' red, or none.
        private static Mesh Cards(int cards, int levels, byte[] keeps)
        {
            var vertices = new List<Vector3>();
            var colours = new List<Color32>();
            var indices = new List<int>();
            for (int card = 0; card < cards; card++)
            {
                int first = vertices.Count;
                vertices.AddRange(new[] { new Vector3(card, 0, 0), new Vector3(card + 1, 0, 0), new Vector3(card + 1, 1, 0), new Vector3(card, 1, 0) });
                indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                if (keeps != null)
                {
                    colours.AddRange(Enumerable.Repeat(new Color32(keeps[card], 0, 0, 255), 4));
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            if (keeps != null)
            {
                mesh.SetColors(colours);
            }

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

        // The cards a level draws, by their vertices.
        private int[] CardsAt(int level)
        {
            int[] indices = _mesh.GetIndices(submesh: 0, applyBaseVertex: false, meshLod: level);
            return indices.Select(index => index / 4).Distinct().ToArray();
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
