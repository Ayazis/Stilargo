using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// One entry of <c>PhotoTour.json</c> → <c>poses</c>: a fixed view at a map focus, or, with
    /// <c>buildingIndex</c> 0 or more, a view framed on that building's <c>subject</c> ("front" or "roof"); there
    /// <c>heightMetres</c> counts from the aimed-at point and <c>yawDegrees</c> swings the camera around it. The tour
    /// logs every building's index when it starts.
    /// </summary>
    [Serializable]
    public sealed class PhotoPoseEntry
    {
        private const float DefaultHeightMetres = 40f;
        private const float DefaultPitchDegrees = 50f;
        private const int NoBuilding = -1;

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private float focusEastMetres;
        [SerializeField] private float focusNorthMetres;
        [SerializeField] private float heightMetres = DefaultHeightMetres;
        [SerializeField] private float pitchDegrees = DefaultPitchDegrees;
        [SerializeField] private float yawDegrees;
        [SerializeField] private int buildingIndex = NoBuilding;
        [SerializeField] private string subject = nameof(PhotoSubject.Front);

        public IPhotoShot ToShot()
        {
            if (buildingIndex == NoBuilding)
            {
                return new PhotoPose(name, focusEastMetres, focusNorthMetres, heightMetres, pitchDegrees, yawDegrees);
            }

            if (!Enum.TryParse(subject, true, out PhotoSubject parsed))
            {
                throw new ArgumentException($"Shot '{name}': subject '{subject}' must be one of {string.Join(", ", Enum.GetNames(typeof(PhotoSubject)))}.");
            }

            return new BuildingShot(name, buildingIndex, parsed).WithCamera(heightMetres, pitchDegrees).WithYawOffset(yawDegrees);
        }
    }
}
