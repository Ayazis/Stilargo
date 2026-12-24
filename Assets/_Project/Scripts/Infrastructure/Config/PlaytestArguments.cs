using System;
using System.Globalization;
using System.IO;
using Stilargo.Core.Scenarios;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// Reads <c>-playtest &lt;folder&gt;</c> from the command line, with <c>-playtestSpeed</c> and
    /// <c>-playtestDamage</c> and <c>-playtestSight</c> (the shares of a mutant's damage and sight that count) as options.
    /// <c>-playtestFirstAct</c> stops at the knife.
    /// </summary>
    public static class PlaytestArguments
    {
        public const string FolderFlag = "-playtest";
        public const string SpeedFlag = "-playtestSpeed";
        public const string DamageFlag = "-playtestDamage";
        public const string SightFlag = "-playtestSight";
        public const string FirstActFlag = "-playtestFirstAct";

        public static PlaytestSettings Parse(string[] arguments)
        {
            string folder = ValueAfter(arguments, FolderFlag);
            return folder == null
                ? PlaytestSettings.Off
                : new PlaytestSettings(
                    Path.GetFullPath(folder),
                    NumberAfter(arguments, SpeedFlag, PlaytestSettings.DefaultSpeed),
                    NumberAfter(arguments, DamageFlag, PlaytestSettings.DefaultDamageShare))
                    .WithSight(NumberAfter(arguments, SightFlag, PlaytestSettings.DefaultSightShare))
                    .FirstActOnly(Array.IndexOf(arguments, FirstActFlag) >= 0);
        }

        private static float NumberAfter(string[] arguments, string flag, float byDefault)
        {
            string text = ValueAfter(arguments, flag);
            if (text == null)
            {
                return byDefault;
            }

            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number)
                ? number
                : throw new InvalidOperationException($"{flag} needs a number after it, not '{text}'.");
        }

        private static string ValueAfter(string[] arguments, string flag)
        {
            int index = Array.IndexOf(arguments, flag);
            if (index < 0)
            {
                return null;
            }

            return index + 1 < arguments.Length ? arguments[index + 1] : throw new InvalidOperationException($"{flag} needs a value after it.");
        }
    }
}
