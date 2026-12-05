using System;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Fits the sun's shadow cascades to what this camera can see, every frame after the camera has moved, through
    /// a global volume of its own that outranks the scene's. Shadows that are visible keep their sharpness; houses
    /// beyond the visible ground are no longer drawn into the shadow maps.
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
        private Camera _camera;
        private ShadowFit _fit;
        private VolumeProfile _profile;
        private HDShadowSettings _shadows;
        private ShadowCascades _applied;

        public void Construct(ShadowFitSettings settings)
        {
            if (_settings != null)
            {
                throw new InvalidOperationException($"{nameof(ViewFittedShadows)} is already constructed.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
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

            ShadowCascades cascades = _fit.CascadesFor(CurrentView());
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
            if (_fit != null)
            {
                return true;
            }

            LayerMask volumeLayers = GetComponent<HDAdditionalCameraData>().volumeLayerMask;
            if (!SceneShadowCascades.TryRead(volumeLayers, out ShadowCascades full))
            {
                return false;
            }

            _fit = new ShadowFit(full, _settings);
            CreateOverrideVolume();
            return true;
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
