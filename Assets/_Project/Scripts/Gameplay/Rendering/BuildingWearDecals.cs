using System;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Projects the planned building wear as HDRP decals at the heights of the real roofs: moss patches lying on the
    /// roof tiles. Spots with no roof under them are skipped.
    /// </summary>
    public sealed class BuildingWearDecals
    {
        // Deep enough to reach a slope rising or falling across the whole patch from its centre height.
        private const float RoofProjectionDepthPerPatchMetre = 1.5f;
        private const float RoofCentreSampleHalfSizeMetres = 0f;
        private const float DownwardPitchDegrees = 90f;

        // Moss lies on the slopes only; it fades out on surfaces steeper than this, like the walls below the eaves.
        private const float RoofAngleFadeStartDegrees = 55f;
        private const float RoofAngleFadeEndDegrees = 75f;

        private readonly AtmosphereAssets _assets;
        private readonly DecalPlacer _decals;
        private readonly RoofHeights _roofs;

        public BuildingWearDecals(AtmosphereAssets assets, DecalPlacer decals, RoofHeights roofs)
        {
            _assets = assets != null ? assets : throw new ArgumentNullException(nameof(assets));
            _decals = decals ?? throw new ArgumentNullException(nameof(decals));
            _roofs = roofs ?? throw new ArgumentNullException(nameof(roofs));
        }

        /// <summary>Places the plan and returns how many decals found a roof and were placed.</summary>
        public int Place(BuildingWearPlan plan)
        {
            int placed = 0;
            foreach (StreetDetailSpot spot in plan.RoofMoss)
            {
                placed += PlaceRoofMoss(spot) ? 1 : 0;
            }

            return placed;
        }

        private bool PlaceRoofMoss(StreetDetailSpot spot)
        {
            float roof = _roofs.HighestUnder(new WorldPoint(spot.X, spot.Z), RoofCentreSampleHalfSizeMetres, float.NaN);
            if (float.IsNaN(roof))
            {
                return false;
            }

            Quaternion downwards = Quaternion.Euler(DownwardPitchDegrees, spot.YawDegrees, 0f);
            var size = new Vector3(spot.SizeMetres, spot.SizeMetres, spot.SizeMetres * RoofProjectionDepthPerPatchMetre);
            DecalProjector projector = _decals.Place(_assets.RoofMoss, new Pose(new Vector3(spot.X, roof, spot.Z), downwards), size);
            projector.startAngleFade = RoofAngleFadeStartDegrees;
            projector.endAngleFade = RoofAngleFadeEndDegrees;
            return true;
        }
    }
}
