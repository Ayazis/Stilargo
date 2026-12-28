using System;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>Finds flags and their values among the arguments the exe was started with.</summary>
    internal static class CommandLine
    {
        /// <summary>Null when the flag is not there.</summary>
        public static string ValueAfter(string[] arguments, string flag)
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
