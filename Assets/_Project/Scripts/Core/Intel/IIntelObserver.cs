using System.Numerics;

namespace Stilargo.Core.Intel
{
    /// <summary>A unit that can learn who owns a building it sees. Positions are world space, Y up.</summary>
    public interface IIntelObserver
    {
        bool IsAlive { get; }

        Vector3 Position { get; }

        int ReconLevel { get; }

        float SightRadiusMetres { get; }
    }
}
