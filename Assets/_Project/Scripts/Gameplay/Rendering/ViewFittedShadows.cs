using System;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ShadowQuality = Stilargo.Core.Rendering.ShadowQuality;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Fits the sun's shadow cascades to what this camera can see, every frame after the camera has moved, through
    /// a global volume of its own that outranks the scene's. Shadows that are visible keep their sharpness; houses
    /// beyond the visible ground are no longer drawn into the shadow maps. Low shadow quality also ends them sooner.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class ViewFittedShadows : MonoBehaviour
    {
        // After the camera rig's LateUpdate, so the fit uses this frame's camera pose.
        private const int ExecutionOrder = 1000;
        private const float OverridePriority = 1000f;
        private const float LastSplit = 1f;

        private static readonly Vector2[] ViewportCorners =
        {
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f)
        };

        private readonly System.Numerics.Vector3[] _cornerDirections = new System.Numerics.Vector3[CameraView.CornerCount];
        private ShadowFitSettings _settings;
        private GraphicsOptions _graphics;
        private Camera _camera;
        private ShadowCascades _full;
        private ShadowFit _fit;
        private ShadowQuality _fittedQuality;
        private VolumeProfile _profile;
        private HDShadowSettings _shadows;
        private ShadowCascades _applied;

        public void Construct(ShadowFitSettings settings, GraphicsOptions graphics)
        {
            if (_settings != null)
            {
                throw new InvalidOperationException($"{nameof(ViewFittedShadows)} is already constructed.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
            CacheComponents();
        }

        private void Awake()
        {
            CacheComponents();
        }

        // Construct can run before Awake when the installer adds this at runtime, so both paths cache.
        private void CacheComponents()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }
        }

        private void LateUpdate()
        {
            if (_settings == null || !_settings.IsViewFitted || !TryStart())
            {
                return;
            }

            FitTo(_graphics.Choices.Quality.Shadows);
            ShadowCascades cascades = _fit.CascadesFor(CurrentView(), _camera.farClipPlane);
            if (cascades != _applied)
            {
                Apply(cascades);
            }
        }

        private void OnDestroy()
        {
            if (_profile != null)
            {
                Destroy(_profile);
            }
        }

        // The scene's volumes register during start-up, so the full cascades are read on the first frame they exist.
        private bool TryStart()
        {
            if (_full != null)
            {
                return true;
            }

            LayerMask volumeLayers = GetComponent<HDAdditionalCameraData>().volumeLayerMask;
            if (!SceneShadowCascades.TryRead(volumeLayers, out _full))
            {
                return false;
            }

            CreateOverrideVolume();
            return true;
        }

        // The graphics menu can change the quality at any time.
        private void FitTo(ShadowQuality quality)
        {
            if (_fit != null && quality == _fittedQuality)
            {
                return;
            }

            _fit = new ShadowFit(_settings.CascadesOn(quality, _full), _settings);
            _fittedQuality = quality;
        }

        private void CreateOverrideVolume()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _shadows = _profile.Add<HDShadowSettings>();
            var volumeObject = new GameObject("View-fitted shadows");
            volumeObject.transform.SetParent(transform, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = OverridePriority;
            volume.sharedProfile = _profile;
        }

        private CameraView CurrentView()
        {
            for (int i = 0; i < ViewportCorners.Length; i++)
            {
                Ray ray = _camera.ViewportPointToRay(ViewportCorners[i]);
                _cornerDirections[i] = ray.direction.ToNumerics();
            }

            Transform pose = _camera.transform;
            return new CameraView(pose.position.ToNumerics(), pose.forward.ToNumerics(), _cornerDirections);
        }

        // HDRP clamps each split between its neighbours while the cascade count uses them, so the count drops to one
        // while the splits are written in rising order, and unused splits sit at the end of the range.
        private void Apply(ShadowCascades cascades)
        {
            _shadows.maxShadowDistance.Override(cascades.DistanceMetres);
            _shadows.cascadeShadowSplitCount.Override(1);
            _shadows.cascadeShadowSplit0.Override(SplitOrEnd(cascades, 0));
            _shadows.cascadeShadowSplit1.Override(SplitOrEnd(cascades, 1));
            _shadows.cascadeShadowSplit2.Override(SplitOrEnd(cascades, 2));
            _shadows.cascadeShadowSplitCount.Override(cascades.Count);
            _applied = cascades;
        }

        private static float SplitOrEnd(ShadowCascades cascades, int index)
        {
            return index < cascades.Count - 1 ? cascades.SplitFraction(index) : LastSplit;
        }
    }
}
