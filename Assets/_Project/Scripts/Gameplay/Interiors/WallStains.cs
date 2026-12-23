using System;
using System.Collections.Generic;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Water stains on the start house's facade, where water runs: below the roof edge, below the sills and up from the
    /// ground. The prefabs hang from or rise from their own origin, with the wall behind them.
    /// </summary>
    [Serializable]
    public sealed class WallStains
    {
        private const float Half = 0.5f;
        private const float WallTop = 1f;

        // Places are numbered in steps of ten centimetres; a stride keeps neighbours from all being stained or all clean.
        private const int PatternStride = 389;
        private const int PatternSteps = 997;

        [SerializeField] private GameObject[] _roofRunoff = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _sillRunoff = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _footDamp = Array.Empty<GameObject>();

        /// <summary>Stains one wall model of the facade; returns null where it stays clean.</summary>
        public GameObject Lay(WallStretch stretch, WallModule module, WallWearSettings wear)
        {
            if (!stretch.Piece.IsExterior || stretch.BottomMetres > 0f)
            {
                return null;
            }

            if (stretch.Piece.Kind == WallPieceKind.Window)
            {
                return Hang(_sillRunoff, (stretch, module), (wear.SillRunoffShare, WallTop));
            }

            if (module.Cells < WallModules.LongestCells)
            {
                return null;
            }

            return stretch.IsGround
                ? Hang(_footDamp, (stretch, module), (wear.FootDampShare, 0f))
                : Hang(_roofRunoff, (stretch, module), (wear.RoofRunoffShare, WallTop));
        }

        // The height is in the box's own space: 0 at the wall's foot, 1 at its top.
        private static GameObject Hang(IReadOnlyList<GameObject> stains, (WallStretch Stretch, WallModule Module) wall, (float Share, float Height) where)
        {
            int draw = wall.Module.Pattern * PatternStride % PatternSteps;
            if (stains.Count == 0 || draw >= where.Share * PatternSteps)
            {
                return null;
            }

            Transform box = wall.Stretch.Box.transform;
            Vector3 outward = StartHouseFrame.DirectionOf(wall.Stretch.Front);
            Vector3 onFace = wall.Module.Foot + (Vector3.up * where.Height) + (outward * Half);
            GameObject stain = UnityEngine.Object.Instantiate(stains[wall.Module.Pattern % stains.Count], box);
            stain.transform.SetPositionAndRotation(box.TransformPoint(onFace), FacingRotation.Of(wall.Stretch.Front));
            return PropFactory.IgnoredByNavigation(stain);
        }
    }
}
