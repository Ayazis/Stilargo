using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// A scripted set of screenshots for reviewing the look of a build (<c>PhotoTour.json</c>). It only runs when the
    /// exe is started with an output folder; the game then quits after the last picture.
    /// </summary>
    public sealed class PhotoTourSettings
    {
        public const float DefaultWarmupSeconds = 20f;
        public const float DefaultSettleSeconds = 2f;
        public const bool DefaultIsFogLifted = true;

        private PhotoTourSettings()
        {
            Shots = Array.Empty<IPhotoShot>();
            WarmupSeconds = DefaultWarmupSeconds;
            SettleSeconds = DefaultSettleSeconds;
            ShowcaseCopies = ShowcaseCopies.None;
        }

        private PhotoTourSettings(PhotoTourSettings basis)
        {
            OutputFolder = basis.OutputFolder;
            WarmupSeconds = basis.WarmupSeconds;
            SettleSeconds = basis.SettleSeconds;
            Shots = basis.Shots;
            IsFogLifted = basis.IsFogLifted;
            LightingPresetName = basis.LightingPresetName;
            GraphicsPresetName = basis.GraphicsPresetName;
            IsHudHidden = basis.IsHudHidden;
            VisionPoints = basis.VisionPoints;
            IsStartHouseOpened = basis.IsStartHouseOpened;
            IsDoorShowcase = basis.IsDoorShowcase;
            StartHouseView = basis.StartHouseView;
            IsSoundShowcase = basis.IsSoundShowcase;
            IsPharmacyScenario = basis.IsPharmacyScenario;
            IsWaterShowcase = basis.IsWaterShowcase;
            Soldier = basis.Soldier;
            IsRemainsYardShown = basis.IsRemainsYardShown;
            ShowcaseCopies = basis.ShowcaseCopies;
        }

        public PhotoTourSettings(string outputFolder, float warmupSeconds, float settleSeconds, IEnumerable<IPhotoShot> shots)
        {
            if (string.IsNullOrWhiteSpace(outputFolder))
            {
                throw new ArgumentException("An output folder is required.", nameof(outputFolder));
            }

            if (!(warmupSeconds >= 0f) || float.IsInfinity(warmupSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(warmupSeconds), warmupSeconds, "Must be zero or more.");
            }

            if (!(settleSeconds > 0f) || float.IsInfinity(settleSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(settleSeconds), settleSeconds, "Must be above zero, so exposure and anti-aliasing settle.");
            }

            IPhotoShot[] list = (shots ?? throw new ArgumentNullException(nameof(shots))).ToArray();
            if (list.Length == 0 || list.Any(shot => shot == null))
            {
                throw new ArgumentException("At least one shot is required, and none may be missing.", nameof(shots));
            }

            if (list.Select(shot => shot.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Length)
            {
                throw new ArgumentException("Shot names must be unique: each names a screenshot file.", nameof(shots));
            }

            OutputFolder = outputFolder;
            WarmupSeconds = warmupSeconds;
            SettleSeconds = settleSeconds;
            Shots = list;
            ShowcaseCopies = ShowcaseCopies.None;
        }

        /// <summary>No tour: the normal game.</summary>
        public static PhotoTourSettings Off { get; } = new PhotoTourSettings();

        public bool IsRequested => OutputFolder != null;

        public string OutputFolder { get; }

        /// <summary>Time after loading before the first picture, so streaming, exposure and the fog have settled.</summary>
        public float WarmupSeconds { get; }

        /// <summary>Time at each pose before its picture, for temporal anti-aliasing and exposure.</summary>
        public float SettleSeconds { get; }

        public IReadOnlyList<IPhotoShot> Shots { get; }

        /// <summary>True when the player's fog of war is lifted for the tour, so the whole town shows.</summary>
        public bool IsFogLifted { get; private set; }

        /// <summary>True when the shots are rendered without the HUD and other overlays, showing only the scene.</summary>
        public bool IsHudHidden { get; private set; }

        /// <summary>The same tour with the fog of war lifted, or kept.</summary>
        public PhotoTourSettings WithFogLifted(bool isFogLifted)
        {
            return new PhotoTourSettings(this) { IsFogLifted = isFogLifted };
        }

        /// <summary>The same tour with the HUD left out of the shots, or kept in.</summary>
        public PhotoTourSettings WithHudHidden(bool isHudHidden)
        {
            return new PhotoTourSettings(this) { IsHudHidden = isHudHidden };
        }

        /// <summary>Spots kept explored during the tour; none unless <see cref="WithVisionPoints"/> is called.</summary>
        public IReadOnlyList<TourVisionPoint> VisionPoints { get; private set; } = Array.Empty<TourVisionPoint>();

        public PhotoTourSettings WithVisionPoints(IEnumerable<TourVisionPoint> points)
        {
            return new PhotoTourSettings(this) { VisionPoints = (points ?? throw new ArgumentNullException(nameof(points))).ToArray() };
        }

        /// <summary>True when the start house's furniture is shown opened, with its loot.</summary>
        public bool IsStartHouseOpened { get; private set; }

        /// <summary>Puts the start house's doors in every look they have (open, shut, damaged, broken, barricaded) for the shots.</summary>
        public bool IsDoorShowcase { get; private set; }

        public PhotoTourSettings WithDoorShowcase(bool isShowcase)
        {
            return new PhotoTourSettings(this) { IsDoorShowcase = isShowcase };
        }

        /// <summary>Lets the first soldier keep making noise, so the shots show sound waves.</summary>
        public bool IsSoundShowcase { get; private set; }

        public PhotoTourSettings WithSoundShowcase(bool isShowcase)
        {
            return new PhotoTourSettings(this) { IsSoundShowcase = isShowcase };
        }

        /// <summary>Keeps things falling into the water where the camera looks and rows a boat there.</summary>
        public bool IsWaterShowcase { get; private set; }

        public PhotoTourSettings WithWaterShowcase(bool isShowcase)
        {
            return new PhotoTourSettings(this) { IsWaterShowcase = isShowcase };
        }

        /// <summary>Lays every model of the remains out in rows south of the map, each to be judged by itself.</summary>
        public bool IsRemainsYardShown { get; private set; }

        public PhotoTourSettings WithRemainsYard(bool isShown)
        {
            return new PhotoTourSettings(this) { IsRemainsYardShown = isShown };
        }

        /// <summary>True when the tour shoots the Pharmacy scenario instead of the normal match.</summary>
        public bool IsPharmacyScenario { get; private set; }

        public PhotoTourSettings WithPharmacyScenario(bool isScenario)
        {
            return new PhotoTourSettings(this) { IsPharmacyScenario = isScenario };
        }

        /// <summary>Where the first soldier stands for the shots; null leaves them where the match starts.</summary>
        public TourSoldier Soldier { get; private set; }

        public PhotoTourSettings WithSoldier(TourSoldier soldier)
        {
            return new PhotoTourSettings(this) { Soldier = soldier };
        }

        /// <summary>How the start house is shown: as in a match, or pinned closed or open on one floor.</summary>
        public StartHouseView StartHouseView { get; private set; }

        public PhotoTourSettings WithStartHouseView(StartHouseView view)
        {
            return new PhotoTourSettings(this) { StartHouseView = view };
        }

        public PhotoTourSettings WithStartHouseOpened(bool isOpened)
        {
            return new PhotoTourSettings(this) { IsStartHouseOpened = isOpened };
        }

        /// <summary>
        /// The lighting preset every tour runs under, so shots of different builds compare; null keeps the match's own
        /// choice from <c>Lighting.json</c>.
        /// </summary>
        public string LightingPresetName { get; private set; }

        /// <summary>The same tour under the named lighting preset, or the match's own choice for null or empty.</summary>
        public PhotoTourSettings WithLightingPreset(string presetName)
        {
            return new PhotoTourSettings(this) { LightingPresetName = string.IsNullOrWhiteSpace(presetName) ? null : presetName };
        }

        /// <summary>
        /// The graphics preset the tour renders with, so frame times compare whatever the player picked; null uses the
        /// player's own graphics choices.
        /// </summary>
        public string GraphicsPresetName { get; private set; }

        /// <summary>The same tour under the named graphics preset, or the player's own choices for null or empty.</summary>
        public PhotoTourSettings WithGraphicsPreset(string presetName)
        {
            return new PhotoTourSettings(this) { GraphicsPresetName = string.IsNullOrWhiteSpace(presetName) ? null : presetName };
        }

        /// <summary>Buildings that show the showcase house's model for this tour (<see cref="Rendering.ShowcaseCopies"/>).</summary>
        public ShowcaseCopies ShowcaseCopies { get; private set; }

        /// <summary>The same tour with the showcase house's model also standing on <paramref name="copies"/>.</summary>
        public PhotoTourSettings WithShowcaseCopies(ShowcaseCopies copies)
        {
            return new PhotoTourSettings(this) { ShowcaseCopies = copies ?? throw new ArgumentNullException(nameof(copies)) };
        }
    }
}
