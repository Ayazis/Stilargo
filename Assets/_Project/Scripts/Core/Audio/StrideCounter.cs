using System;

namespace Stilargo.Core.Audio
{
    /// <summary>Turns distance walked into footfalls.</summary>
    public sealed class StrideCounter
    {
        // Further than this between two frames is a teleport (into a garrison, off a boat), not a walk.
        private const float LongestWalkedFrameMetres = 1.5f;

        private readonly float _strideMetres;
        private float _walkedMetres;

        public StrideCounter(float strideMetres)
        {
            if (!(strideMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(strideMetres), strideMetres, "Must be a positive number.");
            }

            _strideMetres = strideMetres;
        }

        /// <summary>True when the distance just walked completes a stride.</summary>
        public bool Walk(float metres)
        {
            if (!(metres > 0f) || metres > LongestWalkedFrameMetres)
            {
                return false;
            }

            _walkedMetres += metres;
            if (_walkedMetres < _strideMetres)
            {
                return false;
            }

            _walkedMetres %= _strideMetres;
            return true;
        }
    }
}
