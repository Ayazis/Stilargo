using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>StreetDetail.json</c>; see <see cref="StreetDetailSettings"/>.</summary>
    [Serializable]
    public sealed class StreetDetailConfig
    {
        public const string FileName = "StreetDetail.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float wallGrimeShare = StreetDetailSettings.DefaultWallGrimeShare;
        [SerializeField] private float puddleChancePerRoadCell = StreetDetailSettings.DefaultPuddleChancePerRoadCell;
        [SerializeField] private float stainChancePerRoadCell = StreetDetailSettings.DefaultStainChancePerRoadCell;
        [SerializeField] private float mossChancePerRoadCell = StreetDetailSettings.DefaultMossChancePerRoadCell;
        [SerializeField] private float minGroundDecalMetres = StreetDetailSettings.DefaultMinGroundDecalMetres;
        [SerializeField] private float maxGroundDecalMetres = StreetDetailSettings.DefaultMaxGroundDecalMetres;
        [SerializeField] private float clutterChancePerHouse = StreetDetailSettings.DefaultClutterChancePerHouse;
        [SerializeField] private float clutterOffsetMetres = StreetDetailSettings.DefaultClutterOffsetMetres;
        [SerializeField] private string[] clutterKinds = Array.Empty<string>();
        [SerializeField] private float chimneySmokeShare = StreetDetailSettings.DefaultChimneySmokeShare;
        [SerializeField] private float wallFootReachMetres = StreetDetailSettings.DefaultWallFootReachMetres;

        public static StreetDetailSettings Load()
        {
            return ConfigFile.Read<StreetDetailConfig>(FileName).ToSettings();
        }

        public StreetDetailSettings ToSettings()
        {
            try
            {
                var settings = new StreetDetailSettings()
                    .WithWallGrime(wallGrimeShare)
                    .WithGroundDecalChances(puddleChancePerRoadCell, stainChancePerRoadCell, mossChancePerRoadCell)
                    .WithGroundDecalSize(minGroundDecalMetres, maxGroundDecalMetres)
                    .WithClutter(clutterChancePerHouse, clutterOffsetMetres, clutterKinds)
                    .WithChimneySmoke(chimneySmokeShare)
                    .WithWallFoot(wallFootReachMetres);
                return isEnabled ? settings : settings.Disabled();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
