using System;

namespace Stilargo.Core.Garrison
{
    /// <summary>Tunable numbers for fighting from a building: how wide a window lets a unit shoot and how often it may change windows.</summary>
    public sealed class GarrisonCombatSettings
    {
        public const float DefaultWindowFireArcDegrees = 160f;
        public const float DefaultWindowSwitchCooldownSeconds = 2f;

        private const float MaxArcDegrees = 360f;

        /// <summary>How wide a window's field of fire is, in degrees across, centred on the way the wall faces. Roofs see all round.</summary>
        public float WindowFireArcDegrees { get; private set; } = DefaultWindowFireArcDegrees;

        /// <summary>The least time between two window changes of one unit, so it doesn't run back and forth.</summary>
        public float WindowSwitchCooldownSeconds { get; private set; } = DefaultWindowSwitchCooldownSeconds;

        public GarrisonCombatSettings WithWindows(float fireArcDegrees, float switchCooldownSeconds)
        {
            if (!(fireArcDegrees > 0f && fireArcDegrees <= MaxArcDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(fireArcDegrees), fireArcDegrees, "Window fire arc must be in (0, 360] degrees.");
            }

            if (!(switchCooldownSeconds >= 0f) || float.IsInfinity(switchCooldownSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(switchCooldownSeconds), switchCooldownSeconds, "Switch cooldown must not be negative.");
            }

            WindowFireArcDegrees = fireArcDegrees;
            WindowSwitchCooldownSeconds = switchCooldownSeconds;
            return this;
        }
    }
}
