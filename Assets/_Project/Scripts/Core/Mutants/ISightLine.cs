using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>Whether nothing (a building, a wall) blocks the view between two world positions, Y up.</summary>
    public interface ISightLine
    {
        bool IsClear(Vector3 from, Vector3 to);
    }
}
