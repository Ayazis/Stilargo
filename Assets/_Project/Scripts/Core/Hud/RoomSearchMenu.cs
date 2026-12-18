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
    public sealed class RoomSearchMenu
    {
        private readonly UnitSelection _selection;
        private readonly HouseSearch _house;
        private HouseDirections _directions;
        private Func<Vector3, bool> _visible = point => true;

        public RoomSearchMenu(UnitSelection selection, HouseSearch house)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _house = house ?? throw new ArgumentNullException(nameof(house));
        }

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        public RoomSearch Room => _house.CurrentRoom(Selected);

        public RoomSearchMenu WithDirections(WalkableInterior interior, Func<GridPosition, int, Vector3> point)
        {
            _directions = new HouseDirections(interior, point, _house);
            return this;
        }

        public RoomSearchMenu WithSight(Func<Vector3, bool> visible)
        {
            _visible = visible ?? throw new ArgumentNullException(nameof(visible));
            return this;
        }

        public bool CanAct => Room != null && Selected.Orders.IsIdle;

        public RoomRoute NextRoom => CanAct ? _directions?.NextRoom(Room) : null;

        public RoomRoute Up => CanAct ? _directions?.Up(Room) : null;

        public RoomRoute Down => CanAct ? _directions?.Down(Room) : null;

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

        public string ProgressText(RoomSearch room)
        {
            int onFloor = _house.SearchedOn(room.Floor);
            return $"{room.Floor.Name}  {onFloor}/{room.Floor.Rooms.Count}    ·    House  {_house.RoomsSearched}/{_house.RoomCount}";
        }

        public string StatusText(RoomSearch room)
        {
            if (room.LastOpened != null)
            {
                return Findings(room.LastOpened);
            }

            return room.Containers.Any(item => item.IsLocked && CanSee(item))
                ? "Try a drawer for the key or force the cupboard."
                : "Click to approach. Hover to preview noise.";
        }

        public string HoverText(SearchContainer item)
        {
            if (!item.InReach(Selected.Position))
            {
                return "Click to approach. You decide whether to open it once you arrive.";
            }

            return item.IsLocked
                ? "Click to force the lock. A key in this room opens it more quietly."
                : "Click to open. The ring shows maximum noise range. Walls muffle it.";
        }

        public string ButtonText(SearchContainer item)
        {
            string name = item.IsPack ? "Pack" : item.IsCupboard ? "Cupboard" : "Drawer";
            if (item.IsOpen)
            {
                return item.IsEmpty ? "Searched" : $"Take {LeftBehind(item.Supplies)}";
            }

            string action = item.IsLocked ? "Locked cupboard" : name;
            if (item.InReach(Selected.Position))
            {
                action = item.IsLocked ? "Force lock" : $"Open {name.ToLowerInvariant()}";
            }

            return $"{action}\nNoise · {item.NoiseMetres:0.#} m";
        }

        private static string Findings(SearchContainer item)
        {
            var finds = new List<string>();
            ContainerSupplies gear = item.Supplies;
            if (item.FoundKey && !gear.WasRevisited)
            {
                finds.Add("Key found — cupboard unlocked");
            }

            if (item.FoundRifle && !gear.WasRevisited)
            {
                finds.Add("Rifle equipped");
            }

            if (item.MoneyFound > 0 && !gear.WasRevisited)
            {
                finds.Add($"+${item.MoneyFound}");
            }

            if (gear.TookKnife)
            {
                finds.Add("Knife");
            }

            if (gear.TookPistol)
            {
                finds.Add("Pistol");
            }

            if (gear.TookRounds > 0)
            {
                finds.Add($"+{gear.TookRounds} rounds");
            }

            if (gear.TookPocket.HasValue)
            {
                finds.Add(gear.TookPocket.Value.ToString());
            }

            if (gear.HasRemaining)
            {
                finds.Add($"Left behind · {LeftBehind(gear)}");
            }

            return finds.Count == 0 ? "Empty" : string.Join("   ·   ", finds);
        }

        private static string LeftBehind(ContainerSupplies gear)
        {
            if (gear.Rounds > 0)
            {
                return $"{gear.Rounds} rounds";
            }

            return gear.Pocket?.ToString() ?? (gear.Pistol ? "pistol" : "knife");
        }
    }
}
