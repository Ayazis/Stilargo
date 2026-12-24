using System;
using Stilargo.Core.Mutants;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>flashlight</c> part of <c>Pharmacy.json</c>: how much the light gives its bearer away.</summary>
    [Serializable]
    public sealed class PharmacyFlashlightEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float visibilityMultiplier = LightSettings.DefaultVisibilityMultiplier;
        [SerializeField] private float noticeRangeMetres = LightSettings.DefaultNoticeRangeMetres;
        [SerializeField] private float noticeSeconds = LightSettings.DefaultNoticeSeconds;

        public LightSettings ToSettings()
        {
            return new LightSettings()
                .WithVisibility(visibilityMultiplier)
                .WithNotice(noticeRangeMetres, noticeSeconds);
        }
    }
}
