using System;
using Stilargo.Core.Water;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>WaterWaves.json</c>'s <c>splashes</c>. Kind: pebble, bottle or bullet.</summary>
    [Serializable]
    public sealed class SplashEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string kind = string.Empty;
        [SerializeField] private float radiusMetres;
        [SerializeField] private float depthMetres;
        [SerializeField] private int droplets;
        [SerializeField] private float spraySpeedMetresPerSecond = 1f;

        public SplashKind Kind => EnumKeys.Parse<SplashKind>(kind, nameof(kind));

        public SplashSettings ToSettings()
        {
            return new SplashSettings(radiusMetres, depthMetres).WithSpray(droplets, spraySpeedMetresPerSecond);
        }
    }
}
