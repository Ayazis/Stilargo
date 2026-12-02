using System;
using Stilargo.Core.Match;
using UnityEngine;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>
    /// Runs the match at the configured speed while the AI commands both sides, and at normal speed otherwise.
    /// It leaves a paused game alone, so the pause menu and the match-end freeze keep working.
    /// </summary>
    public sealed class AiVsAiTimeScale : MonoBehaviour
    {
        private const float NormalTimeScale = 1f;

        private AiVsAiSwitch _aiVsAi;
        private float _aiVsAiTimeScale = NormalTimeScale;

        public void Construct(AiVsAiSwitch aiVsAi, float timeScale)
        {
            if (_aiVsAi != null)
            {
                throw new InvalidOperationException($"{nameof(AiVsAiTimeScale)} is already constructed.");
            }

            if (!(timeScale > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale, "Must be above 0.");
            }

            _aiVsAi = aiVsAi ?? throw new ArgumentNullException(nameof(aiVsAi));
            _aiVsAiTimeScale = timeScale;
        }

        private void Update()
        {
            if (_aiVsAi == null || Time.timeScale <= 0f)
            {
                return;
            }

            Time.timeScale = _aiVsAi.IsOn ? _aiVsAiTimeScale : NormalTimeScale;
        }
    }
}
