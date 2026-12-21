using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// One place in the command tray: a button with an icon, a caption and its key. The place stays when the button has
    /// no use, so every order keeps its position.
    /// </summary>
    internal sealed class CommandSlot : VisualElement
    {
        private const float MarginPixels = 1.5f;
        private const float IconSizePixels = 34f;
        private const float WeaponSizePixels = 44f;
        private const float KeyInsetPixels = 4f;
        private const int KeyFontSizePixels = 11;
        private const float ContentTopPixels = 10f;

        private readonly HudStyle _style;
        private readonly HudColor _face;
        private readonly PlateButton _button;
        private readonly VisualElement _icon;
        private readonly Label _caption;
        private readonly Label _key;

        public CommandSlot(HudStyle style, HudColor face, Action onClick)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _face = face;
            this.style.flexGrow = 1f;
            this.style.flexBasis = 0f;
            this.style.height = style.Settings.CommandSlotHeightPixels;
            SetMargin(this, MarginPixels);
            Add(CreateEmptyFace());
            _icon = style.CreateIcon(HudIcon.Notice, IconSizePixels, style.Settings.Palette.Text);
            _icon.style.marginRight = 0f;
            _caption = style.CreateSmallLabel(string.Empty);
            _caption.style.color = HudStyle.ToColor(style.Settings.Palette.Text);
            _caption.style.unityFontStyleAndWeight = FontStyle.Bold;
            _caption.style.unityTextAlign = TextAnchor.MiddleCenter;
            _key = CreateKey();
            _button = CreateButton(onClick);
            Add(_button);
            SetUsed(false);
        }

        public bool IsUsed { get; private set; }

        public CommandSlot WithLook(HudIcon icon, string caption)
        {
            ShowPicture(_style.Art.Icon(icon), IconSizePixels, HudStyle.ToColor(_style.Settings.Palette.Text));
            _caption.text = caption;
            return this;
        }

        /// <summary>Shows a weapon in its own colours. Call on every refresh, so the picture follows the resolution.</summary>
        public CommandSlot WithLook(WeaponPicture weapon, string caption)
        {
            ShowPicture(_style.Art.Weapon(weapon, WeaponSizePixels * scaledPixelsPerPoint), WeaponSizePixels, Color.white);
            _caption.text = caption;
            return this;
        }

        public CommandSlot WithKey(string key)
        {
            _key.text = key;
            return this;
        }

        /// <summary>Shows the button, or leaves the slot empty.</summary>
        public void SetUsed(bool isUsed)
        {
            IsUsed = isUsed;
            HudStyle.SetVisible(_button, isUsed);
        }

        public void SetUsable(bool isUsable)
        {
            _button.SetEnabled(isUsable);
        }

        public void MarkActive(bool isActive)
        {
            _button.SetFace(isActive ? _style.Settings.Palette.ActiveButton : _face);
        }

        private void ShowPicture(Texture2D picture, float sizePixels, Color tint)
        {
            _icon.style.backgroundImage = picture;
            _icon.style.width = sizePixels;
            _icon.style.height = sizePixels;
            _icon.style.unityBackgroundImageTintColor = tint;
        }

        private VisualElement CreateEmptyFace()
        {
            VisualElement face = _style.CreateWell();
            Fill(face);
            HudStyle.SetRadius(face, _style.Settings.CornerRadiusPixels);
            return face;
        }

        private PlateButton CreateButton(Action onClick)
        {
            var button = new PlateButton(_style, _face, onClick);
            Fill(button);
            SetMargin(button, 0f);
            HudStyle.SetPadding(button, 0f);
            button.style.paddingTop = ContentTopPixels;
            button.style.flexDirection = FlexDirection.Column;
            button.style.alignItems = Align.Center;
            button.style.justifyContent = Justify.Center;
            button.Add(_icon);
            button.Add(_caption);
            button.Add(_key);
            return button;
        }

        private Label CreateKey()
        {
            Label key = _style.CreateSmallLabel(string.Empty);
            key.style.position = Position.Absolute;
            key.style.top = 0f;
            key.style.right = KeyInsetPixels;
            key.style.fontSize = KeyFontSizePixels;
            HudStyle.SetPadding(key, 0f);
            return key;
        }

        private static void SetMargin(VisualElement element, float pixels)
        {
            element.style.marginLeft = pixels;
            element.style.marginRight = pixels;
            element.style.marginTop = pixels;
            element.style.marginBottom = pixels;
        }

        private static void Fill(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.right = 0f;
            element.style.top = 0f;
            element.style.bottom = 0f;
        }
    }
}
