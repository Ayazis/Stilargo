using System;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>start</c> part of <c>Pharmacy.json</c>: which part of the scenario to begin with.</summary>
    [Serializable]
    public sealed class PharmacyStartEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string place = nameof(StartPlace.House);
        [SerializeField] private int soldiers = 1;

        public ScenarioStart ToStart()
        {
            return ScenarioStart.Parse(place, soldiers);
        }
    }
}
