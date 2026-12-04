using System;

namespace Stilargo.Core.Capture
{
    /// <summary>One team's search of one building, room by room. Progress is kept while nobody searches.</summary>
    public sealed class BuildingSearch
    {
        private float _roomProgress;

        public BuildingSearch(int roomCount)
        {
            if (roomCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomCount), roomCount, "A building has at least one room.");
            }

            RoomCount = roomCount;
        }

        public int RoomCount { get; }

        public int RoomsSearched { get; private set; }

        public bool IsComplete => RoomsSearched == RoomCount;

        public bool HasStarted => RoomsSearched > 0 || _roomProgress > 0f;

        /// <summary>How far the room after the searched ones is, 0 to 1; 0 once the building is searched.</summary>
        public float CurrentRoomFraction => _roomProgress;

        /// <summary>Share of the whole building searched, 0 to 1.</summary>
        public float Fraction => IsComplete ? 1f : (RoomsSearched + _roomProgress) / RoomCount;

        /// <summary>Searches on by a share of a room; returns how many rooms were finished by it.</summary>
        public int Advance(float rooms)
        {
            if (!(rooms >= 0f) || float.IsInfinity(rooms))
            {
                throw new ArgumentOutOfRangeException(nameof(rooms), rooms, "Search progress must be zero or more and finite.");
            }

            int finished = 0;
            _roomProgress += rooms;
            while (_roomProgress >= 1f && !IsComplete)
            {
                _roomProgress -= 1f;
                RoomsSearched++;
                finished++;
            }

            if (IsComplete)
            {
                _roomProgress = 0f;
            }

            return finished;
        }
    }
}
