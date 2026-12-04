namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The match lines of the HUD's top bar and the result in the middle of the screen. <see cref="MatchReport"/>
    /// implements it once the hill and the rival exist; until then <see cref="NoMatchReport"/> stands in.
    /// </summary>
    public interface IMatchReport
    {
        /// <summary>True while there is a match to report on.</summary>
        bool IsActive { get; }

        /// <summary>True once the match is won or lost, so <see cref="ResultText"/> applies.</summary>
        bool IsDecided { get; }

        string TerritoryText();

        string HillText();

        /// <summary>What the AI commanders are doing; empty unless the player's side is under AI command.</summary>
        string PlanText();

        /// <summary>Why the match was won or lost; empty while it runs.</summary>
        string ResultText();
    }
}
