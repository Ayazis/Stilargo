using System;
using System.Collections;
using System.IO;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.CameraControl;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Takes the screenshots of a <see cref="PhotoTourSettings"/> from the match camera, then quits. A review tool:
    /// the camera rig is switched off while it runs so the poses are exact.
    /// </summary>
    public sealed class PhotoTour : MonoBehaviour
    {
        private const string ScreenshotExtension = ".png";

        private PhotoTourSettings _settings;
        private RtsCameraRig _rig;

        public void Construct(PhotoTourSettings settings, RtsCameraRig rig)
        {
            if (_settings != null)
            {
                throw new InvalidOperationException($"{nameof(PhotoTour)} is already constructed.");
            }

            if (rig == null)
            {
                throw new ArgumentNullException(nameof(rig));
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (!_settings.IsRequested)
            {
                throw new ArgumentException("No photo tour was requested.", nameof(settings));
            }

            _rig = rig;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(_settings.WarmupSeconds);
            Directory.CreateDirectory(_settings.OutputFolder);
            Transform view = _rig.transform;
            _rig.enabled = false;
            foreach (PhotoPose pose in _settings.Poses)
            {
                Place(view, pose);
                yield return new WaitForSecondsRealtime(_settings.SettleSeconds);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(_settings.OutputFolder, pose.Name + ScreenshotExtension));
                Debug.Log($"[PhotoTour] {pose.Name}");
            }

            // The last capture is written at the end of the next frame.
            yield return null;
            yield return null;
            Application.Quit();
        }

        // Like the rig: the camera sits behind the focus, against its facing, so the focus is in the centre of the picture.
        private static void Place(Transform view, PhotoPose pose)
        {
            var focus = new Vector3(pose.FocusEastMetres, 0f, pose.FocusNorthMetres);
            float pitchRadians = pose.PitchDegrees * Mathf.Deg2Rad;
            float groundDistance = pose.HeightMetres * Mathf.Cos(pitchRadians) / Mathf.Sin(pitchRadians);
            Vector3 flatForward = Quaternion.Euler(0f, pose.YawDegrees, 0f) * Vector3.forward;
            Vector3 position = focus - (flatForward * groundDistance) + (Vector3.up * pose.HeightMetres);
            view.SetPositionAndRotation(position, Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f));
        }
    }
}
