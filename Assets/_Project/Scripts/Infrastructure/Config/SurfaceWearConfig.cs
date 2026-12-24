using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>SurfaceWear.json</c>; see <see cref="SurfaceWearSettings"/>.</summary>
    [Serializable]
    public sealed class SurfaceWearConfig
    {
        public const string FileName = "SurfaceWear.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float dampShare = SurfaceWearSettings.DefaultDampShare;
        [SerializeField] private float pavingBrightness = SurfaceWearSettings.DefaultPavingBrightness;
        [SerializeField] private float puddleShift = SurfaceWearSettings.DefaultPuddleShift;
        [SerializeField] private float puddleSmoothness = SurfaceWearSettings.DefaultPuddleSmoothness;

        public static SurfaceWearSettings Load()
        {
            return ConfigFile.Read<SurfaceWearConfig>(FileName).ToSettings();
        }

        public SurfaceWearSettings ToSettings()
        {
            try
            {
                return new SurfaceWearSettings(dampShare, pavingBrightness).WithPuddles(puddleShift, puddleSmoothness);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
