using System.Numerics;
using Stilargo.Core.Intel;

namespace Stilargo.Tests.EditMode.Intel
{
    public sealed class FakeObserver : IIntelObserver
    {
        public FakeObserver(Vector3 position, int reconLevel, float sightRadiusMetres)
        {
            Position = position;
            ReconLevel = reconLevel;
            SightRadiusMetres = sightRadiusMetres;
        }

        public bool IsAlive { get; set; } = true;

        public Vector3 Position { get; set; }

        public int ReconLevel { get; }

        public float SightRadiusMetres { get; }
    }
}
