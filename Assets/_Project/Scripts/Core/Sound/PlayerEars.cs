using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// Works out how the player hears any sound: through which doorway, and how much is lost on the way. Sound takes the
    /// same way in both directions, so one wave from the ears outwards answers for every sound until the ears move or
    /// that wave gets old, as doors open and shut.
    /// </summary>
    public sealed class PlayerEars
    {
        private const float RefreshMetres = 1f;
        private const float RefreshSeconds = 0.5f;

        // The way round a corner right next to the ears says nothing about where a sound comes from.
        private const float IgnoredCornerMetres = 1f;

        private readonly SoundPropagation _propagation;
        private readonly Func<Vector3> _position;
        private readonly Func<float> _clock;
        private readonly float _rangeMetres;
        private SoundWave _outwards;
        private float _tracedAt;

        /// <param name="propagation">For the ears alone: its wave is kept between calls.</param>
        public PlayerEars(SoundPropagation propagation, Func<Vector3> position, Func<float> clock, float rangeMetres)
        {
            _propagation = propagation ?? throw new ArgumentNullException(nameof(propagation));
            _position = position ?? throw new ArgumentNullException(nameof(position));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _rangeMetres = rangeMetres;
        }

        public HeardSound Hear(Vector3 source)
        {
            // No way round is shorter than the straight line. Most sounds in the town are this far off, and tracing the
            // wave for them would cost a good part of every frame.
            if (Vector3.Distance(_position(), source) >= _rangeMetres + RefreshMetres)
            {
                return new HeardSound(source, 0f);
            }

            Refresh();
            Vector3 ears = _outwards.Source;
            float travelled = _outwards.TravelledAt(source);
            if (float.IsInfinity(travelled) || travelled >= _rangeMetres)
            {
                return new HeardSound(source, 0f);
            }

            float openness = Math.Clamp(_outwards.RangeLeftAt(source) / (_rangeMetres - travelled), 0f, 1f);
            Vector3 towards = _outwards.SetsOffTowards(source, IgnoredCornerMetres);
            if (towards == source)
            {
                return new HeardSound(source, openness);
            }

            return new HeardSound(ears + (Vector3.Normalize(towards - ears) * travelled), openness);
        }

        private void Refresh()
        {
            Vector3 position = _position();
            float now = _clock();
            if (_outwards == null || now - _tracedAt > RefreshSeconds || Vector3.Distance(position, _outwards.Source) > RefreshMetres)
            {
                _outwards = _propagation.Spread(position, _rangeMetres);
                _tracedAt = now;
            }
        }
    }
}
