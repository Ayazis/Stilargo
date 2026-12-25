using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Where a camera looks.</summary>
    internal static class GroundView
    {
        private const float FurthestMetres = 60f;

        /// <summary>The spot on the ground in the middle of the picture, or as far ahead as makes sense when it looks at the horizon.</summary>
        public static Vector3 MiddleOf(Camera view)
        {
            Transform eye = view.transform;
            Vector3 ahead = eye.forward;
            float distance = ahead.y < 0f ? Mathf.Min(FurthestMetres, -eye.position.y / ahead.y) : FurthestMetres;
            Vector3 spot = eye.position + (ahead * distance);
            return new Vector3(spot.x, 0f, spot.z);
        }
    }
}
