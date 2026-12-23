using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>
    /// Decides where the boards of the start house have rotted through: in clusters round the wet spots, no two holes of one
    /// shape near each other, and only where nothing stands or lies and no wall runs, so nothing hangs over a hole. On the
    /// ground floor people walk over them; upstairs they go round, so there a hole never cuts off part of a room, nor lies
    /// where people have to stand.
    /// </summary>
    public sealed class FloorHolePlan
    {
        private const float WallMarginCells = 0.3f;
        private const int PassageCells = 1;
        private const int UpperPassageCells = 3;

        // Two holes of one shape are at least this far apart.
        private const float SameShapeCells = 10f;

        private readonly float _share;
        private readonly List<FloorLayout> _floors;
        private readonly List<FloorRot> _rot;
        private readonly List<FloorWalk> _walks;
        private readonly List<List<GridRect>> _taken;
        private readonly List<(int Floor, FloorArea Model, FloorHoleShape Shape)> _dug = new List<(int, FloorArea, FloorHoleShape)>();

        /// <param name="layout">The house.</param>
        /// <param name="props">What stands in its rooms.</param>
        /// <param name="wear">The share of the floor models that get a hole where the boards are wettest (0–1), and the size of a layout cell.</param>
        public FloorHolePlan(InteriorLayout layout, IReadOnlyList<DressingPiece> props, (float Share, float CellMetres) wear)
        {
            if (layout == null || props == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : nameof(props));
            }

            _share = wear.Share;
            _floors = layout.Floors.ToList();
            _rot = _floors.Select(floor => new FloorRot(floor)).ToList();
            _walks = _floors.Select(floor => floor.Index == 0 ? null : WalkOn(layout, floor, (props, wear.CellMetres))).ToList();
            _taken = _floors.Select(floor => TakenOn(layout, floor, props)).ToList();
        }

        /// <summary>
        /// Digs the hole of the floor model that covers <paramref name="model"/>, or returns null where the floor stays
        /// whole. Remembers it, so the next models get other shapes.
        /// </summary>
        public FloorHoleShape Dig(int floor, FloorArea model)
        {
            FloorRot rot = _rot[floor];
            int place = PlaceScatter.Number(PlaceScatter.Number(rot.House, (int)Math.Round(model.MiddleEast * 2f)), (int)Math.Round(model.MiddleNorth * 2f));
            if (PlaceScatter.Share(place, 0) >= _share * rot.At(model))
            {
                return null;
            }

            FloorHoleShape shape = FloorHoleShape.All
                .OrderBy(candidate => PlaceScatter.Number(place, candidate.Index + 1))
                .FirstOrDefault(candidate => IsFree(floor, candidate.In(model)) && !IsNearItsLike(floor, model, candidate) && LeavesAWayRound(floor, candidate.In(model)));
            if (shape != null)
            {
                _dug.Add((floor, model, shape));
            }

            return shape;
        }

        private bool IsNearItsLike(int floor, FloorArea model, FloorHoleShape shape)
        {
            return _dug.Any(hole => hole.Floor == floor && hole.Shape == shape
                && Math.Pow(hole.Model.MiddleEast - model.MiddleEast, 2) + Math.Pow(hole.Model.MiddleNorth - model.MiddleNorth, 2) < SameShapeCells * SameShapeCells);
        }

        /// <summary>Where people can walk on a storey, round everything that stands on it.</summary>
        public static FloorWalk WalkOn(InteriorLayout layout, FloorLayout floor, (IReadOnlyList<DressingPiece> Props, float CellMetres) room)
        {
            List<FloorArea> obstacles = room.Props.Where(piece => piece.Floor == floor.Index && piece.Prop.IsSolid)
                .Select(piece => FootprintOf(piece, room.CellMetres)).ToList();
            List<(float, float)> spots = RoomKeepClear.StandingSpots(layout, floor).Concat(RoomKeepClear.Passages(floor, UpperPassageCells))
                .Select(area => (area.Min.X + (area.Width * 0.5f), area.Min.Y + (area.Height * 0.5f))).ToList();
            return new FloorWalk(floor, (obstacles, spots), room.CellMetres);
        }

        private static FloorArea FootprintOf(DressingPiece piece, float cellMetres)
        {
            bool isAlongX = piece.Front == Facing.North || piece.Front == Facing.South;
            float east = (isAlongX ? piece.Prop.WidthMetres : piece.Prop.DepthMetres) * 0.5f;
            float north = (isAlongX ? piece.Prop.DepthMetres : piece.Prop.WidthMetres) * 0.5f;
            return new FloorArea(
                ((piece.EastMetres - east) / cellMetres, (piece.NorthMetres - north) / cellMetres),
                ((piece.EastMetres + east) / cellMetres, (piece.NorthMetres + north) / cellMetres));
        }

        private bool LeavesAWayRound(int floor, FloorArea hole)
        {
            return _walks[floor] == null
                || _walks[floor].StaysWholeWith(_dug.Where(other => other.Floor == floor).Select(other => other.Shape.In(other.Model)).Append(hole).ToList());
        }

        private bool IsFree(int floor, FloorArea hole)
        {
            return !_floors[floor].Walls.Any(wall => hole.IsCrossedBy(wall.Line, WallMarginCells)) && !_taken[floor].Any(hole.Overlaps);
        }

        private static List<GridRect> TakenOn(InteriorLayout layout, FloorLayout floor, IReadOnlyList<DressingPiece> props)
        {
            IEnumerable<GridRect> stairs = new[] { floor.StairsUp, floor.StairsDown }.Where(flight => flight != null).Select(flight => flight.Area);
            bool isUpper = floor.Index > 0;
            return RoomKeepClear.Passages(floor, isUpper ? UpperPassageCells : PassageCells)
                .Concat(isUpper ? RoomKeepClear.StandingSpots(layout, floor) : RoomKeepClear.LooseFinds(floor))
                .Concat(floor.Furniture.Select(piece => piece.Area))
                .Concat(stairs)
                .Concat(props.Where(piece => piece.Floor == floor.Index && !piece.Prop.IsStain).Select(piece => piece.Area))
                .ToList();
        }
    }
}
