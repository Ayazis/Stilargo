using System;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>way</c> part of <c>Pharmacy.json</c>: thickets and patrols between the two houses.</summary>
    [Serializable]
    public sealed class PharmacyWayEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float clearOfHousesMetres = WaySettings.DefaultClearOfHousesMetres;
        [SerializeField] private float thicketSpacingMetres = WaySettings.DefaultThicketSpacingMetres;
        [SerializeField] private float thicketLengthMetres = WaySettings.DefaultThicketLengthMetres;
        [SerializeField] private float thicketDepthMetres = WaySettings.DefaultThicketDepthMetres;
        [SerializeField] private float thicketHeightMetres = WaySettings.DefaultThicketHeightMetres;
        [SerializeField] private int patrolCount = WaySettings.DefaultPatrolCount;
        [SerializeField] private float patrolBeatMetres = WaySettings.DefaultPatrolBeatMetres;

        public WaySettings ToSettings()
        {
            return new WaySettings()
                .WithClearance(clearOfHousesMetres)
                .WithThickets(thicketSpacingMetres, thicketLengthMetres, thicketDepthMetres)
                .WithThicketHeight(thicketHeightMetres)
                .WithPatrols(patrolCount, patrolBeatMetres);
        }
    }
}
