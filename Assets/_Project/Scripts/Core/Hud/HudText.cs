using System;
using System.Collections.Generic;
using System.Globalization;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>The wording of the numbers on the HUD, kept apart from the widgets so it can be tested.</summary>
    public static class HudText
    {
        public const string BaseName = "Base";
        public const string HouseName = "House";

        private const string LineBreak = "\n";
        private const string HealthyText = "Healthy";
        private const string LightlyInjuredText = "Lightly injured";
        private const string InjuredFormat = "Injured ({0})";
        private const string DownFormat = "Down: {0} s";
        private const string DeadText = "Dead";
        private const string SilentText = "silent";
        private const int SecondsPerMinute = 60;
        private const float PercentPerWhole = 100f;

        public static string Money(int balance)
        {
            return $"Money: {balance}";
        }

        /// <summary>One line per skill, in <see cref="SkillSet.All"/> order, as "Skill: level / max".</summary>
        public static string Condition(SoldierVitals vitals)
        {
            if (vitals == null)
            {
                throw new ArgumentNullException(nameof(vitals));
            }

            switch (vitals.State)
            {
                case InjuryState.Healthy:
                    return HealthyText;
                case InjuryState.LightlyInjured:
                    return vitals.IsWounded ? $"{LightlyInjuredText} ({vitals.Site.ToString().ToLowerInvariant()})" : LightlyInjuredText;
                case InjuryState.Injured:
                    return string.Format(InjuredFormat, vitals.Site.ToString().ToLowerInvariant());
                case InjuryState.Down:
                    return string.Format(DownFormat, (int)Math.Ceiling(vitals.BleedOutRemainingSeconds));
                default:
                    return DeadText;
            }
        }

        /// <summary>The posture with how far its footsteps carry, as "Standing · 12 m".</summary>
        public static string Footsteps(Posture posture, float radiusMetres)
        {
            string reach = radiusMetres > 0f ? string.Format(CultureInfo.InvariantCulture, "{0:0.#} m", radiusMetres) : SilentText;
            return $"{posture} · {reach}";
        }

        /// <summary>Adds that the soldier's flashlight is on, since that gives them away.</summary>
        public static string WithLight(string line, bool isLightOn)
        {
            return isLightOn ? $"{line} · light" : line;
        }

        public static string LevelUp(string soldierName, Skill skill, int level)
        {
            return $"{soldierName}: {skill} {level}";
        }

        public static string SoldierSkills(SkillSet skills)
        {
            if (skills == null)
            {
                throw new ArgumentNullException(nameof(skills));
            }

            var lines = new List<string>();
            foreach (Skill skill in SkillSet.All)
            {
                lines.Add($"{skill}: {skills.LevelOf(skill)} / {skills.MaxLevel}");
            }

            return string.Join(LineBreak, lines);
        }

        /// <summary>Whole seconds as mm:ss, rounded up so the timer never shows 00:00 before time is up.</summary>
        public static string MatchTimer(float secondsRemaining)
        {
            if (float.IsNaN(secondsRemaining) || secondsRemaining < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(secondsRemaining), secondsRemaining, "Seconds must be a non-negative number.");
            }

            int wholeSeconds = (int)Math.Ceiling(secondsRemaining);
            return $"Time left: {wholeSeconds / SecondsPerMinute:00}:{wholeSeconds % SecondsPerMinute:00}";
        }

        public static string HouseHealth(string houseName, float currentHealth, float maxHealth)
        {
            return $"{houseName}: {currentHealth:0} / {maxHealth:0} HP";
        }

        public static string Income(int claimedHouses, float moneyPerSecond)
        {
            return string.Format(CultureInfo.InvariantCulture, "Houses: {0} | Income: {1:0.0}/s", claimedHouses, moneyPerSecond);
        }

        /// <summary>Condition as a whole percentage, rounded up so a barely worn house does not read as worse than it is.</summary>
        public static string HouseUpkeep(float condition, float moneyPerSecond)
        {
            int conditionPercent = (int)Math.Ceiling(condition * PercentPerWhole);
            return string.Format(CultureInfo.InvariantCulture, "Condition: {0}% | Earns {1:0.0}/s", conditionPercent, moneyPerSecond);
        }
    }
}
