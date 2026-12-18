using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Audio
{
    /// <summary>Volumes and how far sounds carry, loaded from <c>Audio.json</c>. Volumes are in [0, 1].</summary>
    public sealed class AudioSettings
    {
        public const float DefaultMasterVolume = 0.8f;
        public const float DefaultEffectsVolume = 0.8f;
        public const float DefaultInterfaceVolume = 0.6f;
        public const float DefaultFullVolumeDistanceMetres = 20f;
        public const float DefaultSilentDistanceMetres = 120f;
        public const float DefaultDistantBlendStartMetres = 40f;
        public const float DefaultDistantBlendEndMetres = 100f;
        public const float DefaultPitchVariation = 0.05f;

        public float MasterVolume { get; private set; } = DefaultMasterVolume;

        public float EffectsVolume { get; private set; } = DefaultEffectsVolume;

        public float InterfaceVolume { get; private set; } = DefaultInterfaceVolume;

        /// <summary>World sounds play at full volume within this distance of the listener; beyond it they fall off with the inverse of the distance.</summary>
        public float FullVolumeDistanceMetres { get; private set; } = DefaultFullVolumeDistanceMetres;

        /// <summary>World sounds fade out completely at this distance from the listener, the ground point the camera looks at.</summary>
        public float SilentDistanceMetres { get; private set; } = DefaultSilentDistanceMetres;

        /// <summary>From here on a cue's distant recordings start to take over from its close ones.</summary>
        public float DistantBlendStartMetres { get; private set; } = DefaultDistantBlendStartMetres;

        /// <summary>Beyond this distance only a cue's distant recordings are heard.</summary>
        public float DistantBlendEndMetres { get; private set; } = DefaultDistantBlendEndMetres;

        /// <summary>The largest random pitch change of a world sound either way, as a fraction.</summary>
        public float PitchVariation { get; private set; } = DefaultPitchVariation;

        /// <summary>Recorded takes per cue; a cue without one plays its synthesised recipe.</summary>
        public IReadOnlyList<CueRecording> Recordings { get; private set; } = Array.Empty<CueRecording>();

        public SoundscapeSettings Soundscape { get; private set; } = new SoundscapeSettings();

        public AudioSettings WithSoundscape(SoundscapeSettings soundscape)
        {
            Soundscape = soundscape ?? throw new ArgumentNullException(nameof(soundscape));
            return this;
        }

        public AudioSettings WithVolumes(float master, float effects, float interfaceVolume)
        {
            MasterVolume = RequireVolume(master, nameof(master));
            EffectsVolume = RequireVolume(effects, nameof(effects));
            InterfaceVolume = RequireVolume(interfaceVolume, nameof(interfaceVolume));
            return this;
        }

        public AudioSettings WithFalloff(float fullVolumeDistanceMetres, float silentDistanceMetres)
        {
            if (!(fullVolumeDistanceMetres > 0f) || float.IsInfinity(fullVolumeDistanceMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(fullVolumeDistanceMetres), fullVolumeDistanceMetres, "Must be a positive number.");
            }

            if (!(silentDistanceMetres > fullVolumeDistanceMetres) || float.IsInfinity(silentDistanceMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(silentDistanceMetres), silentDistanceMetres, "Must be further than the full-volume distance.");
            }

            FullVolumeDistanceMetres = fullVolumeDistanceMetres;
            SilentDistanceMetres = silentDistanceMetres;
            return this;
        }

        public AudioSettings WithDistantBlend(float startMetres, float endMetres)
        {
            if (!(startMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(startMetres), startMetres, "Must be a positive number.");
            }

            if (!(endMetres > startMetres) || endMetres > SilentDistanceMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(endMetres), endMetres, "Must be further than the blend start and no further than the silent distance.");
            }

            DistantBlendStartMetres = startMetres;
            DistantBlendEndMetres = endMetres;
            return this;
        }

        public AudioSettings WithPitchVariation(float pitchVariation)
        {
            if (!(pitchVariation >= 0f && pitchVariation < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(pitchVariation), pitchVariation, "Must be in [0, 1).");
            }

            PitchVariation = pitchVariation;
            return this;
        }

        public AudioSettings WithRecordings(IReadOnlyList<CueRecording> recordings)
        {
            if (recordings == null)
            {
                throw new ArgumentNullException(nameof(recordings));
            }

            SoundCue? duplicate = recordings.GroupBy(recording => recording.Cue).Where(group => group.Count() > 1).Select(group => (SoundCue?)group.Key).FirstOrDefault();
            if (duplicate != null)
            {
                throw new ArgumentException($"{duplicate} has more than one recordings entry.", nameof(recordings));
            }

            Recordings = recordings.ToList();
            return this;
        }

        /// <summary>The final volume of a sound on <paramref name="channel"/>: the master volume times the channel volume.</summary>
        public float VolumeOf(SoundChannel channel)
        {
            switch (channel)
            {
                case SoundChannel.Effects:
                    return MasterVolume * EffectsVolume;
                case SoundChannel.Interface:
                    return MasterVolume * InterfaceVolume;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, "Unknown sound channel.");
            }
        }

        private static float RequireVolume(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Volume must be in [0, 1].");
            }

            return value;
        }
    }
}
