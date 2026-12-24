using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// The wild flowers on the overgrown plot round a walkable house.
    /// </summary>
    internal sealed class StartHouseGrounds
    {
        private const float SpotSpacingMetres = 2.2f;
        private const float SpotMarginMetres = 0.6f;
        private const float WallGapMetres = 1.4f;

        private readonly PropModels _models;

        public StartHouseGrounds(PropModels models)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
        }

        public void Lay(PlotFrame plot, GroundRect house, PropFactory props)
        {
            System.Random random = PlotRandom.For(plot.Plot);
            var walls = new GroundRect(house.MinX - WallGapMetres, house.MinZ - WallGapMetres, house.MaxX + WallGapMetres, house.MaxZ + WallGapMetres);
            IEnumerable<Vector3> spots = PropScatter.Spots(plot, SpotSpacingMetres, SpotMarginMetres, random).Where(spot => !walls.Contains(spot.x, spot.z));
            foreach (Vector3 spot in spots)
            {
                props.Model(_models[PropKind.WildflowerClump], spot, PropScatter.AnyHeading(random));
            }
        }
    }
}
