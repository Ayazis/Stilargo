namespace Stilargo.Core.Scenarios
{
    /// <summary>How the companion is doing. Ordered from best to worst, apart from <see cref="Treated"/>.</summary>
    public enum CompanionStage
    {
        Treated,
        Weak,
        Feverish,
        Critical,
        Dead,
    }
}
