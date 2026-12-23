using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Editor.World;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Interiors;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class StartHouseShellTests
    {
        private const float WallHeight = 3.3f;
        private const float CellMetres = 0.5f;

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
            (GameObject ground, IReadOnlyList<GameObject> groundBands) = DressedWall(0, isOutside: true);
            (GameObject upper, IReadOnlyList<GameObject> upperBands) = DressedWall(1, isOutside: true);
            (GameObject inner, IReadOnlyList<GameObject> innerBands) = DressedWall(0, isOutside: false);

            Assert.IsNotNull(FindPart(ground, "Plinth"));
            Assert.IsNotEmpty(groundBands);
            Assert.IsNull(FindPart(upper, "Plinth"));
            Assert.IsEmpty(upperBands);
            Assert.IsNull(FindPart(inner, "Plinth"));
            Assert.IsEmpty(innerBands);
        }

        [Test]
        public void FloorBandRidesOnTheTopOfTheGroundWall()
        {
            (GameObject _, IReadOnlyList<GameObject> bands) = DressedWall(0, isOutside: true);

            Assert.IsTrue(bands.All(band => Mathf.Abs(band.transform.position.y - WallHeight) < 0.02f));
        }

        [Test]
        public void FloorBandBelongsToTheStoreyAboveSoAnOpenGroundFloorHasNoFrame()
        {
            var bandObject = new GameObject("Band");
            bandObject.transform.SetParent(_root.transform);
            var band = new CutawayBand(bandObject, 1, Facing.North);

            band.Hide();
            Assert.IsFalse(bandObject.activeSelf);
            band.Cut(0.6f);
            Assert.IsTrue(bandObject.activeSelf);
            Assert.AreEqual(1, band.Floor);
        }

        [Test]
        public void HeaderHeightFollowsTheWallAboveTheOpening()
        {
            var panels = new OpeningPanels();

            Assert.AreEqual(OpeningPanels.TallHeaderMetres, panels.Header(false, 1f).HeightMetres);
            Assert.AreEqual(OpeningPanels.ShortHeaderMetres, panels.Header(true, 0.5f).HeightMetres);
            Assert.Throws<System.InvalidOperationException>(() => panels.Header(false, 0.5f));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(8)]
        public void WallModelsFillAnInnerWallAtTheirTrueLength(int cells)
        {
            (GameObject wall, _) = DressedWall(0, isOutside: false, cells);
            List<Bounds> parts = wall.transform.Cast<Transform>().Select(part => part.GetComponentInChildren<Renderer>().bounds).ToList();

            Assert.AreEqual(WallModules.Fill(cells).Count, parts.Count);
            Assert.That(parts.Sum(part => part.size.x), Is.EqualTo(cells * CellMetres).Within(0.1f));
        }

        [Test]
        public void EachSideOfAnInnerWallGetsItsRoomsPaint()
        {
            (GameObject wall, _) = DressedWall(0, isOutside: false);

            string[] slots = wall.GetComponentsInChildren<Renderer>().SelectMany(renderer => renderer.sharedMaterials).Select(material => material.name).ToArray();

            Assert.AreEqual(2, slots.Count(slot => slot == $"{RoomPaints.FrontSlot} (room)" || slot == $"{RoomPaints.BackSlot} (room)"));
            CollectionAssert.DoesNotContain(slots, RoomPaints.FrontSlot);
            CollectionAssert.DoesNotContain(slots, RoomPaints.BackSlot);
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

        // Blender's axes flip on import, so only the real models show whether the loss lands on the corner or 2 m away.
        [TestCase(Facing.North, 0, 5, WallAxis.AlongX)]
        [TestCase(Facing.West, 0, 1, WallAxis.AlongY)]
        [TestCase(Facing.South, 1, 0, WallAxis.AlongX)]
        [TestCase(Facing.East, 5, 0, WallAxis.AlongY)]
        public void BrokenHouseCornerShowsItsBrickAtTheCorner(Facing outward, int x, int y, WallAxis axis)
        {
            const int cells = 4;
            var footprint = new GridRect(new GridPosition(0, 0), 5, 5);
            var floor = new FloorLayout(0, footprint, new[] { new LayoutRoom(footprint, new RoomKind("Hall", "Hall")) });
            var piece = new WallPiece(new WallLine(new GridPosition(x, y), cells, axis), WallPieceKind.Solid).Exterior(outward);
            bool isAlongX = axis == WallAxis.AlongX;
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.localScale = isAlongX ? new Vector3(cells * CellMetres, WallHeight, 0.2f) : new Vector3(0.2f, WallHeight, cells * CellMetres);

            _shell.DressWall(new WallStretch(wall, piece, floor).From(0f), new RoomPaints(RoomDressingSettings.Bare));

            // The corner is north-west for the north and west walls and south-east for the others.
            Vector3 towardsCorner = isAlongX ? Vector3.right : Vector3.back;
            towardsCorner *= outward == Facing.North || outward == Facing.West ? -1f : 1f;
            Vector3 outside = StartHouseFrame.DirectionOf(outward);
            GameObject model = wall.transform.GetChild(0).gameObject;
            Assert.That(PlasterLossMetres(model, towardsCorner * 0.8f, outside), Is.GreaterThan(0.01f), "At the house corner");
            Assert.That(PlasterLossMetres(model, towardsCorner * -0.8f, outside), Is.LessThan(0.005f), "At the other end");
        }

        // How deep the wall's surface lies behind whole plaster, seen from outside at half its height: about 2 cm for bare brick.
        private static float PlasterLossMetres(GameObject wall, Vector3 point, Vector3 outside)
        {
            const float plasterMetres = 0.1f;
            const float awayMetres = 1f;
            MeshFilter filter = wall.GetComponentInChildren<MeshFilter>();
            MeshCollider surface = filter.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = filter.sharedMesh;
            Physics.SyncTransforms();
            bool isHit = surface.Raycast(new Ray(point + (outside * awayMetres), -outside), out RaycastHit hit, awayMetres);
            Object.DestroyImmediate(surface);
            Assert.IsTrue(isHit, $"No wall at {point}.");
            return plasterMetres - Vector3.Dot(hit.point, outside);
        }

        // A wall between a room to its south and one to its north, or the north wall of a single room.
        private (GameObject Wall, IReadOnlyList<GameObject> Bands) DressedWall(int floorIndex, bool isOutside, int cells = 4)
        {
            return DressedWall(floorIndex, isOutside, cells, out _);
        }

        private (GameObject Wall, IReadOnlyList<GameObject> Bands) DressedWall(int floorIndex, bool isOutside, int cells, out CutawayWall cutaway)
        {
            const int roomDepth = 5;
            var kind = new RoomKind("Hall", "Hall");
            var rooms = new List<LayoutRoom> { new LayoutRoom(new GridRect(new GridPosition(0, 0), cells, roomDepth), kind) };
            if (!isOutside)
            {
                rooms.Add(new LayoutRoom(new GridRect(new GridPosition(0, roomDepth), cells, roomDepth), kind));
            }

            var floor = new FloorLayout(floorIndex, new GridRect(new GridPosition(0, 0), cells, roomDepth * rooms.Count), rooms);
            var piece = new WallPiece(new WallLine(new GridPosition(0, roomDepth), cells, WallAxis.AlongX), WallPieceKind.Solid);
            piece = isOutside ? piece.Exterior(Facing.North) : piece;
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = Vector3.up * (WallHeight * 0.5f);
            wall.transform.localScale = new Vector3(cells * CellMetres, WallHeight, 0.2f);
            cutaway = isOutside ? new CutawayWall(wall, floorIndex, Facing.North) : null;
            WallStretch stretch = new WallStretch(wall, piece, floor).From(0f).CutBy(cutaway);
            return (wall, _shell.DressWall(stretch, new RoomPaints(RoomDressingSettings.Bare)));
        }

        private static GameObject FindPart(GameObject wall, string modelName)
        {
            Transform part = wall.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name.StartsWith(modelName));
            return part == null ? null : part.gameObject;
        }

        [Test]
        public void CutawayReplacesTheWallWithItsStub()
        {
            (GameObject wall, _) = DressedWall(0, isOutside: true, 3, out CutawayWall cutaway);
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
            Assert.That(wall.transform.localScale.y, Is.EqualTo(WallHeight).Within(0.001f));
            Assert.IsTrue(renderers.All(renderer => renderer.enabled));
        }
    }
}
