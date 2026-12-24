namespace Stilargo.Core.Difficulties
{
    /// <summary>For photo tours and self-played runs, which compare builds: always the default, whatever the player picked.</summary>
    public sealed class NoSavedDifficulty : IDifficultyStore
    {
        public bool TryLoad(out string name)
        {
            name = null;
            return false;
        }

        public void Save(string name)
        {
        }
    }
}
