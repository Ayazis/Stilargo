using System;

namespace Stilargo.Core.Animation
{
    /// <summary>
    /// The way down onto the belly and back up over a knee. A still soldier is seen doing it; a moving one
    /// skips it, so it never slides along the ground on its knees.
    /// </summary>
    public sealed class ProneSequence
    {
        public const string StatePrefix = "Prone";
        public const string GetDown = "ProneGetDown";
        public const string GetUp = "ProneGetUp";
        public const string Idle = "ProneIdle";
        public const string Crawl = "ProneCrawl";
        public const string UnarmedIdle = "ProneIdleUnarmed";
        public const string UnarmedCrawl = "ProneCrawlUnarmed";

        /// <summary>The Animator float that follows how far getting down or up has come.</summary>
        public const string ProgressParameter = "ProneProgress";

        private readonly float _getDownSeconds;
        private readonly float _getUpSeconds;

        // 0 is up, 1 is flat on the ground. Turning back halfway continues from here.
        private float _lowness;

        public ProneSequence(float getDownSeconds, float getUpSeconds)
        {
            _getDownSeconds = Positive(getDownSeconds, nameof(getDownSeconds));
            _getUpSeconds = Positive(getUpSeconds, nameof(getUpSeconds));
        }

        /// <summary>True from the first move down until the soldier is up again.</summary>
        public bool IsLying => _lowness > 0f;

        /// <summary>How far the get down or get up now playing has come, 0 to 1.</summary>
        public float Progress { get; private set; }

        /// <returns>The Animator state to play, or null while the soldier is up.</returns>
        public string Advance(ProneInput input, float seconds)
        {
            float goal = input.WantsProne ? 1f : 0f;
            float duration = input.WantsProne ? _getDownSeconds : _getUpSeconds;
            _lowness = input.IsMoving ? goal : MoveTowards(_lowness, goal, seconds / duration);
            Progress = input.WantsProne ? _lowness : 1f - _lowness;

            if (_lowness != goal)
            {
                return input.WantsProne ? GetDown : GetUp;
            }

            return input.WantsProne ? LyingState(input) : null;
        }

        private static string LyingState(ProneInput input)
        {
            if (input.IsMoving)
            {
                return input.IsArmed ? Crawl : UnarmedCrawl;
            }

            return input.IsArmed ? Idle : UnarmedIdle;
        }

        private static float MoveTowards(float from, float to, float step)
        {
            return Math.Abs(to - from) <= step ? to : from + Math.Sign(to - from) * step;
        }

        private static float Positive(float seconds, string name)
        {
            if (!(seconds > 0f))
            {
                throw new ArgumentOutOfRangeException(name, seconds, "Must be positive.");
            }

            return seconds;
        }
    }
}
