using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Editor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class HouseMeshLodsTests
    {
        private const int WallPart = 0;
        private const int GlassPart = 1;
        private const int CubeTriangles = 12;
        private const float WallMetres = 8f;
        private const float KnobMetres = 0.05f;

        private static readonly string[] Slots = { "PlasterOchre", "Glass" };

        private Mesh _house;
        private Mesh _cube;

        [SetUp]
        public void CreateHouse()
        {
            GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cube = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            _house = House();
            HouseMeshLods.Generate(_house, Slots);
        }

        [TearDown]
        public void DestroyHouse()
        {
            Object.DestroyImmediate(_house);
        }

        [Test]
        public void FullDetail_IsLeftAsItWas()
        {
            Assert.AreEqual(3 * CubeTriangles, TrianglesPerLevel(WallPart)[0]);
        }

        [Test]
        public void WhatIsInsideTheWalls_IsLeftOutFromTheFirstLevelOn()
        {
            List<int> walls = TrianglesPerLevel(WallPart);

            Assert.LessOrEqual(walls[1], 2 * CubeTriangles, "The cube in the middle of the house shows from nowhere.");
        }

        [Test]
        public void TheWallsThemselves_StayAtEveryLevel()
        {
            Assert.That(TrianglesPerLevel(WallPart), Is.All.GreaterThanOrEqualTo(CubeTriangles));
        }

        [Test]
        public void SomethingSmall_ShowsCloseByAndGoesFurtherOff()
        {
            List<int> walls = TrianglesPerLevel(WallPart);

            Assert.Greater(walls[1], CubeTriangles, "A knob of five centimetres shows where two centimetres is a pixel.");
            Assert.AreEqual(CubeTriangles, walls.Last());
        }

        [Test]
        public void Panes_AreDrawnInFullAtEveryLevelAndHideNothing()
        {
            Assert.That(TrianglesPerLevel(GlassPart), Is.All.EqualTo(CubeTriangles));
        }

        [Test]
        public void TheFirstLighterLevel_StartsWhereWhatItLeavesOutIsAPixel()
        {
            const float SmallestShownMetres = 0.02f;
            float errorShare = SmallestShownMetres * MeshDetail.DefaultErrorPixels / (2f * _house.bounds.extents.magnitude);

            Assert.AreEqual(1f, LevelAt(errorShare), 0.001f);
            Assert.AreEqual(2f, LevelAt(errorShare * 2f), 0.001f, "Each level lasts until things are half the size on screen.");
        }

        [Test]
        public void Weeds_HideNothing()
        {
            Mesh house = House();
            HouseMeshLods.Generate(house, new[] { "RuinBaked", WildPlants.GrassSlot });

            Assert.That(TrianglesPerLevel(house, GlassPart), Is.All.EqualTo(CubeTriangles));
            Object.DestroyImmediate(house);
        }

        // Walls round a hidden cube, with a small knob on one of them and a pane that covers another wall and the knob.
        private Mesh House()
        {
            Mesh walls = Combined(
                At(Vector3.zero, WallMetres), At(Vector3.zero, 1f), At(new Vector3(0.7f, 0.3f, -(WallMetres + KnobMetres) * 0.5f), KnobMetres));
            Mesh glass = Combined(Matrix4x4.TRS(new Vector3(0f, 0f, -(WallMetres * 0.5f) - 0.5f), Quaternion.identity, new Vector3(WallMetres, WallMetres, 0.1f)));
            var house = new Mesh();
            house.CombineMeshes(new[] { new CombineInstance { mesh = walls }, new CombineInstance { mesh = glass } }, false, false);
            Object.DestroyImmediate(walls);
            Object.DestroyImmediate(glass);
            return house;
        }

        private static Matrix4x4 At(Vector3 place, float size)
        {
            return Matrix4x4.TRS(place, Quaternion.identity, Vector3.one * size);
        }

        private Mesh Combined(params Matrix4x4[] cubes)
        {
            var mesh = new Mesh();
            mesh.CombineMeshes(cubes.Select(place => new CombineInstance { mesh = _cube, transform = place }).ToArray(), true, true);
            return mesh;
        }

        private float LevelAt(float errorShare)
        {
            Mesh.LodSelectionCurve curve = _house.lodSelectionCurve;
            return (Mathf.Log(errorShare, 2f) * curve.lodSlope) + curve.lodBias;
        }

        private List<int> TrianglesPerLevel(int part)
        {
            return TrianglesPerLevel(_house, part);
        }

        private static List<int> TrianglesPerLevel(Mesh house, int part)
        {
            var levels = new List<MeshLodRange>();
            house.GetLods(levels, part);
            return levels.Select(level => (int)level.indexCount / 3).ToList();
        }
    }
}
