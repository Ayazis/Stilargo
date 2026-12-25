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
        [SerializeField] private string gear = nameof(TourGear.AsPlayed);

        /// <summary>The soldier's place, or null when the file sets none.</summary>
        public TourSoldier ToSoldier()
        {
            return isPlaced ? new TourSoldier(eastMetres, northMetres, floor, headingDegrees).WithFlashlight(hasFlashlight).WithGear(ParsedGear()) : null;
        }

        private TourGear ParsedGear()
        {
            return Enum.TryParse(gear, false, out TourGear parsed) && Enum.IsDefined(typeof(TourGear), parsed)
                ? parsed
                : throw new ArgumentException($"The soldier's gear '{gear}' is not one of {string.Join(", ", Enum.GetNames(typeof(TourGear)))}.");
        }
    }
}
