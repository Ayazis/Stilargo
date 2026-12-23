using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// The overgrown plot round the start house: grass and wild flowers. The grass stops at the walls, or it would show
    /// through the gaps between the floor boards.
    /// </summary>
    internal sealed class StartHouseGrounds
    {
        private const float SpotSpacingMetres = 2.2f;
        private const float SpotMarginMetres = 0.6f;
        private const float WallGapMetres = 1.4f;

        private readonly LandmarkMaterials _materials;
        private readonly PropModels _models;

        public StartHouseGrounds(LandmarkMaterials materials, PropModels models)
        {
            _materials = materials ?? throw new ArgumentNullException(nameof(materials));
            _models = models ?? throw new ArgumentNullException(nameof(models));
        }

        public void Lay(PlotFrame plot, GroundRect house, PropFactory props)
        {
            System.Random random = PlotRandom.For(plot.Plot);
            var ground = new GroundRect(plot.West, plot.South, plot.West + plot.Width, plot.South + plot.Depth);
            foreach (GroundRect part in GroundParts.Around(ground, house))
            {
                GroundCover.Lay(props, part, GroundCover.GrassHeightMetres, _materials.Grass);
            }

            var walls = new GroundRect(house.MinX - WallGapMetres, house.MinZ - WallGapMetres, house.MaxX + WallGapMetres, house.MaxZ + WallGapMetres);
            IEnumerable<Vector3> spots = PropScatter.Spots(plot, SpotSpacingMetres, SpotMarginMetres, random).Where(spot => !walls.Contains(spot.x, spot.z));
            foreach (Vector3 spot in spots)
            {
                props.Model(_models[PropKind.WildflowerClump], spot, PropScatter.AnyHeading(random));
            }
        }
    }
}
