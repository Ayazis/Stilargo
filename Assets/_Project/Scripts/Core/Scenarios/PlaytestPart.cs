namespace Stilargo.Core.Scenarios
{
    /// <summary>How much of the Pharmacy scenario a self-played run covers.</summary>
    public enum PlaytestPart
    {
        Everything,

        /// <summary>The dark house, up to the knife.</summary>
        FirstAct,

        /// <summary>Starts near the boat: over the canal, to the pharmacy and back.</summary>
        Crossing,

        /// <summary>Two soldiers take the boat over, three take it back.</summary>
        SquadCrossing,
    }
}
