using System;
using System.Collections.Generic;
using Stilargo.Core.Audio;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>
    /// Holds the clips of every <see cref="SoundCue"/>. At startup each cue gets its synthesised recipe from the
    /// <see cref="SoundLibrary"/>, rendered at the output's sample rate; recorded takes replace it once they have loaded.
    /// </summary>
    public sealed class SoundBank : IDisposable
    {
        private const int MonoChannels = 1;
        private const float SynthesisedVolume = 1f;

        private readonly Dictionary<SoundCue, CueSounds> _sounds = new Dictionary<SoundCue, CueSounds>();
        private readonly Func<VariationPicker> _createPicker;

        public SoundBank(SoundLibrary library, int sampleRate, Func<VariationPicker> createPicker)
        {
            if (library == null)
            {
                throw new ArgumentNullException(nameof(library));
            }

            if (sampleRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRate), sampleRate, "Sample rate must be positive.");
            }

            _createPicker = createPicker ?? throw new ArgumentNullException(nameof(createPicker));
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            {
                ISoundRecipe recipe = library.RecipeFor(cue);
                float[] samples = recipe.Render(sampleRate);
                AudioClip clip = AudioClip.Create(cue.ToString(), samples.Length, MonoChannels, sampleRate, false);
                clip.SetData(samples, 0);
                _sounds.Add(cue, new CueSounds(recipe.Channel, SynthesisedVolume, new[] { clip }, null, _createPicker));
            }
        }

        public CueSounds SoundsFor(SoundCue cue)
        {
            return _sounds[cue];
        }

        /// <summary>Replaces the synthesised sound of a cue with recorded takes; the cue keeps its volume channel.</summary>
        public void UseRecordings(CueRecording recording, IReadOnlyList<AudioClip> close, IReadOnlyList<AudioClip> distant)
        {
            CueSounds previous = _sounds[recording.Cue];
            var replacement = new CueSounds(previous.Channel, recording.Volume, close, distant, _createPicker);
            _sounds[recording.Cue] = replacement.CarryingTo(recording.AudibleMetres);
            Destroy(previous);
        }

        public void Dispose()
        {
            foreach (CueSounds sounds in _sounds.Values)
            {
                Destroy(sounds);
            }

            _sounds.Clear();
        }

        private static void Destroy(CueSounds sounds)
        {
            foreach (AudioClip clip in sounds.AllClips)
            {
                UnityEngine.Object.Destroy(clip);
            }
        }
    }
}
