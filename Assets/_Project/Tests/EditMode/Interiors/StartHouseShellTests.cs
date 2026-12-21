using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Editor.World;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Interiors;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class StartHouseShellTests
    {
        private GameObject _root;
        private StartHouseShell _shell;

        [SetUp]
        public void LoadShippedShell()
        {
            GameObject world = AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefabBuilder.PrefabPath);
            _shell = world.GetComponentInChildren<CitySpawner>().StartHouseShell;
            _root = new GameObject("Start house shell test");
        }

        [TearDown]
        public void DestroyShell()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void BrokenRoofFitsAboveSlabWithoutAddingACollider()
        {
            var slab = new Bounds(new Vector3(3f, 7f, 4f), new Vector3(18f, 0.2f, 14f));
            GameObject roof = _shell.FitRoof(_root.transform, slab);

            Assert.IsNotNull(roof);
            Assert.AreEqual(slab.max.y, roof.transform.position.y);
            Assert.IsEmpty(roof.GetComponentsInChildren<Collider>());
            Renderer renderer = roof.GetComponentInChildren<Renderer>();
            Assert.That(renderer.bounds.max.y - slab.max.y, Is.GreaterThan(3f));
            Assert.That(renderer.bounds.size.x, Is.GreaterThan(slab.size.x));
            Assert.That(renderer.bounds.size.z, Is.GreaterThan(slab.size.z));
        }

        [TestCase(Facing.North)]
        [TestCase(Facing.South)]
        [TestCase(Facing.East)]
        [TestCase(Facing.West)]
        public void WindowFacesOutwardAndHidesWhenItsWallIsCut(Facing facing)
        {
            Vector3 outward = StartHouseFrame.DirectionOf(facing);
            bool isSideWall = facing == Facing.East || facing == Facing.West;
            Vector3 size = isSideWall ? new Vector3(0.2f, 1.4f, 1.5f) : new Vector3(1.5f, 1.4f, 0.2f);
            var opening = new Bounds(new Vector3(1f, 2f, 3f), size);

            GameObject window = _shell.FitWindow(_root.transform, opening, (facing, 1));

            Assert.IsNotNull(window);
            Assert.That(Vector3.Dot(outward, window.transform.position - opening.center), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(Vector3.Dot(outward, window.transform.forward), Is.EqualTo(1f).Within(0.001f));
            Assert.IsEmpty(window.GetComponentsInChildren<Collider>());
            var cutaway = new CutawayWindow(window, 0, facing, opening.max.y);
            cutaway.Cut(opening.min.y);
            Assert.IsFalse(window.activeSelf);
            cutaway.Restore();
            Assert.IsTrue(window.activeSelf);
        }

        [Test]
        public void EveryTimberTreadMatchesTheWalkableStepFromWestToEast()
        {
            const int steps = 10;
            const float toleranceMetres = 0.01f;
            var flight = new Bounds(new Vector3(12f, 4f, 8f), new Vector3(5f, 3.5f, 2f));
            GameObject stairs = _shell.FitStairs(_root.transform, flight);
            MeshFilter timber = stairs.GetComponentInChildren<MeshFilter>();
            // Probe the actual imported triangles independently of the invisible navigation boxes.
            MeshCollider surface = timber.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = timber.sharedMesh;
            Physics.SyncTransforms();

            for (int step = 0; step < steps; step++)
            {
                // Aim at the middle of the first board, clear of the seam between the two boards.
                float x = flight.min.x + (step + 0.25f) * flight.size.x / steps;
                var origin = new Vector3(x, flight.max.y + 1f, flight.center.z);
                var ray = new Ray(origin, Vector3.down);
                Assert.IsTrue(surface.Raycast(ray, out RaycastHit hit, flight.size.y + 2f), $"Missing tread {step + 1}");
                float height = flight.min.y + (step + 1) * flight.size.y / steps;
                Assert.That(hit.point.y, Is.EqualTo(height).Within(toleranceMetres), $"Tread {step + 1}");
            }
        }

        [Test]
        public void FloorAndStairsUseOpenTimberWithoutAddingColliders()
        {
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.SetParent(_root.transform);
            slab.transform.localScale = new Vector3(6f, 0.2f, 4f);
            _shell.DressFloor(slab);
            Assert.IsTrue(slab.GetComponent<Renderer>().forceRenderingOff);
            Assert.AreEqual(4, slab.transform.childCount);
            Assert.AreEqual(1, slab.GetComponentsInChildren<Collider>().Length);
            var flight = new Bounds(Vector3.zero, new Vector3(5f, 3.5f, 2f));
            GameObject stairs = _shell.FitStairs(_root.transform, flight);
            Assert.IsEmpty(stairs.GetComponentsInChildren<Collider>());
            Assert.That(stairs.GetComponentInChildren<Renderer>().bounds.max.y, Is.EqualTo(flight.max.y).Within(0.02f));
        }

        [Test]
        public void GroundFacadeGetsPlinthAndFloorBandThatUpperAndInnerWallsLack()
        {
            GameObject ground = DressedWall(0, 3.3f, isOutside: true);
            GameObject upper = DressedWall(1, 3.3f, isOutside: true);
            GameObject inner = DressedWall(0, 3.3f, isOutside: false);

            Assert.IsNotNull(FindPart(ground, "Plinth"));
            Assert.IsNotNull(FindPart(ground, "StringCourse"));
            Assert.IsNull(FindPart(upper, "Plinth"));
            Assert.IsNull(FindPart(upper, "StringCourse"));
            Assert.IsNull(FindPart(inner, "Plinth"));
            Assert.IsNull(FindPart(inner, "StringCourse"));
        }

        [Test]
        public void FloorBandRidesOnTheTopOfTheGroundPanelAndHidesWithItWhenCut()
        {
            GameObject wall = DressedWall(0, 3.3f, isOutside: true);
            Transform band = FindPart(wall, "StringCourse").transform;

            Assert.That(band.position.y, Is.EqualTo(3.3f).Within(0.02f));
            Assert.IsTrue(band.gameObject.activeInHierarchy);
            band.parent.gameObject.SetActive(false);
            Assert.IsFalse(band.gameObject.activeInHierarchy);
        }

        [Test]
        public void HeaderHeightFollowsTheWallAboveTheOpening()
        {
            var panels = new WallPanelSet();

            Assert.AreEqual(WallPanelSet.TallHeaderMetres, panels.Header(1f).HeightMetres);
            Assert.Throws<System.InvalidOperationException>(() => panels.Header(0.5f));
        }

        [Test]
        public void WindowModelsAreBuiltAtTheirOpeningHeights()
        {
            var ground = new Bounds(new Vector3(1f, 2f, 3f), new Vector3(1.5f, 1.9f, 0.2f));
            var upper = new Bounds(new Vector3(1f, 2f, 3f), new Vector3(1.5f, 1.4f, 0.2f));

            Assert.IsNotNull(_shell.FitWindow(_root.transform, ground, (Facing.North, 0)));
            Assert.IsNotNull(_shell.FitWindow(_root.transform, upper, (Facing.North, 1)));
            Assert.Throws<System.InvalidOperationException>(() => _shell.FitWindow(_root.transform, upper, (Facing.North, 0)));
        }

        private GameObject DressedWall(int floor, float height, bool isOutside)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = Vector3.up * (height * 0.5f);
            wall.transform.localScale = new Vector3(2f, height, 0.2f);
            CutawayWall cutaway = isOutside ? new CutawayWall(wall, floor, Facing.North) : null;
            _shell.DressWall(wall, Facing.North, (floor, 0f, cutaway));
            return wall;
        }

        private static GameObject FindPart(GameObject wall, string modelName)
        {
            Transform part = wall.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name.StartsWith(modelName));
            return part == null ? null : part.gameObject;
        }

        [Test]
        public void CutawayReplacesTallPierWithSeparateBrickCourses()
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = Vector3.up;
            wall.transform.localScale = new Vector3(1.5f, 2f, 0.2f);
            var cutaway = new CutawayWall(wall, 0, Facing.North);
            _shell.DressWall(wall, Facing.North, (0, 0f, cutaway));
            Renderer[] renderers = wall.GetComponentsInChildren<Renderer>(true);
            GameObject pier = wall.transform.GetChild(0).gameObject;
            GameObject cut = wall.transform.GetChild(wall.transform.childCount - 1).gameObject;
            Assert.IsTrue(pier.activeSelf);
            Assert.IsFalse(cut.activeSelf);
            Assert.IsTrue(wall.GetComponent<Renderer>().forceRenderingOff);
            Assert.AreEqual(1, wall.GetComponentsInChildren<Collider>().Length);
            cutaway.Cut(0.6f);
            Assert.IsTrue(cut.activeSelf);
            Assert.IsFalse(pier.activeSelf);
            Assert.That(wall.transform.localScale.y, Is.EqualTo(0.6f).Within(0.001f));
            Assert.IsTrue(renderers.All(renderer => renderer.enabled));
            cutaway.Hide();
            Assert.IsTrue(renderers.All(renderer => !renderer.enabled));
            cutaway.Restore();
            Assert.IsTrue(pier.activeSelf);
            Assert.IsFalse(cut.activeSelf);
            Assert.AreEqual(2f, wall.transform.localScale.y);
            Assert.IsTrue(renderers.All(renderer => renderer.enabled));
        }
    }
}
