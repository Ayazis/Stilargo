using System;
using Stilargo.Core.Mutants;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    [Serializable]
    public sealed class SightConesConfig
    {
        public const string FileName = "SightCones.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = SightConeSettings.DefaultIsEnabled;
        [SerializeField] private float showDistanceMetres = SightConeSettings.DefaultShowDistanceMetres;
        [SerializeField] private int raysPerCone = SightConeSettings.DefaultRaysPerCone;
        [SerializeField] private float refreshIntervalSeconds = SightConeSettings.DefaultRefreshIntervalSeconds;
        [SerializeField] private float opacity = SightConeSettings.DefaultOpacity;
        [SerializeField] private float unnoticedOpacityShare = SightConeSettings.DefaultUnnoticedOpacityShare;

        public static SightConeSettings Load()
        {
            return ConfigFile.Read<SightConesConfig>(FileName).ToSettings();
        }

        public SightConeSettings ToSettings()
        {
            try
            {
                return new SightConeSettings()
                    .SwitchedTo(isEnabled)
                    .WithShowDistance(showDistanceMetres)
                    .WithTracing(raysPerCone, refreshIntervalSeconds)
                    .WithLook(opacity, unnoticedOpacityShare);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
