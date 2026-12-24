using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>A soft light over a find that lies in plain sight, so it draws the eye in a dark room until it is taken.</summary>
    public sealed class FindGlow : MonoBehaviour
    {
        // Clear above the furniture the find lies on.
        private const float HeightMetres = 1.7f;
        private const int ShadowPixels = 256;

        private SearchContainer _find;
        private LightingOptions _lighting;
        private WalkableHouses _houses;
        private Light _lamp;

        public void Construct(SearchContainer find, LightingOptions lighting, WalkableHouses houses)
        {
            _find = find ?? throw new ArgumentNullException(nameof(find));
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _lamp = PointLamp.Create("Glow", transform, find.Centre.ToUnity() + (Vector3.up * HeightMetres));

            // Without shadows it would shine through the wall into the next room.
            PointLamp.CastShadows(_lamp, ShadowPixels, ShadowUpdateMode.EveryFrame);
        }

        private void LateUpdate()
        {
            EveningLight evening = _lighting?.Current.Evening;
            bool isLit = evening != null && !_find.IsEmpty && _houses.IsOnViewedFloor(_find.Centre.ToUnity());
            _lamp.enabled = isLit;
            if (isLit)
            {
                PointLamp.Set(_lamp, evening.Flashlight.FindGlow);
            }
        }
    }
}
