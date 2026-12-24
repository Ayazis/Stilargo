using System;
using Stilargo.Core.Scenarios.Tutorial;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>tutorial</c> part of <c>Pharmacy.json</c>: whether hints explain the game, and for how long.</summary>
    [Serializable]
    public sealed class PharmacyTutorialEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = TutorialSettings.DefaultIsEnabled;
        [SerializeField] private float optionalHintSeconds = TutorialSettings.DefaultOptionalHintSeconds;

        public TutorialSettings ToSettings()
        {
            return new TutorialSettings()
                .SwitchedTo(isEnabled)
                .WithOptionalHints(optionalHintSeconds);
        }
    }
}
