using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>Takes the nearest fallen or abandoned house the rival has seen, so it profits from the houses it razes.</summary>
    public sealed class ConfiscateChoice : IRivalHouseChoice
    {
        public bool TryChoose(RivalWorld world, out GarrisonBuilding building)
        {
            RivalHouses houses = world.Surroundings.Houses;
            RivalIntel intel = world.Surroundings.Intel;
            ClaimedHouse house = houses.Ledger
                .Where(candidate => houses.IsConfiscatable(candidate) && intel.HasSeen(candidate))
                .OrderBy(candidate => GroundDistance.Between(world.Home, candidate.Position))
                .FirstOrDefault();
            building = house == null ? null : house.Building;
            return building != null;
        }

        public float Desire(RivalWorld world, GarrisonBuilding building)
        {
            return world.Settings.Scores.Confiscate * RivalTimerPlay.AttackFactor(world);
        }
    }
}
