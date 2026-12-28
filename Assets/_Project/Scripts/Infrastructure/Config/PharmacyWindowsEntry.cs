using System;
using Stilargo.Core.Interiors.BreakIns;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>windows</c> part of <c>Pharmacy.json</c>: how long windows hold and how mutants pick one.</summary>
    [Serializable]
    public sealed class PharmacyWindowsEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float hitPoints = WindowSettings.DefaultHitPoints;
        [SerializeField] private float barricadeHitPoints = WindowSettings.DefaultBarricadeHitPoints;
        [SerializeField] private float climberShare = WindowSettings.DefaultClimberShare;
        [SerializeField] private float climbSeconds = WindowSettings.DefaultClimbSeconds;
        [SerializeField] private float climbNoiseMetres = WindowSettings.DefaultClimbNoiseMetres;
        [SerializeField] private float boardedDetourMetres = WindowSettings.DefaultBoardedDetourMetres;
        [SerializeField] private float crowdDetourMetres = WindowSettings.DefaultCrowdDetourMetres;
        [SerializeField] private float soldierDetourMetres = WindowSettings.DefaultSoldierDetourMetres;

        public WindowSettings ToSettings()
        {
            return new WindowSettings()
                .WithStrength(hitPoints, barricadeHitPoints)
                .WithClimbing(climberShare, climbSeconds)
                .WithClimbNoise(climbNoiseMetres)
                .WithDetours(boardedDetourMetres, crowdDetourMetres)
                .WithSoldierDetour(soldierDetourMetres);
        }
    }
}
