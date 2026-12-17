using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>A teammate's view of a room cannot give another unit sight through a wall.</summary>
    public interface IInteriorVisibility
    {
        bool HasClearPath(Vector3 from, Vector3 to);
    }
}
