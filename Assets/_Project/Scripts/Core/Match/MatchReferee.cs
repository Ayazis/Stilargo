using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Territory;

namespace Stilargo.Core.Match
{
    /// <summary>
    /// Decides the territory match. A side that owns every building wins at once. When time runs out, the player
    /// wins only with a larger share of the buildings than the rival; a tie goes to the rival. The player also loses
    /// once they own no building and have no unit left alive. The first result is final.
    /// </summary>
    public sealed class MatchReferee : IMatchDecision
    {
        private readonly TerritoryShare _territory;
        private readonly HouseClaim _playerHouses;

        public MatchReferee(TerritoryShare territory, MatchClock clock, HouseClaim playerHouses)
        {
            _territory = territory ?? throw new ArgumentNullException(nameof(territory));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _playerHouses = playerHouses ?? throw new ArgumentNullException(nameof(playerHouses));
        }

        /// <summary>Raised once, with <see cref="MatchOutcome.Won"/> or <see cref="MatchOutcome.Lost"/>.</summary>
        public event Action<MatchOutcome> Decided;

        public MatchClock Clock { get; }

        public TerritoryShare Territory => _territory;

        public MatchOutcome Outcome { get; private set; } = MatchOutcome.Undecided;

        public MatchEnding Ending { get; private set; } = MatchEnding.None;

        public bool IsDecided => Outcome != MatchOutcome.Undecided;

        /// <summary>Checks every way the match can end; call once per frame after ticking the clock.</summary>
        public void Review(IReadOnlyList<ICombatTarget> playerUnits)
        {
            if (playerUnits == null)
            {
                throw new ArgumentNullException(nameof(playerUnits));
            }

            if (IsDecided)
            {
                return;
            }

            if (!_playerHouses.IsClaimed && !HasAnyAlive(playerUnits))
            {
                Decide(MatchOutcome.Lost, MatchEnding.PlayerWipedOut);
            }
            else if (_territory.OwnsEverything(Team.Blue))
            {
                Decide(MatchOutcome.Won, MatchEnding.PlayerTookEveryBuilding);
            }
            else if (_territory.OwnsEverything(Team.Red))
            {
                Decide(MatchOutcome.Lost, MatchEnding.RivalTookEveryBuilding);
            }
            else if (Clock.IsOver)
            {
                DecideByShare();
            }
        }

        // A loop rather than LINQ: the referee reviews every frame.
        private static bool HasAnyAlive(IReadOnlyList<ICombatTarget> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlive)
                {
                    return true;
                }
            }

            return false;
        }

        private void DecideByShare()
        {
            if (_territory.OwnedBy(Team.Blue) > _territory.OwnedBy(Team.Red))
            {
                Decide(MatchOutcome.Won, MatchEnding.PlayerHadMoreTerritory);
                return;
            }

            Decide(MatchOutcome.Lost, MatchEnding.RivalHadAtLeastAsMuchTerritory);
        }

        private void Decide(MatchOutcome outcome, MatchEnding ending)
        {
            Outcome = outcome;
            Ending = ending;
            Decided?.Invoke(outcome);
        }
    }
}
