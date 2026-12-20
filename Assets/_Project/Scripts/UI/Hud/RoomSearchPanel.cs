using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    internal sealed class RoomSearchPanel : VisualElement
    {
        private const float SummaryWidth = 390f;
        private readonly HudStyle _style;
        private readonly RoomSearchMenu _menu;
        private readonly NoisePreview _preview = new NoisePreview();
        private Button _hovered;
        private readonly StartHouseLook _look;
        private readonly List<(SearchContainer Item, Button Button)> _markers = new();
        private RoomSearch _room;
        private readonly Label _title;
        private readonly Label _progress;
        private readonly Label _status;
        private readonly Button _next;
        private readonly Button _up;
        private readonly Button _down;
        private readonly VisualElement _summary;

        public RoomSearchPanel(HudStyle style, RoomSearchMenu menu, StartHouseLook look)
        {
            _style = style;
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _look = look ?? throw new ArgumentNullException(nameof(look));
            pickingMode = PickingMode.Ignore;
            this.style.position = Position.Absolute;
            this.style.left = this.style.top = this.style.bottom = this.style.right = 0;
            Add(_preview);
            HudStyle.SetVisible(this, false);
            _title = style.CreateLabel(string.Empty);
            _progress = style.CreateSmallLabel(string.Empty);
            _status = style.CreateLabel(string.Empty);
            _next = style.CreateButton(string.Empty, () => _menu.Go(_menu.NextRoom));
            _up = style.CreateButton(string.Empty, () => _menu.Go(_menu.Up));
            _down = style.CreateButton(string.Empty, () => _menu.Go(_menu.Down));
            _summary = style.CreatePanel();
            _summary.style.position = Position.Absolute;
            _summary.style.width = SummaryWidth;
            _summary.style.bottom = style.Settings.EdgeMarginPixels;
            _summary.style.left = Length.Percent(50f);
            _summary.style.translate = new Translate(Length.Percent(-50f), 0);
            _summary.pickingMode = PickingMode.Ignore;
            _summary.Add(_title);
            _summary.Add(_progress);
            _summary.Add(_status);
            var routes = new VisualElement { pickingMode = PickingMode.Ignore };
            routes.style.flexDirection = FlexDirection.Row;
            routes.style.flexWrap = Wrap.Wrap;
            routes.Add(_next);
            routes.Add(_up);
            routes.Add(_down);
            _summary.Add(routes);
            Add(_summary);
        }

        public void Place(Camera camera)
        {
            _preview.ClearPreview();
            if (_menu.Room != _room)
            {
                Refresh();
            }

            if (panel == null || _room == null)
            {
                HudStyle.SetVisible(this, false);
                return;
            }

            HudStyle.SetVisible(this, true);
            foreach (var marker in _markers)
            {
                SearchContainer item = marker.Item;
                float height = item.IsCupboard ? _look.TallFurnitureMetres : _look.LowFurnitureMetres;
                Vector3 position = item.Centre.ToUnity() + Vector3.up * height;
                Vector3 viewport = camera.WorldToViewportPoint(position);
                bool show = viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1
                    && viewport.y >= 0 && viewport.y <= 1 && _menu.CanSee(item);
                HudStyle.SetVisible(marker.Button, show);
                if (show)
                {
                    Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, position, camera);
                    marker.Button.style.left = point.x;
                    marker.Button.style.top = point.y;
                    WorldLabelSizing.ScaleFor(marker.Button, _style.Settings.WorldLabelScale, camera, position);
                    if (marker.Button == _hovered && !item.IsOpen && _menu.CanAct)
                    {
                        _preview.ShowRange(camera, _menu.NoiseOrigin(item).ToUnity(), item.NoiseMetres);
                        _status.text = _menu.HoverText(item);
                    }
                }
            }
        }

        public void Refresh()
        {
            RoomSearch room = _menu.Room;
            if (room != _room)
            {
                RebuildMarkers(room);
            }

            if (room == null)
            {
                return;
            }

            _title.text = $"Room {room.Number} · {room.Room.Kind.DisplayName} · {room.OpenedCount}/{room.Containers.Count} opened";
            _progress.text = _menu.ProgressText(room);
            _status.text = _menu.StatusText(room);
            foreach (var marker in _markers)
            {
                marker.Button.text = _menu.ButtonText(marker.Item);
                marker.Button.style.borderBottomColor = HudStyle.ToColor(marker.Item.IsLocked
                    ? _style.Settings.Palette.SoundPulse : _style.Settings.Palette.MutedText);
                marker.Button.SetEnabled(_menu.CanAct && !marker.Item.IsEmpty);
                marker.Button.pickingMode = marker.Item.IsEmpty ? PickingMode.Ignore : PickingMode.Position;
            }

            ShowRoute(_next, _menu.NextRoom);
            ShowRoute(_up, _menu.Up);
            ShowRoute(_down, _menu.Down);
        }

        private void RebuildMarkers(RoomSearch room)
        {
            _hovered = null;
            foreach (var marker in _markers)
            {
                marker.Button.RemoveFromHierarchy();
            }

            _markers.Clear();
            _room = room;
            if (room == null)
            {
                return;
            }

            foreach (SearchContainer item in room.Containers)
            {
                Button button = _style.CreateButton(string.Empty, () =>
                {
                    _menu.Interact(item);
                    Refresh();
                });
                button.style.position = Position.Absolute;
                button.RegisterCallback<PointerEnterEvent>(_ => _hovered = button);
                button.RegisterCallback<PointerLeaveEvent>(_ => _hovered = null);
                button.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-100f));
                WorldLabelSizing.PivotOnAnchor(button);
                button.style.marginTop = 0;
                button.style.paddingTop = button.style.paddingBottom = _style.Settings.WidgetGapPixels;
                button.style.paddingLeft = button.style.paddingRight = _style.Settings.PanelPaddingPixels;
                button.style.borderBottomWidth = 2;
                button.style.backgroundColor = HudStyle.ToColor(_style.Settings.Palette.Panel);
                button.style.height = StyleKeyword.Auto;
                button.style.whiteSpace = WhiteSpace.Normal;
                button.style.fontSize = _style.Settings.SmallFontSizePixels;
                _markers.Add((item, button));
                Insert(1, button);
            }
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
