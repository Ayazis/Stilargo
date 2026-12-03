using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Picks the most valuable free building within reach of the rival's territory (see <see cref="BuildingValuation"/>).
    /// There is no cap on how many it owns: territory wins the match. A better building is wanted more.
    /// </summary>
    public sealed class ClaimFreeBuildingChoice : IRivalHouseChoice
    {
        private const float MaxValueFactor = 1.5f;

        public bool TryChoose(RivalWorld world, out GarrisonBuilding building)
        {
            RivalHouses houses = world.Surroundings.Houses;
            float reach = world.Settings.Economy.ClaimRadiusMetres;
            building = houses.Buildings
                .Where(candidate => IsFree(houses, candidate))
                .Where(candidate => BuildingValuation.DistanceFromTerritory(world, candidate.Entrance) <= reach)
                .OrderByDescending(candidate => BuildingValuation.ValueOf(world, candidate))
                .FirstOrDefault();
            return building != null;
        }

        public float Desire(RivalWorld world, GarrisonBuilding building)
        {
            float value = BuildingValuation.ValueOf(world, building);
            return world.Settings.Scores.ClaimHouse * RivalOdds.Clamp01(value / MaxValueFactor) * MaxValueFactor;
        }

        // Never claimed, or standing and abandoned; enemy ruins are the confiscate strategy's business.
        private static bool IsFree(RivalHouses houses, GarrisonBuilding building)
        {
            if (!houses.CanTake(building))
            {
                return false;
            }

            return !houses.OwnHouses.Ledger.TryGetHouse(building, out ClaimedHouse house) || (house.IsAlive && house.IsUnoccupied);
        }
    }
}
