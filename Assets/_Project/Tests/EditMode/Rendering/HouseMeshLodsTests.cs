using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class HouseMeshLodsTests
    {
        private const int Levels = 8;
        private const int WallSubmesh = 0;
        private const int GlassSubmesh = 1;
        private const int CornersPerTriangle = 3;
        private const float NoticeablySooner = 0.0085f;

        private static readonly string[] Slots = { "PlasterOchre", "Glass" };

        private Mesh _house;

        [SetUp]
        public void CreateHouse()
        {
            _house = MeshWithLevels();
        }

        [TearDown]
        public void DestroyHouse()
        {
            Object.DestroyImmediate(_house);
        }

        [Test]
        public void KeepPanes_DrawsGlassInFullAtEveryLevel()
        {
            int kept = HouseMeshLods.KeepPanes(_house, Slots);

            Assert.AreEqual(1, kept);
            Assert.That(TrianglesPerLevel(GlassSubmesh), Is.All.EqualTo(Levels));
            Assert.AreEqual(1, TrianglesPerLevel(WallSubmesh).Last());
        }

        [Test]
        public void LightenSooner_StartsTheFirstLighterLevelAtItsShare()
        {
            Assert.AreEqual(Levels, TrianglesShownAt(NoticeablySooner * 1.05f));

            bool isLightened = HouseMeshLods.LightenSooner(_house);

            Assert.IsTrue(isLightened);
            Assert.AreEqual(Levels, TrianglesShownAt(NoticeablySooner * 0.95f));
            Assert.AreEqual(Levels - 1, TrianglesShownAt(NoticeablySooner * 1.05f));
        }

        [Test]
        public void LightenSooner_NeverShowsTheOtherLevelsSooner()
        {
            float[] shares = Enumerable.Range(0, 60).Select(step => NoticeablySooner * Mathf.Pow(2f, step * 0.1f)).ToArray();
            int[] before = shares.Select(TrianglesShownAt).ToArray();

            HouseMeshLods.LightenSooner(_house);

            for (int i = 0; i < shares.Length; i++)
            {
                Assert.GreaterOrEqual(TrianglesShownAt(shares[i]), Mathf.Min(before[i], Levels - 1), $"At an error share of {shares[i]}.");
            }
        }

        [Test]
        public void LightenSooner_LeavesAMeshThatIsLightEnoughAlone()
        {
            _house.lodSelectionCurve = CurveWithFirstLevelAt(NoticeablySooner * 0.5f);

            Assert.IsFalse(HouseMeshLods.LightenSooner(_house));
        }

        [Test]
        public void MeshWithoutLevels_IsLeftAlone()
        {
            _house.lodCount = 1;

            Assert.AreEqual(0, HouseMeshLods.KeepPanes(_house, Slots));
            Assert.IsFalse(HouseMeshLods.LightenSooner(_house));
        }

        // Level by level one triangle less.
        private static Mesh MeshWithLevels()
        {
            var mesh = new Mesh();
            mesh.SetVertices(new List<Vector3> { Vector3.zero, Vector3.right, Vector3.up });
            mesh.subMeshCount = Slots.Length;
            int[] corners = Enumerable.Range(0, Levels * CornersPerTriangle).Select(corner => corner % CornersPerTriangle).ToArray();
            for (int submesh = 0; submesh < Slots.Length; submesh++)
            {
                mesh.SetIndices(corners, MeshTopology.Triangles, submesh);
            }

            uint[] starts = Enumerable.Range(0, Slots.Length).Select(submesh => mesh.GetLod(submesh, 0).indexStart).ToArray();
            mesh.lodCount = Levels;
            mesh.lodSelectionCurve = CurveWithFirstLevelAt(NoticeablySooner * 4f);
            for (int submesh = 0; submesh < Slots.Length; submesh++)
            {
                List<MeshLodRange> levels = Enumerable.Range(0, Levels)
                    .Select(level => new MeshLodRange(starts[submesh], (uint)((Levels - level) * CornersPerTriangle))).ToList();
                mesh.SetLods(levels, submesh, MeshUpdateFlags.DontRecalculateBounds);
            }

            return mesh;
        }

        private static Mesh.LodSelectionCurve CurveWithFirstLevelAt(float errorShare)
        {
            const float Slope = 4f;
            return new Mesh.LodSelectionCurve(Slope, 1f - (Slope * Mathf.Log(errorShare, 2f)));
        }

        private List<int> TrianglesPerLevel(int submesh)
        {
            var levels = new List<MeshLodRange>();
            _house.GetLods(levels, submesh);
            return levels.Select(level => (int)level.indexCount / CornersPerTriangle).ToList();
        }

        private int TrianglesShownAt(float errorShare)
        {
            Mesh.LodSelectionCurve curve = _house.lodSelectionCurve;
            float level = (Mathf.Log(errorShare, 2f) * curve.lodSlope) + curve.lodBias;
            return TrianglesPerLevel(WallSubmesh)[Mathf.Clamp(Mathf.FloorToInt(level), 0, _house.lodCount - 1)];
        }
    }
}
