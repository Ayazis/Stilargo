namespace Stilargo.Core.Match
{
    /// <summary>How the match was decided, so the result screen can say why.</summary>
    public enum MatchEnding
    {
        None,
        PlayerTookEveryBuilding,
        RivalTookEveryBuilding,
        PlayerHadMoreTerritory,
        RivalHadAtLeastAsMuchTerritory,
        PlayerWipedOut,
    }
}
