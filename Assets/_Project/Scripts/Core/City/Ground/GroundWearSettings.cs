using System;

namespace Stilargo.Core.City.Ground
{
    /// <summary>How far a century of soil and grass has crept over the streets, loaded from <c>GroundWear.json</c>.</summary>
    public sealed class GroundWearSettings
    {
        public const float DefaultEdgeReachMetres = 1.8f;
        public const float DefaultSoilPatchShare = 0.22f;
        public const float DefaultGrassPatchShare = 0.08f;
        public const float DefaultPatchSizeMetres = 7f;
        public const float DefaultMaxReliefMetres = 0.05f;
        public const float DefaultKerbKeptShare = 0.85f;
        private const float MostReliefMetres = 0.1f;

        /// <summary>How far soil and grass reach out from walls, lawns and the water's edge.</summary>
        public float EdgeReachMetres { get; private set; } = DefaultEdgeReachMetres;

        /// <summary>Share of the open street that lies under soil, away from the edges.</summary>
        public float SoilPatchShare { get; private set; } = DefaultSoilPatchShare;

        public float GrassPatchShare { get; private set; } = DefaultGrassPatchShare;

        public float PatchSizeMetres { get; private set; } = DefaultPatchSizeMetres;

        /// <summary>How high soil and grass lie on the flat ground people walk on; more would hide their feet.</summary>
        public float MaxReliefMetres { get; private set; } = DefaultMaxReliefMetres;

        /// <summary>Share of the kerbs round lawns and squares that is still there.</summary>
        public float KerbKeptShare { get; private set; } = DefaultKerbKeptShare;

        public GroundWearSettings WithKerbs(float keptShare)
        {
            Share.Require(keptShare, nameof(keptShare));
            KerbKeptShare = keptShare;
            return this;
        }

        public GroundWearSettings WithEdges(float reachMetres)
        {
            EdgeReachMetres = RequirePositive(reachMetres, nameof(reachMetres));
            return this;
        }

        public GroundWearSettings WithPatches(float soilShare, float grassShare, float sizeMetres)
        {
            Share.Require(soilShare, nameof(soilShare));
            Share.Require(grassShare, nameof(grassShare));
            SoilPatchShare = soilShare;
            GrassPatchShare = grassShare;
            PatchSizeMetres = RequirePositive(sizeMetres, nameof(sizeMetres));
            return this;
        }

        public GroundWearSettings WithRelief(float maxMetres)
        {
            if (!(maxMetres >= 0f) || maxMetres > MostReliefMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(maxMetres), maxMetres, $"Must be between 0 and {MostReliefMetres} m.");
            }

            MaxReliefMetres = maxMetres;
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}
