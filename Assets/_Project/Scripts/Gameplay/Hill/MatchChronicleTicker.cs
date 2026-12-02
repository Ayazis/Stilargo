using System;
using Stilargo.Core.Match;
using UnityEngine;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>Ticks Core's <see cref="MatchChronicle"/> while AI-versus-AI is on and closes it with the result.</summary>
    public sealed class MatchChronicleTicker : MonoBehaviour
    {
        private MatchChronicle _chronicle;
        private MatchReferee _referee;
        private AiVsAiSwitch _aiVsAi;

        public void Construct(MatchChronicle chronicle, MatchReferee referee, AiVsAiSwitch aiVsAi)
        {
            if (_chronicle != null)
            {
                throw new InvalidOperationException($"{nameof(MatchChronicleTicker)} is already constructed.");
            }

            _chronicle = chronicle ?? throw new ArgumentNullException(nameof(chronicle));
            _referee = referee ?? throw new ArgumentNullException(nameof(referee));
            _aiVsAi = aiVsAi ?? throw new ArgumentNullException(nameof(aiVsAi));
            _referee.Decided += Conclude;
        }

        private void OnDestroy()
        {
            if (_referee != null)
            {
                _referee.Decided -= Conclude;
            }
        }

        private void Update()
        {
            if (_chronicle == null || _referee.IsDecided || !_aiVsAi.IsOn)
            {
                return;
            }

            _chronicle.Tick(Time.deltaTime);
        }

        private void Conclude(MatchOutcome outcome)
        {
            if (_aiVsAi.IsOn)
            {
                _chronicle.Conclude(outcome);
            }
        }
    }
}
