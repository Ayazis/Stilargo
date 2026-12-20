using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Sizes a label pinned to a world point by the camera's distance to that point, so it zooms with the world.</summary>
    internal static class WorldLabelSizing
    {
        private const float AnchorXPercent = 50f;
        private const float AnchorYPercent = 100f;

        /// <summary>Labels hang above their anchor point, so they scale about their bottom centre.</summary>
        public static void PivotOnAnchor(VisualElement label)
        {
            label.style.transformOrigin = new TransformOrigin(Length.Percent(AnchorXPercent), Length.Percent(AnchorYPercent));
        }

        public static void ScaleFor(VisualElement label, WorldLabelScale scale, Camera camera, Vector3 anchor)
        {
            float size = scale.At(Vector3.Distance(camera.transform.position, anchor));
            label.style.scale = new Scale(new Vector2(size, size));
        }
    }
}
