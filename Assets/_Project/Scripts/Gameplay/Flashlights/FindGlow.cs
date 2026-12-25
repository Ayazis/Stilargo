using System;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>A soft light over something to find that lies in plain sight, so it draws the eye in a dark room until it is dealt with.</summary>
    public sealed class FindGlow : MonoBehaviour
    {
        // Clear above the furniture a find can lie on.
        private const float HeightMetres = 1.7f;
        private const int ShadowPixels = 256;

        private Vector3 _point;
        private Func<bool> _isWanted;
        private LightingOptions _lighting;
        private WalkableHouses _houses;
        private Light _lamp;

        public void Construct((Vector3 Point, Func<bool> IsWanted) find, LightingOptions lighting, WalkableHouses houses)
        {
            _point = find.Point;
            _isWanted = find.IsWanted ?? throw new ArgumentNullException(nameof(find));
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _lamp = PointLamp.Create("Glow", transform, _point + (Vector3.up * HeightMetres));

            // Without shadows it would shine through the wall into the next room.
            PointLamp.CastShadows(_lamp, ShadowPixels, ShadowUpdateMode.EveryFrame);
        }

        private void LateUpdate()
        {
            EveningLight evening = _lighting?.Current.Evening;
            bool isLit = evening != null && _isWanted() && _houses.IsOnViewedFloor(_point);
            _lamp.enabled = isLit;
            if (isLit)
            {
                PointLamp.Set(_lamp, evening.Flashlight.FindGlow);
            }
        }
    }
}
