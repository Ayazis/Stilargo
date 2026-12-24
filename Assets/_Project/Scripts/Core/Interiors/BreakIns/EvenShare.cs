using System;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>Picks a fixed share of a row of things, evenly spread instead of at random: a third is every third one.</summary>
    public sealed class EvenShare
    {
        private readonly float _share;
        private float _due;

        public EvenShare(float share)
        {
            _share = share >= 0f && share <= 1f ? share : throw new ArgumentOutOfRangeException(nameof(share), share, "Must be between 0 and 1.");
        }

        /// <summary>Whether the next one belongs to the share.</summary>
        public bool TakesNext()
        {
            _due += _share;
            if (_due < 1f)
            {
                return false;
            }

            _due -= 1f;
            return true;
        }
    }
}
