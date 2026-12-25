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
        // Just deep enough for a steep roof to rise and fall across the patch: any deeper and it runs down the wall below.
        private const float RoofProjectionDepthPerPatchMetre = 0.8f;
        private const float RoofCentreSampleHalfSizeMetres = 0f;
        private const float DownwardPitchDegrees = 90f;

        // Moss lies on the slopes only; it fades out on surfaces steeper than this, like the walls below the eaves.
        private const float RoofAngleFadeStartDegrees = 55f;
        private const float RoofAngleFadeEndDegrees = 75f;

        private const float SlopeSampleShare = 0.4f;
        private const float SteepestSlope = 0.95f;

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

        // A patch over a ridge, an eave or a gable would run down whatever stands steep below it.
        private bool IsEvenSlope(StreetDetailSpot spot, float roof)
        {
            float reach = spot.SizeMetres * SlopeSampleShare;
            foreach ((float east, float north) in new[] { (reach, 0f), (-reach, 0f), (0f, reach), (0f, -reach) })
            {
                float beside = _roofs.HighestUnder(new WorldPoint(spot.X + east, spot.Z + north), RoofCentreSampleHalfSizeMetres, float.NaN);
                if (float.IsNaN(beside) || Mathf.Abs(beside - roof) > reach * SteepestSlope)
                {
                    return false;
                }
            }

            return true;
        }

        private bool PlaceRoofMoss(StreetDetailSpot spot)
        {
            float roof = _roofs.HighestUnder(new WorldPoint(spot.X, spot.Z), RoofCentreSampleHalfSizeMetres, float.NaN);
            if (float.IsNaN(roof) || !IsEvenSlope(spot, roof))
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
