using System;
using UnityEngine;

namespace Stilargo.Editor.LookContest
{
    /// <summary>Three.js space is right-handed; Unity mirrors it over x, which also turns angles and triangles around.</summary>
    public static class ContestSpace
    {
        public static Vector3 Point(ContestPoint point)
        {
            return new Vector3(-point.x, point.y, point.z);
        }

        public static Quaternion Turn(float radians)
        {
            return Quaternion.Euler(0f, -radians * Mathf.Rad2Deg, 0f);
        }

        public static Color Colour(string html)
        {
            if (!ColorUtility.TryParseHtmlString(html, out Color colour))
            {
                throw new FormatException($"'{html}' is no colour; write it as #rrggbb.");
            }

            return colour;
        }
    }
}
