using System.Text;

namespace Stilargo.Core.Hud
{
    /// <summary>Every character the HUD may show: printable ASCII, accented Latin letters and the typographic marks its texts use.</summary>
    public static class HudCharacters
    {
        private const char FirstAscii = ' ';
        private const char LastAscii = '~';
        private const char FirstLatin = '\u00A1';
        private const char LastLatin = '\u00FF';
        private const char SoftHyphen = '\u00AD';
        private const string TypographicMarks = "\u2013\u2014\u2018\u2019\u201C\u201D\u2022\u2026";

        public static string All { get; } = Collect();

        private static string Collect()
        {
            var characters = new StringBuilder();
            AppendRange(characters, FirstAscii, LastAscii);
            AppendRange(characters, FirstLatin, LastLatin);

            // It is invisible, and fonts often leave it out.
            characters.Replace(SoftHyphen.ToString(), string.Empty);
            return characters.Append(TypographicMarks).ToString();
        }

        private static void AppendRange(StringBuilder characters, char first, char last)
        {
            for (char character = first; character <= last; character++)
            {
                characters.Append(character);
            }
        }
    }
}
