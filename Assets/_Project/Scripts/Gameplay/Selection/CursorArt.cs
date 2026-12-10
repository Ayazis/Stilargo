using System;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>
    /// Draws the hover cursors in code, so they need no texture assets: corner brackets for something to select
    /// (own units, buildings) and a crosshair for an enemy. Both are white with a dark rim so they read on any ground.
    /// </summary>
    public static class CursorArt
    {
        public const int Size = 32;

        private const int Centre = Size / 2;
        private const int BracketInset = 4;
        private const int BracketLength = 8;
        private const int RingRadius = 10;
        private const int CrossGap = 4;
        private const int CrossReach = 14;
        private const float StrokeHalfWidth = 1f;
        private const float RimHalfWidth = 2f;

        private static readonly Color Stroke = new Color(1f, 1f, 1f, 1f);
        private static readonly Color Rim = new Color(0.05f, 0.05f, 0.05f, 0.85f);

        public static Vector2 Hotspot => new Vector2(Centre, Centre);

        public static Texture2D SelectCursor()
        {
            return Draw(SelectDistance);
        }

        public static Texture2D AttackCursor()
        {
            return Draw(AttackDistance);
        }

        // Paints the rim where the shape is within the rim width, then the stroke inside it.
        private static Texture2D Draw(Func<int, int, float> distanceToShape)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float distance = distanceToShape(x, y);
                    pixels[(y * Size) + x] = distance <= StrokeHalfWidth ? Stroke : distance <= RimHalfWidth ? Rim : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // Four L-shaped corners around the centre, like a selection frame.
        private static float SelectDistance(int x, int y)
        {
            int min = BracketInset;
            int max = Size - 1 - BracketInset;
            float nearest = float.PositiveInfinity;
            foreach (int cornerX in new[] { min, max })
            {
                foreach (int cornerY in new[] { min, max })
                {
                    int towardX = cornerX == min ? 1 : -1;
                    int towardY = cornerY == min ? 1 : -1;
                    nearest = Mathf.Min(nearest, SegmentDistance(x, y, cornerX, cornerY, cornerX + (towardX * BracketLength), cornerY));
                    nearest = Mathf.Min(nearest, SegmentDistance(x, y, cornerX, cornerY, cornerX, cornerY + (towardY * BracketLength)));
                }
            }

            return nearest;
        }

        // A ring with four ticks that stop short of the centre.
        private static float AttackDistance(int x, int y)
        {
            float ring = Mathf.Abs(Vector2.Distance(new Vector2(x, y), Hotspot) - RingRadius);
            float horizontal = Mathf.Min(
                SegmentDistance(x, y, Centre - CrossReach, Centre, Centre - CrossGap, Centre),
                SegmentDistance(x, y, Centre + CrossGap, Centre, Centre + CrossReach, Centre));
            float vertical = Mathf.Min(
                SegmentDistance(x, y, Centre, Centre - CrossReach, Centre, Centre - CrossGap),
                SegmentDistance(x, y, Centre, Centre + CrossGap, Centre, Centre + CrossReach));
            return Mathf.Min(ring, Mathf.Min(horizontal, vertical));
        }

        private static float SegmentDistance(int x, int y, int ax, int ay, int bx, int by)
        {
            var point = new Vector2(x, y);
            var a = new Vector2(ax, ay);
            Vector2 ab = new Vector2(bx, by) - a;
            float along = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(point, a + (ab * along));
        }
    }
}
