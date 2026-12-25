using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>The town a wood is planned for: its ground, the lamps that must stay visible and the trees that stand already.</summary>
    public sealed class WoodlandSite
    {
        public WoodlandSite(RemainsSite ground, IReadOnlyList<GroundPose> lamps, IReadOnlyList<Crown> standingTrees)
        {
            Ground = ground ?? throw new ArgumentNullException(nameof(ground));
            Lamps = lamps ?? throw new ArgumentNullException(nameof(lamps));
            StandingTrees = standingTrees ?? throw new ArgumentNullException(nameof(standingTrees));
            Doors = ground.Layout.Plots.Where(plot => plot.HasBuilding).Select(DoorOf).ToList();
        }

        public RemainsSite Ground { get; }

        public CityLayout Layout => Ground.Layout;

        public IReadOnlyList<GroundPose> Lamps { get; }

        public IReadOnlyList<Crown> StandingTrees { get; }

        /// <summary>Every building's door, in the middle of its front.</summary>
        public IReadOnlyList<GroundPose> Doors { get; }

        private GroundPose DoorOf(Plot plot)
        {
            FrontEdge front = FrontEdge.Of(plot, Layout.CellSize);
            return new GroundPose(front.CentreX, front.CentreZ, front.YawDegrees);
        }
    }
}
