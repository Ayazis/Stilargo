using System;
using System.Numerics;

namespace Stilargo.Core.Rendering
{
    /// <summary>Where a camera stands and looks, with the directions of the rays through its four screen corners.</summary>
    public readonly struct CameraView
    {
        public const int CornerCount = 4;

        private readonly Vector3[] _cornerDirections;

        public CameraView(Vector3 position, Vector3 forward, Vector3[] cornerDirections)
        {
            if (cornerDirections == null || cornerDirections.Length != CornerCount)
            {
                throw new ArgumentException($"Pass exactly {CornerCount} corner directions.", nameof(cornerDirections));
            }

            Position = position;
            Forward = forward;
            _cornerDirections = cornerDirections;
        }

        public Vector3 Position { get; }

        /// <summary>Unit length; view depth is measured along it.</summary>
        public Vector3 Forward { get; }

        public Vector3 CornerDirection(int index)
        {
            return _cornerDirections[index];
        }
    }
}
