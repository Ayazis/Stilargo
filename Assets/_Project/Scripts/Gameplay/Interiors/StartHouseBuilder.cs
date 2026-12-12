using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Builds the grey-box start house from its layout out of plain boxes: a slab per level (with the stair hole), the
    /// walls with their doorways and windows, solid stepped stairs and the furniture. Boxes keep their colliders, so
    /// clicks land on floors and the city's NavMesh bake sees walls, steps and furniture as solid.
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

        public StartHouseBuilder(StartHouseLook look, StartHouseMaterials materials)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _materials = materials ?? throw new ArgumentNullException(nameof(materials));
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
                _parts.Add(level, Box(new Bounds(centre, size), isRoof ? _materials.Roof : _materials.Floor));
            }
        }

        private void BuildWalls(FloorLayout floor)
        {
            foreach (WallPiece piece in floor.Walls)
            {
                foreach ((float bottom, float top) in Spans(piece.Kind))
                {
                    GameObject box = Box(WallBounds(piece, floor.Index, (bottom, top)), _materials.Wall);
                    if (piece.IsExterior)
                    {
                        _parts.AddOuterWall(new CutawayWall(box, floor.Index, piece.Outward));
                        continue;
                    }

                    _parts.Add(floor.Index, box);
                }
            }
        }

        // Heights above the floor that a piece fills with wall: all of it, above a doorway, or under and over a window.
        private IEnumerable<(float Bottom, float Top)> Spans(WallPieceKind kind)
        {
            switch (kind)
            {
                case WallPieceKind.Door:
                    yield return (_look.DoorTopMetres, WallHeight);
                    break;
                case WallPieceKind.Window:
                    yield return (0f, _look.WindowSillMetres);
                    yield return (_look.WindowTopMetres, WallHeight);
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
            for (int step = 0; step < steps; step++)
            {
                var tread = new GridRect(new GridPosition(flight.Area.Min.X + step, flight.Area.Min.Y), 1, flight.Area.Height);
                float rise = _frame.StoreyHeightMetres * (step + 1) / steps;
                Vector3 centre = _frame.AreaCentre(tread, floor.Index);
                centre.y = floorHeight + (rise * Half);
                var size = new Vector3(_frame.CellMetres, rise, tread.Height * _frame.CellMetres);
                _parts.Add(floor.Index, Box(new Bounds(centre, size), _materials.Stairs));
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
                _parts.Add(floor.Index, Box(new Bounds(centre, size), isTall ? _materials.TallFurniture : _materials.LowFurniture));
            }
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
