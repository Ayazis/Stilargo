using System;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The wall under and over the openings: every window and door is one width, so each model fits exactly.</summary>
    [Serializable]
    public sealed class OpeningPanels
    {
        public const float SillMetres = 0.9f;
        public const float ShortHeaderMetres = 0.5f;
        public const float TallHeaderMetres = 1f;

        // Spans between the two header heights go to the closer model.
        private const float ShortHeaderLimitMetres = 0.75f;

        [SerializeField] private GameObject _groundSill;
        [SerializeField] private GameObject _brokenGroundSill;
        [SerializeField] private GameObject _groundShortHeader;
        [SerializeField] private GameObject _groundTallHeader;
        [SerializeField] private GameObject _upperSill;
        [SerializeField] private GameObject _brokenUpperSill;
        [SerializeField] private GameObject _upperTallHeader;
        [SerializeField] private GameObject _innerHeader;
        [SerializeField] private GameObject _brokenInnerHeader;

        public bool IsAssigned => _groundSill != null && _groundShortHeader != null && _groundTallHeader != null
            && _upperSill != null && _upperTallHeader != null && _innerHeader != null
            && _brokenGroundSill != null && _brokenUpperSill != null && _brokenInnerHeader != null;

        public (GameObject Model, float HeightMetres) Sill(bool isGround, WallWearKind wear)
        {
            if (wear == WallWearKind.Broken)
            {
                return (isGround ? _brokenGroundSill : _brokenUpperSill, SillMetres);
            }

            return (isGround ? _groundSill : _upperSill, SillMetres);
        }

        /// <summary>The outer wall over an opening: the short header over a tall ground-floor window, else the tall one.</summary>
        public (GameObject Model, float HeightMetres) Header(bool isGround, float spanMetres)
        {
            if (spanMetres >= ShortHeaderLimitMetres)
            {
                return (isGround ? _groundTallHeader : _upperTallHeader, TallHeaderMetres);
            }

            if (!isGround)
            {
                throw new InvalidOperationException(
                    $"The upper storey has no {ShortHeaderMetres} m header model for a {spanMetres} m wall above an opening. Lower its windows or add the model.");
            }

            return (_groundShortHeader, ShortHeaderMetres);
        }

        /// <summary>The inner wall over a door.</summary>
        public (GameObject Model, float HeightMetres) InnerHeader(WallWearKind wear)
        {
            return (wear == WallWearKind.Broken ? _brokenInnerHeader : _innerHeader, TallHeaderMetres);
        }
    }
}
