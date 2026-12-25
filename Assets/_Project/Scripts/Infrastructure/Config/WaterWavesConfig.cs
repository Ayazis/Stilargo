using System;
using Stilargo.Core.Water;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of <c>WaterWaves.json</c>; see <see cref="WaterWavesSettings"/>. Splashes left out keep their defaults.
    /// </summary>
    [Serializable]
    public sealed class WaterWavesConfig
    {
        public const string FileName = "WaterWaves.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float depthMetres = WaterWavesSettings.DefaultDepthMetres;
        [SerializeField] private float dampingPerSecond = WaterWavesSettings.DefaultDampingPerSecond;
        [SerializeField] private float rippleDampingSquareMetresPerSecond = WaterWavesSettings.DefaultRippleDampingSquareMetresPerSecond;
        [SerializeField] private float windWaveHeightMetres = WaterWavesSettings.DefaultWindWaveHeightMetres;
        [SerializeField] private float windWaveLengthMetres = WaterWavesSettings.DefaultWindWaveLengthMetres;
        [SerializeField] private float windowMetres = WaterWavesSettings.DefaultWindowMetres;
        [SerializeField] private float highCellMetres = WaterWavesSettings.DefaultHighCellMetres;
        [SerializeField] private float ultraCellMetres = WaterWavesSettings.DefaultUltraCellMetres;
        [SerializeField] private float slopeStrength = WaterWavesSettings.DefaultSlopeStrength;
        [SerializeField] private float foamSeconds = WaterWavesSettings.DefaultFoamSeconds;
        [SerializeField] private float duckweedClosesSeconds = WaterWavesSettings.DefaultDuckweedClosesSeconds;
        [SerializeField] private float boatDraughtMetres = WaterWavesSettings.DefaultBoatDraughtMetres;
        [SerializeField] private float boatRockingSeconds = WaterWavesSettings.DefaultBoatRockingSeconds;
        [SerializeField] private float boatRockingDamping = WaterWavesSettings.DefaultBoatRockingDamping;
        [SerializeField] private float bottleFloatsSeconds = WaterWavesSettings.DefaultBottleFloatsSeconds;
        [SerializeField] private SplashEntry[] splashes = Array.Empty<SplashEntry>();

        public static WaterWavesSettings Load()
        {
            return ConfigFile.Read<WaterWavesConfig>(FileName).ToSettings();
        }

        public WaterWavesSettings ToSettings()
        {
            try
            {
                WaterWavesSettings settings = new WaterWavesSettings()
                    .WithWaves(depthMetres, dampingPerSecond, rippleDampingSquareMetresPerSecond)
                    .WithWind(windWaveHeightMetres, windWaveLengthMetres)
                    .WithDetail(windowMetres, highCellMetres, ultraCellMetres)
                    .WithSurface(slopeStrength, foamSeconds, duckweedClosesSeconds)
                    .WithFloating(new FloatSettings(boatDraughtMetres, boatRockingSeconds, boatRockingDamping), bottleFloatsSeconds);
                foreach (SplashEntry splash in splashes)
                {
                    settings.WithSplash(splash.Kind, splash.ToSettings());
                }

                return settings;
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
