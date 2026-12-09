namespace Stilargo.Core.Rendering
{
    /// <summary>Keeps the player's graphics choices between sessions.</summary>
    public interface IGraphicsChoicesStore
    {
        /// <summary>False when nothing was saved yet.</summary>
        bool TryLoad(out GraphicsChoices choices);

        void Save(GraphicsChoices choices);
    }
}
