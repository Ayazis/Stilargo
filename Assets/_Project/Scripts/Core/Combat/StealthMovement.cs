using System;

namespace Stilargo.Core.Combat
{
    /// <summary>Low postures keep movement orders but suppress jogging and automatic engagement.</summary>
    public sealed class StealthMovement
    {
        private const float StillThresholdMetresPerSecond = 0.05f;
        private StealthSettings _settings = new StealthSettings();

        public Posture Current { get; private set; }
        public bool IsSneaking => Current != Posture.Standing;

        public void Configure(StealthSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Choose(Posture posture)
        {
            Current = posture;
        }

        /// <summary>Choosing the posture already held stands up again.</summary>
        public void Toggle(Posture posture)
        {
            Current = Current == posture ? Posture.Standing : posture;
        }

        public float VisibilityMultiplier => Current switch
        {
            Posture.Crouched => _settings.CrouchVisibility,
            Posture.Prone => _settings.ProneVisibility,
            _ => 1f
        };

        public float SpeedMultiplier(float standingMultiplier)
        {
            return Current switch
            {
                Posture.Crouched => _settings.CrouchSpeed,
                Posture.Prone => _settings.ProneSpeed,
                _ => standingMultiplier
            };
        }

        public float Footsteps(float speed, float walkingSpeed)
        {
            if (speed < StillThresholdMetresPerSecond)
            {
                return 0f;
            }

            return Current switch
            {
                Posture.Crouched => _settings.CrouchNoise,
                Posture.Prone => _settings.ProneNoise,
                _ => speed > walkingSpeed + StillThresholdMetresPerSecond ? _settings.JogNoise : _settings.WalkNoise
            };
        }
    }
}
