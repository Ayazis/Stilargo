using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Applies the player's graphics choices to the camera, the sun, the effects volume, the models' detail and the
    /// window, at start and whenever the graphics menu changes one.
    /// </summary>
    public sealed class GraphicsView : MonoBehaviour
    {
        private GraphicsOptions _options;
        private CameraUpscaling _upscaling;
        private EffectsVolume _effects;
        private HDAdditionalLightData _sun;
        private DisplayChoice _appliedDisplay;

        public void Construct(GraphicsOptions options, Camera camera, Light sun)
        {
            if (sun == null)
            {
                throw new ArgumentNullException(nameof(sun));
            }

            _options = options ?? throw new ArgumentNullException(nameof(options));
            _upscaling = new CameraUpscaling(camera);
            _effects = new EffectsVolume(transform);
            _sun = sun.GetComponent<HDAdditionalLightData>();
            if (_sun == null)
            {
                throw new InvalidOperationException($"The sun '{sun.name}' has no HDAdditionalLightData. Run Stilargo → Recreate Main Scene.");
            }

            Subscribe();
            Apply();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            if (_options != null)
            {
                _options.Changed -= Apply;
            }
        }

        private void OnDestroy()
        {
            if (_effects != null)
            {
                _effects.Dispose();
            }
        }

        // Construct runs after OnEnable when the component is added at runtime, so both subscribe; the removal first
        // keeps it to one subscription.
        private void Subscribe()
        {
            if (_options == null)
            {
                return;
            }

            _options.Changed -= Apply;
            _options.Changed += Apply;
        }

        // The chosen upscaler, not the one detected: HDRP detects DLSS only once it renders, and falls back to FSR 2
        // by itself where DLSS is missing.
        private void Apply()
        {
            GraphicsQuality quality = _options.Choices.Quality;
            _upscaling.Apply(quality.Upscaling);
            _effects.Apply(quality);
            QualitySettings.meshLodThreshold = _options.Presets.MeshDetail.ScreenErrorPixelsFor(quality.Upscaling);
            _sun.SetShadowResolutionLevel((int)quality.Shadows);
            _sun.SetShadowResolutionOverride(false);
            ApplyDisplayIfChanged(_options.Choices.Display);
        }

        // Setting the resolution again flickers the window, so it is only set when the display choice changes.
        private void ApplyDisplayIfChanged(DisplayChoice display)
        {
            if (display.Equals(_appliedDisplay))
            {
                return;
            }

            DisplayApplier.Apply(display);
            _appliedDisplay = display;
        }
    }
}
