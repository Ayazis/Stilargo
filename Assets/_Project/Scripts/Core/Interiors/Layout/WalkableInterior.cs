using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Keeps each walkable room paired with its building record, even when several share a name.</summary>
    public sealed class WalkableInterior
    {
        private readonly Dictionary<InteriorFloor, FloorLayout> _floors = new Dictionary<InteriorFloor, FloorLayout>();
        private readonly Dictionary<InteriorRoom, GridPosition> _targets = new Dictionary<InteriorRoom, GridPosition>();
        private readonly InteriorLayout _layout;

        public WalkableInterior(InteriorLayout layout, FloorNames names)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            Building = new BuildingInterior(layout.Floors.Select(floor => Map(floor, names)).ToList());
            foreach (FloorLayout floor in layout.Floors)
            {
                InteriorFloor mapped = Building.Floors[floor.Index];
                _floors.Add(mapped, floor);
                for (int index = 0; index < mapped.Rooms.Count; index++)
                {
                    _targets.Add(mapped.Rooms[index], floor.FreeCells(floor.Rooms[index]).First());
                }
            }
        }

        public BuildingInterior Building { get; }

        public InteriorRoom StartingRoom => RoomAt(0, _layout.StartCells()[0]);

        /// <summary>Whether the floor is one of this house.</summary>
        public bool Has(InteriorFloor floor)
        {
            return _floors.ContainsKey(floor);
        }

        public FloorLayout LayoutOf(InteriorFloor floor)
        {
            return _floors[floor];
        }

        public GridPosition TargetOf(InteriorRoom room)
        {
            return _targets[room];
        }

        /// <summary>No room is occupied while on the stairs or outside the house.</summary>
        public InteriorRoom RoomAt(int level, GridPosition cell)
        {
            if (level < 0 || level >= _layout.Floors.Count)
            {
                return null;
            }

            FloorLayout floor = _layout.Floors[level];
            if (floor.IsBlocked(cell))
            {
                return null;
            }

            for (int index = 0; index < floor.Rooms.Count; index++)
            {
                if (floor.Rooms[index].Area.Contains(cell))
                {
                    return Building.Floors[level].Rooms[index];
                }
            }

            return null;
        }

        private static InteriorFloor Map(FloorLayout floor, FloorNames names)
        {
            FloorKind kind = floor.Index == 0 ? FloorKind.Ground : FloorKind.Upper;
            var rooms = floor.Rooms.Select(room => new InteriorRoom(room.Kind)).ToList();
            return new InteriorFloor(names.LabelFor(kind, floor.Index), rooms, Array.Empty<GarrisonSlot>());
        }
    }
}
