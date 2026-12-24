using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Bottom middle: small popups for what the searches turn up, and the stairs while the soldier is in their room.</summary>
    internal sealed class RoomSearchPanel : VisualElement
    {
        private readonly HudStyle _style;
        private readonly RoomSearchMenu _menu;
        private readonly FindNotices _finds;
        private readonly VisualElement _findList;
        private readonly Button _up;
        private readonly Button _down;
        private int _shownRevision = -1;
        private float _lastSeconds;

        public RoomSearchPanel(HudStyle style, RoomSearchMenu menu, FindNotices finds)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _finds = finds;
            _findList = new VisualElement { pickingMode = PickingMode.Ignore };
            _findList.style.alignItems = Align.Center;
            _up = style.CreateActionButton(string.Empty, () => _menu.Go(_menu.Up));
            _down = style.CreateActionButton(string.Empty, () => _menu.Go(_menu.Down));
            var stairs = new VisualElement { pickingMode = PickingMode.Ignore };
            stairs.style.flexDirection = FlexDirection.Row;
            stairs.style.justifyContent = Justify.Center;
            stairs.Add(_up);
            stairs.Add(_down);
            Add(_findList);
            Add(stairs);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            bool hasFinds = RefreshFinds();
            bool hasUp = ShowRoute(_up, _menu.Up);
            bool hasDown = ShowRoute(_down, _menu.Down);
            HudStyle.SetVisible(parent, hasFinds || hasUp || hasDown);
        }

        private bool RefreshFinds()
        {
            if (_finds == null)
            {
                return false;
            }

            // Real time, so the popups still fade while a notice has stopped the game.
            float now = Time.unscaledTime;
            _finds.Tick(now - _lastSeconds);
            _lastSeconds = now;
            if (_finds.Revision != _shownRevision)
            {
                _shownRevision = _finds.Revision;
                Rebuild();
            }

            return _finds.Notices.Count > 0;
        }

        private void Rebuild()
        {
            _findList.Clear();
            foreach (FindNotice notice in _finds.Notices)
            {
                _findList.Add(CreateFind(notice));
            }
        }

        private VisualElement CreateFind(FindNotice notice)
        {
            VisualElement well = _style.CreateWell();
            well.style.flexDirection = FlexDirection.Row;
            well.style.alignItems = Align.Center;
            well.style.marginBottom = _style.Settings.WidgetGapPixels;
            HudStyle.SetPadding(well, _style.Settings.WidgetGapPixels * 2f);
            HudIcon? icon = IconOf(notice.Kind);
            if (icon.HasValue)
            {
                well.Add(_style.CreateIcon(icon.Value, _style.Settings.FontSizePixels * 1.25f, _style.Settings.Palette.Value));
            }

            well.Add(_style.CreateLabel(notice.Text));
            return well;
        }

        private static HudIcon? IconOf(FoundKind kind)
        {
            switch (kind)
            {
                case FoundKind.Key:
                case FoundKind.Flashlight:
                case FoundKind.Note:
                    return HudIcon.Notice;
                case FoundKind.Rifle:
                    return HudIcon.Rifle;
                case FoundKind.Pistol:
                    return HudIcon.Pistol;
                case FoundKind.Rounds:
                    return HudIcon.Ammo;
                case FoundKind.Planks:
                    return HudIcon.Planks;
                case FoundKind.Medicine:
                case FoundKind.Bandage:
                    return HudIcon.Bandage;
                case FoundKind.Bottle:
                    return HudIcon.Bottle;
                default:
                    return null;
            }
        }

        private static bool ShowRoute(Button button, RoomRoute route)
        {
            HudStyle.SetVisible(button, route != null);
            if (route != null)
            {
                button.text = route.Label;
            }

            return route != null;
        }
    }
}
