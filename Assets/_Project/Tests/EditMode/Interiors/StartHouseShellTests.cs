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
using Stilargo.Infrastructure.Config;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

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
            InteriorLayout layout = PlannedHouse();
            _shell.DressFloor(slab, (0, new GridRect(new GridPosition(0, 0), 12, 8)), new FloorHolePlan(layout, new DressingPiece[0], (0f, CellMetres)));
            Assert.IsTrue(slab.GetComponent<Renderer>().forceRenderingOff);
            Assert.AreEqual(4, slab.transform.childCount);
            Assert.AreEqual(1, slab.GetComponentsInChildren<Collider>().Length);
            var flight = new Bounds(Vector3.zero, new Vector3(5f, 3.5f, 2f));
            GameObject stairs = _shell.FitStairs(_root.transform, flight);
            Assert.IsEmpty(stairs.GetComponentsInChildren<Collider>());
            Assert.That(stairs.GetComponentInChildren<Renderer>().bounds.max.y, Is.EqualTo(flight.max.y).Within(0.02f));
        }

        [Test]
        public void OneStoreyHouse_BuildsAndLosesOnlyItsRoofWhenOpenedUp()
        {
            StartHouseConfig config = StartHouseConfig.Load();
            StartHouseSettings settings = PharmacyConfig.Load().Building.BasedOn(config.ToSettings());
            StartHouseLook look = config.ToLook(settings);
            InteriorLayout layout = new InteriorLayoutPlanner(settings, InteriorsConfig.Load().ToSettings()).Plan(3);

            StartHouseParts parts = new StartHouseBuilder(look, new StartHouseMaterials(look))
                .WithShell(_shell)
                .Build(layout, new StartHouseFrame(Vector3.zero, settings), _root.transform);

            // New colliders have no bounds before this.
            Physics.SyncTransforms();
            Collider roof = _root.GetComponentsInChildren<Collider>().OrderBy(collider => collider.bounds.center.y).Last();
            parts.ShowUpTo(0);

            Assert.AreEqual(1, parts.FloorCount);
            Assert.IsFalse(roof.enabled);
            Assert.IsEmpty(parts.Holes.InFloor(1));
            Assert.IsTrue(layout.Ground.Walls.Where(wall => wall.Kind == WallPieceKind.Door).All(parts.HasDoorIn));
        }

        // Blender's axes flip on import, so only the real models show whether the hole is where the plan keeps the floor clear.
        [TestCase(0)]
        [TestCase(1)]
        public void FloorHoleLiesWhereThePlanKeepsTheFloorClear(int level)
        {
            const float step = 0.05f;

            // Past the boards but not down to the joists, which cross every hole; and past the floor's whole thickness.
            const float underBoards = 0.036f;
            const float rightThrough = 0.25f;
            InteriorLayout layout = PlannedHouse();

            // A plan remembers its holes, so the expected and the laid hole each come from a fresh one.
            FloorHolePlan FreshPlan() => new FloorHolePlan(layout, new DressingPiece[0], (1f, CellMetres));
            var tried = new HashSet<FloorHoleShape>();
            GridRect house = layout.Ground.Footprint;
            for (int x = 0; x < house.Width; x += 6)
            {
                for (int y = 0; y < house.Height; y += 4)
                {
                    var cells = new GridRect(new GridPosition(x, y), 6, 4);
                    var area = new FloorArea((x, y), (x + 6, y + 4));
                    FloorHoleShape shape = FreshPlan().Dig(level, area);
                    if (shape == null)
                    {
                        continue;
                    }

                    tried.Add(shape);
                    FloorArea hole = shape.In(area);
                    List<Vector2> open = DeepSpots(cells, (level, FreshPlan()), (step, underBoards));
                    foreach (Vector2 deep in open)
                    {
                        Assert.That(deep.x, Is.InRange(hole.West - 0.1f, hole.East + 0.1f), $"Hole {shape.Index + 1} of {cells}, east");
                        Assert.That(deep.y, Is.InRange(hole.South - 0.1f, hole.North + 0.1f), $"Hole {shape.Index + 1} of {cells}, north");
                    }

                    Assert.IsNotEmpty(DeepSpots(cells, (level, FreshPlan()), (step, rightThrough)), $"Nothing to look through in {cells}, hole {shape.Index + 1}");
                    Assert.That(open.Count * step * step, Is.GreaterThan(0.03f), $"Square metres open in {cells}, hole {shape.Index + 1}");
                }
            }

            Assert.That(tried.Count, Is.GreaterThan(FloorHoleShape.All.Count / 2), "Shapes tried on this floor");
        }

        // Spots of a dressed floor, in cells, where nothing holds a ball wider than the gaps between boards up to this depth.
        private List<Vector2> DeepSpots(GridRect cells, (int Level, FloorHolePlan Plan) floor, (float Step, float Depth) probe)
        {
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.localScale = new Vector3(cells.Width * CellMetres, 0.2f, cells.Height * CellMetres);
            _shell.DressFloor(slab, (floor.Level, cells), floor.Plan);
            Object.DestroyImmediate(slab.GetComponent<Collider>());
            foreach (MeshFilter filter in slab.GetComponentsInChildren<MeshFilter>().Where(filter => filter.gameObject != slab))
            {
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            Physics.SyncTransforms();
            var deep = new List<Vector2>();
            const float edge = 0.1f;
            const float ball = 0.02f;
            for (float east = edge; east < cells.Width * CellMetres - edge; east += probe.Step)
            {
                for (float north = edge; north < cells.Height * CellMetres - edge; north += probe.Step)
                {
                    var origin = new Vector3(east - (cells.Width * CellMetres * 0.5f), 1f, north - (cells.Height * CellMetres * 0.5f));
                    if (!Physics.SphereCast(origin, ball, Vector3.down, out RaycastHit _, 0.9f + probe.Depth - ball))
                    {
                        deep.Add(new Vector2(cells.Min.X + (east / CellMetres), cells.Min.Y + (north / CellMetres)));
                    }
                }
            }

            Object.DestroyImmediate(slab);
            return deep;
        }

        // The holes sight and sound go through are only numbers in code; the models must be open in the same places.
        [Test]
        public void WallModelsAreOpenWhereSightGoesThroughThem()
        {
            const float besideHole = 0.2f;
            var wrong = new List<string>();
            var seen = new HashSet<string>();
            InteriorLayout layout = PlannedHouse();
            var settings = new WallWearSettings().WithHoles(1f, 1f, 0f);
            var plan = new WallWearPlan(settings, StartHouseShell.OpenRoof);
            foreach (FloorLayout floor in layout.Floors)
            {
                foreach (WallPiece piece in floor.Walls.Where(wall => wall.Kind == WallPieceKind.Solid))
                {
                    GameObject wall = Wall(piece.Line.Axis, piece.Line.Length);
                    _shell.DressWall(new WallStretch(wall, piece, floor).From(0f), new WallFinish(new RoomPaints(RoomDressingSettings.Bare), settings));
                    AddSurfaces(wall);
                    foreach (WallHole hole in WallHoleShape.In(floor, piece, (plan, CellMetres)).Where(hole => hole.IsSeeThrough))
                    {
                        float beside = besideHole / CellMetres;
                        float inside = OpenShare(wall, piece, (hole.From, hole.To));
                        float before = OpenShare(wall, piece, (hole.From - beside, hole.From));
                        float after = OpenShare(wall, piece, (hole.To, hole.To + beside));
                        if (inside < 0.7f || before > 0.6f || after > 0.6f)
                        {
                            wrong.Add($"{hole.From:0.00} to {hole.To:0.00} of {piece.Line}, floor {floor.Index}, outside wall {piece.IsExterior}: open {inside:0.00}, before {before:0.00}, after {after:0.00}");
                        }

                        seen.Add($"{piece.IsExterior} {hole.To - hole.From:0.00}");
                    }

                    Object.DestroyImmediate(wall);
                }
            }

            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.That(seen.Count, Is.GreaterThan(5), "Different holes tried");
        }

        // The share of the wall one can look through somewhere from the waist up to the eyes, between two places along it in
        // cells from its start.
        private static float OpenShare(GameObject wall, WallPiece piece, (float From, float To) stretch)
        {
            const int rays = 20;
            float[] heights = { 1f, 1.15f, 1.3f, 1.5f, 1.7f };
            bool isAlongX = piece.Line.Axis == WallAxis.AlongX;
            Vector3 along = isAlongX ? Vector3.right : Vector3.forward;
            Vector3 across = isAlongX ? Vector3.forward : Vector3.right;
            Vector3 start = wall.transform.position - (along * (piece.Line.Length * CellMetres * 0.5f)) - (Vector3.up * WallHeight * 0.5f);
            int open = 0;
            for (int ray = 0; ray < rays; ray++)
            {
                float at = Mathf.Lerp(stretch.From, stretch.To, (ray + 0.5f) / rays) * CellMetres;
                Vector3 foot = start + (along * at) - across;
                open += heights.Any(height => !Physics.Raycast(foot + (Vector3.up * height), across, 2f)) ? 1 : 0;
            }

            return open / (float)rays;
        }

        private static void AddSurfaces(GameObject wall)
        {
            foreach (MeshFilter filter in wall.GetComponentsInChildren<MeshFilter>().Where(filter => filter.gameObject != wall))
            {
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            Object.DestroyImmediate(wall.GetComponent<Collider>());
            Physics.SyncTransforms();
        }

        private static InteriorLayout PlannedHouse()
        {
            return new InteriorLayoutPlanner(new StartHouseSettings().Validated(), InteriorsConfig.Load().ToSettings()).Plan(0);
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

        // Blender's axes flip on import, so only the real models show whether two neighbours agree about their joint.
        [TestCase(WallAxis.AlongX, true)]
        [TestCase(WallAxis.AlongY, true)]
        [TestCase(WallAxis.AlongX, false)]
        [TestCase(WallAxis.AlongY, false)]
        public void PlasterRunsOnFromOneWallModelToTheNext(WallAxis axis, bool isInner)
        {
            const int cells = 36;
            const float besideJoint = 0.03f;
            bool isAlongX = axis == WallAxis.AlongX;
            GameObject wall = LongWall(axis, cells, isInner);
            Vector3 along = isAlongX ? Vector3.right : Vector3.forward;
            Vector3 intoRoom = isAlongX ? Vector3.back : Vector3.left;
            int held = 0;
            for (int joint = WallModules.LongestCells; joint < cells; joint += WallModules.LongestCells)
            {
                Vector3 at = along * ((joint - (cells * 0.5f)) * CellMetres);
                bool isHeldBefore = HasPlaster(wall, at - (along * besideJoint), intoRoom);
                Assert.AreEqual(isHeldBefore, HasPlaster(wall, at + (along * besideJoint), intoRoom), $"Joint {joint}");
                held += isHeldBefore ? 1 : 0;
            }

            Assert.That(held, Is.InRange(1, (cells / WallModules.LongestCells) - 2), "Both kinds of joint must be tried");
        }

        [Test]
        public void OpenRoofIsWhereTheRoofModelHasFallenIn()
        {
            const float step = 0.1f;
            const float half = step * 0.5f;
            GameObject roof = _shell.FitRoof(_root.transform, new Bounds(Vector3.zero, new Vector3(18f, 0.2f, 14f)));
            foreach (MeshFilter filter in roof.GetComponentsInChildren<MeshFilter>())
            {
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            Physics.SyncTransforms();
            var covered = new List<bool>();
            var open = new List<bool>();
            for (float east = half; east < 1f; east += step)
            {
                for (float north = half; north < 1f; north += step)
                {
                    var origin = new Vector3((east - 0.5f) * 18f, 20f, (north - 0.5f) * 14f);
                    (StartHouseShell.OpenRoof.Contains(east, north) ? open : covered).Add(Physics.Raycast(origin, Vector3.down, 19.5f));
                }
            }

            Assert.That(open.Count(isHit => isHit) / (float)open.Count, Is.LessThan(0.35f), "Roof over the open part");
            Assert.That(covered.Count(isHit => isHit) / (float)covered.Count, Is.GreaterThan(0.8f), "Roof over the rest");
        }

        [Test]
        public void StainsHangOnTheFacadeAndGoWhenTheWallIsCut()
        {
            var finish = new WallFinish(new RoomPaints(RoomDressingSettings.Bare), new WallWearSettings().WithStains(1f, 1f, 1f));
            GameObject wall = Wall(WallAxis.AlongX, 4);
            var floor = new FloorLayout(0, new GridRect(new GridPosition(0, 0), 4, 5), new[] { HallOf(new GridRect(new GridPosition(0, 0), 4, 5)) });
            var piece = new WallPiece(new WallLine(new GridPosition(0, 5), 4, WallAxis.AlongX), WallPieceKind.Solid).Exterior(Facing.North);
            var cutaway = new CutawayWall(wall, 0, Facing.North);
            _shell.DressWall(new WallStretch(wall, piece, floor).From(0f).CutBy(cutaway), finish);

            DecalProjector stain = wall.GetComponentInChildren<DecalProjector>();
            Assert.IsNotNull(stain);
            Assert.That(Vector3.Dot(stain.transform.forward, Vector3.back), Is.EqualTo(1f).Within(0.001f), "Looks at the wall from outside");
            Assert.That(stain.transform.position.z, Is.EqualTo(0.1f).Within(0.01f), "On the facade");
            cutaway.Cut(-1f);
            Assert.IsFalse(stain.gameObject.activeInHierarchy);
            cutaway.Restore();
            Assert.IsTrue(stain.gameObject.activeInHierarchy);
        }

        // A straight wall over the whole width of a house, dressed as shipped.
        private GameObject LongWall(WallAxis axis, int cells, bool isInner)
        {
            const int roomDepth = 5;
            bool isAlongX = axis == WallAxis.AlongX;
            GridRect Room(int across) => isAlongX
                ? new GridRect(new GridPosition(0, across), cells, roomDepth)
                : new GridRect(new GridPosition(across, 0), roomDepth, cells);
            var rooms = new List<LayoutRoom> { HallOf(Room(0)) };
            if (isInner)
            {
                rooms.Add(HallOf(Room(roomDepth)));
            }

            int depth = roomDepth * rooms.Count;
            var footprint = new GridRect(new GridPosition(0, 0), isAlongX ? cells : depth, isAlongX ? depth : cells);
            var start = isAlongX ? new GridPosition(0, roomDepth) : new GridPosition(roomDepth, 0);
            var piece = new WallPiece(new WallLine(start, cells, axis), WallPieceKind.Solid);
            piece = isInner ? piece : piece.Exterior(isAlongX ? Facing.North : Facing.East);
            GameObject wall = Wall(axis, cells);
            _shell.DressWall(new WallStretch(wall, piece, new FloorLayout(0, footprint, rooms).WithWalls(new[] { piece })).From(0f), WallFinish.Plain);
            AddSurfaces(wall);
            return wall;
        }

        private GameObject Wall(WallAxis axis, int cells)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.localScale = axis == WallAxis.AlongX
                ? new Vector3(cells * CellMetres, WallHeight, 0.2f)
                : new Vector3(0.2f, WallHeight, cells * CellMetres);
            return wall;
        }

        private static LayoutRoom HallOf(GridRect area)
        {
            return new LayoutRoom(area, new RoomKind("Hall", "Hall"));
        }

        // Plaster stands about 2 cm proud of the brick. Looks at the wall from inside the room, at half its height.
        private static bool HasPlaster(GameObject wall, Vector3 point, Vector3 intoRoom)
        {
            const float plasterMetres = 0.1f;
            const float toleranceMetres = 0.01f;
            bool isHit = Physics.Raycast(point + intoRoom, -intoRoom, out RaycastHit hit, 1f);
            Assert.IsTrue(isHit, $"No wall at {point}.");
            return Vector3.Dot(hit.point, intoRoom) > plasterMetres - toleranceMetres;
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
            
            // Whole plaster, so every wall has paint on it.
            var finish = new WallFinish(new RoomPaints(RoomDressingSettings.Bare), new WallWearSettings().WithPlaster(1f, 1f).WithHoles(0f, 0f, 0f));
            return (wall, _shell.DressWall(stretch, finish));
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
