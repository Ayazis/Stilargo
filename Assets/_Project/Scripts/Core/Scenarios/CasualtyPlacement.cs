using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// Where in a room someone lies flat: a straight stretch of open floor as long as a body, clear of walls and
    /// furniture so nothing hides them, and as far from the room's middle as that allows, out of a sentry's way.
    /// </summary>
    public sealed class CasualtyPlacement
    {
        private const float BodyMetres = 2f;

        private static readonly GridPosition[] Directions =
        {
            new GridPosition(0, -1),
            new GridPosition(0, 1),
            new GridPosition(-1, 0),
            new GridPosition(1, 0),
        };

        private readonly IReadOnlyList<GridPosition> _nearestMiddleFirst;
        private readonly HashSet<GridPosition> _free;
        private readonly IReadOnlyList<GridRect> _passages;
        private readonly int _bodyCells;

        /// <param name="freeCells">The room's free cells, nearest its middle first.</param>
        /// <param name="passages">Doorways and stairs, where nobody should lie.</param>
        /// <param name="cellMetres">How wide a cell is.</param>
        public CasualtyPlacement(IEnumerable<GridPosition> freeCells, IReadOnlyList<GridRect> passages, float cellMetres)
        {
            _nearestMiddleFirst = (freeCells ?? throw new ArgumentNullException(nameof(freeCells))).ToList();
            _passages = passages ?? throw new ArgumentNullException(nameof(passages));
            if (!(cellMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cellMetres), cellMetres, "Must be positive.");
            }

            _free = new HashSet<GridPosition>(_nearestMiddleFirst);
            _bodyCells = (int)Math.Ceiling(BodyMetres / cellMetres);
        }

        /// <summary>A place in a dressed room, clear of its solid props as well as its furniture.</summary>
        public static CasualtyPlacement In(FloorLayout floor, LayoutRoom room, IReadOnlyList<DressingPiece> props, StartHouseSettings house)
        {
            List<GridRect> solids = props.Where(piece => piece.Floor == floor.Index && piece.Prop.IsSolid).Select(piece => piece.Area).ToList();
            IEnumerable<GridPosition> open = floor.FreeCells(room).Where(cell => !solids.Any(solid => solid.Contains(cell)));
            return new CasualtyPlacement(open, RoomKeepClear.Passages(floor, house.PassageCells), house.CellMetres);
        }

        /// <summary>The cells under the feet and the head.</summary>
        public (GridPosition Feet, GridPosition Head) Find()
        {
            foreach (GridPosition feet in _nearestMiddleFirst.Reverse())
            {
                foreach (GridPosition direction in Directions)
                {
                    List<GridPosition> body = BodyFrom(feet, direction);
                    if (body.All(IsOpen))
                    {
                        return (feet, body[body.Count - 1]);
                    }
                }
            }

            throw new InvalidOperationException("The room has no open stretch of floor long enough for someone to lie on.");
        }

        private List<GridPosition> BodyFrom(GridPosition feet, GridPosition direction)
        {
            return Enumerable.Range(0, _bodyCells)
                .Select(step => new GridPosition(feet.X + (direction.X * step), feet.Y + (direction.Y * step)))
                .ToList();
        }

        // A free cell all round keeps arms and shoulders out of walls and furniture.
        private bool IsOpen(GridPosition cell)
        {
            var around = new GridRect(new GridPosition(cell.X - 1, cell.Y - 1), 3, 3);
            return around.Cells().All(_free.Contains) && !_passages.Any(passage => passage.Contains(cell));
        }
    }
}
