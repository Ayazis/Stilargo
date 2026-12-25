using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace Stilargo.UI.Hud
{
    /// <summary>Loads an installed Windows font for the HUD. Returns null, with a warning, when the machine doesn't have it.</summary>
    internal static class HudFont
    {
        private const string StyleName = "Regular";

        // Large enough for sharp text at 4K, small enough for all HUD characters to share one atlas texture.
        private const int SamplingPointSize = 64;
        private const int AtlasPaddingPixels = 6;

        public static FontAsset Load(string familyName)
        {
            FontAsset font = FontAsset.CreateFontAsset(
                familyName, StyleName, SamplingPointSize, AtlasPaddingPixels, GlyphRenderMode.SDFAA);
            if (font == null)
            {
                Debug.LogWarning($"Font '{familyName}' from Hud.json is not installed; the HUD uses Unity's own font.");
                return null;
            }

            AddAllCharacters(font, familyName);
            return font;
        }

        // Added before any text is drawn: letters that were added to the atlas during play sometimes came out garbled.
        private static void AddAllCharacters(FontAsset font, string familyName)
        {
            if (!font.TryAddCharacters(HudCharacters.All, out string missing))
            {
                Debug.LogWarning($"Font '{familyName}' has no glyphs for '{missing}'; the HUD takes those from another font.");
            }
        }
    }
}
