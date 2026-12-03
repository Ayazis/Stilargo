using System;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Territory;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// What a building is worth to the commanding side: a base of 1, plus how much of its block it would complete,
    /// whether it links to the side's territory, whether it is a block corner or a landmark; minus the walk from the
    /// side's nearest house and the known enemies and mutants near its door.
    /// </summary>
    public static class BuildingValuation
    {
        private const float BaseValue = 1f;

        public static float ValueOf(RivalWorld world, GarrisonBuilding building)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            RivalTerritorySettings settings = world.Settings.Territory;
            float value = BaseValue + BlockAndLinkValue(world, building) + LandmarkValue(settings, building);
            value -= DistanceFromTerritory(world, building.Entrance) * settings.DistancePenaltyPerMetre;
            value -= KnownDanger(world, building.Entrance) * settings.DangerPenaltyPerEnemy;
            return value;
        }

        /// <summary>Metres from the side's nearest standing house, or from its home while it has none.</summary>
        public static float DistanceFromTerritory(RivalWorld world, Vector3 point)
        {
            ClaimedHouse[] owned = world.Surroundings.Houses.OwnHouses.Houses.Where(house => house.IsAlive).ToArray();
            if (owned.Length == 0)
            {
                return GroundDistance.Between(world.Home, point);
            }

            return owned.Min(house => GroundDistance.Between(house.Position, point));
        }

        private static float KnownDanger(RivalWorld world, Vector3 point)
        {
            float radius = world.Settings.Decisions.ThreatRadiusMetres;
            RivalIntel intel = world.Surroundings.Intel;
            return intel.CountNear(point, radius) + intel.CountMutantsNear(point, radius);
        }

        private static float BlockAndLinkValue(RivalWorld world, GarrisonBuilding building)
        {
            RivalTerritory territory = world.Surroundings.Territory;
            if (territory == null)
            {
                return 0f;
            }

            RivalTerritorySettings settings = world.Settings.Territory;
            Team team = world.Surroundings.Houses.OwnHouses.Team;
            TerritoryBlocks blocks = territory.Map.Blocks;
            int block = blocks.BlockOf(building);
            int ownedInBlock = OwnedIn(territory.Map, block, team);
            float completion = (ownedInBlock + 1f) / blocks.BuildingsIn(block).Count;
            bool isLinked = ownedInBlock > 0 || blocks.NeighboursOf(block).Any(neighbour => OwnedIn(territory.Map, neighbour, team) > 0);

            float value = settings.BlockValue * completion;
            value += isLinked ? settings.ConnectionValue : 0f;
            value += blocks.IsOnCorner(building) ? settings.CornerValue : 0f;
            return value;
        }

        private static int OwnedIn(TerritoryMap map, int block, Team team)
        {
            return map.Blocks.BuildingsIn(block).Count(candidate => map.OwnerOf(candidate) == team);
        }

        private static float LandmarkValue(RivalTerritorySettings settings, GarrisonBuilding building)
        {
            PlotUse use = building.Plot.Use;
            bool isLandmark = use == PlotUse.Church || use == PlotUse.School || use == PlotUse.Tavern;
            return isLandmark ? settings.LandmarkValue : 0f;
        }
    }
}
