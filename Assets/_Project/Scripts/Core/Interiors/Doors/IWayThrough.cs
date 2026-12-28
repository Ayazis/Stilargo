using System.Numerics;
using Stilargo.Core.Orders;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>A way through a wall besides the doors, such as a window someone can climb.</summary>
    public interface IWayThrough
    {
        Crossing Crossing { get; }

        /// <param name="standPoint">The side of <see cref="Crossing"/> the walk gets to first.</param>
        IShutWay From(Vector3 standPoint);
    }
}
