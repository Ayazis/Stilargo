using System;
using System.Collections.Generic;
using Stilargo.Core.Intel;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>Draws a grey ground ring where each enemy was last seen; it fades as the sighting gets older.</summary>
    public sealed class LastKnownMarkerView : MonoBehaviour
    {
        private const float RadiusMetres = 0.8f;
        private const float WidthMetres = 0.12f;
        private const float GroundLiftMetres = 0.25f;

        // Neutral greys within PBR-safe range; the faded tone never reaches black.
        private static readonly Color FreshColor = new Color(0.7f, 0.7f, 0.7f);
        private static readonly Color FadedColor = new Color(0.2f, 0.2f, 0.2f);

        private LastKnownSightings _sightings;
        private GroundRings _rings;

        public void Construct(LastKnownSightings sightings)
        {
            if (_sightings != null)
            {
                throw new InvalidOperationException($"{nameof(LastKnownMarkerView)} is already constructed.");
            }

            _sightings = sightings ?? throw new ArgumentNullException(nameof(sightings));
            _rings = new GroundRings(transform, "LastKnownRing");
        }

        private void LateUpdate()
        {
            if (_sightings == null)
            {
                return;
            }

            float lifetime = _sightings.Settings.LastKnownMarkerSeconds;
            _rings.Begin();
            IReadOnlyList<LastKnownMarker> markers = _sightings.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                LastKnownMarker marker = markers[i];
                float freshness = 1f - Mathf.Clamp01(marker.AgeSeconds / lifetime);
                Vector3 centre = marker.Position.ToUnity() + (Vector3.up * GroundLiftMetres);
                _rings.Draw(centre, RadiusMetres, WidthMetres, Color.Lerp(FadedColor, FreshColor, freshness));
            }

            _rings.End();
        }

        private void OnDestroy()
        {
            if (_rings != null)
            {
                _rings.Dispose();
            }
        }
    }
}
