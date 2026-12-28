using System;
using System.Collections.Generic;
using System.Globalization;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Scenarios.Tutorial;

namespace Stilargo.Core.Hud
{
    /// <summary>The Pharmacy scenario in words: the goal, how the companion and the siege stand, and how it ended.</summary>
    public sealed class PharmacyReport : IMatchReport, IGoalLine
    {
        private const string CompanionFormat = "Companion: {0}";
        private const string WorseningCompanionFormat = "Companion: {0} · {1} to live";
        private const string SiegeFormat = "Hold out · {0}";
        private const string Separator = "   ";
        private const string GoalWithWayFormat = "{0} · {1}";
        private const int SecondsPerMinute = 60;

        private static readonly IReadOnlyDictionary<PharmacyMilestone, string> Goals = new Dictionary<PharmacyMilestone, string>
        {
            { PharmacyMilestone.LightFound, "Pick up the flashlight" },
            { PharmacyMilestone.BandageFound, "You are hurt. Find bandages" },
            { PharmacyMilestone.WoundTreated, "Use the bandage" },
            { PharmacyMilestone.KnifeFound, "Find the cupboard the key fits" },
            { PharmacyMilestone.CompanionFound, "Find your companion upstairs" },
            { PharmacyMilestone.CanalCrossed, "Barricade the doors with planks, then sneak to the rowing boat" },
            { PharmacyMilestone.PharmacyReached, "Sneak to the pharmacy" },
            { PharmacyMilestone.MedicineTaken, "Find the medicine in the pharmacy's storeroom" },
            { PharmacyMilestone.CanalCrossedBack, "Get back to the rowing boat with the medicine" },
            { PharmacyMilestone.HomeReached, "Bring the medicine home" },
            { PharmacyMilestone.CompanionTreated, "Give your companion the medicine" },
            { PharmacyMilestone.SiegeOver, "Hold the house" },
        };

        private static readonly IReadOnlyDictionary<PharmacyEnding, string> Endings = new Dictionary<PharmacyEnding, string>
        {
            { PharmacyEnding.None, string.Empty },
            { PharmacyEnding.CompanionSaved, "Your companion lives and the house held. You win!" },
            { PharmacyEnding.CompanionDied, "Your companion died. You lose." },
            { PharmacyEnding.EveryoneDown, "Nobody is left standing. You lose." },
        };

        private readonly PharmacyRun _run;
        private readonly Dictionary<PharmacyMilestone, string> _ways = new Dictionary<PharmacyMilestone, string>();
        private PharmacyTutorial _tutorial;

        public PharmacyReport(PharmacyRun run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
        }

        public PharmacyReport WithTutorial(PharmacyTutorial tutorial)
        {
            _tutorial = tutorial ?? throw new ArgumentNullException(nameof(tutorial));
            return this;
        }

        /// <summary>Tells with that goal which way to go, the same wherever the soldiers are, e.g. "65 m north".</summary>
        public PharmacyReport WithWay(PharmacyMilestone goal, string way)
        {
            _ways[goal] = way ?? throw new ArgumentNullException(nameof(way));
            return this;
        }

        /// <summary>False: the top bar has no territory or hill to report.</summary>
        public bool IsActive => false;

        public bool IsDecided => _run.IsDecided;

        public string GoalText => _run.IsDecided || !_run.Goal.HasValue ? string.Empty : GoalOf(_run.Goal.Value);

        public string HintText => _run.IsDecided || _tutorial == null ? string.Empty : _tutorial.Text;

        public string StatusText
        {
            get
            {
                if (_run.IsDecided)
                {
                    return string.Empty;
                }

                var parts = new List<string>();
                CompanionCondition companion = _run.Companion;
                if (_run.HasReached(PharmacyMilestone.CompanionFound) && !companion.IsTreated)
                {
                    parts.Add(CompanionText(companion));
                }

                if (_run.Siege.IsRunning)
                {
                    parts.Add(string.Format(SiegeFormat, Minutes(_run.Siege.SecondsLeft)));
                }

                return string.Join(Separator, parts);
            }
        }

        public string TerritoryText()
        {
            return string.Empty;
        }

        public string HillText()
        {
            return string.Empty;
        }

        public string PlanText()
        {
            return string.Empty;
        }

        public string ResultText()
        {
            return Endings[_run.Ending];
        }

        private string GoalOf(PharmacyMilestone milestone)
        {
            return _ways.TryGetValue(milestone, out string way) ? string.Format(GoalWithWayFormat, Goals[milestone], way) : Goals[milestone];
        }

        // No time for a companion who doesn't get worse: a clock that stands still looks broken.
        private static string CompanionText(CompanionCondition companion)
        {
            string stage = companion.Stage.ToString().ToLowerInvariant();
            return companion.IsWorsening
                ? string.Format(WorseningCompanionFormat, stage, Minutes(companion.SecondsToLive))
                : string.Format(CompanionFormat, stage);
        }

        private static string Minutes(float seconds)
        {
            int whole = (int)Math.Ceiling(seconds);
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", whole / SecondsPerMinute, whole % SecondsPerMinute);
        }
    }
}
