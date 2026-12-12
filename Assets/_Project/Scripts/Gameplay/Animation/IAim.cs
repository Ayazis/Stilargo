using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Where a soldier is aiming.</summary>
    public interface IAim
    {
        /// <summary>The world position aimed at; meaningless while <see cref="Weight"/> is 0.</summary>
        Vector3 Point { get; }

        /// <summary>From 0 (not aiming) to 1 (fully on the target).</summary>
        float Weight { get; }
    }
}
