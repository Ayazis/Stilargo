using System.Numerics;

namespace Stilargo.Core.Orders
{
    /// <summary>Clears something that cut a unit's path short, such as a shut door, so it can walk on.</summary>
    public interface IWayOpener
    {
        /// <summary>True when the way from <paramref name="from"/> towards <paramref name="to"/> was opened.</summary>
        bool TryOpenWay(Vector3 from, Vector3 to);
    }
}
