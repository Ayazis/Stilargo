using System;
using Stilargo.Core.Audio;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>What a soldier's sounds need from the composition root.</summary>
    public sealed class UnitSoundSetup
    {
        public UnitSoundSetup(ISoundPlayer sounds, SoundscapeSettings soundscape, Func<Vector3, bool> isIndoors)
        {
            Sounds = sounds ?? throw new ArgumentNullException(nameof(sounds));
            Soundscape = soundscape ?? throw new ArgumentNullException(nameof(soundscape));
            IsIndoors = isIndoors ?? throw new ArgumentNullException(nameof(isIndoors));
        }

        public ISoundPlayer Sounds { get; }

        public SoundscapeSettings Soundscape { get; }

        public Func<Vector3, bool> IsIndoors { get; }

        /// <summary>The cue of this side's rifle.</summary>
        public SoundCue RifleShot { get; private set; } = SoundCue.RifleShot;

        public UnitSoundSetup ForEnemy()
        {
            return new UnitSoundSetup(Sounds, Soundscape, IsIndoors) { RifleShot = SoundCue.EnemyRifleShot };
        }
    }
}
