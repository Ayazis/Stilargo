using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// One line per floor listing its rooms in search order: searched, the one being searched (with its progress) and
    /// the ones still to do. Rooms are searched one after another, so the first <see cref="BuildingSearch.RoomsSearched"/>
    /// are done. Until step 5 brings real interiors, rooms are spread evenly over the storeys.
    /// </summary>
    public static class RoomSearchLines
    {
        public const string Searched = "done";
        public const string NotSearched = "-";
        private const string FloorFormat = "Floor {0}: {1}";
        private const string RoomSeparator = " · ";
        private const string PercentFormat = "0%";

        public static IReadOnlyList<string> Describe(BuildingSearch search, int floors)
        {
            if (search == null)
            {
                throw new ArgumentNullException(nameof(search));
            }

            if (floors < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(floors), floors, "A building has at least one floor.");
            }

            int roomsPerFloor = (int)Math.Ceiling(search.RoomCount / (double)floors);
            var lines = new List<string>();
            for (int firstRoom = 0; firstRoom < search.RoomCount; firstRoom += roomsPerFloor)
            {
                int lastRoom = Math.Min(firstRoom + roomsPerFloor, search.RoomCount);
                lines.Add(string.Format(CultureInfo.InvariantCulture, FloorFormat, lines.Count + 1, Rooms(search, firstRoom, lastRoom)));
            }

            return lines;
        }

        private static string Rooms(BuildingSearch search, int firstRoom, int lastRoom)
        {
            var text = new StringBuilder();
            for (int room = firstRoom; room < lastRoom; room++)
            {
                if (room > firstRoom)
                {
                    text.Append(RoomSeparator);
                }

                text.Append(RoomText(search, room));
            }

            return text.ToString();
        }

        private static string RoomText(BuildingSearch search, int room)
        {
            if (room < search.RoomsSearched)
            {
                return Searched;
            }

            bool isBeingSearched = room == search.RoomsSearched && search.CurrentRoomFraction > 0f;
            return isBeingSearched ? search.CurrentRoomFraction.ToString(PercentFormat, CultureInfo.InvariantCulture) : NotSearched;
        }
    }
}
