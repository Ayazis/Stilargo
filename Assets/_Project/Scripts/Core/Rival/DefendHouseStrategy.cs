using System.Linq;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Mans the rival house most threatened by player units the rival knows of: the squad garrisons it and fires
    /// from its windows and roof. Wanted strongly while a house is threatened, not at all otherwise.
    /// </summary>
    public sealed class DefendHouseStrategy : IRivalStrategy
    {
        private RivalShelter _shelter;

        public string Name => "Defending its house";

        public float Score(RivalWorld world)
        {
            return FindThreatened(world) == null ? 0f : world.Settings.Scores.DefendHouse * RivalTimerPlay.DefenceFactor(world);
        }

        public void Enter(RivalWorld world)
        {
            _shelter = null;
            Tick(world, 0f);
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            ClaimedHouse house = FindThreatened(world);
            if (house == null)
            {
                return;
            }

            if (_shelter == null || _shelter.House != house)
            {
                _shelter = new RivalShelter(house);
            }

            foreach (IRivalUnit unit in world.Squad.Available)
            {
                _shelter.Take(world, unit);
            }
        }

        private static ClaimedHouse FindThreatened(RivalWorld world)
        {
            RivalIntel intel = world.Surroundings.Intel;
            float radius = world.Settings.Decisions.ThreatRadiusMetres;
            return world.Surroundings.Houses.OwnHouses.Houses
                .Where(house => house.IsAlive)
                .Select(house => (House: house, Threat: intel.CountNear(house.Position, radius)))
                .Where(entry => entry.Threat > 0)
                .OrderByDescending(entry => entry.Threat)
                .Select(entry => entry.House)
                .FirstOrDefault();
        }
    }
}
