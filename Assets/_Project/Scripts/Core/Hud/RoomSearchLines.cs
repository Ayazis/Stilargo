using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Stilargo.Core.Capture;
using Stilargo.Core.Interiors;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// One line per floor with rooms, listing them in search order by name with their state: searched, being searched
    /// (with its progress) or still to do. Rooms are searched one after another, so the first
    /// <see cref="BuildingSearch.RoomsSearched"/> are done. The roof has no rooms and gets no line.
    /// </summary>
    public sealed class RoomSearchLines
    {
        private const string PercentFormat = "0%";

        private readonly RoomSearchText _text;

        public RoomSearchLines(RoomSearchText text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public IReadOnlyList<string> Describe(BuildingSearch search, BuildingInterior interior)
        {
            if (search == null)
            {
                throw new ArgumentNullException(nameof(search));
            }

            if (interior == null)
            {
                throw new ArgumentNullException(nameof(interior));
            }

            if (search.RoomCount != interior.RoomCount)
            {
                throw new ArgumentException($"The search has {search.RoomCount} rooms but the interior {interior.RoomCount}.", nameof(search));
            }

            var lines = new List<string>();
            int firstRoom = 0;
            foreach (InteriorFloor floor in interior.Floors)
            {
                if (floor.Rooms.Count == 0)
                {
                    continue;
                }

                lines.Add(string.Format(CultureInfo.InvariantCulture, _text.FloorLineFormat, floor.Name, Rooms(search, floor, firstRoom)));
                firstRoom += floor.Rooms.Count;
            }

            return lines;
        }

        private string Rooms(BuildingSearch search, InteriorFloor floor, int firstRoom)
        {
            var text = new StringBuilder();
            for (int index = 0; index < floor.Rooms.Count; index++)
            {
                if (index > 0)
                {
                    text.Append(_text.RoomSeparator);
                }

                string state = StateOf(search, firstRoom + index);
                text.AppendFormat(CultureInfo.InvariantCulture, _text.RoomFormat, floor.Rooms[index].Kind.DisplayName, state);
            }

            return text.ToString();
        }

        private string StateOf(BuildingSearch search, int room)
        {
            if (room < search.RoomsSearched)
            {
                return _text.Searched;
            }

            bool isBeingSearched = room == search.RoomsSearched && search.CurrentRoomFraction > 0f;
            return isBeingSearched ? search.CurrentRoomFraction.ToString(PercentFormat, CultureInfo.InvariantCulture) : _text.NotSearched;
        }
    }
}
