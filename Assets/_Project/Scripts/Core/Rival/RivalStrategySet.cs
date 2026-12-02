using System.Collections.Generic;

namespace Stilargo.Core.Rival
{
    /// <summary>The rival's strategies, one instance each. On equal scores the one listed first wins.</summary>
    public sealed class RivalStrategySet
    {
        public RivalStrategySet()
        {
            All = new[] { DefendHouse, Regroup, ContestHill, ClaimHouse, ConfiscateHouse, RaidHouse, Scavenge, Scout };
        }

        public IRivalStrategy DefendHouse { get; } = new DefendHouseStrategy();

        public IRivalStrategy Regroup { get; } = new RegroupStrategy();

        public IRivalStrategy ContestHill { get; } = new ContestHillStrategy();

        public IRivalStrategy ClaimHouse { get; } = new TakeHouseStrategy("Claiming a house", new ClaimFreeBuildingChoice());

        public IRivalStrategy ConfiscateHouse { get; } = new TakeHouseStrategy("Confiscating a house", new ConfiscateChoice());

        public IRivalStrategy RaidHouse { get; } = new RaidHouseStrategy();

        public IRivalStrategy Scavenge { get; } = new ScavengeStrategy();

        public IRivalStrategy Scout { get; } = new ScoutStrategy();

        public IReadOnlyList<IRivalStrategy> All { get; }
    }
}
