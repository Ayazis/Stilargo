using System.Linq;
using System.Numerics;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Looks for the player while the rival knows none of the player's houses: the squad walks toward the map edge
    /// the player came from and back past the hill, until its fog of war shows a player house. It knows no more of
    /// the map than the player does, so it has to go and look.
    /// </summary>
    public sealed class ScoutStrategy : IRivalStrategy
    {
        private int _waypoint;

        public string Name => "Scouting";

        public float Score(RivalWorld world)
        {
            RivalHouses houses = world.Surroundings.Houses;
            bool knowsPlayerHouse = world.Surroundings.Intel.KnownHousesOf(houses.PlayerHouses.Team).Any();
            return knowsPlayerHouse ? 0f : world.Settings.Scores.Scout;
        }

        public void Enter(RivalWorld world)
        {
            _waypoint = 0;
            SendAll(world);
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            if (!world.Squad.Available.All(unit => unit.Orders.IsIdle))
            {
                return;
            }

            // Everyone has arrived, so the squad walks on to the next waypoint.
            _waypoint++;
            SendAll(world);
        }

        private void SendAll(RivalWorld world)
        {
            Vector3 destination = Waypoint(world);
            foreach (IRivalUnit unit in world.Squad.Available)
            {
                RivalSquad.SendUnlessNear(unit, destination, world.Settings.ArrivalToleranceMetres);
            }
        }

        private Vector3 Waypoint(RivalWorld world)
        {
            RivalMap map = world.Surroundings.Map;
            bool isHillInPlay = map.Hill.Settings.IsEnabled;
            return _waypoint % 2 == 0 || !isHillInPlay ? map.PlayerEntry : map.Hill.Zone.Center;
        }
    }
}
