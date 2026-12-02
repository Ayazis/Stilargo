using System;
using System.Numerics;
using Stilargo.Core.Cover;
using Stilargo.Core.Hill;
using Stilargo.Core.Scavenging;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The parts of the battlefield both sides know from the start: the hill, the loot, the cover along the streets
    /// and the map edge the player's soldiers enter from.
    /// </summary>
    public sealed class RivalMap
    {
        public RivalMap(HillControl hill, ScavengingArea scavenging, ICoverFinder cover)
        {
            Hill = hill ?? throw new ArgumentNullException(nameof(hill));
            Scavenging = scavenging ?? throw new ArgumentNullException(nameof(scavenging));
            Cover = cover ?? throw new ArgumentNullException(nameof(cover));
            PlayerEntry = hill.Zone.Center;
            Standing = HillStanding.ForRival(hill);
        }

        /// <summary>The hill seen from the commanding side; the rival's view unless <see cref="WithStanding"/> says otherwise.</summary>
        public HillStanding Standing { get; private set; }

        public RivalMap WithStanding(HillStanding standing)
        {
            Standing = standing ?? throw new ArgumentNullException(nameof(standing));
            return this;
        }

        public HillControl Hill { get; }

        /// <summary>The shared loot caches, with the rival's own drop-off and wallet.</summary>
        public ScavengingArea Scavenging { get; }

        public ICoverFinder Cover { get; }

        /// <summary>Where the player's soldiers came onto the map; scouts head there first. Defaults to the hill.</summary>
        public Vector3 PlayerEntry { get; private set; }

        public RivalMap WithPlayerEntry(Vector3 entry)
        {
            PlayerEntry = entry;
            return this;
        }
    }
}
