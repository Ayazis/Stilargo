using System;
using Stilargo.Core.Hill;
using Stilargo.Core.Scavenging;

namespace Stilargo.Core.Rival
{
    /// <summary>What the rival reads about the world: the map, the houses and what it has seen of the player.</summary>
    public sealed class RivalSurroundings
    {
        public RivalSurroundings(RivalMap map, RivalHouses houses, RivalIntel intel)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Houses = houses ?? throw new ArgumentNullException(nameof(houses));
            Intel = intel ?? throw new ArgumentNullException(nameof(intel));
        }

        public RivalMap Map { get; }

        public RivalHouses Houses { get; }

        public RivalIntel Intel { get; }

        public HillControl Hill => Map.Hill;

        public ScavengingArea Scavenging => Map.Scavenging;

        /// <summary>The hill seen from this commander's side; its state is shown to both, like the HUD shows it.</summary>
        public HillStanding HillStanding => Map.Standing;
    }
}
