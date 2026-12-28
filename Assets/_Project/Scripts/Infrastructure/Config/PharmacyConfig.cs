using System;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Pharmacy.json</c>. Defaults match a new <see cref="PharmacySettings"/>.</summary>
    [Serializable]
    public sealed class PharmacyConfig
    {
        public const string FileName = "Pharmacy.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = PharmacySettings.DefaultIsEnabled;
        [SerializeField] private PharmacyStartEntry start = new PharmacyStartEntry();
        [SerializeField] private float startHealthFraction = PharmacySettings.DefaultStartHealthFraction;
        [SerializeField] private int bandageRoomNumber = PharmacySettings.DefaultBandageRoomNumber;
        [SerializeField] private int knifeRoomNumber = PharmacySettings.DefaultKnifeRoomNumber;
        [SerializeField] private int companionRoomNumber = PharmacySettings.DefaultCompanionRoomNumber;
        [SerializeField] private float companionSecondsPerStage = PharmacySettings.DefaultCompanionSecondsPerStage;
        [SerializeField] private float mutantInspectSeconds = PharmacySettings.DefaultMutantInspectSeconds;
        [SerializeField] private PharmacySiegeEntry siege = new PharmacySiegeEntry();
        [SerializeField] private PharmacyWindowsEntry windows = new PharmacyWindowsEntry();
        [SerializeField] private PharmacyStoreroomEntry storeroom = new PharmacyStoreroomEntry();
        [SerializeField] private PharmacyScavengerEntry scavenger = new PharmacyScavengerEntry();
        [SerializeField] private PharmacyCrossingEntry crossing = new PharmacyCrossingEntry();
        [SerializeField] private PharmacyWayEntry way = new PharmacyWayEntry();
        [SerializeField] private HiddenFindEntry[] hiddenFinds = Array.Empty<HiddenFindEntry>();
        [SerializeField] private PharmacyFlashlightEntry flashlight = new PharmacyFlashlightEntry();
        [SerializeField] private PharmacyTutorialEntry tutorial = new PharmacyTutorialEntry();
        [SerializeField] private PharmacyBuildingEntry building = new PharmacyBuildingEntry();

        public static PharmacySettings Load()
        {
            return ConfigFile.Read<PharmacyConfig>(FileName).ToSettings();
        }

        public PharmacySettings ToSettings()
        {
            try
            {
                return crossing.ApplyTo(new PharmacySettings())
                    .SwitchedTo(isEnabled)
                    .WithStart(start.ToStart())
                    .WithStartHealth(startHealthFraction)
                    .WithFinds(new FixedFinds(bandageRoomNumber, knifeRoomNumber))
                    .WithCompanionRoom(companionRoomNumber)
                    .WithCompanionDecline(companionSecondsPerStage)
                    .WithMutantInspecting(mutantInspectSeconds)
                    .WithSiege(siege.ToSettings())
                    .WithWindows(windows.ToSettings())
                    .WithStoreroom(storeroom.ToSettings())
                    .WithScavenger(scavenger.ToSettings())
                    .WithWay(way.ToSettings())
                    .WithHiddenFinds(hiddenFinds.Select(find => find.ToFind()))
                    .WithFlashlight(flashlight.ToSettings())
                    .WithTutorial(tutorial.ToSettings())
                    .WithBuilding(building.ToSettings());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
