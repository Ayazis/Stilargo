using System;
using Stilargo.Core.Interiors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Capture
{
    /// <summary>One room in a walkable house. Stopping keeps the work already done in that room.</summary>
    public sealed class RoomSearch
    {
        private readonly float _seconds;
        private float _elapsed;

        internal RoomSearch(InteriorFloor floor, int index, float secondsPerRoom)
        {
            Floor = floor;
            Room = floor.Rooms[index];
            Number = index + 1;
            _seconds = secondsPerRoom * Room.Kind.SearchTimeMultiplier;
        }

        public int Number { get; }

        public InteriorRoom Room { get; }

        public InteriorFloor Floor { get; }

        public float SecondsLeft => _seconds - _elapsed;

        public float Fraction => _elapsed / _seconds;

        public bool IsComplete => _elapsed >= _seconds;

        public bool IsSearching => Searcher != null;

        public int MoneyFound { get; internal set; }

        public bool FoundRifle { get; internal set; }

        internal ISelectable Searcher { get; set; }

        internal void Advance(float seconds)
        {
            _elapsed = Math.Min(_seconds, _elapsed + seconds);
        }
    }
}
