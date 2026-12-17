using System;
using System.Numerics;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>The selected character can search the room they are in, in any order.</summary>
    public sealed class RoomSearchMenu
    {
        private readonly UnitSelection _selection;
        private readonly HouseSearch _house;
        private HouseDirections _directions;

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

        private bool CanAct => Room != null && !Room.IsSearching && Selected.Orders.IsIdle;

        public bool CanSearch => CanAct && !Room.IsComplete;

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

        public void Search()
        {
            _house.Begin(Selected);
        }

        public string ProgressText(RoomSearch room)
        {
            int onFloor = _house.SearchedOn(room.Floor);
            return $"{room.Floor.Name}  {onFloor}/{room.Floor.Rooms.Count}    ·    House  {_house.RoomsSearched}/{_house.RoomCount}";
        }

        public string StatusText(RoomSearch room)
        {
            if (room.IsComplete)
            {
                return Findings(room);
            }

            if (room.IsSearching)
            {
                return $"Searching  {Math.Floor(room.Fraction * 100f)}%    ·    Move to pause";
            }

            if (!Selected.Orders.IsIdle)
            {
                return "Stop in a room to search it.";
            }

            if (_house.HasStartingStash(room))
            {
                return _house.IsArmed(Selected) ? "Search the starting stash for supplies."
                    : "Search this room to equip a rifle and collect cash.";
            }

            return _house.IsArmed(Selected) ? "Look for cash." : "Look for cash and a rifle.";
        }

        public string ButtonText(RoomSearch room)
        {
            string action = room.Fraction > 0f ? "Resume search" : "Search room";
            return $"{action}    ·    {room.SecondsLeft:0.#} s";
        }

        private static string Findings(RoomSearch room)
        {
            if (room.FoundRifle)
            {
                return room.MoneyFound > 0 ? $"Rifle equipped    ·    +${room.MoneyFound}" : "Rifle equipped";
            }

            return room.MoneyFound > 0 ? $"Searched    ·    +${room.MoneyFound}" : "Searched    ·    Nothing found";
        }
    }
}
