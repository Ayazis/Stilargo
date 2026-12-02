using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Every AI style and difficulty to choose from, loaded from <c>AiProfiles.json</c>, and the ones each side's
    /// AI starts with. The settings page cycles through them in this order.
    /// </summary>
    public sealed class AiProfiles
    {
        public AiProfiles(IReadOnlyList<AiStyle> styles, IReadOnlyList<AiDifficulty> difficulties)
        {
            Styles = RequireUniqueNames(styles, style => style.Name, nameof(styles));
            Difficulties = RequireUniqueNames(difficulties, difficulty => difficulty.Name, nameof(difficulties));
            RivalStart = new AiProfileChoice(Styles[0].Name, Difficulties[0].Name);
            PlayerStart = RivalStart;
        }

        public IReadOnlyList<AiStyle> Styles { get; }

        public IReadOnlyList<AiDifficulty> Difficulties { get; }

        /// <summary>What the rival (Red) AI starts with; the first style and difficulty unless set.</summary>
        public AiProfileChoice RivalStart { get; private set; }

        /// <summary>What the AI for the player's side (Blue) starts with in AI-versus-AI mode.</summary>
        public AiProfileChoice PlayerStart { get; private set; }

        public AiProfiles WithStarts(AiProfileChoice rival, AiProfileChoice player)
        {
            RivalStart = RequireKnown(rival, nameof(rival));
            PlayerStart = RequireKnown(player, nameof(player));
            return this;
        }

        public int IndexOfStyle(string name)
        {
            return IndexOf(Styles.Select(style => style.Name).ToList(), name, "style");
        }

        public int IndexOfDifficulty(string name)
        {
            return IndexOf(Difficulties.Select(difficulty => difficulty.Name).ToList(), name, "difficulty");
        }

        private AiProfileChoice RequireKnown(AiProfileChoice choice, string parameterName)
        {
            if (choice == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            IndexOfStyle(choice.Style);
            IndexOfDifficulty(choice.Difficulty);
            return choice;
        }

        private static int IndexOf(IReadOnlyList<string> names, string name, string kind)
        {
            for (int index = 0; index < names.Count; index++)
            {
                if (string.Equals(names[index], name, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            throw new ArgumentException($"There is no AI {kind} named '{name}'. Known: {string.Join(", ", names)}.");
        }

        private static IReadOnlyList<T> RequireUniqueNames<T>(IReadOnlyList<T> items, Func<T, string> nameOf, string parameterName)
        {
            if (items == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            if (items.Count == 0 || items.Any(item => item == null))
            {
                throw new ArgumentException("Needs at least one entry and no empty ones.", parameterName);
            }

            if (items.Select(nameOf).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Count)
            {
                throw new ArgumentException("Every entry needs its own name.", parameterName);
            }

            return items.ToList();
        }
    }
}
