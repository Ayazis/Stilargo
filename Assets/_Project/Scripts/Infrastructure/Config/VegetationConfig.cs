using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Vegetation.json</c>; see <see cref="VegetationSettings"/>.</summary>
    [Serializable]
    public sealed class VegetationConfig
    {
        public const string FileName = "Vegetation.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float parkTreeSpacingMetres = VegetationSettings.DefaultParkTreeSpacingMetres;
        [SerializeField] private float gardenSquareMetresPerTree = VegetationSettings.DefaultGardenSquareMetresPerTree;
        [SerializeField] private float treeSizeVariation = VegetationSettings.DefaultTreeSizeVariation;
        [SerializeField] private bool doFieldsCastShadows = VegetationSettings.DefaultDoFieldsCastShadows;

        public static VegetationSettings Load()
        {
            return ConfigFile.Read<VegetationConfig>(FileName).ToSettings();
        }

        public VegetationSettings ToSettings()
        {
            try
            {
                return new VegetationSettings()
                    .WithParkTreeSpacing(parkTreeSpacingMetres)
                    .WithGardenTreeArea(gardenSquareMetresPerTree)
                    .WithTreeSizeVariation(treeSizeVariation)
                    .WithFieldShadows(doFieldsCastShadows);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
