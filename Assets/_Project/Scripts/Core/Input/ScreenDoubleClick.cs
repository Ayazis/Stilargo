using System;
using System.Numerics;

namespace Stilargo.Core.Input
{
    /// <summary>
    /// Recognises a second click close to the first on screen within a short time, for clicks on things that are not
    /// an object, such as the ground.
    /// </summary>
    public sealed class ScreenDoubleClick
    {
        private readonly float _windowSeconds;
        private readonly float _radiusPixels;
        private Vector2 _lastPosition;
        private float _lastClickSeconds = float.NegativeInfinity;

        public ScreenDoubleClick(float windowSeconds, float radiusPixels)
        {
            if (!(windowSeconds > 0f) || float.IsInfinity(windowSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(windowSeconds), windowSeconds, "Must be a positive number.");
            }

            if (!(radiusPixels >= 0f) || float.IsInfinity(radiusPixels))
            {
                throw new ArgumentOutOfRangeException(nameof(radiusPixels), radiusPixels, "Must be a non-negative number.");
            }

            _windowSeconds = windowSeconds;
            _radiusPixels = radiusPixels;
        }

        /// <summary>Records a click and returns true when it completes a double click.</summary>
        public bool Register(Vector2 screenPosition, float timeSeconds)
        {
            bool isDouble = timeSeconds - _lastClickSeconds <= _windowSeconds
                && Vector2.Distance(screenPosition, _lastPosition) <= _radiusPixels;

            // A completed double click starts over, so a third click is a new first click.
            _lastClickSeconds = isDouble ? float.NegativeInfinity : timeSeconds;
            _lastPosition = screenPosition;
            return isDouble;
        }
    }
}
