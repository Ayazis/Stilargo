using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors;

namespace Stilargo.Core.Capture
{
    /// <summary>One cash roll and one possible rifle per room, regardless of furniture density.</summary>
    public sealed class RoomSearch
    {
        private SearchContainer _rifle;
        private SearchContainer _key;
        private SearchContainer _cash;
        private int _amount;
        private readonly List<SearchContainer> _containers;

        internal RoomSearch(InteriorFloor floor, int index, IReadOnlyList<SearchContainer> containers)
        {
            Floor = floor;
            Room = floor.Rooms[index];
            Number = index + 1;
            _containers = containers.ToList();
        }

        public int Number { get; }
        public InteriorRoom Room { get; }
        public InteriorFloor Floor { get; }
        public IReadOnlyList<SearchContainer> Containers => _containers;
        public SearchContainer LastOpened { get; private set; }
        internal SearchContainer Drawer => _cash;
        internal SearchContainer GunCache => _rifle;

        internal void Revisit(SearchContainer item)
        {
            LastOpened = item;
        }
        public int OpenedCount => Containers.Count(item => item.IsOpen);
        public bool IsComplete => OpenedCount == Containers.Count;

        internal void Add(SearchContainer container)
        {
            _containers.Add(container);
        }

        internal void PlaceCash(int amount)
        {
            _amount = amount;
            _cash = Containers.FirstOrDefault(item => !item.IsCupboard) ?? Containers[0];
        }

        internal void PlaceRifle()
        {
            _rifle = Containers.FirstOrDefault(item => item.IsCupboard) ?? Containers.Last();
            _key = Containers.FirstOrDefault(item => !item.IsCupboard);
            _rifle.IsLocked = _rifle.IsCupboard && _key != null;
        }

        internal void Open(SearchContainer item)
        {
            LastOpened = item;
            item.IsOpen = true;
            item.IsLocked = false;
            item.MoneyFound = item == _cash ? _amount : 0;
            if (item == _key && _rifle.IsLocked)
            {
                item.FoundKey = true;
                _rifle.IsLocked = false;
                _rifle.IsUnlockedByKey = true;
            }
        }

        internal bool HoldsRifle(SearchContainer item)
        {
            return item == _rifle;
        }
    }
}
