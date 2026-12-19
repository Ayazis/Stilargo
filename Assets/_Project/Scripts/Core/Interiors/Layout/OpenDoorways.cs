namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>A house without door leaves: every doorway stays open.</summary>
    public sealed class OpenDoorways : IDoorways
    {
        public bool IsShut(WallPiece doorway)
        {
            return false;
        }
    }
}
