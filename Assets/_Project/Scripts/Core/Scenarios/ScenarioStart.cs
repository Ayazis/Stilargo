using System;
using System.Collections.Generic;
using Stilargo.Core.Boats;

namespace Stilargo.Core.Scenarios
{
    /// <summary>Where the Pharmacy scenario starts and with how many soldiers; whatever comes before that place counts as done.</summary>
    public sealed class ScenarioStart
    {
        public const int MostSoldiers = BoatTrip.MostRiders;

        // The first thing still to do at each place.
        private static readonly IReadOnlyDictionary<StartPlace, PharmacyMilestone> FirstGoals = new Dictionary<StartPlace, PharmacyMilestone>
        {
            { StartPlace.House, PharmacyMilestone.LightFound },
            { StartPlace.Boat, PharmacyMilestone.CanalCrossed },
            { StartPlace.Pharmacy, PharmacyMilestone.PharmacyReached },
            { StartPlace.Storeroom, PharmacyMilestone.MedicineTaken },
            { StartPlace.WayBack, PharmacyMilestone.CanalCrossedBack },
            { StartPlace.Home, PharmacyMilestone.HomeReached },
        };

        public ScenarioStart(StartPlace place, int soldiers)
        {
            if (soldiers < 1 || soldiers > MostSoldiers)
            {
                throw new ArgumentOutOfRangeException(nameof(soldiers), soldiers, $"The scenario starts with 1 to {MostSoldiers} soldiers.");
            }

            Place = place;
            Soldiers = soldiers;
        }

        /// <summary>One soldier in the start house.</summary>
        public static ScenarioStart Normal { get; } = new ScenarioStart(StartPlace.House, 1);

        public StartPlace Place { get; }

        public int Soldiers { get; }

        public bool IsNormal => Place == StartPlace.House && Soldiers == 1;

        /// <summary>What the player would have done by then, in order.</summary>
        public IEnumerable<PharmacyMilestone> Done
        {
            get
            {
                for (PharmacyMilestone step = PharmacyMilestone.LightFound; step < FirstGoals[Place]; step++)
                {
                    yield return step;
                }
            }
        }

        /// <param name="place">The name of a <see cref="StartPlace"/>, in any case.</param>
        public static ScenarioStart Parse(string place, int soldiers)
        {
            return Enum.TryParse(place, true, out StartPlace known) && Enum.IsDefined(typeof(StartPlace), known)
                ? new ScenarioStart(known, soldiers)
                : throw new ArgumentException($"The scenario can't start at '{place}'. Pick one of: {string.Join(", ", Enum.GetNames(typeof(StartPlace)))}.");
        }
    }
}
