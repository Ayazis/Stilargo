using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.City;
using Unity.AI.Navigation;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Builds a walkable house from its layout. The underlying boxes keep their colliders for clicks and navigation.
    /// </summary>
    public sealed class StartHouseBuilder
    {
        private const float Half = 0.5f;
        private const float FurnitureInsetMetres = 0.05f;
        private const float HoleGuardHeightMetres = 1f;

        // Anything narrower could fall between the cells of the NavMesh (0.17 m).
        private const float LeastHoleGuardMetres = 0.2f;

        private readonly StartHouseLook _look;
        private readonly StartHouseMaterials _materials;
        private InteriorLayout _layout;
        private StartHouseFrame _frame;
        private Transform _root;
        private FloorHolePlan _holes;
        private IReadOnlyList<DressingPiece> _props = Array.Empty<DressingPiece>();
        private StartHouseParts _parts;
        private FurnitureModels _furniture = new FurnitureModels();
        private DoorModels _doors = new DoorModels();
        private StartHouseShell _shell = new StartHouseShell();
        private WallFinish _finish = WallFinish.Plain;

        public StartHouseBuilder(StartHouseLook look, StartHouseMaterials materials)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _materials = materials ?? throw new ArgumentNullException(nameof(materials));
        }

        /// <summary>Stands these models where there is one for a piece's size.</summary>
        public StartHouseBuilder WithFurniture(FurnitureModels furniture)
        {
            _furniture = furniture ?? throw new ArgumentNullException(nameof(furniture));
            return this;
        }

        /// <summary>Hangs these door models where there is one for a doorway.</summary>
        public StartHouseBuilder WithDoors(DoorModels doors)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            return this;
        }

        public StartHouseBuilder WithShell(StartHouseShell shell)
        {
            _shell = shell ?? throw new ArgumentNullException(nameof(shell));
            return this;
        }

        /// <summary>Paints and ages the walls like this.</summary>
        public StartHouseBuilder WithFinish(WallFinish finish)
        {
            _finish = finish ?? throw new ArgumentNullException(nameof(finish));
            return this;
        }

        /// <summary>Keeps the floor whole under what will stand in the rooms.</summary>
        public StartHouseBuilder WithProps(IReadOnlyList<DressingPiece> props)
        {
            _props = props ?? throw new ArgumentNullException(nameof(props));
            return this;
        }

        private float WallHeight => _frame.StoreyHeightMetres - _look.FloorThicknessMetres;

        /// <summary>Builds the house as children of <paramref name="root"/>, which should sit at the world origin.</summary>
        public StartHouseParts Build(InteriorLayout layout, StartHouseFrame frame, Transform root)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
            _root = root != null ? root : throw new ArgumentNullException(nameof(root));
            _holes = new FloorHolePlan(layout, _props, (_finish.Wear.FloorHoleShare, frame.CellMetres));
            _parts = new StartHouseParts(layout.Floors.Count, _root);
            for (int level = 0; level <= layout.Floors.Count; level++)
            {
                BuildSlab(level);
            }

            foreach (FloorLayout floor in layout.Floors)
            {
                BuildWalls(floor);
                BuildStairs(floor);
                BuildFurniture(floor);
            }

            LayWallFoot();
            return _parts;
        }

        private void BuildSlab(int level)
        {
            bool isRoof = level == _layout.Floors.Count;
            GridRect footprint = _layout.Ground.Footprint;
            StairFlight hole = isRoof ? null : _layout.Floors[level].StairsDown;
            List<GridRect> pieces = hole == null ? new List<GridRect> { footprint } : SlabParts.Around(footprint, hole.Area);
            float top = _frame.LevelHeight(level);
            foreach (GridRect piece in pieces)
            {
                Vector3 centre = _frame.AreaCentre(piece, level);
                centre.y = top - (_look.FloorThicknessMetres * Half);
                var size = new Vector3(piece.Width * _frame.CellMetres, _look.FloorThicknessMetres, piece.Height * _frame.CellMetres);
                Material floor = _furniture.Floor != null ? _furniture.Floor : _materials.Floor;
                var slab = new Bounds(centre, size);
                GameObject surface = Box(slab, isRoof ? _materials.Roof : floor);
                _parts.Add(level, surface);
                if (!isRoof)
                {
                    AddHoles(level, _shell.DressFloor(surface, (level, piece), _holes));
                    continue;
                }

                GameObject roof = _shell.FitRoof(_root, slab);
                if (roof != null)
                {
                    StartHouseShell.KeepForNavigation(surface);
                    _parts.Add(level, roof);
                }
            }
        }

        // On the ground floor the earth is right under the boards: people walk over the holes there.
        private void AddHoles(int level, IReadOnlyList<FloorArea> holes)
        {
            if (level == 0)
            {
                return;
            }

            foreach (FloorArea hole in holes)
            {
                _parts.Holes.AddTo(level, hole);

                // The NavMesh keeps a whole body away from the guard, so it is smaller than the hole.
                FloorArea guard = hole.ShrunkBy(_finish.Wear.FloorHoleOverhangMetres / _frame.CellMetres, LeastHoleGuardMetres / _frame.CellMetres);
                float width = (guard.East - guard.West) * _frame.CellMetres;
                float depth = (guard.North - guard.South) * _frame.CellMetres;
                Vector3 middle = _frame.Corner(new GridPosition(0, 0), level) + new Vector3(hole.MiddleEast * _frame.CellMetres, 0f, hole.MiddleNorth * _frame.CellMetres);
                Vector3 foot = middle - (Vector3.up * (HoleGuardHeightMetres * Half));
                new PropFactory(_root).Obstacle(foot, new Vector3(width, HoleGuardHeightMetres, depth));
            }
        }

        private void BuildWalls(FloorLayout floor)
        {
            bool hasBalcony = false;
            var wear = new WallWearPlan(_finish.Wear, StartHouseShell.OpenRoof);
            foreach (WallPiece piece in floor.Walls)
            {
                if (_shell.HasWalls)
                {
                    _parts.Holes.AddTo(piece, WallHoleShape.In(floor, piece, (wear, _frame.CellMetres)));
                }

                if (piece.Kind == WallPieceKind.Door)
                {
                    BuildDoor(piece, floor.Index);
                }
                else if (piece.Kind == WallPieceKind.Window && piece.IsExterior)
                {
                    GameObject window = BuildWindow(piece, floor.Index);
                    if (window != null && floor.Index > 0 && !hasBalcony)
                    {
                        _shell.AddBalcony(window.transform);
                        hasBalcony = true;
                    }
                }

                foreach ((float bottom, float top) in Spans(piece.Kind, floor.Index))
                {
                    GameObject box = Box(WallBounds(piece, floor.Index, (bottom, top)), _materials.Wall);
                    WallStretch stretch = new WallStretch(box, piece, floor).From(bottom);
                    if (!piece.IsExterior)
                    {
                        _shell.DressWall(stretch, _finish);
                        _parts.Add(floor.Index, box);
                        continue;
                    }

                    var cutaway = new CutawayWall(box, floor.Index, piece.Outward);
                    foreach (GameObject band in _shell.DressWall(stretch.CutBy(cutaway), _finish))
                    {
                        _parts.AddOuterWall(new CutawayBand(band, floor.Index + 1, piece.Outward));
                    }

                    _parts.AddOuterWall(cutaway);
                }
            }
        }

        // Soil and weeds against the outside of the walls, on every side up to the front door, and round the corners.
        private void LayWallFoot()
        {
            float width = _layout.WidthCells * _frame.CellMetres;
            float depth = _layout.DepthCells * _frame.CellMetres;
            float reach = _look.WallThicknessMetres * Half;
            Vector3 southWest = _frame.Origin + new Vector3(-reach, 0f, -reach);
            Vector3 southEast = _frame.Origin + new Vector3(width + reach, 0f, -reach);
            Vector3 northWest = _frame.Origin + new Vector3(-reach, 0f, depth + reach);
            Vector3 northEast = _frame.Origin + new Vector3(width + reach, 0f, depth + reach);
            WallLine door = _layout.Entrance.Line;
            Vector3 doorWest = new Vector3(_frame.Corner(door.Start, 0).x, southWest.y, southWest.z);
            Vector3 doorEast = new Vector3(_frame.Corner(door.End, 0).x, southWest.y, southWest.z);
            var sides = new[]
            {
                (From: southWest, To: doorWest, Outward: Facing.South),
                (From: doorEast, To: southEast, Outward: Facing.South),
                (From: southEast, To: northEast, Outward: Facing.East),
                (From: northWest, To: northEast, Outward: Facing.North),
                (From: southWest, To: northWest, Outward: Facing.West),
            };
            foreach ((Vector3 from, Vector3 to, Facing outward) in sides)
            {
                foreach (GameObject strip in _shell.LayWallFoot(_root, (from, to), outward))
                {
                    _parts.Add(0, strip);
                }
            }

            var corners = new[] { (southEast, Facing.South), (northEast, Facing.East), (northWest, Facing.North), (southWest, Facing.West) };
            foreach ((Vector3 corner, Facing outward) in corners)
            {
                GameObject fill = _shell.LayWallFootCorner(_root, corner, outward);
                if (fill != null)
                {
                    _parts.Add(0, fill);
                }
            }
        }

        private GameObject BuildWindow(WallPiece piece, int floor)
        {
            Bounds opening = WallBounds(piece, floor, (_look.WindowSillMetres, _look.WindowTopMetres(floor)));
            GameObject window = _shell.FitWindow(_root, opening, (piece.Outward, floor));
            if (window != null)
            {
                _parts.AddWindow(piece, window);
                _parts.AddOuterWall(new CutawayWindow(window, floor, piece.Outward, opening.max.y));
            }

            return window;
        }

        // An outside door belongs to the cutaway like the wall around it, so it is cut down with it.
        private void BuildDoor(WallPiece doorway, int floor)
        {
            DoorView door = new DoorLeafBuilder(_look, _materials, _frame).WithModels(_doors).Build(doorway, floor, _root);
            _parts.Add(floor, door.gameObject);
            _parts.AddDoor(doorway, door);
            if (doorway.IsExterior)
            {
                _parts.AddOuterWall(new CutawayDoor(door.Visual, floor, doorway.Outward, _look.DoorTopMetres));
            }
        }

        // Heights above the floor that a piece fills with wall: all of it, above a doorway, or under and over a window.
        private IEnumerable<(float Bottom, float Top)> Spans(WallPieceKind kind, int floor)
        {
            switch (kind)
            {
                case WallPieceKind.Door:
                    yield return (_look.DoorTopMetres, WallHeight);
                    break;
                case WallPieceKind.Window:
                    yield return (0f, _look.WindowSillMetres);
                    yield return (_look.WindowTopMetres(floor), WallHeight);
                    break;
                default:
                    yield return (0f, WallHeight);
                    break;
            }
        }

        // Outer walls running east–west reach half a wall past the house corners, so the corners are closed.
        private Bounds WallBounds(WallPiece piece, int floor, (float Bottom, float Top) span)
        {
            WallLine line = piece.Line;
            Vector3 start = _frame.Corner(line.Start, floor);
            Vector3 end = _frame.Corner(line.End, floor);
            float thickness = _look.WallThicknessMetres;
            float length = Vector3.Distance(start, end) + CornerOverlap(piece, line.Start) + CornerOverlap(piece, line.End);
            Vector3 centre = ((start + end) * Half) + (Vector3.right * ((CornerOverlap(piece, line.End) - CornerOverlap(piece, line.Start)) * Half));
            centre.y = _frame.LevelHeight(floor) + ((span.Bottom + span.Top) * Half);
            float height = span.Top - span.Bottom;
            Vector3 size = line.Axis == WallAxis.AlongX ? new Vector3(length, height, thickness) : new Vector3(thickness, height, length);
            return new Bounds(centre, size);
        }

        private float CornerOverlap(WallPiece piece, GridPosition corner)
        {
            bool isHouseCorner = (corner.X == 0 || corner.X == _layout.WidthCells) && (corner.Y == 0 || corner.Y == _layout.DepthCells);
            return piece.IsExterior && piece.Line.Axis == WallAxis.AlongX && isHouseCorner ? _look.WallThicknessMetres * Half : 0f;
        }

        // Solid steps, one per cell of the flight, so nobody walks under the stairs.
        private void BuildStairs(FloorLayout floor)
        {
            StairFlight flight = floor.StairsUp;
            if (flight == null)
            {
                return;
            }

            int steps = flight.Area.Width;
            float floorHeight = _frame.LevelHeight(floor.Index);
            Material wood = _furniture.Floor != null ? _furniture.Floor : _materials.Stairs;
            Vector3 flightSize = new Vector3(steps * _frame.CellMetres, _frame.StoreyHeightMetres, flight.Area.Height * _frame.CellMetres);
            Vector3 flightCentre = _frame.AreaCentre(flight.Area, floor.Index) + Vector3.up * (flightSize.y * Half);
            GameObject stairs = _shell.FitStairs(_root, new Bounds(flightCentre, flightSize));
            if (stairs != null)
            {
                _parts.Add(floor.Index, stairs);
            }

            for (int step = 0; step < steps; step++)
            {
                var tread = new GridRect(new GridPosition(flight.Area.Min.X + step, flight.Area.Min.Y), 1, flight.Area.Height);
                float rise = _frame.StoreyHeightMetres * (step + 1) / steps;
                Vector3 centre = _frame.AreaCentre(tread, floor.Index);
                centre.y = floorHeight + (rise * Half);
                var size = new Vector3(_frame.CellMetres, rise, tread.Height * _frame.CellMetres);
                GameObject stepBox = Box(new Bounds(centre, size), wood);
                if (stairs != null)
                {
                    StartHouseShell.KeepForNavigation(stepBox);
                }

                _parts.Add(floor.Index, stepBox);
            }
        }

        private void BuildFurniture(FloorLayout floor)
        {
            foreach (FurniturePiece piece in floor.Furniture)
            {
                bool isTall = piece.Height == FurnitureHeight.Tall;
                float height = isTall ? _look.TallFurnitureMetres : _look.LowFurnitureMetres;
                Vector3 centre = _frame.AreaCentre(piece.Area, floor.Index);
                centre.y += height * Half;
                float inset = FurnitureInsetMetres + FurnitureInsetMetres;
                var size = new Vector3((piece.Area.Width * _frame.CellMetres) - inset, height, (piece.Area.Height * _frame.CellMetres) - inset);
                GameObject box = Box(new Bounds(centre, size), isTall ? _materials.TallFurniture : _materials.LowFurniture);
                _parts.Add(floor.Index, box);
                StandModel(floor, piece, box);
            }
        }

        // The box stays as the solid footprint for clicks and the NavMesh bake; the model is only looked at.
        private void StandModel(FloorLayout floor, FurniturePiece piece, GameObject box)
        {
            GameObject prefab = _furniture.Find(piece.Height, Math.Max(piece.Area.Width, piece.Area.Height));
            if (prefab == null)
            {
                return;
            }

            box.GetComponent<Renderer>().forceRenderingOff = true;
            GameObject model = UnityEngine.Object.Instantiate(prefab, _root);
            model.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var rig = model.GetComponent<FurnitureRig>();
            LayoutRoom room = floor.Rooms.First(candidate => candidate.Area.Contains(piece.Area.Min));
            Facing facing = FurnitureFacing.Of(piece.Area, room.Area, FurnitureAccess.Approach(floor, room, piece.Area));
            float yaw = Vector3.SignedAngle(rig.LocalFront, StartHouseFrame.DirectionOf(facing), Vector3.up);
            Vector3 position = _frame.AreaCentre(piece.Area, floor.Index) + AwayFromWalls(piece.Area, room.Area);
            model.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _parts.Add(floor.Index, model);
            _parts.AddFurniture(piece, rig);
        }

        // Walls stand on the cell line, so half their thickness reaches into the room.
        private Vector3 AwayFromWalls(GridRect area, GridRect room)
        {
            float reach = _look.WallThicknessMetres * Half;
            var shift = Vector3.zero;
            shift.x += area.Min.X == room.Min.X ? reach : 0f;
            shift.x -= area.XMax == room.XMax ? reach : 0f;
            shift.z += area.Min.Y == room.Min.Y ? reach : 0f;
            shift.z -= area.YMax == room.YMax ? reach : 0f;
            return shift;
        }

        private GameObject Box(Bounds bounds, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = material.name;
            box.transform.SetParent(_root, false);
            box.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
            box.transform.localScale = bounds.size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }
    }
}