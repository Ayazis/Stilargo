using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Lets cloud shadows drift over the town: a repeating pattern in front of the sun or moon (a light cookie), moved by
    /// moving the light sideways. A directional light shines the same from everywhere, so nothing else changes.
    /// </summary>
    public sealed class CloudShadows : MonoBehaviour
    {
        private const int Texels = 256;
        private const int Cells = 3;
        private const int Seed = 97;
        private const float ClearBelow = 0.4f;
        private const float DarkAbove = 0.62f;

        private Transform _sun;
        private CloudShadowSettings _settings;
        private float _driftMetres;

        public void Construct(Light sun, CloudShadowSettings settings)
        {
            if (sun == null || settings == null)
            {
                throw new ArgumentNullException(sun == null ? nameof(sun) : nameof(settings));
            }

            _sun = sun.transform;
            _settings = settings;
            sun.GetComponent<HDAdditionalLightData>().SetCookie(CreateClouds(settings.DarkestShare), Vector2.one * settings.SizeMetres);
        }

        // The pattern repeats, so the light never has to wander further than one repeat.
        private void LateUpdate()
        {
            _driftMetres = Mathf.Repeat(_driftMetres + (_settings.DriftMetresPerSecond * Time.deltaTime), _settings.SizeMetres);
            _sun.position = _sun.right * _driftMetres;
        }

        private static Texture2D CreateClouds(float darkestShare)
        {
            var noise = new TileableNoise(Cells, Seed);
            var texels = new Color[Texels * Texels];
            for (int index = 0; index < texels.Length; index++)
            {
                var point = new Vector3(index % Texels, index / Texels, 0f) / Texels;
                float cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClearBelow, DarkAbove, noise.At(point)));
                float light = 1f - (darkestShare * cloud);
                texels[index] = new Color(light, light, light, light);
            }

            var clouds = new Texture2D(Texels, Texels, TextureFormat.RGBA32, true, true) { name = "Cloud Shadows", wrapMode = TextureWrapMode.Repeat };
            clouds.SetPixels(texels);
            clouds.Apply(true, true);
            return clouds;
        }
    }
}
