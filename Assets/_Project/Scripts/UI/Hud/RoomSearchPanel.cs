using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    internal sealed class RoomSearchPanel : VisualElement
    {
        private const float Width = 240f;
        private const float HeightAboveFloorMetres = 0.8f;
        private readonly RoomSearchMenu _menu;
        private readonly Func<RoomSearch, Vector3?> _anchor;
        private RoomSearch _room;
        private readonly Label _title;
        private readonly Label _progress;
        private readonly Label _status;
        private readonly Button _search;
        private readonly Button _next;
        private readonly Button _up;
        private readonly Button _down;

        public RoomSearchPanel(HudStyle style, RoomSearchMenu menu, Func<RoomSearch, Vector3?> anchor)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _anchor = anchor ?? throw new ArgumentNullException(nameof(anchor));
            pickingMode = PickingMode.Ignore;
            this.style.position = Position.Absolute;
            this.style.width = Width;
            this.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-100f));
            HudStyle.SetVisible(this, false);
            _title = style.CreateLabel(string.Empty);
            _progress = style.CreateSmallLabel(string.Empty);
            _status = style.CreateLabel(string.Empty);
            _search = style.CreateButton(string.Empty, _menu.Search);
            _next = style.CreateButton(string.Empty, () => _menu.Go(_menu.NextRoom));
            _up = style.CreateButton(string.Empty, () => _menu.Go(_menu.Up));
            _down = style.CreateButton(string.Empty, () => _menu.Go(_menu.Down));
            VisualElement background = style.CreatePanel();
            background.pickingMode = PickingMode.Ignore;
            background.Add(_title);
            background.Add(_progress);
            background.Add(_status);
            background.Add(_search);
            background.Add(_next);
            background.Add(_up);
            background.Add(_down);
            Add(background);
        }

        public void Place(Camera camera)
        {
            RoomSearch room = _menu.Room;
            Vector3? anchor = room == null ? null : _anchor(room);
            if (panel == null || !anchor.HasValue)
            {
                HudStyle.SetVisible(this, false);
                return;
            }

            Vector3 position = anchor.Value + Vector3.up * HeightAboveFloorMetres;
            Vector3 viewport = camera.WorldToViewportPoint(position);
            bool isOnScreen = viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f
                && viewport.y >= 0f && viewport.y <= 1f;
            HudStyle.SetVisible(this, isOnScreen);
            if (!isOnScreen)
            {
                return;
            }

            Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, position, camera);
            style.left = point.x;
            style.top = point.y;
            if (room != _room)
            {
                Refresh();
            }
        }

        public void Refresh()
        {
            RoomSearch room = _menu.Room;
            _room = room;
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
