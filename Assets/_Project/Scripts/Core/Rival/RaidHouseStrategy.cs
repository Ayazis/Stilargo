using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Marches the squad into cover around the nearest player house the rival has seen, where its units shoot it.
    /// Wanted as much as the squad expects to win the fight there; worthless once no known player house stands.
    /// </summary>
    public sealed class RaidHouseStrategy : IRivalStrategy
    {
        private ClaimedHouse _target;
        private RivalApproach _approach;

        public string Name => "Raiding your house";

        public float Score(RivalWorld world)
        {
            ClaimedHouse target = FindTarget(world);
            if (target == null)
            {
                return 0f;
            }

            return world.Settings.Scores.Raid * RivalTimerPlay.AttackFactor(world) * RivalOdds.ConfidenceAt(world, target.Position);
        }

        public void Enter(RivalWorld world)
        {
            Aim(FindTarget(world));
            foreach (IRivalUnit unit in world.Squad.Available)
            {
                Advance(world, unit);
            }
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            if (!world.Surroundings.Houses.IsRaidable(_target))
            {
                Aim(FindTarget(world));
            }

            foreach (IRivalUnit unit in world.Squad.Available)
            {
                if (unit.Orders.IsIdle)
                {
                    Advance(world, unit);
                }
            }
        }

        private void Aim(ClaimedHouse target)
        {
            _target = target;
            _approach = target == null ? null : new RivalApproach(target.Position);
        }

        private void Advance(RivalWorld world, IRivalUnit unit)
        {
            if (_approach != null)
            {
                _approach.Send(world, unit);
            }
        }

        private static ClaimedHouse FindTarget(RivalWorld world)
        {
            RivalHouses houses = world.Surroundings.Houses;
            return world.Surroundings.Intel.KnownHousesOf(houses.PlayerHouses.Team)
                .OrderBy(house => GroundDistance.Between(world.Home, house.Position))
                .FirstOrDefault();
        }
    }
}
