using System;
using System.Collections.Generic;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The sun's shadow cascades as the view distances (metres) where each one ends; the last one ends at the shadow
    /// distance. A cascade's sharpness depends on how much ground it spans, so keeping these bounds and only dropping
    /// or shortening the cascades beyond what the camera can see never makes a visible shadow blurrier.
    /// </summary>
    public sealed class ShadowCascades
    {
        public const int MaxCount = 4;

        private readonly float[] _farBoundsMetres;

        public ShadowCascades(IReadOnlyList<float> farBoundsMetres)
        {
            if (farBoundsMetres == null)
            {
                throw new ArgumentNullException(nameof(farBoundsMetres));
            }

            if (farBoundsMetres.Count < 1 || farBoundsMetres.Count > MaxCount)
            {
                throw new ArgumentOutOfRangeException(nameof(farBoundsMetres), farBoundsMetres.Count, $"Needs 1 to {MaxCount} cascades.");
            }

            _farBoundsMetres = new float[farBoundsMetres.Count];
            float previous = 0f;
            for (int i = 0; i < _farBoundsMetres.Length; i++)
            {
                float bound = farBoundsMetres[i];
                if (!(bound > previous) || float.IsInfinity(bound))
                {
                    throw new ArgumentException("Cascade bounds must be finite, positive and increasing.", nameof(farBoundsMetres));
                }

                _farBoundsMetres[i] = bound;
                previous = bound;
            }
        }

        public int Count => _farBoundsMetres.Length;

        public float DistanceMetres => _farBoundsMetres[_farBoundsMetres.Length - 1];

        /// <summary>From HDRP's form: a shadow distance, a cascade count and split fractions of that distance.</summary>
        public static ShadowCascades FromSplits(float distanceMetres, int count, IReadOnlyList<float> splitFractions)
        {
            if (splitFractions == null)
            {
                throw new ArgumentNullException(nameof(splitFractions));
            }

            if (count < 1 || count > MaxCount || splitFractions.Count < count - 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Needs one split fraction per cascade but the last.");
            }

            var bounds = new float[count];
            for (int i = 0; i < count - 1; i++)
            {
                bounds[i] = splitFractions[i] * distanceMetres;
            }

            bounds[count - 1] = distanceMetres;
            return new ShadowCascades(bounds);
        }

        public float FarBoundMetres(int index)
        {
            return _farBoundsMetres[index];
        }

        /// <summary>Where cascade <paramref name="index"/> ends, as a fraction of the shadow distance (HDRP's split).</summary>
        public float SplitFraction(int index)
        {
            return _farBoundsMetres[index] / DistanceMetres;
        }

        /// <summary>
        /// The cascades that still cover view distances up to <paramref name="depthMetres"/>: every bound before that
        /// depth is kept and the last cascade ends there. Returns these cascades when they already end sooner.
        /// </summary>
        public ShadowCascades CoveringUpTo(float depthMetres)
        {
            if (!(depthMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(depthMetres), depthMetres, "Depth must be positive.");
            }

            if (depthMetres >= DistanceMetres)
            {
                return this;
            }

            var bounds = new List<float>(MaxCount);
            foreach (float bound in _farBoundsMetres)
            {
                if (bound < depthMetres)
                {
                    bounds.Add(bound);
                }
            }

            bounds.Add(depthMetres);
            return new ShadowCascades(bounds);
        }

        /// <summary>
        /// The same reach in at most <paramref name="count"/> cascades: the nearest ones stay as they are and the last
        /// one takes over the rest. Returns these cascades when there are no more than that.
        /// </summary>
        public ShadowCascades AtMost(int count)
        {
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Needs at least one cascade.");
            }

            if (Count <= count)
            {
                return this;
            }

            var bounds = new float[count];
            Array.Copy(_farBoundsMetres, bounds, count - 1);
            bounds[count - 1] = DistanceMetres;
            return new ShadowCascades(bounds);
        }
    }
}
