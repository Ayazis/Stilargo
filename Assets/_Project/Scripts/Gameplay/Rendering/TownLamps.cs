using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Lights the street and bridge lamps while the lighting is an evening's. Their shadows are drawn once and kept, since
    /// neither lamps nor houses move; people walking past throw none.
    /// </summary>
    public sealed class TownLamps : MonoBehaviour
    {
        // Lamps further off than this are only seen as glowing glass.
        private const float FadeDistanceMetres = 140f;
        private const int ShadowFacePixels = 128;

        // As many as HDRP's 2048-pixel atlas for kept shadows holds, at six faces each.
        private const int MostShadows = 42;

        private readonly List<Light> _lamps = new List<Light>();
        private LightingOptions _options;

        public void Construct(LightingOptions options, IReadOnlyList<Vector3> places)
        {
            if (places == null)
            {
                throw new ArgumentNullException(nameof(places));
            }

            _options = options ?? throw new ArgumentNullException(nameof(options));
            foreach (Vector3 place in places)
            {
                Light lamp = PointLamp.Create("Lamp light", transform, place);
                lamp.GetComponent<HDAdditionalLightData>().fadeDistance = FadeDistanceMetres;
                if (_lamps.Count < MostShadows)
                {
                    PointLamp.CastShadows(lamp, ShadowFacePixels, ShadowUpdateMode.OnEnable);
                }

                _lamps.Add(lamp);
            }

            Debug.Log($"Town lamps: {_lamps.Count}, {Math.Min(_lamps.Count, MostShadows)} with shadows.");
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

        private void Apply()
        {
            EveningLight evening = _options.Current.Evening;
            LampLight light = evening == null ? LampLight.Off : evening.Lamps;
            _lamps.ForEach(lamp => PointLamp.Set(lamp, light));
        }
    }
}
