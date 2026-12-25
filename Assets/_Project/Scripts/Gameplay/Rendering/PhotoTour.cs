using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.CameraControl;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Takes the screenshots of a <see cref="PhotoTourSettings"/> from the match camera, then quits. A review tool:
    /// the camera rig is switched off while it runs so the poses are exact. It logs every building's index first, so
    /// a tour file can frame any of them (<see cref="BuildingShot"/>).
    /// </summary>
    public sealed class PhotoTour : MonoBehaviour
    {
        private const string ScreenshotExtension = ".png";

        private const int ColourDepthBits = 24;

        // Frame times are sampled after this much of each shot's settle, once exposure and streaming have caught up.
        private const float TimingStartShare = 0.4f;
        private const float TimingPercentile = 0.95f;
        private const float BytesPerMegabyte = 1024f * 1024f;
        private const int Uncapped = -1;
        private const double LeastLoggedPassMilliseconds = 0.15d;
        private const double LeastLoggedMarkerMilliseconds = 0.2d;

        private readonly FrameTiming[] _latestTiming = new FrameTiming[1];
        private PhotoTourSettings _settings;
        private RtsCameraRig _rig;
        private Camera _camera;
        private CityLayout _layout;

        public void Construct(PhotoTourSettings settings, RtsCameraRig rig, CityLayout layout)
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
            _camera = rig.GetComponent<Camera>();
            if (_camera == null)
            {
                throw new InvalidOperationException($"{nameof(PhotoTour)} needs a Camera on the {nameof(RtsCameraRig)}.");
            }

            _layout = layout ?? throw new ArgumentNullException(nameof(layout));

            // The tour runs unattended; without this the player pauses whenever its window loses focus and never finishes.
            Application.runInBackground = true;
            // Uncapped, so the frame times it logs are what each view costs, not the frame cap.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Uncapped;
            LogBuildings();
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(_settings.WarmupSeconds);
            Directory.CreateDirectory(_settings.OutputFolder);
            Transform view = _rig.transform;
            _rig.enabled = false;
            RenderTexture sceneOnly = _settings.IsHudHidden ? RenderIntoTexture() : null;
            if (sceneOnly != null)
            {
                StartCoroutine(MirrorToWindow(sceneOnly));
            }

            using var gpuPasses = FrameMarkerRecorders.OfGpuPasses();
            using var mainThread = FrameMarkerRecorders.OfThisThread();
            using var draws = new DrawCounts();
            foreach (IPhotoShot shot in _settings.Shots)
            {
                Place(view, shot.PoseIn(_layout));
                yield return new WaitForSecondsRealtime(_settings.SettleSeconds * TimingStartShare);
                var frames = new FrameTimeStats();
                var threads = new FrameThreadTimes();
                var passes = new PassTimes();
                var markers = new PassTimes();
                float timingEnd = Time.realtimeSinceStartup + (_settings.SettleSeconds * (1f - TimingStartShare));
                while (Time.realtimeSinceStartup < timingEnd)
                {
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime);
                    AddLatestTiming(threads);
                    passes.AddFrame(gpuPasses.LastFrameMilliseconds());
                    markers.AddFrame(mainThread.LastFrameMilliseconds());
                }

                string drawn = draws.Describe();
                yield return new WaitForEndOfFrame();
                string path = Path.Combine(_settings.OutputFolder, shot.Name + ScreenshotExtension);
                if (sceneOnly == null)
                {
                    ScreenCapture.CaptureScreenshot(path);
                }
                else
                {
                    SaveTexture(sceneOnly, path);
                }

                LogShot(shot.Name, frames, threads, drawn);
                if (gpuPasses.IsMeasuring)
                {
                    LogTimes($"{shot.Name} GPU passes", passes.MeansFrom(LeastLoggedPassMilliseconds));
                    // Unity's job markers count in units of their own, far above the length of a frame.
                    LogTimes($"{shot.Name} main thread", markers.MeansFrom(LeastLoggedMarkerMilliseconds).Where(marker => marker.Value <= frames.PercentileMilliseconds(1f)));
                }
            }

            // The last capture is written at the end of the next frame.
            yield return null;
            yield return null;
            Application.Quit();
        }

        // The last finished frame's CPU threads and the main thread's wait on present (FrameThreadTimes says which limits
        // the frame). When the wait is most of the frame, the GPU is the limit and the whole-frame time is the GPU's.
        // Its own GPU time is not used: with DX12's split graphics jobs it covers only a sliver of the frame. Players
        // only measure these with Frame Timing Stats on in the Player settings; without, nothing is added.
        private void AddLatestTiming(FrameThreadTimes threads)
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings((uint)_latestTiming.Length, _latestTiming) == 0)
            {
                return;
            }

            FrameTiming timing = _latestTiming[0];
            if (timing.cpuMainThreadFrameTime > 0d)
            {
                threads.Add(timing.cpuMainThreadFrameTime, timing.cpuRenderThreadFrameTime, timing.cpuMainThreadPresentWaitTime);
            }
        }

        // Frame cost of the view (mean and 95th percentile), the texture memory loaded, where the time went and how much
        // was drawn, for budget checks.
        private static void LogShot(string name, FrameTimeStats frames, FrameThreadTimes threads, string drawn)
        {
            float textureMegabytes = Texture.currentTextureMemory / BytesPerMegabyte;
            string cpu = threads.Count == 0
                ? "CPU not measured"
                : $"CPU main {threads.MainThreadMilliseconds:0.0} ms, render {threads.RenderThreadMilliseconds:0.0} ms, " +
                  $"waiting on the GPU {threads.PresentWaitMilliseconds:0.0} ms";
            Debug.Log($"[PhotoTour] {name}: {frames.MeanMilliseconds:0.0} ms mean, " +
                $"{frames.PercentileMilliseconds(TimingPercentile):0.0} ms p95 over {frames.Count} frames, " +
                $"textures {textureMegabytes:0} MB, {cpu}, {drawn}");
        }

        private static void LogTimes(string what, IEnumerable<KeyValuePair<string, double>> milliseconds)
        {
            var line = new StringBuilder($"[PhotoTour] {what} (ms, nested ones count in their parent too):");
            foreach (KeyValuePair<string, double> part in milliseconds)
            {
                line.Append(FormattableString.Invariant($" {part.Key} {part.Value:0.00};"));
            }

            Debug.Log(line.ToString());
        }

        private void LogBuildings()
        {
            IReadOnlyList<Plot> buildings = BuildingShot.BuildingsOf(_layout);
            for (int i = 0; i < buildings.Count; i++)
            {
                Debug.Log($"[PhotoTour] building {i}: {BuildingShot.Describe(buildings[i], _layout.CellSize)}");
            }
        }

        // The HUD and other overlays draw onto the screen, not into the camera's target, so a texture holds the scene alone.
        private RenderTexture RenderIntoTexture()
        {
            var texture = new RenderTexture(Screen.width, Screen.height, ColourDepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _camera.targetTexture = texture;
            return texture;
        }

        // With the camera drawing into a texture the window gets no picture and flickers; show it the scene instead.
        private static IEnumerator MirrorToWindow(RenderTexture scene)
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (true)
            {
                yield return endOfFrame;
                Graphics.Blit(scene, (RenderTexture)null);
            }
        }

        private static void SaveTexture(RenderTexture source, string path)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = source;
            var picture = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Destroy(picture);
        }

        // Like the rig: the camera sits behind the focus, against its facing, so the focus is in the centre of the picture.
        private static void Place(Transform view, PhotoPose pose)
        {
            var focus = new Vector3(pose.FocusEastMetres, pose.FocusHeightMetres, pose.FocusNorthMetres);
            float pitchRadians = pose.PitchDegrees * Mathf.Deg2Rad;
            float groundDistance = pose.HeightMetres * Mathf.Cos(pitchRadians) / Mathf.Sin(pitchRadians);
            Vector3 flatForward = Quaternion.Euler(0f, pose.YawDegrees, 0f) * Vector3.forward;
            Vector3 position = focus - (flatForward * groundDistance) + (Vector3.up * pose.HeightMetres);
            view.SetPositionAndRotation(position, Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f));
        }
    }
}
