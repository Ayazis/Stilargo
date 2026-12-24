using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Something a soldier can nail planks over: an outside door or a window.</summary>
    public interface IBarricadable
    {
        DoorSpot Spot { get; }

        bool CanBarricade { get; }

        bool IsBarricaded { get; }

        /// <summary>Share of the barricade that is left, 1 for a fresh one.</summary>
        float BarricadeFraction { get; }

        /// <summary>Whether someone at <paramref name="point"/> is on a side the planks can be reached from.</summary>
        bool CanWorkFrom(Vector3 point);

        /// <summary>Where someone coming from <paramref name="point"/> stands to work on it.</summary>
        Vector3 StandPoint(Vector3 point, float distanceMetres);

        void Barricade();

        /// <summary>Takes the barricade down and returns the planks that are still whole.</summary>
        int TearDownBarricade();
    }
}
