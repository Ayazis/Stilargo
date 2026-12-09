using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// One team's search of one building, room by room in a fixed order. Each room has an effort: how many standard
    /// rooms its search is worth (a hall 1, a stairwell less). Progress is kept while nobody searches.
    /// </summary>
    public sealed class BuildingSearch
    {
        private readonly float[] _roomEfforts;
        private readonly float _totalEffort;
        private float _roomProgress;
        private float _searchedEffort;

        /// <summary>A building of <paramref name="roomCount"/> standard rooms.</summary>
        public BuildingSearch(int roomCount)
            : this(StandardRooms(roomCount))
        {
        }

        public BuildingSearch(IReadOnlyList<float> roomEfforts)
        {
            if (roomEfforts == null || roomEfforts.Count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomEfforts), "A building has at least one room.");
            }

            if (roomEfforts.Any(effort => !(effort > 0f) || float.IsInfinity(effort)))
            {
                throw new ArgumentOutOfRangeException(nameof(roomEfforts), "Every room's search effort must be positive and finite.");
            }

            _roomEfforts = roomEfforts.ToArray();
            _totalEffort = _roomEfforts.Sum();
        }

        public int RoomCount => _roomEfforts.Length;

        public int RoomsSearched { get; private set; }

        public bool IsComplete => RoomsSearched == RoomCount;

        public bool HasStarted => RoomsSearched > 0 || _roomProgress > 0f;

        /// <summary>How far the room after the searched ones is, 0 to 1; 0 once the building is searched.</summary>
        public float CurrentRoomFraction => IsComplete ? 0f : _roomProgress / _roomEfforts[RoomsSearched];

        /// <summary>Share of the whole building's search effort done, 0 to 1.</summary>
        public float Fraction => IsComplete ? 1f : (_searchedEffort + _roomProgress) / _totalEffort;

        /// <summary>Searches on by an amount of standard rooms; returns how many rooms were finished by it.</summary>
        public int Advance(float rooms)
        {
            if (!(rooms >= 0f) || float.IsInfinity(rooms))
            {
                throw new ArgumentOutOfRangeException(nameof(rooms), rooms, "Search progress must be zero or more and finite.");
            }

            int finished = 0;
            _roomProgress += rooms;
            while (!IsComplete && _roomProgress >= _roomEfforts[RoomsSearched])
            {
                float effort = _roomEfforts[RoomsSearched];
                _roomProgress -= effort;
                _searchedEffort += effort;
                RoomsSearched++;
                finished++;
            }

            if (IsComplete)
            {
                _roomProgress = 0f;
            }

            return finished;
        }

        private static float[] StandardRooms(int roomCount)
        {
            if (roomCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomCount), roomCount, "A building has at least one room.");
            }

            return Enumerable.Repeat(1f, roomCount).ToArray();
        }
    }
}
