using System;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Marches the squad to a building's door and claims it for the rival as soon as one unit gets there. Its choice
    /// decides which building (a fallen house, an empty one near home) and how much it is wanted; the odds of the
    /// fight at the door scale that down. Picks the next building once one is taken.
    /// </summary>
    public sealed class TakeHouseStrategy : IRivalStrategy
    {
        private readonly IRivalHouseChoice _choice;
        private GarrisonBuilding _target;

        public TakeHouseStrategy(string name, IRivalHouseChoice choice)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A strategy needs a name.", nameof(name));
            }

            Name = name;
            _choice = choice ?? throw new ArgumentNullException(nameof(choice));
        }

        public string Name { get; }

        public float Score(RivalWorld world)
        {
            if (!_choice.TryChoose(world, out GarrisonBuilding building))
            {
                return 0f;
            }

            return _choice.Desire(world, building) * RivalOdds.ConfidenceAt(world, building.Entrance);
        }

        public void Enter(RivalWorld world)
        {
            Choose(world);
            SendAll(world);
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            RivalHouses houses = world.Surroundings.Houses;
            if (_target == null || !houses.CanClaim(_target))
            {
                Choose(world);
                SendAll(world);
                return;
            }

            if (IsAnyUnitAtDoor(world))
            {
                houses.TryClaim(_target);
                Choose(world);
                SendAll(world);
                return;
            }

            foreach (IRivalUnit unit in world.Squad.Available)
            {
                if (unit.Orders.IsIdle)
                {
                    SendToDoor(world, unit);
                }
            }
        }

        private void Choose(RivalWorld world)
        {
            _target = _choice.TryChoose(world, out GarrisonBuilding building) ? building : null;
        }

        private void SendAll(RivalWorld world)
        {
            if (_target == null)
            {
                return;
            }

            foreach (IRivalUnit unit in world.Squad.Available)
            {
                SendToDoor(world, unit);
            }
        }

        // Units walk to the door itself rather than to cover, since the claim needs someone standing there.
        private void SendToDoor(RivalWorld world, IRivalUnit unit)
        {
            RivalSquad.SendUnlessNear(unit, _target.Entrance, world.Settings.ArrivalToleranceMetres);
        }

        private bool IsAnyUnitAtDoor(RivalWorld world)
        {
            return world.Squad.Available.Any(unit =>
                GroundDistance.Between(unit.Position, _target.Entrance) <= world.Settings.ArrivalToleranceMetres);
        }
    }
}
