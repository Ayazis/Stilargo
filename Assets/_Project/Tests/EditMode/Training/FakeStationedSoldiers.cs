using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Garrison;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Training;

namespace Stilargo.Tests.EditMode.Training
{
    /// <summary>Soldiers placed by hand in buildings.</summary>
    public sealed class FakeStationedSoldiers : IStationedSoldiers
    {
        private readonly Dictionary<GarrisonBuilding, List<Soldier>> _byBuilding = new Dictionary<GarrisonBuilding, List<Soldier>>();

        public void Station(Soldier soldier, GarrisonBuilding building)
        {
            if (!_byBuilding.TryGetValue(building, out List<Soldier> soldiers))
            {
                soldiers = new List<Soldier>();
                _byBuilding.Add(building, soldiers);
            }

            soldiers.Add(soldier);
        }

        public IEnumerable<Soldier> In(GarrisonBuilding building)
        {
            return _byBuilding.TryGetValue(building, out List<Soldier> soldiers) ? soldiers : Enumerable.Empty<Soldier>();
        }
    }
}
