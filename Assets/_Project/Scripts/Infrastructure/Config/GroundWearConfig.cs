using System;
using Stilargo.Core.City.Ground;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>GroundWear.json</c>; see <see cref="GroundWearSettings"/>.</summary>
    [Serializable]
    public sealed class GroundWearConfig
    {
        public const string FileName = "GroundWear.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float edgeReachMetres = GroundWearSettings.DefaultEdgeReachMetres;
        [SerializeField] private float soilPatchShare = GroundWearSettings.DefaultSoilPatchShare;
        [SerializeField] private float grassPatchShare = GroundWearSettings.DefaultGrassPatchShare;
        [SerializeField] private float patchSizeMetres = GroundWearSettings.DefaultPatchSizeMetres;
        [SerializeField] private float maxReliefMetres = GroundWearSettings.DefaultMaxReliefMetres;
        [SerializeField] private float kerbKeptShare = GroundWearSettings.DefaultKerbKeptShare;

        public static GroundWearSettings Load()
        {
            return ConfigFile.Read<GroundWearConfig>(FileName).ToSettings();
        }

        public GroundWearSettings ToSettings()
        {
            try
            {
                return new GroundWearSettings()
                    .WithEdges(edgeReachMetres)
                    .WithPatches(soilPatchShare, grassPatchShare, patchSizeMetres)
                    .WithRelief(maxReliefMetres)
                    .WithKerbs(kerbKeptShare);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
