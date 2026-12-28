using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>A small dial that turns with the camera, so its N always points to where north is on screen.</summary>
    internal sealed class CompassDial : VisualElement
    {
        private const float SizePixels = 92f;
        private const float LetterBoxPixels = 24f;
        private const float LetterRadiusPixels = 31f;
        private const float HubPixels = 6f;
        private const float DegreesPerLetter = 90f;

        // Clockwise from north.
        private static readonly string[] Letters = { "N", "E", "S", "W" };

        private readonly Func<float> _cameraYawDegrees;
        private readonly Label[] _letters = new Label[Letters.Length];
        private float _shownYaw = float.NaN;

        /// <param name="cameraYawDegrees">The way the camera looks: 0 is north, 90 is east.</param>
        public CompassDial(HudStyle hudStyle, Func<float> cameraYawDegrees)
        {
            if (hudStyle == null)
            {
                throw new ArgumentNullException(nameof(hudStyle));
            }

            _cameraYawDegrees = cameraYawDegrees ?? throw new ArgumentNullException(nameof(cameraYawDegrees));
            pickingMode = PickingMode.Ignore;
            style.width = SizePixels;
            style.height = SizePixels;
            style.alignSelf = Align.FlexEnd;
            style.marginBottom = hudStyle.Settings.WidgetGapPixels;
            style.backgroundColor = HudStyle.ToColor(hudStyle.Settings.Palette.Backdrop);
            HudStyle.SetRadius(this, SizePixels * 0.5f);
            Add(CreateHub(HudStyle.ToColor(hudStyle.Settings.Palette.Text)));
            for (int index = 0; index < Letters.Length; index++)
            {
                _letters[index] = CreateLetter(hudStyle, index);
                Add(_letters[index]);
            }

            Refresh();
        }

        /// <summary>Call every frame, so it turns as smoothly as the view.</summary>
        public void Refresh()
        {
            float yaw = _cameraYawDegrees();
            if (yaw == _shownYaw)
            {
                return;
            }

            _shownYaw = yaw;
            for (int index = 0; index < _letters.Length; index++)
            {
                float clockwiseFromUp = ((index * DegreesPerLetter) - yaw) * Mathf.Deg2Rad;
                PlaceAt(_letters[index], Mathf.Sin(clockwiseFromUp) * LetterRadiusPixels, -Mathf.Cos(clockwiseFromUp) * LetterRadiusPixels);
            }
        }

        private static Label CreateLetter(HudStyle hudStyle, int index)
        {
            const int North = 0;
            Label letter = hudStyle.CreateLabel(Letters[index]);
            letter.pickingMode = PickingMode.Ignore;
            letter.style.position = Position.Absolute;
            letter.style.width = LetterBoxPixels;
            letter.style.height = LetterBoxPixels;
            letter.style.marginLeft = 0f;
            letter.style.marginRight = 0f;
            letter.style.marginTop = 0f;
            letter.style.marginBottom = 0f;
            HudStyle.SetPadding(letter, 0f);
            letter.style.unityTextAlign = TextAnchor.MiddleCenter;
            letter.style.unityFontStyleAndWeight = FontStyle.Bold;
            letter.style.color = HudStyle.ToColor(index == North ? hudStyle.Settings.Palette.Value : hudStyle.Settings.Palette.Text);
            return letter;
        }

        private static VisualElement CreateHub(Color color)
        {
            var hub = new VisualElement { pickingMode = PickingMode.Ignore };
            hub.style.position = Position.Absolute;
            hub.style.width = HubPixels;
            hub.style.height = HubPixels;
            hub.style.left = (SizePixels - HubPixels) * 0.5f;
            hub.style.top = (SizePixels - HubPixels) * 0.5f;
            hub.style.backgroundColor = color;
            HudStyle.SetRadius(hub, HubPixels * 0.5f);
            return hub;
        }

        private static void PlaceAt(VisualElement letter, float right, float down)
        {
            const float FirstEdge = (SizePixels - LetterBoxPixels) * 0.5f;
            letter.style.left = FirstEdge + right;
            letter.style.top = FirstEdge + down;
        }
    }
}
