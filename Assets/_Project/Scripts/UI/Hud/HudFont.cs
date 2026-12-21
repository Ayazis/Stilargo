using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Stilargo.UI.Hud
{
    /// <summary>Loads an installed Windows font for the HUD. Returns null, with a warning, when the machine doesn't have it.</summary>
    internal static class HudFont
    {
        private const string StyleName = "Regular";

        public static FontAsset Load(string familyName)
        {
            FontAsset font = FontAsset.CreateFontAsset(familyName, StyleName);
            if (font == null)
            {
                Debug.LogWarning($"Font '{familyName}' from Hud.json is not installed; the HUD uses Unity's own font.");
            }

            return font;
        }
    }
}
