namespace Stilargo.Core.Hud
{
    /// <summary>What a scenario asks of the player now, for the line at the top of the screen.</summary>
    public interface IGoalLine
    {
        /// <summary>The goal in one short sentence; empty when there is none.</summary>
        string GoalText { get; }

        /// <summary>How to go about it, for someone new to the game; empty when there is nothing to explain.</summary>
        string HintText { get; }

        /// <summary>Something running out or going on, such as the companion's condition; empty when there is nothing.</summary>
        string StatusText { get; }
    }
}
