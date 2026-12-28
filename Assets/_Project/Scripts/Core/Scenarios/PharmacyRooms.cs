using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The pharmacy's ground floor by room number, counting from 1 in the order the game numbers rooms: what can be
    /// searched in a room and which inside doors lead to it.
    /// </summary>
    public sealed class PharmacyRooms
    {
        private const string StoreroomName = "Storeroom";

        private readonly InteriorLayout _layout;
        private readonly IReadOnlyList<RoomSearch> _rooms;
        private readonly HouseDoors _doors;

        public PharmacyRooms(InteriorLayout layout, IReadOnlyList<RoomSearch> rooms, HouseDoors doors)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _rooms = rooms ?? throw new ArgumentNullException(nameof(rooms));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
        }

        public int Count => _rooms.Count;

        public RoomSearch Room(int number)
        {
            RequireRoom(number);
            return _rooms[number - 1];
        }

        /// <summary>The only inside door of a dead-end room, such as the storeroom.</summary>
        public Door DoorInto(int roomNumber)
        {
            RequireRoom(roomNumber);
            IReadOnlyList<Door> doors = _doors.InsideDoorsOf(_layout, roomNumber);
            return doors.Count == 1
                ? doors[0]
                : throw new InvalidOperationException($"Room {roomNumber} of the pharmacy has {doors.Count} inside doors, not one; choose a dead end or change building in Pharmacy.json.");
        }

        /// <summary>The inside door between two rooms, or null when they don't adjoin or have none.</summary>
        public Door DoorBetween(int firstRoomNumber, int secondRoomNumber)
        {
            RequireRoom(firstRoomNumber);
            RequireRoom(secondRoomNumber);
            return _doors.InsideDoorsOf(_layout, firstRoomNumber).Intersect(_doors.InsideDoorsOf(_layout, secondRoomNumber)).FirstOrDefault();
        }

        /// <summary>Locks the storeroom, with the medicine in plain sight in it, and hides its key in another room.</summary>
        public void LockAway(HouseSearch search, StoreroomSettings storeroom)
        {
            RoomSearch room = Room(storeroom.RoomNumber);
            Door door = DoorInto(storeroom.RoomNumber);
            door.Name = StoreroomName;
            search.WithMedicineOn(room, LowestIn(room)).WithDoorKeyIn(LowestIn(Room(storeroom.KeyRoomNumber)), door);
        }

        // A drawer when there is one: it opens with less noise than a cupboard.
        private static SearchContainer LowestIn(RoomSearch room)
        {
            return room.Containers.OrderBy(item => item.IsCupboard).First();
        }

        private void RequireRoom(int number)
        {
            if (number < 1 || number > _rooms.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, $"The pharmacy has rooms 1 to {_rooms.Count}.");
            }
        }
    }
}
