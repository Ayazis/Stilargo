using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using Unity.AI.Navigation;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Builds the start house from its layout. The underlying boxes keep their colliders for clicks and navigation.
    /// </summary>
    public sealed class StartHouseBuilder
    {
        private const float Half = 0.5f;
        private const float FurnitureInsetMetres = 0.05f;

        private readonly StartHouseLook _look;
        private readonly StartHouseMaterials _materials;
        private InteriorLayout _layout;
        private StartHouseFrame _frame;
        private Transform _root;
        private StartHouseParts _parts;
        private FurnitureModels _furniture = new FurnitureModels();
        private DoorModels _doors = new DoorModels();
        private StartHouseShell _shell = new StartHouseShell();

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

        private float WallHeight => _frame.StoreyHeightMetres - _look.FloorThicknessMetres;

        /// <summary>Builds the house as children of <paramref name="root"/>, which should sit at the world origin.</summary>
        public StartHouseParts Build(InteriorLayout layout, StartHouseFrame frame, Transform root)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
            _root = root != null ? root : throw new ArgumentNullException(nameof(root));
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
                    _shell.DressFloor(surface);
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

        private void BuildWalls(FloorLayout floor)
        {
            bool hasBalcony = false;
            foreach (WallPiece piece in floor.Walls)
            {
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
                    if (piece.IsExterior)
                    {
                        var cutaway = new CutawayWall(box, floor.Index, piece.Outward);
                        _shell.DressWall(box, piece.Outward, (floor.Index, bottom, cutaway));
                        _parts.AddOuterWall(cutaway);
                        continue;
                    }

                    Facing facing = piece.Line.Axis == WallAxis.AlongX ? Facing.North : Facing.East;
                    _shell.DressWall(box, facing, (floor.Index, bottom, null));
                    _parts.Add(floor.Index, box);
                }
            }
        }

        private GameObject BuildWindow(WallPiece piece, int floor)
        {
            Bounds opening = WallBounds(piece, floor, (_look.WindowSillMetres, _look.WindowTopMetres(floor)));
            GameObject window = _shell.FitWindow(_root, opening, (piece.Outward, floor));
            if (window != null)
            {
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