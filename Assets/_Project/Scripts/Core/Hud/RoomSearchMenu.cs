using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the selected soldiers can do in the rooms of a walkable house they are in: one searches, all take the stairs.</summary>
    public sealed class RoomSearchMenu
    {
        private readonly UnitSelection _selection;
        private readonly HouseSearch _house;
        private readonly List<HouseDirections> _directions = new List<HouseDirections>();
        private Func<Vector3, bool> _visible = point => true;

        public RoomSearchMenu(UnitSelection selection, HouseSearch house)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _house = house ?? throw new ArgumentNullException(nameof(house));
        }

        /// <summary>The room of the first selected soldier who is in one.</summary>
        public RoomSearch Room => Rooms.FirstOrDefault();

        private IEnumerable<RoomSearch> Rooms => _selection.Selected.Select(_house.CurrentRoom).Where(room => room != null);

        // Rooms with a soldier who isn't on the way elsewhere.
        private IEnumerable<RoomSearch> RoomsAtRest => _selection.Selected
            .Where(unit => unit.Orders.IsIdle).Select(_house.CurrentRoom).Where(room => room != null);

        /// <summary>Adds the stairs of one house; call once per house.</summary>
        public RoomSearchMenu WithDirections(WalkableInterior interior, Func<GridPosition, int, Vector3> point)
        {
            _directions.Add(new HouseDirections(interior, point));
            return this;
        }

        public RoomSearchMenu WithSight(Func<Vector3, bool> visible)
        {
            _visible = visible ?? throw new ArgumentNullException(nameof(visible));
            return this;
        }

        public RoomRoute Up => RoomsAtRest.SelectMany(room => _directions.Select(house => house.Up(room))).FirstOrDefault(route => route != null);

        public RoomRoute Down => RoomsAtRest.SelectMany(room => _directions.Select(house => house.Down(room))).FirstOrDefault(route => route != null);

        /// <summary>The whole squad takes the stairs, also who waits in the next room.</summary>
        public void Go(RoomRoute route)
        {
            if (route == null)
            {
                return;
            }

            foreach (ISelectable unit in _selection.Selected)
            {
                unit.Orders.MoveTo(route.Destination);
            }
        }

        public bool CanSee(SearchContainer item)
        {
            return Rooms.Any(room => room.Containers.Contains(item)) && _visible(item.Centre);
        }

        /// <summary>True while someone in the item's room isn't on the way elsewhere.</summary>
        public bool CanSearch(SearchContainer item)
        {
            ISelectable searcher = SearcherOf(item);
            return searcher != null && searcher.Orders.IsIdle;
        }

        public void Interact(SearchContainer item)
        {
            if (CanSearch(item) && CanSee(item))
            {
                _house.Interact(SearcherOf(item), item);
            }
        }

        public Vector3 NoiseOrigin(SearchContainer item)
        {
            ISelectable searcher = SearcherOf(item);
            if (searcher == null || !item.InReach(searcher.Position))
            {
                return item.Approach;
            }

            return new Vector3(searcher.Position.X, item.Centre.Y, searcher.Position.Z);
        }

        /// <summary>Extra advice about a container; empty when there is none.</summary>
        public string DetailText(SearchContainer item)
        {
            if (!item.IsLocked)
            {
                return string.Empty;
            }

            string key = item.IsKeyElsewhere ? "Its key is in another room." : "A key in this room opens it more quietly.";
            return CanOpen(item) ? key : $"{key} You are too hurt to force it.";
        }

        public string ButtonText(SearchContainer item)
        {
            if (item.IsWoodPile && !item.IsOpen)
            {
                return "Take planks";
            }

            if (item.IsInPlainSight && !item.IsOpen)
            {
                return item.Supplies.Medicine ? "Take the medicine" : "Take the bandages and the key";
            }

            string name = item.IsPack ? "Pack" : item.IsCupboard ? "Cupboard" : "Drawer";
            if (item.IsOpen)
            {
                if (item.IsEmpty)
                {
                    return "Searched";
                }

                return _house.IsBlockedByFullPack(SearcherOf(item), item)
                    ? $"Pack full\n{LeftBehind(item.Supplies)} left here"
                    : $"Take {LeftBehind(item.Supplies)}";
            }

            if (!CanOpen(item))
            {
                return "Locked";
            }

            string action = item.IsLocked ? "Force lock" : $"Open {name.ToLowerInvariant()}";
            return $"{action}\nNoise · {item.NoiseMetres:0.#} m";
        }

        /// <summary>False for a lock the selected soldiers there are too hurt to force.</summary>
        public bool CanOpen(SearchContainer item)
        {
            return !item.IsLocked || SearcherOf(item) is ISelectable searcher && CanOpen(searcher, item);
        }

        private bool CanOpen(ISelectable unit, SearchContainer item)
        {
            return !item.IsLocked || _house.CanForceLocks(unit);
        }

        // Someone in the item's room; rather one who is free, strong enough and has space for what is in it.
        private ISelectable SearcherOf(SearchContainer item)
        {
            return _selection.Selected
                .Where(unit => _house.CurrentRoom(unit)?.Containers.Contains(item) == true)
                .OrderByDescending(unit => unit.Orders.IsIdle)
                .ThenByDescending(unit => CanOpen(unit, item) && !_house.IsBlockedByFullPack(unit, item))
                .ThenBy(unit => Vector3.DistanceSquared(unit.Position, item.Centre))
                .FirstOrDefault();
        }

        private static string LeftBehind(ContainerSupplies gear)
        {
            if (gear.Rounds > 0)
            {
                return $"{gear.Rounds} rounds";
            }

            if (gear.Planks > 0)
            {
                return $"{gear.Planks} planks";
            }

            if (gear.Note != null)
            {
                return "note";
            }

            return gear.Pocket?.ToString() ?? (gear.Pistol ? "pistol" : "knife");
        }
    }
}
