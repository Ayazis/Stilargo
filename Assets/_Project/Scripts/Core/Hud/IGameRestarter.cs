namespace Stilargo.Core.Hud
{
    /// <summary>Starts the game over from the beginning. Hides the engine call so the menu stays testable.</summary>
    public interface IGameRestarter
    {
        void Restart();
    }
}
