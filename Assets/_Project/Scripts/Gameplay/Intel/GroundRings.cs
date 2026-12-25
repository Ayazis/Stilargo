using System;
using System.Collections.Generic;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>
    /// A pool of flat ground rings drawn with LineRenderers on an HDRP/Unlit material, for map markers. Call
    /// <see cref="Begin"/> each frame, <see cref="Draw"/> per ring, then <see cref="End"/> to hide unused rings.
    /// </summary>
    public sealed class GroundRings : IDisposable
    {
        private const string UnlitShaderName = "HDRP/Unlit";
        private const string UnlitColorProperty = "_UnlitColor";
        private const int SegmentCount = 40;
        private const float FullTurnRadians = 2f * Mathf.PI;

        private static readonly int UnlitColorId = Shader.PropertyToID(UnlitColorProperty);

        private readonly Transform _parent;
        private readonly string _name;
        private readonly Material _material;
        private readonly MaterialPropertyBlock _propertyBlock = new MaterialPropertyBlock();
        private readonly List<LineRenderer> _rings = new List<LineRenderer>();
        private readonly Vector3[] _points = new Vector3[SegmentCount];
        private int _used;

        public GroundRings(Transform parent, string name)
        {
            _parent = parent;
            _name = name;
            _material = CreateMaterial(name);
        }

        public void Begin()
        {
            _used = 0;
        }

        public void Draw(Vector3 centre, float radiusMetres, float widthMetres, Color color)
        {
            for (int i = 0; i < SegmentCount; i++)
            {
                float angle = FullTurnRadians * i / SegmentCount;
                _points[i] = centre + new Vector3(Mathf.Cos(angle) * radiusMetres, 0f, Mathf.Sin(angle) * radiusMetres);
            }

            DrawLoop(_points, widthMetres, color);
        }

        public void DrawLoop(Vector3[] points, float widthMetres, Color color)
        {
            if (_used == _rings.Count)
            {
                _rings.Add(CreateRing());
            }

            LineRenderer ring = _rings[_used++];
            ring.positionCount = points.Length;
            ring.SetPositions(points);
            ring.widthMultiplier = widthMetres;
            _propertyBlock.SetColor(UnlitColorId, color);
            ring.SetPropertyBlock(_propertyBlock);
            ring.enabled = true;
        }

        public void End()
        {
            for (int i = _used; i < _rings.Count; i++)
            {
                _rings[i].enabled = false;
            }
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_material);
        }

        private LineRenderer CreateRing()
        {
            var ringObject = new GameObject($"{_name}{_rings.Count}");
            ringObject.layer = WorldMarkers.Layer;
            ringObject.transform.SetParent(_parent, false);
            LineRenderer ring = ringObject.AddComponent<LineRenderer>();
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.sharedMaterial = _material;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            return ring;
        }

        private static Material CreateMaterial(string name)
        {
            Shader shader = Shader.Find(UnlitShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException(
                    $"Shader '{UnlitShaderName}' not found; add it to Always Included Shaders in Graphics settings.");
            }

            return new Material(shader) { name = name };
        }
    }
}
