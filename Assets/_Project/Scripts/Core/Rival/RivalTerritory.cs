using System;
using Stilargo.Core.Intel;
using Stilargo.Core.Match;
using Stilargo.Core.Territory;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The territory match as the commanding side reads it: blocks and connections, the territory share, the match
    /// clock, and which of the other side's buildings it knows about.
    /// </summary>
    public sealed class RivalTerritory
    {
        public RivalTerritory(TerritoryMap map, TerritoryShare share, MatchClock clock)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Share = share ?? throw new ArgumentNullException(nameof(share));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public TerritoryMap Map { get; }

        public TerritoryShare Share { get; }

        public MatchClock Clock { get; }

        /// <summary>What the commanding side knows about owners; without it, it counts the other side exactly.</summary>
        public OwnershipIntel Knowledge { get; private set; }

        public RivalTerritory WithKnowledge(OwnershipIntel knowledge)
        {
            Knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
            return this;
        }

        /// <summary>Share of the match time gone, 0 to 1.</summary>
        public float MatchProgress
        {
            get
            {
                float total = Clock.ElapsedSeconds + Clock.RemainingSeconds;
                return total <= 0f ? 1f : Clock.ElapsedSeconds / total;
            }
        }
    }
}
