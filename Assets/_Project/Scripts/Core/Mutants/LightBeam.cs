using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>Where a flashlight shines, as far as mutants care: a level cone from its bearer.</summary>
    public readonly struct LightBeam
    {
        private readonly Vector2 _ahead;
        private readonly float _halfConeCosine;
        private readonly float _rangeMetres;

        public LightBeam(Vector3 source, Vector3 ahead, float coneDegrees, float rangeMetres)
        {
            Source = source;
            _ahead = Vector2.Normalize(new Vector2(ahead.X, ahead.Z));
            _halfConeCosine = MathF.Cos(coneDegrees / 2f * MathF.PI / 180f);
            _rangeMetres = rangeMetres;
        }

        public Vector3 Source { get; }

        public bool Reaches(Vector3 point)
        {
            var towards = new Vector2(point.X - Source.X, point.Z - Source.Z);
            return GroundDistance.Between(Source, point) <= _rangeMetres && Vector2.Dot(towards, _ahead) >= _halfConeCosine * towards.Length();
        }
    }
}
