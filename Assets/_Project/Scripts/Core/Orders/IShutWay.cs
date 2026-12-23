using System.Numerics;

namespace Stilargo.Core.Orders
{
    /// <summary>Something shut on a unit's way, which it walks up to and opens.</summary>
    public interface IShutWay
    {
        Vector3 StandPoint { get; }

        /// <summary>True once the way is open; false while <paramref name="from"/> is out of reach or it can't be opened.</summary>
        bool TryOpen(Vector3 from);
    }
}
