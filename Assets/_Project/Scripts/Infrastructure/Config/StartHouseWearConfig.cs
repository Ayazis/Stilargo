using System;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>StartHouseWear.json</c>; see <see cref="WallWearSettings"/>.</summary>
    [Serializable]
    public sealed class StartHouseWearConfig
    {
        public const string FileName = "StartHouseWear.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float groundPlasterShare = WallWearSettings.DefaultGroundPlasterShare;
        [SerializeField] private float upperPlasterShare = WallWearSettings.DefaultUpperPlasterShare;
        [SerializeField] private float shortestSheetMetres = WallWearSettings.DefaultShortestSheetMetres;
        [SerializeField] private float longestSheetMetres = WallWearSettings.DefaultLongestSheetMetres;
        [SerializeField] private float roofRunoffShare = WallWearSettings.DefaultRoofRunoffShare;
        [SerializeField] private float sillRunoffShare = WallWearSettings.DefaultSillRunoffShare;
        [SerializeField] private float footDampShare = WallWearSettings.DefaultFootDampShare;
        [SerializeField] private float wallHoleShare = WallWearSettings.DefaultWallHoleShare;
        [SerializeField] private float innerWallHoleShare = WallWearSettings.DefaultInnerWallHoleShare;
        [SerializeField] private float floorHoleShare = WallWearSettings.DefaultFloorHoleShare;
        [SerializeField] private float floorHoleOverhangMetres = WallWearSettings.DefaultFloorHoleOverhangMetres;

        public static WallWearSettings Load()
        {
            return ConfigFile.Read<StartHouseWearConfig>(FileName).ToSettings();
        }

        public WallWearSettings ToSettings()
        {
            try
            {
                return new WallWearSettings()
                    .WithPlaster(groundPlasterShare, upperPlasterShare)
                    .WithSheets(shortestSheetMetres, longestSheetMetres)
                    .WithStains(roofRunoffShare, sillRunoffShare, footDampShare)
                    .WithHoles(wallHoleShare, innerWallHoleShare, floorHoleShare)
                    .WithFloorHoleOverhang(floorHoleOverhangMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
