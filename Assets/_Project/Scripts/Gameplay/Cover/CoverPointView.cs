using System;
using System.Collections.Generic;
using Stilargo.Core.Cover;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Cover
{
    /// <summary>
    /// Shows a low piece of ruin (fallen kerb, wall stub, rubble, soil bank…) at every cover point, so players can read
    /// cover from the ground. Render-only (no colliders, not in the NavMesh) so raycasts and paths stay unaffected.
    /// </summary>
    public sealed class CoverPointView : MonoBehaviour
    {
        // Shifts the piece from the point toward the building so a unit standing on the point is shielded.
        private const float OffsetTowardWallMetres = 0.45f;

        private static readonly PropKind[] Pieces =
        {
            PropKind.CoverKerbStone, PropKind.CoverWallStub, PropKind.CoverRubbleHeap, PropKind.CoverSunkenBlock,
            PropKind.CoverSoilBank, PropKind.CoverToppledPost
        };

        private bool _isConstructed;

        public void Construct(IReadOnlyList<CoverPoint> points, PropModels models)
        {
            if (points == null || models == null)
            {
                throw new ArgumentNullException(points == null ? nameof(points) : nameof(models));
            }

            if (_isConstructed)
            {
                throw new InvalidOperationException("CoverPointView is already constructed.");
            }

            _isConstructed = true;
            var props = new PropFactory(transform);
            IReadOnlyList<CoverPieceLook> looks = new CoverPieceVariety(Pieces.Length).LooksFor(points);
            for (int index = 0; index < points.Count; index++)
            {
                Place(points[index], looks[index], models, props);
            }
        }

        private static void Place(CoverPoint point, CoverPieceLook look, PropModels models, PropFactory props)
        {
            Vector3 normal = point.Normal.ToUnity();
            Vector3 foot = point.Position.ToUnity() - (normal * OffsetTowardWallMetres);
            foot.y = 0f;
            Quaternion facing = Quaternion.LookRotation(normal, Vector3.up) * Quaternion.Euler(0f, look.YawDegrees, look.TiltDegrees);
            props.Model(models[Pieces[look.Variant]], foot, facing);
        }
    }
}
