using System;
using System.Collections.Generic;
using Stilargo.Gameplay.Intel;
using UnityEngine;

namespace Stilargo.Gameplay.Orders
{
    /// <summary>Flashes a small ring where a move order was given; it shrinks and fades within a second.</summary>
    public sealed class OrderMarkerView : MonoBehaviour
    {
        private const float LifetimeSeconds = 0.8f;
        private const float StartRadiusMetres = 0.7f;
        private const float EndRadiusMetres = 0.25f;
        private const float WidthMetres = 0.08f;
        private const float GroundLiftMetres = 0.15f;

        // Light neutral tone inside the PBR-safe range; it fades to dark grey, never to black.
        private static readonly Color FreshColor = new Color(0.85f, 0.85f, 0.8f);
        private static readonly Color FadedColor = new Color(0.2f, 0.2f, 0.2f);

        private readonly List<Marker> _markers = new List<Marker>();
        private MoveOrderController _controller;
        private GroundRings _rings;

        public void Construct(MoveOrderController controller)
        {
            if (_controller != null)
            {
                throw new InvalidOperationException($"{nameof(OrderMarkerView)} is already constructed.");
            }

            _controller = controller != null ? controller : throw new ArgumentNullException(nameof(controller));
            _rings = new GroundRings(transform, "OrderMarker");
            _controller.MoveOrdered += OnMoveOrdered;
        }

        private void OnMoveOrdered(Vector3 destination)
        {
            _markers.Add(new Marker(destination, Time.time));
        }

        private void LateUpdate()
        {
            if (_rings == null)
            {
                return;
            }

            _markers.RemoveAll(marker => Time.time - marker.StartTime >= LifetimeSeconds);
            _rings.Begin();
            foreach (Marker marker in _markers)
            {
                float progress = (Time.time - marker.StartTime) / LifetimeSeconds;
                Vector3 centre = marker.Position + (Vector3.up * GroundLiftMetres);
                _rings.Draw(centre, Mathf.Lerp(StartRadiusMetres, EndRadiusMetres, progress), WidthMetres, Color.Lerp(FreshColor, FadedColor, progress));
            }

            _rings.End();
        }

        private void OnDestroy()
        {
            if (_controller != null)
            {
                _controller.MoveOrdered -= OnMoveOrdered;
            }

            if (_rings != null)
            {
                _rings.Dispose();
            }
        }

        private readonly struct Marker
        {
            public Marker(Vector3 position, float startTime)
            {
                Position = position;
                StartTime = startTime;
            }

            public Vector3 Position { get; }
            public float StartTime { get; }
        }
    }
}
