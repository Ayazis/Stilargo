namespace Stilargo.Core.Difficulties
{
    /// <summary>Keeps the player's difficulty between matches.</summary>
    public interface IDifficultyStore
    {
        /// <summary>False when nothing was saved yet.</summary>
        bool TryLoad(out string name);

        void Save(string name);
    }
}
