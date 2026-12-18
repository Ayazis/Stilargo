using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Audio;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>The clips one cue can play: close takes, optional distant takes and how loud they play.</summary>
    public sealed class CueSounds
    {
        private readonly IReadOnlyList<AudioClip> _close;
        private readonly IReadOnlyList<AudioClip> _distant;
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

        public AudioClip PickDistant()
        {
            if (!HasDistantTakes)
            {
                throw new InvalidOperationException("This cue has no distant takes.");
            }

            return _distant[_distantPicker.PickIndex(_distant.Count)];
        }
    }
}
