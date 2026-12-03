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

        /// <summary>The territory match; null until <see cref="WithTerritory"/> is called, then strategies value buildings and play the timer.</summary>
        public RivalTerritory Territory { get; private set; }

        public RivalSurroundings WithTerritory(RivalTerritory territory)
        {
            Territory = territory ?? throw new ArgumentNullException(nameof(territory));
            return this;
        }

        public RivalHouses Houses { get; }

        public RivalIntel Intel { get; }

        public HillControl Hill => Map.Hill;

        public ScavengingArea Scavenging => Map.Scavenging;
    }
}
