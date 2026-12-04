namespace Stilargo.Core.Hud
{
    /// <summary>Stands in for <see cref="MatchReport"/> while there is no match; the HUD then hides the match lines.</summary>
    public sealed class NoMatchReport : IMatchReport
    {
        public bool IsActive => false;

        public bool IsDecided => false;

        public string TerritoryText()
        {
            return string.Empty;
        }

        public string HillText()
        {
            return string.Empty;
        }

        public string PlanText()
        {
            return string.Empty;
        }

        public string ResultText()
        {
            return string.Empty;
        }
    }
}
