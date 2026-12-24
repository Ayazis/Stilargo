namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The planks of a barricade, which come off one by one.</summary>
    public interface IBoardsLook
    {
        int BoardCount { get; }

        void ShowBoards(int count);
    }
}
