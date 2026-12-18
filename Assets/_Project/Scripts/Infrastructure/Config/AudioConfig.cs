using System;
using System.Linq;
using UnityEngine;
using GameAudioSettings = Stilargo.Core.Audio.AudioSettings;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Audio.json</c>. Defaults match a new <see cref="GameAudioSettings"/>.</summary>
    [Serializable]
    public sealed class AudioConfig
    {
        public const string FileName = "Audio.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float masterVolume = GameAudioSettings.DefaultMasterVolume;
        [SerializeField] private float effectsVolume = GameAudioSettings.DefaultEffectsVolume;
        [SerializeField] private float interfaceVolume = GameAudioSettings.DefaultInterfaceVolume;
        [SerializeField] private float fullVolumeDistanceMetres = GameAudioSettings.DefaultFullVolumeDistanceMetres;
        [SerializeField] private float silentDistanceMetres = GameAudioSettings.DefaultSilentDistanceMetres;
        [SerializeField] private float distantBlendStartMetres = GameAudioSettings.DefaultDistantBlendStartMetres;
        [SerializeField] private float distantBlendEndMetres = GameAudioSettings.DefaultDistantBlendEndMetres;
        [SerializeField] private float pitchVariation = GameAudioSettings.DefaultPitchVariation;
        [SerializeField] private CueRecordingEntry[] recordings = Array.Empty<CueRecordingEntry>();

        [SerializeField] private SoundscapeConfig soundscape = new SoundscapeConfig();

        public static GameAudioSettings Load()
        {
            return ConfigFile.Read<AudioConfig>(FileName).ToSettings();
        }

        public GameAudioSettings ToSettings()
        {
            try
            {
                return new GameAudioSettings()
                    .WithVolumes(masterVolume, effectsVolume, interfaceVolume)
                    .WithFalloff(fullVolumeDistanceMetres, silentDistanceMetres)
                    .WithDistantBlend(distantBlendStartMetres, distantBlendEndMetres)
                    .WithPitchVariation(pitchVariation)
                    .WithSoundscape((soundscape ?? new SoundscapeConfig()).ToSettings())
                    .WithRecordings((recordings ?? Array.Empty<CueRecordingEntry>()).Select(entry => entry.ToRecording()).ToList());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
