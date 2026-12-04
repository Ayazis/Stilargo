using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Sends a search party (<c>economy.searchPartySize</c>, nearest soldiers first) into a building to search it,
    /// and claims it for the rival once the search allows the claim (searched fully, a unit inside, no enemy inside).
    /// Its choice decides which building (a fallen house, an empty one near home) and how much it is wanted; the odds
    /// of the fight at the door scale that down. Picks the next building once one is taken.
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
            SendSearchParty(world);
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            RivalHouses houses = world.Surroundings.Houses;
            if (_target == null || !houses.CanTake(_target))
            {
                Choose(world);
                SendSearchParty(world);
                return;
            }

            if (houses.TryClaim(_target))
            {
                Choose(world);
                SendSearchParty(world);
                return;
            }

            SendSearchParty(world);
        }

        private void Choose(RivalWorld world)
        {
            _target = _choice.TryChoose(world, out GarrisonBuilding building) ? building : null;
        }

        // Units go inside rather than to the door, since only garrisoned units search. Only a search party goes, the
        // nearest ones first; the rest stay free so the squad is not tied up in one building.
        private void SendSearchParty(RivalWorld world)
        {
            if (_target == null)
            {
                return;
            }

            int partySize = world.Settings.Economy.SearchPartySize;
            int missing = partySize - world.Squad.Available.Count(unit => unit.IsBoundFor(_target));
            IEnumerable<IRivalUnit> recruits = world.Squad.Available
                .Where(unit => !unit.IsBoundFor(_target))
                .OrderBy(unit => Vector3.DistanceSquared(unit.Position, _target.Entrance))
                .Take(Math.Max(0, missing));
            foreach (IRivalUnit unit in recruits.ToList())
            {
                unit.Garrison(_target);
            }
        }
    }
}
