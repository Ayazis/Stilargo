namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Tells sight whether a doorway is shut right now; the layout itself only knows where doorways are.</summary>
    public interface IDoorways
    {
        bool IsShut(WallPiece doorway);
    }
}
