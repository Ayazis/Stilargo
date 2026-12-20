using System;
using Stilargo.Core.Camera;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Camera.json</c>; see <see cref="CameraLimits"/>.</summary>
    [Serializable]
    public sealed class CameraConfig
    {
        public const string FileName = "Camera.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float minHeightMetres = CameraLimits.DefaultMinHeightMetres;
        [SerializeField] private float maxHeightMetres = CameraLimits.DefaultMaxHeightMetres;
        [SerializeField] private float startHeightMetres = CameraLimits.DefaultStartHeightMetres;
        [SerializeField] private float minTiltDegrees = CameraLimits.DefaultMinTiltDegrees;
        [SerializeField] private float maxTiltDegrees = CameraLimits.DefaultMaxTiltDegrees;

        public static CameraLimits Load()
        {
            return ConfigFile.Read<CameraConfig>(FileName).ToLimits();
        }

        public CameraLimits ToLimits()
        {
            try
            {
                return new CameraLimits()
                    .WithHeight(minHeightMetres, maxHeightMetres)
                    .WithStartHeight(startHeightMetres)
                    .WithTilt(minTiltDegrees, maxTiltDegrees);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
