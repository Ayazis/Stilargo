using System;
using System.Collections.Generic;
using Stilargo.Core.Sound;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>
    /// Draws each heard noise as a fading ground ring plus an expanding inner ring, using pooled LineRenderers.
    /// Added at runtime and set up through <see cref="Construct"/>.
    /// </summary>
    public sealed class NoisePulseView : MonoBehaviour
    {
        private const string UnlitShaderName = "HDRP/Unlit";
        private const string UnlitColorProperty = "_UnlitColor";
        private const int SegmentCount = 48;
        private const float MinRingRadiusMetres = 4f;
        private const float GroundLiftMetres = 0.3f;
        private const float OuterWidthMetres = 0.25f;
        private const float InnerWidthMetres = 0.15f;
        private const float FullTurnRadians = 2f * Mathf.PI;

        // Warm orange; the faded tone stays a dim orange so the ring never turns pure black.
        private static readonly Color BrightColor = new Color(0.95f, 0.5f, 0.12f);
        private static readonly Color FadedColor = new Color(0.25f, 0.12f, 0.04f);

        private static readonly int UnlitColorId = Shader.PropertyToID(UnlitColorProperty);

        private readonly List<LineRenderer> _rings = new List<LineRenderer>();
        private readonly Vector3[] _points = new Vector3[SegmentCount];

        private NoiseMap _map;
        private Material _ringMaterial;
        private MaterialPropertyBlock _propertyBlock;

        public void Construct(NoiseMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _ringMaterial = CreateRingMaterial();
            _propertyBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_map == null)
            {
                return;
            }

            IReadOnlyList<NoisePulse> pulses = _map.Pulses;
            EnsureRingCount(pulses.Count * 2);
            for (int i = 0; i < pulses.Count; i++)
            {
                DrawPulse(pulses[i], _rings[i * 2], _rings[(i * 2) + 1]);
            }

            for (int i = pulses.Count * 2; i < _rings.Count; i++)
            {
                _rings[i].enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (_ringMaterial != null)
            {
                Destroy(_ringMaterial);
            }
        }

        private void DrawPulse(NoisePulse pulse, LineRenderer outer, LineRenderer inner)
        {
            float remaining = Mathf.Clamp01(pulse.RemainingFraction);
            float radius = Mathf.Max(pulse.ErrorRadiusMetres, MinRingRadiusMetres);
            Vector3 centre = pulse.Position.ToUnity() + (Vector3.up * GroundLiftMetres);
            Color color = Color.Lerp(FadedColor, BrightColor, remaining);

            DrawRing(outer, centre, radius, OuterWidthMetres * remaining, color);
            DrawRing(inner, centre, radius * (1f - remaining), InnerWidthMetres * remaining, color);
        }

        private void DrawRing(LineRenderer ring, Vector3 centre, float radius, float width, Color color)
        {
            for (int i = 0; i < SegmentCount; i++)
            {
                float angle = FullTurnRadians * i / SegmentCount;
                _points[i] = centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            ring.SetPositions(_points);
            ring.widthMultiplier = width;
            _propertyBlock.SetColor(UnlitColorId, color);
            ring.SetPropertyBlock(_propertyBlock);
            ring.enabled = true;
        }

        private void EnsureRingCount(int count)
        {
            while (_rings.Count < count)
            {
                _rings.Add(CreateRing(_rings.Count));
            }
        }

        private LineRenderer CreateRing(int index)
        {
            GameObject ringObject = new GameObject($"NoiseRing{index}");
            ringObject.layer = WorldMarkers.Layer;
            ringObject.transform.SetParent(transform, false);
            LineRenderer ring = ringObject.AddComponent<LineRenderer>();
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = SegmentCount;
            ring.sharedMaterial = _ringMaterial;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.enabled = false;
            return ring;
        }

        private static Material CreateRingMaterial()
        {
            Shader shader = Shader.Find(UnlitShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException(
                    $"Shader '{UnlitShaderName}' not found; add it to Always Included Shaders in Graphics settings.");
            }

            Material material = new Material(shader) { name = "NoisePulseRing" };
            material.SetColor(UnlitColorId, BrightColor);
            return material;
        }
    }
}
