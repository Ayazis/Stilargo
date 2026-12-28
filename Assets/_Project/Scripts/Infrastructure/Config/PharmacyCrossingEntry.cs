using System;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>crossing</c> part of <c>Pharmacy.json</c>: the rowing boat over the canal.</summary>
    [Serializable]
    public sealed class PharmacyCrossingEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float landingShare = PharmacySettings.DefaultBoatLandingShare;
        [SerializeField] private float crossingSeconds = PharmacySettings.DefaultBoatCrossingSeconds;
        [SerializeField] private float boardingSeconds = PharmacySettings.DefaultBoatBoardingSeconds;

        public PharmacySettings ApplyTo(PharmacySettings settings)
        {
            return settings.WithCrossing(landingShare, crossingSeconds, boardingSeconds);
        }
    }
}
