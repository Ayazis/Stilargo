using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Bottom middle: for a moment what the last search turned up, and the stairs while the soldier is in their room.</summary>
    internal sealed class RoomSearchPanel : VisualElement
    {
        private readonly HudStyle _style;
        private readonly RoomSearchMenu _menu;
        private readonly Label _findings;
        private readonly Button _up;
        private readonly Button _down;
        private RoomSearch _room;
        private SearchContainer _lastOpened;
        private float _hideFindingsAt;

        public RoomSearchPanel(HudStyle style, RoomSearchMenu menu)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _findings = style.CreateLabel(string.Empty);
            _up = style.CreateButton(string.Empty, () => _menu.Go(_menu.Up));
            _down = style.CreateButton(string.Empty, () => _menu.Go(_menu.Down));
            var stairs = new VisualElement { pickingMode = PickingMode.Ignore };
            stairs.style.flexDirection = FlexDirection.Row;
            stairs.style.justifyContent = Justify.Center;
            stairs.Add(_up);
            stairs.Add(_down);
            Add(_findings);
            Add(stairs);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            bool hasFindings = RefreshFindings();
            bool hasUp = ShowRoute(_up, _menu.Up);
            bool hasDown = ShowRoute(_down, _menu.Down);
            HudStyle.SetVisible(parent, hasFindings || hasUp || hasDown);
        }

        private bool RefreshFindings()
        {
            RoomSearch room = _menu.Room;
            string text = room == null ? string.Empty : _menu.FindingsText(room);
            if (room != _room)
            {
                // What was found here on an earlier visit is old news.
                _room = room;
                _lastOpened = room?.LastOpened;
                _findings.text = text;
                _hideFindingsAt = 0f;
            }
            else if (room != null && (room.LastOpened != _lastOpened || text != _findings.text))
            {
                _lastOpened = room.LastOpened;
                _findings.text = text;
                _hideFindingsAt = Time.time + _style.Settings.FindingsSeconds;
            }

            bool isShown = text.Length > 0 && Time.time < _hideFindingsAt;
            HudStyle.SetVisible(_findings, isShown);
            return isShown;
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
