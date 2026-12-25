using System;
using Stilargo.Core.Fog;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Vision.json</c>. Defaults match a new <see cref="VisionSettings"/>.</summary>
    [Serializable]
    public sealed class VisionConfig
    {
        public const string FileName = "Vision.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float unitVisionRadiusMetres = VisionSettings.DefaultUnitVisionRadiusMetres;
        [SerializeField] private float eyeHeightMetres = VisionSettings.DefaultEyeHeightMetres;
        [SerializeField] private float sightMetresPerMetreOfHeight = VisionSettings.DefaultSightMetresPerMetreOfHeight;
        [SerializeField] private float maxVisionRadiusMetres = VisionSettings.DefaultMaxVisionRadiusMetres;
        [SerializeField] private int fogCellsPerCityCell = VisionSettings.DefaultFogCellsPerCityCell;
        [SerializeField] private float fogEdgeSoftnessMetres = VisionSettings.DefaultFogEdgeSoftnessMetres;
        [SerializeField] private float fogRefreshIntervalSeconds = VisionSettings.DefaultFogRefreshIntervalSeconds;
        [SerializeField] private float fogMillisecondsPerFrame = VisionSettings.DefaultFogMillisecondsPerFrame;
        [SerializeField] private bool isViewEndedAtFog = true;

        public static VisionSettings Load()
        {
            return ConfigFile.Read<VisionConfig>(FileName).ToSettings();
        }

        public VisionSettings ToSettings()
        {
            try
            {
                VisionSettings settings = new VisionSettings()
                    .WithUnitVision(unitVisionRadiusMetres, eyeHeightMetres)
                    .WithHeightBonus(sightMetresPerMetreOfHeight, maxVisionRadiusMetres)
                    .WithFogResolution(fogCellsPerCityCell)
                    .WithFogEdgeSoftness(fogEdgeSoftnessMetres)
                    .WithFogRefreshInterval(fogRefreshIntervalSeconds)
                    .WithFogMillisecondsPerFrame(fogMillisecondsPerFrame);
                return isViewEndedAtFog ? settings : settings.SeeingBeyondFog();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
