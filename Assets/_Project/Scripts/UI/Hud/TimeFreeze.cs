using UnityEngine;

namespace Stilargo.UI.Hud
{
    /// <summary>Stops game time while a full-screen panel is open, then restores the speed the game ran at.</summary>
    internal sealed class TimeFreeze
    {
        private const float FrozenTimeScale = 0f;

        private float _timeScaleBefore = 1f;

        public void SetFrozen(bool isFrozen)
        {
            if (isFrozen)
            {
                _timeScaleBefore = Time.timeScale;
                Time.timeScale = FrozenTimeScale;
                return;
            }

            Time.timeScale = _timeScaleBefore;
        }
    }
}
