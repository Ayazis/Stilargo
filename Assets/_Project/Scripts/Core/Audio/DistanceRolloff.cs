using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Audio
{
    /// <summary>
    /// How loud a world sound is at each distance from the listener. Volume falls off with the inverse of the distance,
    /// like real sound, and fades to silence over the outer half of the range, so fights out of earshot are not heard. A cue with close and distant recordings plays both: the
    /// close layer hands over to the distant one across the blend band, so far-off gunfire sounds like distant thunder.
    /// </summary>
    public sealed class DistanceRolloff
    {
        private const int SampleCount = 48;
        // Fading over the whole outer half, not just its last stretch, keeps a short range from cutting loud shots off at the edge.
        private const float SilentFadeFraction = 0.5f;

        private readonly float _fullVolumeMetres;
        private readonly float _silentMetres;
        private readonly float _blendStartMetres;
        private readonly float _blendEndMetres;

        public DistanceRolloff(AudioSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _fullVolumeMetres = settings.FullVolumeDistanceMetres;
            _silentMetres = settings.SilentDistanceMetres;
            _blendStartMetres = settings.DistantBlendStartMetres;
            _blendEndMetres = settings.DistantBlendEndMetres;
        }

        public float MaxDistanceMetres => _silentMetres;

        /// <summary>The gain of a cue that has only one layer.</summary>
        public float SingleLayerGain(float distanceMetres)
        {
            return InverseDistance(distanceMetres) * EdgeFade(distanceMetres);
        }

        public float CloseLayerGain(float distanceMetres)
        {
            return SingleLayerGain(distanceMetres) * (1f - DistantShare(distanceMetres));
        }

        public float DistantLayerGain(float distanceMetres)
        {
            return SingleLayerGain(distanceMetres) * DistantShare(distanceMetres);
        }

        /// <summary>
        /// Samples <paramref name="gain"/> from 0 to the silent distance, as (distance / silent distance, gain) points,
        /// closer together near the listener where the volume changes fastest.
        /// </summary>
        public IReadOnlyList<Vector2> Sample(Func<float, float> gain)
        {
            if (gain == null)
            {
                throw new ArgumentNullException(nameof(gain));
            }

            var points = new List<Vector2> { new Vector2(0f, gain(0f)) };
            double ratio = Math.Pow(_silentMetres / _fullVolumeMetres, 1.0 / (SampleCount - 1));
            for (int index = 0; index < SampleCount; index++)
            {
                float distance = (float)(_fullVolumeMetres * Math.Pow(ratio, index));
                points.Add(new Vector2(distance / _silentMetres, gain(distance)));
            }

            return points;
        }

        private float InverseDistance(float distanceMetres)
        {
            return distanceMetres <= _fullVolumeMetres ? 1f : _fullVolumeMetres / distanceMetres;
        }

        private float EdgeFade(float distanceMetres)
        {
            float fadeStart = _silentMetres * SilentFadeFraction;
            if (distanceMetres <= fadeStart)
            {
                return 1f;
            }

            return Math.Max(0f, (_silentMetres - distanceMetres) / (_silentMetres - fadeStart));
        }

        private float DistantShare(float distanceMetres)
        {
            if (distanceMetres <= _blendStartMetres)
            {
                return 0f;
            }

            if (distanceMetres >= _blendEndMetres)
            {
                return 1f;
            }

            return (distanceMetres - _blendStartMetres) / (_blendEndMetres - _blendStartMetres);
        }
    }
}
