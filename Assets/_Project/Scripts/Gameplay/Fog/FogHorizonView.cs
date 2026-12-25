using System;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.Sound;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using HdrpFog = UnityEngine.Rendering.HighDefinition.Fog;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// Ends the camera's view just past the farthest ground the player has explored. The fog of war paints everything
    /// beyond it black, sky included, so the picture stays the same, but the town back there is no longer drawn. The
    /// background is black and free of haze meanwhile, or leaves in front of the dark would get a bright edge. Only while
    /// the lighting's brightness is fixed: automatic brightness looks at the whole picture, hidden parts included.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class FogHorizonView : MonoBehaviour
    {
        // After the camera rig has moved, before the shadows and the water are fitted to the view.
        private const int ExecutionOrder = 900;

        private const float NearestEndMetres = 30f;

        // Above the lighting's volumes and the graphics menu's.
        private const float OverridePriority = 1200f;

        // In steps, so the view doesn't change with every metre the camera moves.
        private const float StepMetres = 10f;

        private Camera _camera;
        private HDAdditionalCameraData _background;
        private VolumeProfile _clearAir;
        private Volume _clearBackground;
        private IFogView _fog;
        private SoundWaveView _overFog;
        private float _fullViewMetres;

        /// <param name="overFog">Drawn on top of the fog, so it must stay in view wherever it is.</param>
        public void Construct(IFogView fog, SoundWaveView overFog)
        {
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _overFog = overFog != null ? overFog : throw new ArgumentNullException(nameof(overFog));
            _camera = GetComponent<Camera>();
            _background = GetComponent<HDAdditionalCameraData>();
            _background.backgroundColorHDR = Color.black;
            _fullViewMetres = _camera.farClipPlane;
            CreateClearBackground();
        }

        private void OnDestroy()
        {
            if (_clearAir != null)
            {
                Destroy(_clearAir);
            }
        }

        private void LateUpdate()
        {
            // The first frame comes before the render pipeline has started, and there is no lighting to ask about yet.
            if (_fog == null || !VolumeManager.instance.isInitialized)
            {
                return;
            }

            // The camera's own: the volume manager's belongs to whichever camera was drawn last.
            VolumeStack lighting = HDCamera.GetOrCreate(_camera).volumeStack;
            Transform view = _camera.transform;
            System.Numerics.Vector3 eye = view.position.ToNumerics();
            System.Numerics.Vector3 forward = view.forward.ToNumerics();
            float explored = IsBrightnessFixed(lighting) ? _fog.FarthestExploredDepth(eye, forward) : float.PositiveInfinity;
            bool isDarkBeyond = !float.IsPositiveInfinity(explored);
            _background.clearColorMode = isDarkBeyond ? HDAdditionalCameraData.ClearColorMode.Color : HDAdditionalCameraData.ClearColorMode.Sky;
            _clearBackground.enabled = isDarkBeyond;
            float end = Mathf.Max(explored, _overFog.FarthestDepth(eye, forward), LitAirDepth(lighting), NearestEndMetres);
            _camera.farClipPlane = Mathf.Min(_fullViewMetres, Mathf.Ceil(end / StepMetres) * StepMetres);
        }

        // HDRP lays haze over the empty background as if it lay this far away; everything drawn keeps its own.
        private void CreateClearBackground()
        {
            _clearAir = ScriptableObject.CreateInstance<VolumeProfile>();
            _clearAir.Add<HdrpFog>().maxFogDistance.Override(0f);
            var holder = new GameObject("Clear background behind the fog of war");
            holder.transform.SetParent(transform, false);
            _clearBackground = holder.AddComponent<Volume>();
            _clearBackground.isGlobal = true;
            _clearBackground.priority = OverridePriority;
            _clearBackground.sharedProfile = _clearAir;
            _clearBackground.enabled = false;
        }

        private static bool IsBrightnessFixed(VolumeStack lighting)
        {
            return lighting.GetComponent<Exposure>().mode.value == ExposureMode.Fixed;
        }

        // Air that catches light is worked out over this depth; ending the view sooner would change how it looks.
        private static float LitAirDepth(VolumeStack lighting)
        {
            HdrpFog air = lighting.GetComponent<HdrpFog>();
            return air.enabled.value && air.enableVolumetricFog.value ? air.depthExtent.value : 0f;
        }
    }
}
