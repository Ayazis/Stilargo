using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>PhotoTour.json</c> → <c>poses</c>.</summary>
    [Serializable]
    public sealed class PhotoPoseEntry
    {
        private const float DefaultHeightMetres = 40f;
        private const float DefaultPitchDegrees = 50f;

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private float focusEastMetres;
        [SerializeField] private float focusNorthMetres;
        [SerializeField] private float heightMetres = DefaultHeightMetres;
        [SerializeField] private float pitchDegrees = DefaultPitchDegrees;
        [SerializeField] private float yawDegrees;

        public PhotoPose ToPose()
        {
            return new PhotoPose(name, focusEastMetres, focusNorthMetres, heightMetres, pitchDegrees, yawDegrees);
        }
    }
}
