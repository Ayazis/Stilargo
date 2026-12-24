using System;
using System.Collections.Generic;
using Stilargo.Core.Scenarios;

namespace Stilargo.Core.Hud
{
    /// <summary>The words of the talk with the rival scavenger: their line and the player's three answers.</summary>
    public sealed class ScavengerTalk
    {
        public const string Line = "\"Easy. I'm here for the medicine too. There's enough for one of us... or for two who stick together.\"";

        /// <summary>The answers in the order they are shown.</summary>
        public static readonly IReadOnlyList<ScavengerChoice> Answers = new[] { ScavengerChoice.Trust, ScavengerChoice.Trade, ScavengerChoice.TakeDown };

        private readonly ScavengerMeeting _meeting;

        public ScavengerTalk(ScavengerMeeting meeting)
        {
            _meeting = meeting ?? throw new ArgumentNullException(nameof(meeting));
        }

        public bool IsOpen => _meeting.IsTalking;

        public string AnswerText(ScavengerChoice answer)
        {
            switch (answer)
            {
                case ScavengerChoice.Trust:
                    return "\"Come with me.\"\nThey join you";
                case ScavengerChoice.Trade:
                    string offer = $"\"Take this and go.\"\nCosts {_meeting.TradeSupplies} things from your pack";
                    return CanAnswer(answer) ? offer : $"{offer} · too little to offer";
                case ScavengerChoice.TakeDown:
                    return "Take them down\nQuiet, and you get their pistol";
                default:
                    throw new ArgumentOutOfRangeException(nameof(answer), answer, "Not an answer.");
            }
        }

        public bool CanAnswer(ScavengerChoice answer)
        {
            return _meeting.CanChoose(answer);
        }

        public void Answer(ScavengerChoice answer)
        {
            _meeting.Choose(answer);
        }
    }
}
