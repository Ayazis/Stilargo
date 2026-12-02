using System;

namespace Stilargo.Core.Rival
{
    /// <summary>A style and a difficulty, by name, e.g. what a side's AI starts with.</summary>
    public sealed class AiProfileChoice
    {
        public AiProfileChoice(string style, string difficulty)
        {
            if (string.IsNullOrWhiteSpace(style))
            {
                throw new ArgumentException("Name a style.", nameof(style));
            }

            if (string.IsNullOrWhiteSpace(difficulty))
            {
                throw new ArgumentException("Name a difficulty.", nameof(difficulty));
            }

            Style = style;
            Difficulty = difficulty;
        }

        public string Style { get; }

        public string Difficulty { get; }
    }
}
