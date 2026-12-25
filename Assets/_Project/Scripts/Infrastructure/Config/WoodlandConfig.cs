using System;
using Stilargo.Core.City.Growth;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Woodland.json</c>; see <see cref="WoodlandSettings"/>.</summary>
    [Serializable]
    public sealed class WoodlandConfig
    {
        public const string FileName = "Woodland.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = WoodlandSettings.DefaultIsEnabled;
        [SerializeField] private float treeSpacingMetres = WoodlandSettings.DefaultTreeSpacingMetres;
        [SerializeField] private float maxCrownShare = WoodlandSettings.DefaultMaxCrownShare;
        [SerializeField] private float gladeShare = WoodlandSettings.DefaultGladeShare;
        [SerializeField] private float gladeSizeMetres = WoodlandSettings.DefaultGladeSizeMetres;
        [SerializeField] private float squareEdgeMetres = WoodlandSettings.DefaultSquareEdgeMetres;
        [SerializeField] private float streetTreeSpacingMetres = WoodlandSettings.DefaultStreetTreeSpacingMetres;
        [SerializeField] private float junctionClearanceMetres = WoodlandSettings.DefaultJunctionClearanceMetres;
        [SerializeField] private float lampClearanceMetres = WoodlandSettings.DefaultLampClearanceMetres;
        [SerializeField] private float doorClearanceMetres = WoodlandSettings.DefaultDoorClearanceMetres;
        [SerializeField] private float entryClearanceMetres = WoodlandSettings.DefaultEntryClearanceMetres;
        [SerializeField] private float seeThroughRadiusMetres = WoodlandSettings.DefaultSeeThroughRadiusMetres;

        public static WoodlandSettings Load()
        {
            return ConfigFile.Read<WoodlandConfig>(FileName).ToSettings();
        }

        public WoodlandSettings ToSettings()
        {
            try
            {
                return new WoodlandSettings()
                    .Enabled(isEnabled)
                    .WithTrees(treeSpacingMetres, maxCrownShare)
                    .WithGlades(gladeShare, gladeSizeMetres)
                    .WithSquares(squareEdgeMetres)
                    .WithSeeThroughCrowns(seeThroughRadiusMetres)
                    .WithStreets(streetTreeSpacingMetres, junctionClearanceMetres)
                    .KeepingClear(lampClearanceMetres, doorClearanceMetres, entryClearanceMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
