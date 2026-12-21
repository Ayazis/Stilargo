using System;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.CameraControl;
using UnityEngine;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// Writes the start room's fog state to the player log a few times as the match opens. On some launches the room
    /// stays black; these lines show whether the soldiers' sight, the painted map or the drawing went wrong.
    /// </summary>
    public sealed class StartFogLog : MonoBehaviour
    {
        private static readonly float[] LogAtSeconds = { 0f, 1f, 5f, 15f };

        private FogOverlay _overlay;
        private Transform _soldier;
        private RtsCameraRig _camera;
        private float _startSeconds;
        private int _logged;

        public void Construct(FogOverlay overlay, Transform soldier, RtsCameraRig cameraRig)
        {
            _overlay = overlay != null ? overlay : throw new ArgumentNullException(nameof(overlay));
            _soldier = soldier != null ? soldier : throw new ArgumentNullException(nameof(soldier));
            _camera = cameraRig != null ? cameraRig : throw new ArgumentNullException(nameof(cameraRig));
        }

        private void Start()
        {
            _startSeconds = Time.realtimeSinceStartup;
        }

        private void Update()
        {
            // The soldier can die before the last line is due.
            if (_logged >= LogAtSeconds.Length || _soldier == null)
            {
                enabled = false;
                return;
            }

            float elapsed = Time.realtimeSinceStartup - _startSeconds;
            if (elapsed < LogAtSeconds[_logged])
            {
                return;
            }

            _logged++;
            Vector3 position = _soldier.position;
            string fog = _overlay.DescribeInteriorAt(new WorldPoint(position.x, position.y, position.z));
            Debug.Log($"[StartFog] {elapsed:0.0} s, frame {Time.frameCount} ({Time.unscaledDeltaTime:0.000} s), "
                + $"soldier {position}, camera focus {_camera.FocusPoint}, screen {Screen.width}x{Screen.height}: {fog}");
        }
    }
}
