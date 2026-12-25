using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Water;

namespace Stilargo.Tests.EditMode.Water
{
    /// <summary>Water everywhere below a level.</summary>
    internal sealed class FakeOpenWater : IOpenWater
    {
        private readonly float _level;

        public FakeOpenWater(float level)
        {
            _level = level;
        }

        public List<SplashKind> Splashes { get; } = new List<SplashKind>();

        public bool TryHit(Vector3 origin, Vector3 direction, out Vector3 point)
        {
            point = origin + (direction * ((_level - origin.Y) / direction.Y));
            return direction.Y < 0f;
        }

        public bool IsWaterAt(Vector3 point)
        {
            return point.Y <= _level;
        }

        public void Splash(Vector3 point, SplashKind kind)
        {
            Splashes.Add(kind);
        }
    }
}
