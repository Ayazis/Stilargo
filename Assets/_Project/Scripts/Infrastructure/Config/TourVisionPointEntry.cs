using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>PhotoTour.json</c> → <c>visionPoints</c>.</summary>
    [Serializable]
    public sealed class TourVisionPointEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float eastMetres;
        [SerializeField] private float northMetres;
        [SerializeField] private float radiusMetres;

        public TourVisionPoint ToPoint()
        {
            return new TourVisionPoint(eastMetres, northMetres, radiusMetres);
        }
    }
}
