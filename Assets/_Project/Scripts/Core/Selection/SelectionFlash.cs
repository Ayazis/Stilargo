using System;
using System.Collections.Generic;

namespace Stilargo.Core.Selection
{
    /// <summary>
    /// Times the short white flash on things that were just selected: it starts at the peak and fades out quickly.
    /// The flashing things are opaque keys, e.g. the scene objects to tint.
    /// </summary>
    public sealed class SelectionFlash<T>
    {
        private readonly HighlightSettings _settings;
        private readonly Dictionary<T, float> _elapsedSeconds = new Dictionary<T, float>();
        private readonly List<T> _flashing = new List<T>();

        public SelectionFlash(HighlightSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Everything still flashing, in the order the flashes started.</summary>
        public IReadOnlyList<T> Flashing => _flashing;

        /// <summary>Starts (or restarts) the flash on <paramref name="target"/>.</summary>
        public void Start(T target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (!_elapsedSeconds.ContainsKey(target))
            {
                _flashing.Add(target);
            }

            _elapsedSeconds[target] = 0f;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            for (int i = _flashing.Count - 1; i >= 0; i--)
            {
                T target = _flashing[i];
                float elapsed = _elapsedSeconds[target] + deltaSeconds;
                if (elapsed >= _settings.FlashSeconds)
                {
                    _elapsedSeconds.Remove(target);
                    _flashing.RemoveAt(i);
                    continue;
                }

                _elapsedSeconds[target] = elapsed;
            }
        }

        /// <summary>How white <paramref name="target"/> is now, 0 to the peak; it eases out so the flash ends softly.</summary>
        public float OpacityOf(T target)
        {
            if (target == null || !_elapsedSeconds.TryGetValue(target, out float elapsed))
            {
                return 0f;
            }

            float remaining = 1f - (elapsed / _settings.FlashSeconds);
            return _settings.FlashPeakOpacity * remaining * remaining;
        }
    }
}
