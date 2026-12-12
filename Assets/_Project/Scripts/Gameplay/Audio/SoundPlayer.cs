using System;
using System.Collections.Generic;
using Stilargo.Core.Audio;
using Stilargo.Gameplay.Units;
using UnityEngine;
using GameAudioSettings = Stilargo.Core.Audio.AudioSettings;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>
    /// Plays the game's sounds: world sounds from a pool of 3D sources so they fade with distance from the listener,
    /// and interface sounds flat. Every play picks one of the cue's takes and a slightly different pitch, so a
    /// firefight never sounds like one sample on repeat. A cue with distant takes plays a close and a distant layer
    /// together; their rolloff curves hand over from one to the other with distance.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour, ISoundPlayer
    {
        private const int DefaultWorldVoices = 32;
        private const float FlatBlend = 0f;
        private const float WorldBlend = 1f;
        private const float FlatPitch = 1f;
        private const string WorldVoiceName = "World Voice";

        [SerializeField, Min(1)] private int _worldVoices = DefaultWorldVoices;

        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private SoundBank _bank;
        private GameAudioSettings _settings;
        private VariationPicker _pitch;
        private RolloffCurves _curves;
        private AudioSource _flat;
        private int _nextVoice;

        public void Construct(SoundBank bank, GameAudioSettings settings, VariationPicker pitch)
        {
            if (_bank != null)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _pitch = pitch ?? throw new ArgumentNullException(nameof(pitch));
            _curves = new RolloffCurves(new DistanceRolloff(settings));
            _flat = CreateSource(gameObject, FlatBlend);
            for (int index = 0; index < _worldVoices; index++)
            {
                var voice = new GameObject(WorldVoiceName);
                voice.transform.SetParent(transform, false);
                _voices.Add(CreateSource(voice, WorldBlend));
            }
        }

        public void Play(SoundCue cue)
        {
            CueSounds sounds = _bank.SoundsFor(cue);
            _flat.pitch = FlatPitch;
            _flat.PlayOneShot(sounds.PickClose(), VolumeOf(sounds));
        }

        public void PlayAt(SoundCue cue, System.Numerics.Vector3 position)
        {
            CueSounds sounds = _bank.SoundsFor(cue);
            float pitch = _pitch.PickPitch();
            if (!sounds.HasDistantTakes)
            {
                PlayVoice(sounds.PickClose(), _curves.SingleLayer, VolumeOf(sounds), pitch, position);
                return;
            }

            PlayVoice(sounds.PickClose(), _curves.CloseLayer, VolumeOf(sounds), pitch, position);
            PlayVoice(sounds.PickDistant(), _curves.DistantLayer, VolumeOf(sounds), pitch, position);
        }

        private float VolumeOf(CueSounds sounds)
        {
            return _settings.VolumeOf(sounds.Channel) * sounds.Volume;
        }

        private void PlayVoice(AudioClip clip, AnimationCurve rolloff, float volume, float pitch, System.Numerics.Vector3 position)
        {
            AudioSource voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            voice.transform.position = position.ToUnity();
            voice.SetCustomCurve(AudioSourceCurveType.CustomRolloff, rolloff);
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch;
            voice.Play();
        }

        private void OnDestroy()
        {
            if (_bank != null)
            {
                _bank.Dispose();
            }
        }

        private AudioSource CreateSource(GameObject owner, float spatialBlend)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, _curves.SingleLayer);
            source.minDistance = _settings.FullVolumeDistanceMetres;
            source.maxDistance = _curves.MaxDistanceMetres;
            source.dopplerLevel = 0f;
            return source;
        }
    }
}
