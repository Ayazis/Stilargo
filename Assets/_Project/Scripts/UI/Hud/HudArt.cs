using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The HUD's pictures from <c>StreamingAssets/Hud</c>, which ship next to the exe so they can be swapped without
    /// rebuilding. The plate and icons are colourless and get tinted; the weapons are in full colour. A missing file is skipped with a warning.
    /// </summary>
    internal sealed class HudArt
    {
        private const string FolderName = "Hud";
        private const string IconFolderName = "Icons";
        private const string PlateFileName = "plate.png";
        private const string PortraitFileName = "scout.png";
        private const string IconExtension = ".png";
        private const string WeaponFolderName = "Weapons";
        private const int SmallWeaponPixels = 48;
        private const int LargeWeaponPixels = 256;

        private readonly Dictionary<HudIcon, Texture2D> _icons = new Dictionary<HudIcon, Texture2D>();
        private readonly Dictionary<(WeaponPicture Weapon, int Pixels), Texture2D> _weapons = new Dictionary<(WeaponPicture Weapon, int Pixels), Texture2D>();

        public HudArt()
        {
            Plate = Load(PlateFileName);
            Portrait = Load(PortraitFileName);
        }

        /// <summary>The worn steel face of panels and buttons; null when the file is missing.</summary>
        public Texture2D Plate { get; }

        /// <summary>The soldier portrait; null when the file is missing.</summary>
        public Texture2D Portrait { get; }

        public Texture2D Icon(HudIcon icon)
        {
            if (!_icons.TryGetValue(icon, out Texture2D texture))
            {
                texture = Load(Path.Combine(IconFolderName, icon.ToString().ToLowerInvariant() + IconExtension));
                _icons.Add(icon, texture);
            }

            return texture;
        }

        /// <summary>The small picture, or the large one when <paramref name="screenPixels"/> would stretch the small one.</summary>
        public Texture2D Weapon(WeaponPicture weapon, float screenPixels)
        {
            return screenPixels > SmallWeaponPixels ? LargeWeapon(weapon) : LoadWeapon(weapon, SmallWeaponPixels);
        }

        public Texture2D LargeWeapon(WeaponPicture weapon)
        {
            return LoadWeapon(weapon, LargeWeaponPixels);
        }

        private Texture2D LoadWeapon(WeaponPicture weapon, int pixels)
        {
            if (!_weapons.TryGetValue((weapon, pixels), out Texture2D texture))
            {
                texture = Load(Path.Combine(WeaponFolderName, $"{weapon.ToString().ToLowerInvariant()}-{pixels}{IconExtension}"));
                _weapons.Add((weapon, pixels), texture);
            }

            return texture;
        }

        private static Texture2D Load(string relativePath)
        {
            string path = Path.Combine(Application.streamingAssetsPath, FolderName, relativePath);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"HUD picture '{path}' is missing; the HUD leaves it out.");
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Object.Destroy(texture);
                throw new InvalidDataException($"HUD picture '{path}' is not a readable image.");
            }

            return texture;
        }
    }
}
