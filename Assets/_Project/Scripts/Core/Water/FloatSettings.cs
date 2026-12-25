using System;

namespace Stilargo.Core.Water
{
    /// <summary>How something lies in the water and rocks on it.</summary>
    public sealed class FloatSettings
    {
        public FloatSettings(float draughtMetres, float rockingSeconds, float rockingDamping)
        {
            if (!(draughtMetres >= 0f) || float.IsInfinity(draughtMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(draughtMetres), draughtMetres, "Must be zero or a positive number.");
            }

            DraughtMetres = draughtMetres;
            RockingSeconds = rockingSeconds;
            RockingDamping = rockingDamping;
            // Fails here, on loading, instead of when the first boat is launched.
            _ = NewFloater();
        }

        /// <summary>How deep it lies in the water.</summary>
        public float DraughtMetres { get; }

        /// <summary>Time it takes to rock once.</summary>
        public float RockingSeconds { get; }

        /// <summary>How quickly the rocking dies out: 0 never, 1 without swinging back.</summary>
        public float RockingDamping { get; }

        public Floater NewFloater()
        {
            return new Floater(RockingSeconds, RockingDamping);
        }
    }
}
