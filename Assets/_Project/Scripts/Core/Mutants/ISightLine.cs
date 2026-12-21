using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>Whether nothing (a building, a wall) blocks the view between two world positions, Y up.</summary>
    public interface ISightLine
    {
        bool IsClear(Vector3 from, Vector3 to);

        /// <summary>
        /// Whether ordinary noise (footsteps, searching, a door) carries between the points: round shut doors and walls
        /// like <see cref="IsClear"/>, but also between storeys, since sound follows an open way and not a straight line.
        /// </summary>
        bool IsAudible(Vector3 from, Vector3 to);
    }
}
