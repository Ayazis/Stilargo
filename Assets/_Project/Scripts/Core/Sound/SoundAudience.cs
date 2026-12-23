using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// Whether the player notices a sound: its source is in sight, or it reaches one of the soldiers. An unseen gunshot
    /// doesn't count, because <see cref="NoiseHearing"/> already places those, with an error.
    /// </summary>
    public sealed class SoundAudience
    {
        private readonly IVisibilityQuery _visibility;
        private readonly IReadOnlyList<ICombatTarget> _soldiers;

        public SoundAudience(IVisibilityQuery visibility, IReadOnlyList<ICombatTarget> soldiers)
        {
            _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
        }

        public bool Notices(SoundWave wave)
        {
            if (_visibility.IsVisible(wave.Source))
            {
                return true;
            }

            bool isGunshot = wave.ThroughWallsMetres > 0f;
            return !isGunshot && IsHeard(wave);
        }

        private bool IsHeard(SoundWave wave)
        {
            for (int i = 0; i < _soldiers.Count; i++)
            {
                if (_soldiers[i].IsAlive && wave.Reaches(_soldiers[i].Position))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
