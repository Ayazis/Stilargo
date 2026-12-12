using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class IvyMeshLodsTests
    {
        private const int HouseLevels = 3;

        private Mesh _house;
        private Mesh _ivy;

        [SetUp]
        public void CreateMeshes()
        {
            _house = Triangle();
            _house.lodCount = HouseLevels;
            _house.lodSelectionCurve = new Mesh.LodSelectionCurve(2f, 0.5f);
            _ivy = Triangle();
        }

        [TearDown]
        public void DestroyMeshes()
        {
            Object.DestroyImmediate(_house);
            Object.DestroyImmediate(_ivy);
        }

        [Test]
        public void ShareLevels_GivesTheIvyTheHousesLevelCountAndCurve()
        {
            IvyMeshLods.ShareLevels(_ivy, _house);

            Assert.AreEqual(HouseLevels, _ivy.lodCount);
            Assert.AreEqual(_house.lodSelectionCurve, _ivy.lodSelectionCurve);
        }

        [Test]
        public void ShareLevels_LetsTheCardsThinThoughTheyHadOneLevel()
        {
            IvyMeshLods.ShareLevels(_ivy, _house);

            int thinned = WildPlants.ThinWithDistance(_ivy, new[] { WildPlants.IvyStemSlot });

            var levels = new List<MeshLodRange>();
            _ivy.GetLods(levels, 0);
            Assert.AreEqual(1, thinned);
            Assert.AreEqual(3u, levels[0].indexCount);
            Assert.AreEqual(0u, levels[HouseLevels - 1].indexCount);
        }

        private static Mesh Triangle()
        {
            var mesh = new Mesh();
            mesh.SetVertices(new List<Vector3> { Vector3.zero, Vector3.right, Vector3.up });
            mesh.SetIndices(new[] { 0, 1, 2 }, MeshTopology.Triangles, 0);
            return mesh;
        }
    }
}
