using System;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The brick wall panel models of one storey: tall wall stretches in a few variants, the sill under a window and
    /// the header over a window or a door. Each model is built at an exact height, so a panel only stretches when the
    /// wall span it fills is a little different.
    /// </summary>
    [Serializable]
    public sealed class WallPanelSet
    {
        public const float TallMetres = 3.3f;
        public const float SillMetres = 0.9f;
        public const float ShortHeaderMetres = 0.5f;
        public const float TallHeaderMetres = 1f;

        // Spans between the two header heights go to the closer model.
        private const float ShortHeaderLimitMetres = 0.75f;

        [SerializeField] private GameObject _pier;
        [SerializeField] private GameObject _fracture;
        [SerializeField] private GameObject _spall;
        [SerializeField] private GameObject _breach;
        [SerializeField] private GameObject _sill;
        [SerializeField] private GameObject _shortHeader;
        [SerializeField] private GameObject _tallHeader;

        public bool IsAssigned => _pier != null && _sill != null && _tallHeader != null;

        /// <summary>A tall wall stretch; a storey without a variant (a storey with no broken wall) skips it.</summary>
        public (GameObject Model, float HeightMetres) Tall(int pattern, bool isBroken)
        {
            if (isBroken && _breach != null)
            {
                return (_breach, TallMetres);
            }

            GameObject[] variants = new[] { _fracture, _pier, _spall }.Where(variant => variant != null).ToArray();
            return (variants[pattern % variants.Length], TallMetres);
        }

        public (GameObject Model, float HeightMetres) Sill()
        {
            return (_sill, SillMetres);
        }

        /// <summary>The wall over an opening: the short header over a tall window, else the tall one.</summary>
        public (GameObject Model, float HeightMetres) Header(float spanMetres)
        {
            if (spanMetres >= ShortHeaderLimitMetres)
            {
                return (_tallHeader, TallHeaderMetres);
            }

            if (_shortHeader == null)
            {
                throw new InvalidOperationException(
                    $"This storey has no {ShortHeaderMetres} m header model for a {spanMetres} m wall above an opening. Lower its windows or add the model.");
            }

            return (_shortHeader, ShortHeaderMetres);
        }
    }
}
