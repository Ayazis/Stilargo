using System;
using System.Globalization;
using System.IO;
using Stilargo.Core.Scenarios;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// Reads <c>-playtest &lt;folder&gt;</c> from the command line, with <c>-playtestSpeed</c> and
    /// <c>-playtestDamage</c> and <c>-playtestSight</c> (the shares of a mutant's damage and sight that count) as options.
    /// <c>-playtestFirstAct</c> stops at the knife, <c>-playtestCrossing</c> only takes the boat to the pharmacy and back
    /// and <c>-playtestSquad</c> does that with two and three soldiers at once.
    /// </summary>
    public static class PlaytestArguments
    {
        public const string FolderFlag = "-playtest";
        public const string SpeedFlag = "-playtestSpeed";
        public const string DamageFlag = "-playtestDamage";
        public const string SightFlag = "-playtestSight";
        public const string FirstActFlag = "-playtestFirstAct";
        public const string CrossingFlag = "-playtestCrossing";
        public const string SquadFlag = "-playtestSquad";

        public static PlaytestSettings Parse(string[] arguments)
        {
            string folder = CommandLine.ValueAfter(arguments, FolderFlag);
            return folder == null
                ? PlaytestSettings.Off
                : new PlaytestSettings(
                    Path.GetFullPath(folder),
                    NumberAfter(arguments, SpeedFlag, PlaytestSettings.DefaultSpeed),
                    NumberAfter(arguments, DamageFlag, PlaytestSettings.DefaultDamageShare))
                    .WithSight(NumberAfter(arguments, SightFlag, PlaytestSettings.DefaultSightShare))
                    .Only(PartIn(arguments));
        }

        private static PlaytestPart PartIn(string[] arguments)
        {
            if (Array.IndexOf(arguments, FirstActFlag) >= 0)
            {
                return PlaytestPart.FirstAct;
            }

            if (Array.IndexOf(arguments, SquadFlag) >= 0)
            {
                return PlaytestPart.SquadCrossing;
            }

            return Array.IndexOf(arguments, CrossingFlag) >= 0 ? PlaytestPart.Crossing : PlaytestPart.Everything;
        }

        private static float NumberAfter(string[] arguments, string flag, float byDefault)
        {
            string text = CommandLine.ValueAfter(arguments, flag);
            if (text == null)
            {
                return byDefault;
            }

            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number)
                ? number
                : throw new InvalidOperationException($"{flag} needs a number after it, not '{text}'.");
        }
    }
}
