using System.Numerics;

namespace Stilargo.Core.Water
{
    /// <summary>The town's open water as the rest of the game sees it: aim at it and drop things in.</summary>
    public interface IOpenWater
    {
        /// <summary>Where a look from <paramref name="origin"/> meets water, whatever stands in between.</summary>
        bool TryHit(Vector3 origin, Vector3 direction, out Vector3 point);

        /// <summary>Whether the point lies on or under the water's surface.</summary>
        bool IsWaterAt(Vector3 point);

        void Splash(Vector3 point, SplashKind kind);
    }
}
