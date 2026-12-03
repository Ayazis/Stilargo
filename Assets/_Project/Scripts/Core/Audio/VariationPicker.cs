using System;

namespace Stilargo.Core.Audio
{
    /// <summary>
    /// Picks which recording of a cue to play and at what pitch, so repeated sounds never play the same take twice in
    /// a row and each one sits slightly higher or lower.
    /// </summary>
    public sealed class VariationPicker
    {
        private const int NoPreviousPick = -1;

        private readonly Random _random;
        private readonly float _pitchVariation;
        private int _previous = NoPreviousPick;

        /// <param name="pitchVariation">The largest pitch change either way, as a fraction: 0.05 plays between 0.95 and 1.05.</param>
        public VariationPicker(Random random, float pitchVariation)
        {
            if (!(pitchVariation >= 0f && pitchVariation < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(pitchVariation), pitchVariation, "Pitch variation must be in [0, 1).");
            }

            _random = random ?? throw new ArgumentNullException(nameof(random));
            _pitchVariation = pitchVariation;
        }

        /// <summary>An index in [0, <paramref name="count"/>), never the same as the last pick when there is a choice.</summary>
        public int PickIndex(int count)
        {
            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "There must be at least one variation.");
            }

            if (count == 1)
            {
                _previous = 0;
                return 0;
            }

            bool hasPrevious = _previous != NoPreviousPick && _previous < count;
            int pick = hasPrevious ? _random.Next(count - 1) : _random.Next(count);
            if (hasPrevious && pick >= _previous)
            {
                pick++;
            }

            _previous = pick;
            return _previous;
        }

        public float PickPitch()
        {
            return 1f + ((((float)_random.NextDouble() * 2f) - 1f) * _pitchVariation);
        }
    }
}
