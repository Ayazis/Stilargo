using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City.Ground;
using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>The ground a meadow is planned for: where it is green, where water lies, and what must not disappear in the grass.</summary>
    public sealed class MeadowSite
    {
        private readonly IReadOnlyList<GroundRect> _water;

        /// <param name="water">The ground plan knows nothing of what is sunk into the ground, such as the canal.</param>
        public MeadowSite(GroundWearPlan ground, IReadOnlyList<GroundRect> water, IEnumerable<GroundPose> things)
        {
            Ground = ground ?? throw new ArgumentNullException(nameof(ground));
            _water = water ?? throw new ArgumentNullException(nameof(water));
            Things = (things ?? throw new ArgumentNullException(nameof(things))).ToList();
        }

        public GroundWearPlan Ground { get; }

        public IReadOnlyList<GroundPose> Things { get; }

        /// <summary>Whether a patch of grass this wide would hang over water.</summary>
        public bool IsWaterWithin(GroundPose middle, float metres)
        {
            return _water.Any(water => middle.DistanceTo(water) < metres);
        }
    }
}
