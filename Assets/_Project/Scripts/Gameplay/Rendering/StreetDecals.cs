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
