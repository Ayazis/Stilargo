using System;
using System.Collections.Generic;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// For photo tours of the water: keeps things falling in where the camera looks, one after another at the same spots
    /// round its middle, and rows a boat up and down there.
    /// </summary>
    public sealed class WaterShowcase : MonoBehaviour
    {
        private const float SecondsBetweenSplashes = 1.9f;
        private const float RowMetres = 9f;
        private const float RowRadiansPerSecond = 0.28f;
        private const float RowOffsetMetres = -4.5f;

        private static readonly (Vector2 Offset, SplashKind Kind)[] Throws =
        {
            (new Vector2(1.2f, 2.4f), SplashKind.Pebble), (new Vector2(-3.4f, 0.8f), SplashKind.Bottle), (new Vector2(3.8f, -0.9f), SplashKind.Bullet)
        };

        private OpenWater _water;
        private Transform _viewer;
        private IReadOnlyList<Transform> _boats;
        private float _untilNext;
        private int _next;

        public void Construct(OpenWater water, Camera viewer, IReadOnlyList<Transform> boats)
        {
            _water = water != null ? water : throw new ArgumentNullException(nameof(water));
            _viewer = viewer != null ? viewer.transform : throw new ArgumentNullException(nameof(viewer));
            _boats = boats ?? throw new ArgumentNullException(nameof(boats));
        }

        private void Update()
        {
            if (!_water.TryHit(_viewer.position.ToNumerics(), _viewer.forward.ToNumerics(), out System.Numerics.Vector3 middle))
            {
                return;
            }

            Row(middle.ToUnity());
            _untilNext -= Time.deltaTime;
            if (_untilNext > 0f)
            {
                return;
            }

            _untilNext = SecondsBetweenSplashes;
            (Vector2 offset, SplashKind kind) = Throws[_next];
            _next = (_next + 1) % Throws.Length;
            var place = new System.Numerics.Vector3(middle.X + offset.x, middle.Y, middle.Z + offset.y);
            if (_water.IsWaterAt(place))
            {
                _water.Splash(place, kind);
            }
        }

        private void Row(Vector3 middle)
        {
            if (_boats.Count == 0)
            {
                return;
            }

            float along = Mathf.Sin(Time.time * RowRadiansPerSecond) * RowMetres;
            var place = new System.Numerics.Vector3(middle.x + along, middle.y, middle.z + RowOffsetMetres);
            if (_water.IsWaterAt(place))
            {
                _boats[0].position = new Vector3(place.X, _boats[0].position.y, place.Z);
            }
        }
    }
}
