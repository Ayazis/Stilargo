using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Audio;
using Stilargo.Core.Sound;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>The clips one cue can play: close takes, optional distant takes and how loud they play.</summary>
    public sealed class CueSounds
    {
        private readonly IReadOnlyList<AudioClip> _close;
        private readonly IReadOnlyList<AudioClip> _distant;
        private readonly Dictionary<AudioClip, LoudnessTrack> _loudness = new Dictionary<AudioClip, LoudnessTrack>();
        private readonly VariationPicker _closePicker;
        private readonly VariationPicker _distantPicker;

        public CueSounds(SoundChannel channel, float volume, IReadOnlyList<AudioClip> close, IReadOnlyList<AudioClip> distant, Func<VariationPicker> createPicker)
        {
            if (close == null || close.Count == 0)
            {
                throw new ArgumentException("A cue needs at least one close clip.", nameof(close));
            }

            if (createPicker == null)
            {
                throw new ArgumentNullException(nameof(createPicker));
            }

            Channel = channel;
            Volume = volume;
            _close = close.ToList();
            _distant = (distant ?? Array.Empty<AudioClip>()).ToList();
            foreach (AudioClip clip in _close)
            {
                _loudness[clip] = Measure(clip);
            }

            _closePicker = createPicker();
            _distantPicker = createPicker();
        }

        public SoundChannel Channel { get; }

        public float Volume { get; }

        public bool HasDistantTakes => _distant.Count > 0;

        /// <summary>How far a quiet cue carries; 0 means as far as any world sound.</summary>
        public float AudibleMetres { get; private set; }

        public bool IsShortRange => AudibleMetres > 0f;

        public CueSounds CarryingTo(float metres)
        {
            AudibleMetres = metres;
            return this;
        }

        public IEnumerable<AudioClip> AllClips => _close.Concat(_distant);

        public AudioClip PickClose()
        {
            return _close[_closePicker.PickIndex(_close.Count)];
        }

        /// <summary>How loud one of the close takes is from moment to moment.</summary>
        public LoudnessTrack LoudnessOf(AudioClip closeClip)
        {
            return _loudness[closeClip];
        }

        public AudioClip PickDistant()
        {
            if (!HasDistantTakes)
            {
                throw new InvalidOperationException("This cue has no distant takes.");
            }

            return _distant[_distantPicker.PickIndex(_distant.Count)];
        }

        private static LoudnessTrack Measure(AudioClip clip)
        {
            var samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0))
            {
                throw new InvalidOperationException($"The samples of sound '{clip.name}' can't be read.");
            }

            return LoudnessTrack.Measure(samples, clip.frequency * clip.channels);
        }
    }
}
