using Stilargo.Core.Capture;
using Stilargo.Core.Garrison;

namespace Stilargo.Tests.EditMode.Capture
{
    /// <summary>Every building has the same number of rooms.</summary>
    public sealed class FakeInteriors : IBuildingInteriors
    {
        private readonly int _rooms;

        public FakeInteriors(int rooms)
        {
            _rooms = rooms;
        }

        public int RoomCountOf(GarrisonBuilding building)
        {
            return _rooms;
        }
    }
}
