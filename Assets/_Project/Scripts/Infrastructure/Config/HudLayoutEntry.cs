using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>layout</c> section of <c>Hud.json</c>: edge margin, column widths, the Esc menu width, the portrait size, the command slot height and the found-weapon popup in pixels.</summary>
    [Serializable]
    public sealed class HudLayoutEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float edgeMarginPixels = HudSettings.DefaultEdgeMarginPixels;
        [SerializeField] private float leftColumnWidthPixels = HudSettings.DefaultLeftColumnWidthPixels;
        [SerializeField] private float rightColumnWidthPixels = HudSettings.DefaultRightColumnWidthPixels;
        [SerializeField] private float pauseMenuWidthPixels = HudSettings.DefaultPauseMenuWidthPixels;
        [SerializeField] private float portraitSizePixels = HudSettings.DefaultPortraitSizePixels;
        [SerializeField] private float commandSlotHeightPixels = HudSettings.DefaultCommandSlotHeightPixels;
        [SerializeField] private float weaponPopupWidthPixels = HudSettings.DefaultWeaponPopupWidthPixels;
        [SerializeField] private float weaponPopupPicturePixels = HudSettings.DefaultWeaponPopupPicturePixels;

        public HudSettings ApplyTo(HudSettings settings)
        {
            return settings.WithLayout(edgeMarginPixels, leftColumnWidthPixels, rightColumnWidthPixels)
                .WithPauseMenuWidth(pauseMenuWidthPixels)
                .WithPortraitSize(portraitSizePixels)
                .WithCommandSlotHeight(commandSlotHeightPixels)
                .WithWeaponPopup(weaponPopupWidthPixels, weaponPopupPicturePixels);
        }
    }
}
