using System;
using System.Collections.Generic;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Everything soldiers can peek past. A door is two places: shut one peeks past it, open round its frame.</summary>
    public sealed class PeekPlaces
    {
        private readonly List<IPeekPlace> _all = new List<IPeekPlace>();
        private readonly Dictionary<Door, (IPeekPlace Shut, IPeekPlace Open)> _byDoor = new Dictionary<Door, (IPeekPlace, IPeekPlace)>();

        public IReadOnlyList<IPeekPlace> All => _all;

        public void Add(IPeekPlace place)
        {
            _all.Add(place ?? throw new ArgumentNullException(nameof(place)));
        }

        public void AddDoor(Door door, float widthMetres)
        {
            var places = (new ShutDoorPeek(door), new DoorwayPeek(door, widthMetres));
            _byDoor.Add(door, places);
            Add(places.Item1);
            Add(places.Item2);
        }

        /// <summary>How a door can be peeked past as it stands now.</summary>
        public IPeekPlace At(Door door)
        {
            return door.IsShut ? _byDoor[door].Shut : _byDoor[door].Open;
        }
    }
}
