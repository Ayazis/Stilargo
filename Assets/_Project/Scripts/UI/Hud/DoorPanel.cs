using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>A small button stack over each door near the selected soldier: open or close, and the barricade.</summary>
    internal sealed class DoorPanel : VisualElement
    {
        private const float MarkerHeightMetres = 2.6f;
        private const float MarkerBorderPixels = 2f;

        private readonly HudStyle _style;
        private readonly DoorMenu _menu;
        private readonly List<(Door Door, VisualElement Root, Button Use, Button Barricade)> _markers = new();

        public DoorPanel(HudStyle style, DoorMenu menu)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            pickingMode = PickingMode.Ignore;
            this.style.position = Position.Absolute;
            this.style.left = this.style.top = this.style.bottom = this.style.right = 0;
            foreach (Door door in menu.Doors.All)
            {
                AddMarker(door);
            }
        }

        public void Place(Camera camera)
        {
            if (panel == null)
            {
                return;
            }

            foreach (var marker in _markers)
            {
                Vector3 position = marker.Door.Spot.Centre.ToUnity() + (Vector3.up * MarkerHeightMetres);
                Vector3 viewport = camera.WorldToViewportPoint(position);
                bool show = viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1 && viewport.y >= 0 && viewport.y <= 1
                    && _menu.IsShown(marker.Door);
                HudStyle.SetVisible(marker.Root, show);
                if (show)
                {
                    Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, position, camera);
                    marker.Root.style.left = point.x;
                    marker.Root.style.top = point.y;
                    WorldLabelSizing.ScaleFor(marker.Root, _style.Settings.WorldLabelScale, camera, position);
                }
            }
        }

        public void Refresh()
        {
            foreach (var marker in _markers)
            {
                Door door = marker.Door;
                marker.Use.text = _menu.UseText(door);
                marker.Use.SetEnabled(_menu.CanUse(door));
                bool hasBarricade = _menu.HasBarricadeButton(door);
                HudStyle.SetVisible(marker.Barricade, hasBarricade);
                if (hasBarricade)
                {
                    marker.Barricade.text = _menu.BarricadeText(door);
                    marker.Barricade.SetEnabled(_menu.CanWorkOnBarricade(door));
                }
            }
        }

        private void AddMarker(Door door)
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.style.position = Position.Absolute;
            root.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-100f));
            WorldLabelSizing.PivotOnAnchor(root);
            Button use = CreateButton(() => _menu.Use(door));
            Button barricade = CreateButton(() => _menu.WorkOnBarricade(door));
            barricade.style.borderBottomColor = HudStyle.ToColor(_style.Settings.Palette.SoundPulse);
            root.Add(use);
            root.Add(barricade);
            HudStyle.SetVisible(root, false);
            _markers.Add((door, root, use, barricade));
            Add(root);
        }

        private Button CreateButton(Action onClick)
        {
            Button button = _style.CreateButton(string.Empty, () =>
            {
                onClick();
                Refresh();
            });
            button.style.marginTop = 0;
            button.style.paddingTop = button.style.paddingBottom = _style.Settings.WidgetGapPixels;
            button.style.paddingLeft = button.style.paddingRight = _style.Settings.PanelPaddingPixels;
            button.style.borderBottomWidth = MarkerBorderPixels;
            button.style.backgroundColor = HudStyle.ToColor(_style.Settings.Palette.Panel);
            button.style.height = StyleKeyword.Auto;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.fontSize = _style.Settings.SmallFontSizePixels;
            return button;
        }
    }
}
