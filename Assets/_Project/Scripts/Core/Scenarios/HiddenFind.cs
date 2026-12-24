using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Scenarios
{
    /// <summary>Something a scenario hides in one room besides the usual stock: a note to read, something for the pack or rounds.</summary>
    public sealed class HiddenFind
    {
        private HiddenFind(bool isInPharmacy, int floor, int roomNumber)
        {
            IsInPharmacy = isInPharmacy;
            Floor = floor >= 0 ? floor : throw new ArgumentOutOfRangeException(nameof(floor), floor, "Floors count from 0.");
            RoomNumber = roomNumber >= 1 ? roomNumber : throw new ArgumentOutOfRangeException(nameof(roomNumber), roomNumber, "Room numbers count from 1.");
        }

        /// <summary>In the pharmacy, else in the start house.</summary>
        public bool IsInPharmacy { get; }

        public int Floor { get; }

        public int RoomNumber { get; }

        /// <summary>What a note says; null for anything else.</summary>
        public string Note { get; private set; }

        public PackItem? Item { get; private set; }

        public int Rounds { get; private set; }

        public static HiddenFind OfNote(bool isInPharmacy, int floor, int roomNumber, string text)
        {
            return new HiddenFind(isInPharmacy, floor, roomNumber)
            {
                Note = string.IsNullOrWhiteSpace(text) ? throw new ArgumentException("A note needs a text.", nameof(text)) : text
            };
        }

        public static HiddenFind OfItem(bool isInPharmacy, int floor, int roomNumber, PackItem item)
        {
            return new HiddenFind(isInPharmacy, floor, roomNumber) { Item = item };
        }

        public static HiddenFind OfRounds(bool isInPharmacy, int floor, int roomNumber, int count)
        {
            return new HiddenFind(isInPharmacy, floor, roomNumber)
            {
                Rounds = count > 0 ? count : throw new ArgumentOutOfRangeException(nameof(count), count, "Must be positive.")
            };
        }
    }
}
