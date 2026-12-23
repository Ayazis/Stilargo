using System.Numerics;

namespace Stilargo.Core.Orders
{
    /// <summary>Knows what is shut but can be opened, such as a door, so a unit's way can lead through it.</summary>
    public interface IWayOpener
    {
        /// <summary>The first thing to open on the way from <paramref name="from"/> to <paramref name="to"/>; null when nothing is.</summary>
        IShutWay FirstShutOnTheWay(Vector3 from, Vector3 to);
    }
}
