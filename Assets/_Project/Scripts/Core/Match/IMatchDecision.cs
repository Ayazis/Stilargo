using System;

namespace Stilargo.Core.Match
{
    /// <summary>Whatever decides that the match is won or lost: the territory referee, or a scenario's own rules.</summary>
    public interface IMatchDecision
    {
        /// <summary>Raised once, with <see cref="MatchOutcome.Won"/> or <see cref="MatchOutcome.Lost"/>.</summary>
        event Action<MatchOutcome> Decided;

        bool IsDecided { get; }
    }
}
