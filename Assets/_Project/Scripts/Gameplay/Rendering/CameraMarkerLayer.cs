using System;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Takes everything on the <see cref="WorldMarkers"/> layer out of one camera's picture.</summary>
    public sealed class CameraMarkerLayer : IMarkerDisplay
    {
        private readonly UnityEngine.Camera _camera;

        public CameraMarkerLayer(UnityEngine.Camera camera)
        {
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
        }

        public void HideMarkers()
        {
            _camera.cullingMask &= ~WorldMarkers.Mask;
        }

        public void ShowMarkers()
        {
            _camera.cullingMask |= WorldMarkers.Mask;
        }
    }
}
