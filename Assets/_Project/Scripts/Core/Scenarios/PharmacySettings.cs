using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Boats;
using Stilargo.Core.Capture;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Mutants;
using Stilargo.Core.Scenarios.Tutorial;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The Pharmacy scenario, loaded from <c>Pharmacy.json</c>: whether it is on, how hurt the first soldier starts and
    /// which rooms of the start house hold what. Room numbers count from 1, in the order the game numbers them.
    /// Defaults match the shipped file; every setter validates.
    /// </summary>
    public sealed class PharmacySettings
    {
        public const bool DefaultIsEnabled = true;
        public const float DefaultStartHealthFraction = 0.3f;
        public const int DefaultBandageRoomNumber = 3;
        public const int DefaultKnifeRoomNumber = 4;
        public const int DefaultCompanionRoomNumber = 3;
        public const float DefaultCompanionSecondsPerStage = 290f;
        public const float DefaultMutantInspectSeconds = 8f;
        public const float DefaultBoatLandingShare = 0.02f;
        public const float DefaultBoatCrossingSeconds = 22f;
        public const float DefaultBoatBoardingSeconds = 0.5f;

        public bool IsEnabled { get; private set; } = DefaultIsEnabled;

        /// <summary>Share of full health the first soldier starts with.</summary>
        public float StartHealthFraction { get; private set; } = DefaultStartHealthFraction;

        /// <summary>The ground-floor rooms of the start house that hold the bandages and the knife.</summary>
        public FixedFinds Finds { get; private set; } = new FixedFinds(DefaultBandageRoomNumber, DefaultKnifeRoomNumber);

        /// <summary>The room on the first floor of the start house where the companion lies.</summary>
        public int CompanionRoomNumber { get; private set; } = DefaultCompanionRoomNumber;

        /// <summary>How long the companion stays in each stage before getting worse; after the third they die.</summary>
        public float CompanionSecondsPerStage { get; private set; } = DefaultCompanionSecondsPerStage;

        /// <summary>How long a lured mutant keeps its back turned, bent over what it heard.</summary>
        public float MutantInspectSeconds { get; private set; } = DefaultMutantInspectSeconds;

        public PharmacySettings WithMutantInspecting(float seconds)
        {
            MutantInspectSeconds = seconds >= 0f && !float.IsInfinity(seconds)
                ? seconds
                : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be zero or positive.");
            return this;
        }

        public SiegeSettings Siege { get; private set; } = new SiegeSettings();

        public PharmacySettings WithCompanionDecline(float secondsPerStage)
        {
            if (!(secondsPerStage > 0f) || float.IsInfinity(secondsPerStage))
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerStage), secondsPerStage, "Must be positive and finite.");
            }

            CompanionSecondsPerStage = secondsPerStage;
            return this;
        }

        /// <summary>True when the companion never gets worse, so there is no hurry to bring the medicine; it can change during a run.</summary>
        public bool IsCompanionStable { get; set; }

        public ScavengerSettings Scavenger { get; private set; } = new ScavengerSettings();

        public PharmacySettings WithScavenger(ScavengerSettings scavenger)
        {
            Scavenger = scavenger ?? throw new ArgumentNullException(nameof(scavenger));
            return this;
        }

        public StoreroomSettings Storeroom { get; private set; } = new StoreroomSettings();

        public PharmacySettings WithStoreroom(StoreroomSettings storeroom)
        {
            Storeroom = storeroom ?? throw new ArgumentNullException(nameof(storeroom));
            return this;
        }

        public PharmacySettings WithSiege(SiegeSettings siege)
        {
            Siege = siege ?? throw new ArgumentNullException(nameof(siege));
            return this;
        }

        /// <summary>The windows mutants can climb in through and soldiers can board up.</summary>
        public WindowSettings Windows { get; private set; } = new WindowSettings();

        public PharmacySettings WithWindows(WindowSettings windows)
        {
            Windows = windows ?? throw new ArgumentNullException(nameof(windows));
            return this;
        }

        /// <summary>The pharmacy itself: its size and rooms, where it stands and what lies in it.</summary>
        public PharmacyBuildingSettings Building { get; private set; } = new PharmacyBuildingSettings();

        public PharmacySettings WithBuilding(PharmacyBuildingSettings building)
        {
            Building = building ?? throw new ArgumentNullException(nameof(building));
            return this;
        }

        /// <summary>The rowing boat between the safe house's bank and the pharmacy's; the only way over the canal.</summary>
        public FerrySettings Crossing { get; private set; } = BoatAt(DefaultBoatLandingShare);

        /// <param name="landingShare">Where the boat lies, as a share of the town's quay from the west.</param>
        public PharmacySettings WithCrossing(float landingShare, float crossingSeconds, float boardingSeconds)
        {
            FerrySettings boat = BoatAt(landingShare);
            boat.CrossingSeconds = crossingSeconds;
            boat.BoardingSeconds = boardingSeconds;
            boat.Validate();
            BoatTrip.RequireTimeFor(BoatTrip.MostRiders, crossingSeconds);
            Crossing = boat;
            return this;
        }

        /// <summary>Where the scenario begins, to try one part of it.</summary>
        public ScenarioStart Start { get; private set; } = ScenarioStart.Normal;

        public PharmacySettings WithStart(ScenarioStart start)
        {
            Start = start ?? throw new ArgumentNullException(nameof(start));
            return this;
        }

        private static FerrySettings BoatAt(float landingShare)
        {
            return new FerrySettings
            {
                LandingShares = new[] { landingShare },
                CrossingSeconds = DefaultBoatCrossingSeconds,
                BoardingSeconds = DefaultBoatBoardingSeconds,
                IsOnRequest = true,
            };
        }

        /// <summary>What stands and walks between the two houses.</summary>
        public WaySettings Way { get; private set; } = new WaySettings();

        public PharmacySettings WithWay(WaySettings way)
        {
            Way = way ?? throw new ArgumentNullException(nameof(way));
            return this;
        }

        /// <summary>Notes and extra finds; none until <see cref="WithHiddenFinds"/> is called.</summary>
        public IReadOnlyList<HiddenFind> HiddenFinds { get; private set; } = Array.Empty<HiddenFind>();

        public PharmacySettings WithHiddenFinds(IEnumerable<HiddenFind> finds)
        {
            HiddenFinds = (finds ?? throw new ArgumentNullException(nameof(finds))).ToList();
            return this;
        }

        /// <summary>How much the flashlight gives its bearer away.</summary>
        public LightSettings Flashlight { get; private set; } = new LightSettings();

        public PharmacySettings WithFlashlight(LightSettings flashlight)
        {
            Flashlight = flashlight ?? throw new ArgumentNullException(nameof(flashlight));
            return this;
        }

        /// <summary>The hints that explain the game along the way.</summary>
        public TutorialSettings Tutorial { get; private set; } = new TutorialSettings();

        public PharmacySettings WithTutorial(TutorialSettings tutorial)
        {
            Tutorial = tutorial ?? throw new ArgumentNullException(nameof(tutorial));
            return this;
        }

        public PharmacySettings SwitchedTo(bool isEnabled)
        {
            var copy = (PharmacySettings)MemberwiseClone();
            copy.IsEnabled = isEnabled;
            return copy;
        }

        public PharmacySettings WithStartHealth(float fraction)
        {
            if (!(fraction > 0f && fraction < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "The start health must be between 0 and 1.");
            }

            StartHealthFraction = fraction;
            return this;
        }

        public PharmacySettings WithFinds(FixedFinds finds)
        {
            Finds = finds ?? throw new ArgumentNullException(nameof(finds));
            return this;
        }

        public PharmacySettings WithCompanionRoom(int roomNumber)
        {
            if (roomNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomNumber), roomNumber, "Room numbers count from 1.");
            }

            CompanionRoomNumber = roomNumber;
            return this;
        }
    }
}
