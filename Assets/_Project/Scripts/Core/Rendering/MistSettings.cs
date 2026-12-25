using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Air that light shows up in, only where it belongs: mist low over the canal and dust in the houses people walk
    /// into. Haze over the whole town would hide the map instead. Loaded from <c>Mist.json</c>.
    /// </summary>
    public sealed class MistSettings
    {
        public const float DefaultCanalMeanFreePathMetres = 16f;
        public const float DefaultCanalHeightMetres = 4f;
        public const float DefaultCanalBankReachMetres = 5f;
        public const float DefaultPatchMetres = 26f;
        public const float DefaultDriftMetresPerSecond = 0.3f;
        public const float DefaultRoomMeanFreePathMetres = 22f;
        public static readonly LinearColor DefaultColor = new LinearColor(0.78f, 0.84f, 0.92f);

        public bool IsEnabled { get; private set; } = true;

        /// <summary>How far one sees through the canal's mist: smaller is thicker.</summary>
        public float CanalMeanFreePathMetres { get; private set; } = DefaultCanalMeanFreePathMetres;

        /// <summary>From the water up; the mist thins out towards its top.</summary>
        public float CanalHeightMetres { get; private set; } = DefaultCanalHeightMetres;

        /// <summary>How far the mist creeps over either quay.</summary>
        public float CanalBankReachMetres { get; private set; } = DefaultCanalBankReachMetres;

        public float PatchMetres { get; private set; } = DefaultPatchMetres;

        public float DriftMetresPerSecond { get; private set; } = DefaultDriftMetresPerSecond;

        /// <summary>The same for the dust in a house.</summary>
        public float RoomMeanFreePathMetres { get; private set; } = DefaultRoomMeanFreePathMetres;

        public LinearColor Color { get; private set; } = DefaultColor;

        public MistSettings Enabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public MistSettings OverCanal(float meanFreePathMetres, float heightMetres, float bankReachMetres)
        {
            CanalMeanFreePathMetres = RequirePositive(meanFreePathMetres, nameof(meanFreePathMetres));
            CanalHeightMetres = RequirePositive(heightMetres, nameof(heightMetres));
            LightingPreset.RequireNonNegative(bankReachMetres, nameof(bankReachMetres));
            CanalBankReachMetres = bankReachMetres;
            return this;
        }

        public MistSettings InPatches(float patchMetres, float driftMetresPerSecond)
        {
            PatchMetres = RequirePositive(patchMetres, nameof(patchMetres));
            LightingPreset.RequireNonNegative(driftMetresPerSecond, nameof(driftMetresPerSecond));
            DriftMetresPerSecond = driftMetresPerSecond;
            return this;
        }

        public MistSettings InRooms(float meanFreePathMetres)
        {
            RoomMeanFreePathMetres = RequirePositive(meanFreePathMetres, nameof(meanFreePathMetres));
            return this;
        }

        public MistSettings Coloured(LinearColor color)
        {
            Color = color;
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
        }
    }
}
