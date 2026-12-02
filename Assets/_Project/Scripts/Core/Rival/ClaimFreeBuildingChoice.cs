using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Takes the empty building nearest the rival's home until it owns its target number of houses, and more while
    /// it has money above the comfort level to fortify them, the way the player settles: houses earn money, hold fortifications and give the squad a place to fall back to.
    /// </summary>
    public sealed class ClaimFreeBuildingChoice : IRivalHouseChoice
    {
        public bool TryChoose(RivalWorld world, out GarrisonBuilding building)
        {
            building = null;
            RivalEconomySettings economy = world.Settings.Economy;
            int owned = world.Surroundings.Houses.OwnHouses.Houses.Count;
            bool isWealthy = world.Surroundings.Scavenging.DropOff.Wallet.Balance >= economy.ComfortMoney;
            if (owned >= economy.MaxHouseCount || (owned >= economy.TargetHouseCount && !isWealthy))
            {
                return false;
            }

            return world.Surroundings.Houses.TryFindFreeBuildingNear(world.Home, economy.ClaimRadiusMetres, out building);
        }

        public float Desire(RivalWorld world, GarrisonBuilding building)
        {
            return world.Settings.Scores.ClaimHouse;
        }
    }
}
