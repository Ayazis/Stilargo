using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>building</c> part of <c>Pharmacy.json</c>. Defaults match a new <see cref="PharmacyBuildingSettings"/>.</summary>
    [Serializable]
    public sealed class PharmacyBuildingEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int seed = PharmacyBuildingSettings.DefaultSeed;
        [SerializeField] private int widthCells = PharmacyBuildingSettings.DefaultWidthCells;
        [SerializeField] private int depthCells = PharmacyBuildingSettings.DefaultDepthCells;
        [SerializeField] private int storeys = PharmacyBuildingSettings.DefaultStoreys;
        [SerializeField] private int minRoomCells = PharmacyBuildingSettings.DefaultMinRoomCells;
        [SerializeField] private int maxRoomCells = PharmacyBuildingSettings.DefaultMaxRoomCells;
        [SerializeField] private float minDistanceFromStartHouseMetres = PharmacyBuildingSettings.DefaultMinDistanceMetres;
        [SerializeField] private string interiorTemplate = PharmacyBuildingSettings.DefaultTemplateKey;
        [SerializeField] private int bandageCount = HouseStock.DefaultBandages;
        [SerializeField] private int bottleCount = HouseStock.DefaultBottles;
        [SerializeField] private int plankCount = HouseStock.DefaultPlanks;

        public PharmacyBuildingSettings ToSettings()
        {
            return new PharmacyBuildingSettings()
                .WithSeed(seed)
                .WithSize(widthCells, depthCells, storeys)
                .WithRoomCells(minRoomCells, maxRoomCells)
                .WithMinDistance(minDistanceFromStartHouseMetres)
                .WithTemplate(interiorTemplate)
                .WithStock(new HouseStock(bandageCount, bottleCount, plankCount));
        }
    }
}
