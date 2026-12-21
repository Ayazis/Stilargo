namespace Stilargo.Core.Mutants
{
    /// <summary>How aware a mutant is of the humans around it, as the player sees it.</summary>
    public enum MutantAlert
    {
        /// <summary>Wandering; it has noticed nothing.</summary>
        Calm,

        /// <summary>Saw or heard something and is going to look, until it loses interest.</summary>
        Investigating,

        /// <summary>Has confirmed sight of prey and attacks.</summary>
        Chasing
    }
}
