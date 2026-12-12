using System;

namespace Stilargo.Core.Animation
{
    /// <summary>
    /// Chooses between a walk and a jog for a ground speed, and how fast to play them so the feet keep pace. The
    /// walk alone is sped up as far as still reads as walking; only beyond that is the jog mixed in.
    /// </summary>
    public sealed class StrideBlend
    {
        private readonly Gait _walk;
        private readonly Gait _jog;
        private readonly float _topWalkMetresPerSecond;

        public StrideBlend(Gait walk, Gait jog, float maxWalkRate)
        {
            if (!(maxWalkRate >= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(maxWalkRate), maxWalkRate, "Must be at least 1.");
            }

            _walk = walk;
            _jog = jog;
            _topWalkMetresPerSecond = walk.MetresPerSecond * maxWalkRate;

            if (jog.MetresPerSecond <= _topWalkMetresPerSecond)
            {
                throw new ArgumentException("The jog must be faster than the fastest walk.", nameof(jog));
            }
        }

        /// <summary>0 is all walk, 1 all jog.</summary>
        public float JogWeight(float metresPerSecond)
        {
            float weight = (metresPerSecond - _topWalkMetresPerSecond) / (_jog.MetresPerSecond - _topWalkMetresPerSecond);
            return Math.Max(0f, Math.Min(1f, weight));
        }

        /// <summary>A mix of two loops covers the mixed stride in the mixed duration; this makes up the rest.</summary>
        public float PlaybackRate(float metresPerSecond)
        {
            float weight = JogWeight(metresPerSecond);
            float stride = _walk.StrideMetres + ((_jog.StrideMetres - _walk.StrideMetres) * weight);
            float seconds = _walk.CycleSeconds + ((_jog.CycleSeconds - _walk.CycleSeconds) * weight);
            return metresPerSecond * seconds / stride;
        }
    }
}
