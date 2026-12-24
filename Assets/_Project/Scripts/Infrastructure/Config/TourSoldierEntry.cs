using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The optional <c>soldier</c> part of a photo tour file; left out, the soldier stands where the match starts.</summary>
    [Serializable]
    public sealed class TourSoldierEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isPlaced;
        [SerializeField] private float eastMetres;
        [SerializeField] private float northMetres;
        [SerializeField] private int floor;
        [SerializeField] private float headingDegrees;
        [SerializeField] private bool hasFlashlight;

        /// <summary>The soldier's place, or null when the file sets none.</summary>
        public TourSoldier ToSoldier()
        {
            return isPlaced ? new TourSoldier(eastMetres, northMetres, floor, headingDegrees).WithFlashlight(hasFlashlight) : null;
        }
    }
}
