using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// Works out how the player hears any sound: through which doorway, and how much is lost on the way. Sound takes the
    /// same way in both directions, so one wave from the ears outwards answers for every sound until the ears move or
    /// that wave gets old, as doors open and shut. Tracing one takes longer than a frame, so the next is made bit by bit
    /// (<see cref="KeepUp"/>) while the last one still answers.
    /// </summary>
    public sealed class PlayerEars
    {
        private const float RefreshMetres = 1f;
        private const float RefreshSeconds = 0.5f;

        // Beyond these the last wave is no answer any more, and a sound has to wait for a new one.
        private const float UsableMetres = 4f;
        private const float UsableSeconds = 3f;

        // The way round a corner right next to the ears says nothing about where a sound comes from.
        private const float IgnoredCornerMetres = 1f;

        private readonly Func<Vector3> _position;
        private readonly Func<float> _clock;
        private readonly float _rangeMetres;
        private SoundPropagation _last;
        private SoundPropagation _next;
        private SoundWave _outwards;
        private float _tracedAt;
        private float _nextTracedAt;
        private bool _isTracing;

        /// <param name="createPropagation">Called twice: the ears need one for the wave in use and one for the next.</param>
        public PlayerEars(Func<SoundPropagation> createPropagation, Func<Vector3> position, Func<float> clock, float rangeMetres)
        {
            if (createPropagation == null)
            {
                throw new ArgumentNullException(nameof(createPropagation));
            }

            _last = createPropagation();
            _next = createPropagation();
            _position = position ?? throw new ArgumentNullException(nameof(position));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _rangeMetres = rangeMetres;
        }

        /// <summary>A sound that carries as far as any.</summary>
        public HeardSound Hear(Vector3 source)
        {
            return Hear(source, _rangeMetres);
        }

        /// <param name="carriesMetres">How far this sound is heard; from further off it is not worked out.</param>
        public HeardSound Hear(Vector3 source, float carriesMetres)
        {
            // No way round is shorter than the straight line. Most sounds in the town are this far off, and tracing the
            // wave for them would cost a good part of every frame.
            if (Vector3.Distance(_position(), source) >= Math.Min(carriesMetres, _rangeMetres) + RefreshMetres)
            {
                return new HeardSound(source, 0f);
            }

            if (!IsWithin(UsableMetres, UsableSeconds))
            {
                TraceAtOnce();
            }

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

        /// <summary>
        /// Does a small part of the next wave when the last one is getting old. True when there is nothing to do for now.
        /// </summary>
        public bool KeepUp()
        {
            if (!_isTracing)
            {
                if (IsWithin(RefreshMetres, RefreshSeconds))
                {
                    return true;
                }

                BeginTracing();
                return false;
            }

            if (!_next.Continue())
            {
                return false;
            }

            _isTracing = false;
            _outwards = _next.Wave;
            _tracedAt = _nextTracedAt;
            (_last, _next) = (_next, _last);
            return true;
        }

        private void TraceAtOnce()
        {
            BeginTracing();
            while (!KeepUp())
            {
            }
        }

        private void BeginTracing()
        {
            _nextTracedAt = _clock();
            _next.Begin(_position(), _rangeMetres);
            _isTracing = true;
        }

        private bool IsWithin(float metres, float seconds)
        {
            return _outwards != null && _clock() - _tracedAt <= seconds && Vector3.Distance(_position(), _outwards.Source) <= metres;
        }
    }
}
