using System;
using System.IO;
using System.Linq;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of <c>PhotoTour.json</c>. The tour runs only when the exe is started with
    /// <c>-photoTour &lt;folder&gt;</c>; otherwise the file is not read and the game plays normally.
    /// </summary>
    [Serializable]
    public sealed class PhotoTourConfig
    {
        public const string FileName = "PhotoTour.json";
        public const string CommandLineFlag = "-photoTour";

        /// <summary>Optional: a tour file to read instead of the shipped <see cref="FileName"/>, for one-off reviews.</summary>
        public const string FileCommandLineFlag = "-photoTourFile";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float warmupSeconds = PhotoTourSettings.DefaultWarmupSeconds;
        [SerializeField] private float settleSeconds = PhotoTourSettings.DefaultSettleSeconds;
        [SerializeField] private bool isFogLifted = PhotoTourSettings.DefaultIsFogLifted;
        [SerializeField] private string lightingPresetName = string.Empty;
        [SerializeField] private string graphicsPresetName = string.Empty;
        [SerializeField] private bool isHudHidden;
        [SerializeField] private bool isStartHouseOpened;
        [SerializeField] private bool isDoorShowcase;
        [SerializeField] private string startHouseView = nameof(StartHouseView.AsPlayed);
        [SerializeField] private bool isSoundShowcase;
        [SerializeField] private string waterShowcase = EnumKeys.KeyOf(WaterShowcaseKind.None);
        [SerializeField] private bool isPharmacyScenario;
        [SerializeField] private bool isRemainsYardShown;
        [SerializeField] private TourSoldierEntry soldier = new TourSoldierEntry();

        // Optional: the showcase house's model also stands on this many buildings round showcaseCopiesAroundBuilding
        // (ShowcaseCopies), to measure a district of ruins. 0 leaves every building as it is.
        [SerializeField] private int showcaseCopies;
        [SerializeField] private int showcaseCopiesAroundBuilding;
        [SerializeField] private TourVisionPointEntry[] visionPoints = Array.Empty<TourVisionPointEntry>();
        [SerializeField] private PhotoPoseEntry[] poses = Array.Empty<PhotoPoseEntry>();

        public static PhotoTourSettings Load()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            string folder = FolderFrom(arguments);
            if (folder == null)
            {
                return PhotoTourSettings.Off;
            }

            string tourFile = ValueAfter(arguments, FileCommandLineFlag);
            PhotoTourConfig config = tourFile == null ? ConfigFile.Read<PhotoTourConfig>(FileName) : ConfigFile.ReadFrom<PhotoTourConfig>(Path.GetFullPath(tourFile));
            return config.ToSettings(Path.GetFullPath(folder));
        }

        /// <summary>The folder after <see cref="CommandLineFlag"/>, or null when the flag is absent.</summary>
        public static string FolderFrom(string[] arguments)
        {
            return ValueAfter(arguments, CommandLineFlag);
        }

        // The argument after flag, or null when the flag is absent.
        private static string ValueAfter(string[] arguments, string flag)
        {
            int index = Array.IndexOf(arguments, flag);
            if (index < 0)
            {
                return null;
            }

            if (index + 1 >= arguments.Length)
            {
                throw new InvalidOperationException($"{flag} needs a path after it.");
            }

            return arguments[index + 1];
        }

        private StartHouseView ParsedView()
        {
            return Enum.TryParse(startHouseView, true, out StartHouseView view) && Enum.IsDefined(typeof(StartHouseView), view)
                ? view
                : throw new ArgumentException($"startHouseView '{startHouseView}' is not one of {string.Join(", ", Enum.GetNames(typeof(StartHouseView)))}.");
        }

        public PhotoTourSettings ToSettings(string outputFolder)
        {
            try
            {
                return new PhotoTourSettings(outputFolder, warmupSeconds, settleSeconds, poses.Select(pose => pose.ToShot()))
                    .WithFogLifted(isFogLifted)
                    .WithLightingPreset(lightingPresetName)
                    .WithGraphicsPreset(graphicsPresetName)
                    .WithHudHidden(isHudHidden)
                    .WithVisionPoints(visionPoints.Select(point => point.ToPoint()))
                    .WithStartHouseOpened(isStartHouseOpened)
                    .WithDoorShowcase(isDoorShowcase)
                    .WithStartHouseView(ParsedView())
                    .WithSoundShowcase(isSoundShowcase)
                    .WithWaterShowcase(EnumKeys.Parse<WaterShowcaseKind>(waterShowcase, nameof(waterShowcase)))
                    .WithPharmacyScenario(isPharmacyScenario)
                    .WithRemainsYard(isRemainsYardShown)
                    .WithSoldier(soldier.ToSoldier())
                    .WithShowcaseCopies(showcaseCopies == 0 ? ShowcaseCopies.None : new ShowcaseCopies(showcaseCopies, showcaseCopiesAroundBuilding));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
