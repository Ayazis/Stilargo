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
    /// <summary>What the one selected soldier can do in the room of a walkable house they are in.</summary>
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

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        public RoomSearch Room => _house.CurrentRoom(Selected);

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

        public bool CanAct => Room != null && Selected.Orders.IsIdle;

        public RoomRoute Up => CanAct ? _directions.Select(house => house.Up(Room)).FirstOrDefault(route => route != null) : null;

        public RoomRoute Down => CanAct ? _directions.Select(house => house.Down(Room)).FirstOrDefault(route => route != null) : null;

        public void Go(RoomRoute route)
        {
            if (route != null && CanAct)
            {
                Selected.Orders.MoveTo(route.Destination);
            }
        }

        public bool CanSee(SearchContainer item)
        {
            return Room != null && Room.Containers.Contains(item) && _visible(item.Centre);
        }

        public void Interact(SearchContainer item)
        {
            if (CanAct && CanSee(item))
            {
                _house.Interact(Selected, item);
            }
        }

        public Vector3 NoiseOrigin(SearchContainer item)
        {
            if (!item.InReach(Selected.Position))
            {
                return item.Approach;
            }

            return new Vector3(Selected.Position.X, item.Centre.Y, Selected.Position.Z);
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
                return "Take the bandages and the key";
            }

            string name = item.IsPack ? "Pack" : item.IsCupboard ? "Cupboard" : "Drawer";
            if (item.IsOpen)
            {
                if (item.IsEmpty)
                {
                    return "Searched";
                }

                return _house.IsBlockedByFullPack(Selected, item)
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

        /// <summary>False for a lock the selected soldier is too hurt to force.</summary>
        public bool CanOpen(SearchContainer item)
        {
            return !item.IsLocked || _house.CanForceLocks(Selected);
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
