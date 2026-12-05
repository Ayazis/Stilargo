using System.Numerics;

namespace Stilargo.Core.Intel
{
    /// <summary>
    /// An observer read once per look-around: its position and sight may come from engine transforms, and each
    /// observer is checked against every visible building.
    /// </summary>
    internal readonly struct ObserverSnapshot
    {
        public ObserverSnapshot(IIntelObserver observer)
        {
            Position = observer.Position;
            ReconLevel = observer.ReconLevel;
            SightRadiusMetres = observer.SightRadiusMetres;
        }

        public Vector3 Position { get; }

        public int ReconLevel { get; }

        public float SightRadiusMetres { get; }
    }
}
