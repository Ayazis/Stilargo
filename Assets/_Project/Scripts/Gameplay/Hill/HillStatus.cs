using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Match;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>Feeds the match time left to FL's HUD; the timer hides once the match is decided.</summary>
    public sealed class HillStatus : IHillStatus
    {
        private readonly MatchReferee _referee;

        public HillStatus(MatchReferee referee)
        {
            _referee = referee ?? throw new ArgumentNullException(nameof(referee));
        }

        public bool IsActive => !_referee.IsDecided;

        public float SecondsRemaining => _referee.Clock.RemainingSeconds;
    }
}
