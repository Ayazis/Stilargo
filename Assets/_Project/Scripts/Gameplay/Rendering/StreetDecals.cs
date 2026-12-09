using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Projects the planned grime onto building fronts and the puddles, stains and moss onto the streets as HDRP
    /// decals. Decals only tint what lies inside their box, so a strip that misses a wall shows nothing.
    /// </summary>
    public sealed class StreetDecals
    {
        private const float GroundProjectionDepthMetres = 1f;
        private const float WallGrimeHeightMetres = 1.6f;
        private const float WallProjectionDepthMetres = 4f;
        private const float WallStandOffMetres = 1f;
        private const float Half = 0.5f;
        private const float DownwardPitchDegrees = 90f;

        // The wall-foot strip starts this far under the wall, so no gap of clean ground shows at the joint. Its box only
        // reaches a little way up and down, so the walls take just a splash of it at their foot instead of long streaks.
        private const float WallFootUnderWallMetres = 0.1f;
        private const float WallFootProjectionDepthMetres = 0.3f;
        private const float HalfTurnDegrees = 180f;

        private readonly AtmosphereAssets _assets;
        private readonly DecalPlacer _decals;

        public StreetDecals(AtmosphereAssets assets, DecalPlacer decals)
        {
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _decals = decals ?? throw new ArgumentNullException(nameof(decals));
        }

        public void Place(StreetDetailPlan plan)
        {
            foreach (StreetDetailSpot spot in plan.WallGrime)
            {
                PlaceWallGrime(spot);
            }

            foreach (StreetDetailSpot spot in plan.GroundDecals)
            {
                PlaceGroundDecal(spot);
            }

            foreach (StreetDetailSpot spot in plan.WallFoot)
            {
                PlaceWallFoot(spot, plan.WallFootReachMetres);
            }
        }

        // The projector stands on the street a metre out from the plot edge and looks back at the building front.
        private void PlaceWallGrime(StreetDetailSpot spot)
        {
            Quaternion facingStreet = Quaternion.Euler(0f, spot.YawDegrees, 0f);
            Vector3 outwards = facingStreet * Vector3.forward;
            Vector3 position = new Vector3(spot.X, WallGrimeHeightMetres * Half, spot.Z) + (outwards * WallStandOffMetres);
            Quaternion lookingAtWall = Quaternion.Euler(0f, spot.YawDegrees + HalfTurnDegrees, 0f);
            _decals.Place(_assets.WallGrime, new Pose(position, lookingAtWall), new Vector3(spot.SizeMetres, WallGrimeHeightMetres, WallProjectionDepthMetres));
        }

        // Projected straight down, the texture's top edge (its wall side) towards the wall, stretched once along the
        // wall and on past both corners, where its faded ends overlap the neighbouring strips' into one soft patch.
        private void PlaceWallFoot(StreetDetailSpot spot, float reachMetres)
        {
            Vector3 outwards = Quaternion.Euler(0f, spot.YawDegrees, 0f) * Vector3.forward;
            float width = reachMetres + WallFootUnderWallMetres;
            Vector3 centre = new Vector3(spot.X, 0f, spot.Z) + (outwards * ((reachMetres - WallFootUnderWallMetres) * Half));
            Quaternion downwardsWallUp = Quaternion.Euler(DownwardPitchDegrees, spot.YawDegrees + HalfTurnDegrees, 0f);
            float length = spot.SizeMetres + (2f * reachMetres);
            _decals.Place(_assets.WallFoot, new Pose(centre, downwardsWallUp), new Vector3(length, width, WallFootProjectionDepthMetres));
        }

        private void PlaceGroundDecal(StreetDetailSpot spot)
        {
            Quaternion downwards = Quaternion.Euler(DownwardPitchDegrees, spot.YawDegrees, 0f);
            var size = new Vector3(spot.SizeMetres, spot.SizeMetres, GroundProjectionDepthMetres);
            _decals.Place(MaterialFor((GroundDecalKind)spot.Variant), new Pose(new Vector3(spot.X, 0f, spot.Z), downwards), size);
        }

        private Material MaterialFor(GroundDecalKind kind)
        {
            switch (kind)
            {
                case GroundDecalKind.Puddle:
                    return _assets.Puddle;
                case GroundDecalKind.Moss:
                    return _assets.Moss;
                default:
                    return _assets.Stain;
            }
        }
    }
}
