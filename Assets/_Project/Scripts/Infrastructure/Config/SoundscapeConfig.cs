using System;
using Stilargo.Core.Audio;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>soundscape</c> block of <c>Audio.json</c>.</summary>
    [Serializable]
    public sealed class SoundscapeConfig
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float strideMetres = SoundscapeSettings.DefaultStrideMetres;
        [SerializeField] private float mutantStrideMetres = SoundscapeSettings.DefaultMutantStrideMetres;
        [SerializeField] private float hurtCooldownSeconds = SoundscapeSettings.DefaultHurtCooldownSeconds;
        [SerializeField] private float attackShoutChance = SoundscapeSettings.DefaultAttackShoutChance;
        [SerializeField] private float growlMinSeconds = SoundscapeSettings.DefaultGrowlMinSeconds;
        [SerializeField] private float growlMaxSeconds = SoundscapeSettings.DefaultGrowlMaxSeconds;
        [SerializeField] private float ambientMinSeconds = SoundscapeSettings.DefaultAmbientMinSeconds;
        [SerializeField] private float ambientMaxSeconds = SoundscapeSettings.DefaultAmbientMaxSeconds;

        public SoundscapeSettings ToSettings()
        {
            return new SoundscapeSettings()
                .WithStrides(strideMetres, mutantStrideMetres)
                .WithHurtCooldown(hurtCooldownSeconds)
                .WithAttackShoutChance(attackShoutChance)
                .WithIntervals(new SecondsRange(growlMinSeconds, growlMaxSeconds), new SecondsRange(ambientMinSeconds, ambientMaxSeconds));
        }
    }
}
