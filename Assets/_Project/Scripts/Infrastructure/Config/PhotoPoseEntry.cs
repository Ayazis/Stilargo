using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// One entry of <c>PhotoTour.json</c> → <c>poses</c>: a fixed view at a map focus, or, with
    /// <c>buildingIndex</c> 0 or more, a view framed on that building's <c>subject</c> ("front" or "roof"); there
    /// <c>heightMetres</c> counts from the aimed-at point and <c>yawDegrees</c> swings the camera around it. The tour
    /// logs every building's index when it starts. With <c>isShowcaseHouse</c> true the shot frames the showcase house
    /// (the test house outside the town) the same way, and <c>buildingIndex</c> must be left out.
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
        [SerializeField] private bool isShowcaseHouse;

        public IPhotoShot ToShot()
        {
            if (isShowcaseHouse && buildingIndex != NoBuilding)
            {
                throw new ArgumentException($"Shot '{name}': give either buildingIndex or isShowcaseHouse, not both.");
            }

            if (!isShowcaseHouse && buildingIndex == NoBuilding)
            {
                return new PhotoPose(name, focusEastMetres, focusNorthMetres, heightMetres, pitchDegrees, yawDegrees);
            }

            BuildingShot shot = isShowcaseHouse ? BuildingShot.OfShowcaseHouse(name, ParsedSubject()) : new BuildingShot(name, buildingIndex, ParsedSubject());
            return shot.WithCamera(heightMetres, pitchDegrees).WithYawOffset(yawDegrees);
        }

        private PhotoSubject ParsedSubject()
        {
            if (!Enum.TryParse(subject, true, out PhotoSubject parsed))
            {
                throw new ArgumentException($"Shot '{name}': subject '{subject}' must be one of {string.Join(", ", Enum.GetNames(typeof(PhotoSubject)))}.");
            }

            return parsed;
        }
    }
}
