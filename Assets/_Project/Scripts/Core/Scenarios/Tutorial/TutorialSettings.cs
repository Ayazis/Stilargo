using System;

namespace Stilargo.Core.Scenarios.Tutorial
{
    /// <summary>The <c>tutorial</c> part of <c>Pharmacy.json</c>.</summary>
    public sealed class TutorialSettings
    {
        public const bool DefaultIsEnabled = true;
        public const float DefaultOptionalHintSeconds = 20f;

        /// <summary>Whether hints explain what to do; without them only the goals show.</summary>
        public bool IsEnabled { get; private set; } = DefaultIsEnabled;

        /// <summary>How long a hint shows about something the player doesn't have to do.</summary>
        public float OptionalHintSeconds { get; private set; } = DefaultOptionalHintSeconds;

        public TutorialSettings SwitchedTo(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public TutorialSettings WithOptionalHints(float seconds)
        {
            OptionalHintSeconds = seconds > 0f && !float.IsInfinity(seconds)
                ? seconds
                : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive and finite.");
            return this;
        }
    }
}
