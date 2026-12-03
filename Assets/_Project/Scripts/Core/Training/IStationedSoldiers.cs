using System.Collections.Generic;
using Stilargo.Core.Garrison;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Training
{
    /// <summary>The soldiers currently holding a garrison slot in a building.</summary>
    public interface IStationedSoldiers
    {
        IEnumerable<Soldier> In(GarrisonBuilding building);
    }
}
