using System;
using Stilargo.Core.Audio;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>The life around the match: a crow or a far-off noise now and then.</summary>
    public sealed class AmbiencePlayer : MonoBehaviour
    {
        private const float CrowShare = 0.4f;

        private ISoundPlayer _sounds;
        private SoundscapeSettings _soundscape;
        private float _nextEventAt;

        private bool IsConstructed => _sounds != null;

        public void Construct(ISoundPlayer sounds, SoundscapeSettings soundscape)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} already plays an ambience.");
            }

            _sounds = sounds ?? throw new ArgumentNullException(nameof(sounds));
            _soundscape = soundscape ?? throw new ArgumentNullException(nameof(soundscape));
            ScheduleEvent();
        }

        private void Update()
        {
            if (!IsConstructed || Time.time < _nextEventAt)
            {
                return;
            }

            _sounds.Play(Random.value < CrowShare ? SoundCue.Crow : SoundCue.DistantNoise);
            ScheduleEvent();
        }

        private void ScheduleEvent()
        {
            _nextEventAt = Time.time + _soundscape.AmbientInterval.At(Random.value);
        }
    }
}
