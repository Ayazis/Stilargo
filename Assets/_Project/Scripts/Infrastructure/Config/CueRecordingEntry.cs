using System;
using Stilargo.Core.Audio;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of the <c>recordings</c> list in <c>Audio.json</c>.</summary>
    [Serializable]
    public sealed class CueRecordingEntry
    {
        private const float DefaultVolume = 1f;

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string cue = string.Empty;
        [SerializeField] private float volume = DefaultVolume;
        [SerializeField] private string[] closeFiles = Array.Empty<string>();
        [SerializeField] private string[] distantFiles = Array.Empty<string>();

        [SerializeField] private float audibleMetres;

        public CueRecording ToRecording()
        {
            if (!Enum.TryParse(cue, false, out SoundCue parsed) || !Enum.IsDefined(typeof(SoundCue), parsed))
            {
                throw new ArgumentException($"recordings: '{cue}' is not a sound cue. Use one of: {string.Join(", ", Enum.GetNames(typeof(SoundCue)))}.");
            }

            return new CueRecording(parsed, volume, closeFiles, distantFiles).WithAudibleRange(audibleMetres);
        }
    }
}
