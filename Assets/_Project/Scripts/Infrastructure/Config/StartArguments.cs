using System;
using System.Globalization;
using Stilargo.Core.Scenarios;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// Reads <c>-start &lt;place&gt;</c> and <c>-soldiers &lt;number&gt;</c> from the command line, to play the Pharmacy scenario from
    /// any <see cref="StartPlace"/>. They go before <c>start</c> in <c>Pharmacy.json</c>.
    /// </summary>
    public static class StartArguments
    {
        public const string PlaceFlag = "-start";
        public const string SoldiersFlag = "-soldiers";

        /// <summary>Null without <c>-start</c>.</summary>
        public static ScenarioStart Parse(string[] arguments)
        {
            string place = CommandLine.ValueAfter(arguments, PlaceFlag);
            if (place == null)
            {
                return null;
            }

            string number = CommandLine.ValueAfter(arguments, SoldiersFlag) ?? "1";
            if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int soldiers))
            {
                throw new InvalidOperationException($"{SoldiersFlag} needs a number after it, not '{number}'.");
            }

            try
            {
                return ScenarioStart.Parse(place, soldiers);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{PlaceFlag} {place} {SoldiersFlag} {number} is not possible: {exception.Message}", exception);
            }
        }
    }
}
