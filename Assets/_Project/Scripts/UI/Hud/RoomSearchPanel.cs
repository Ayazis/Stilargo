using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    internal sealed class RoomSearchPanel : VisualElement
    {
        private readonly RoomSearchMenu _menu;
        private readonly Label _title;
        private readonly Label _progress;
        private readonly Label _status;
        private readonly Button _search;
        private readonly Button _next;
        private readonly Button _up;
        private readonly Button _down;

        public RoomSearchPanel(HudStyle style, RoomSearchMenu menu)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _title = style.CreateLabel(string.Empty);
            _progress = style.CreateSmallLabel(string.Empty);
            _status = style.CreateLabel(string.Empty);
            _search = style.CreateButton(string.Empty, _menu.Search);
            _next = style.CreateButton(string.Empty, () => _menu.Go(_menu.NextRoom));
            _up = style.CreateButton(string.Empty, () => _menu.Go(_menu.Up));
            _down = style.CreateButton(string.Empty, () => _menu.Go(_menu.Down));
            Add(_title);
            Add(_progress);
            Add(_status);
            Add(_search);
            Add(_next);
            Add(_up);
            Add(_down);
        }

        public void Refresh()
        {
            RoomSearch room = _menu.Room;
            HudStyle.SetVisible(parent, room != null);
            if (room == null)
            {
                return;
            }

            _title.text = $"Room {room.Number}    ·    {room.Room.Kind.DisplayName}";
            _progress.text = _menu.ProgressText(room);
            _status.text = _menu.StatusText(room);
            HudStyle.SetVisible(_search, _menu.CanSearch);
            _search.text = _menu.ButtonText(room);
            ShowRoute(_next, _menu.NextRoom);
            ShowRoute(_up, _menu.Up);
            ShowRoute(_down, _menu.Down);
        }

        private static void ShowRoute(Button button, RoomRoute route)
        {
            HudStyle.SetVisible(button, route != null);
            if (route != null)
            {
                button.text = route.Label;
            }
        }
    }
}
