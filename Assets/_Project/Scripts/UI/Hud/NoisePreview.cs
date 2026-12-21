using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Maximum hearing range on the floor plane. Does not query hidden patrols.</summary>
    internal sealed class NoisePreview : VisualElement
    {
        private const int Segments = 80;
        private const float StrokeWidth = 2f;
        private const float StrokeAlpha = 0.85f;

        private readonly Color _strokeColor;
        private Camera _camera;
        private Vector3 _origin;
        private float _radius;

        public NoisePreview(Color color)
        {
            color.a = StrokeAlpha;
            _strokeColor = color;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.bottom = style.top = 0;
            generateVisualContent += Draw;
        }

        public void ClearPreview()
        {
            if (_camera != null)
            {
                _camera = null;
                MarkDirtyRepaint();
            }
        }

        public void ShowRange(Camera camera, Vector3 origin, float radius)
        {
            _camera = camera;
            _origin = origin;
            _radius = radius;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_camera == null)
            {
                return;
            }

            Painter2D pen = context.painter2D;
            pen.strokeColor = _strokeColor;
            pen.lineWidth = StrokeWidth;
            pen.BeginPath();
            bool connected = false;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = 2f * Mathf.PI * i / Segments;
                Vector3 world = _origin + _radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                if (_camera.WorldToViewportPoint(world).z <= _camera.nearClipPlane)
                {
                    connected = false;
                    continue;
                }

                Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, _camera);
                if (connected)
                {
                    pen.LineTo(point);
                }
                else
                {
                    pen.MoveTo(point);
                    connected = true;
                }
            }

            pen.Stroke();
        }
    }
}
