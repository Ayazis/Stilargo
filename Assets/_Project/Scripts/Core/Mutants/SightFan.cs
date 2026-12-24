using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// The outline of everything a mutant can see from where it stands: a closed ring of points around it, each at the
    /// end of a sight line cut off by the same obstacles as its real sight. Extra lines find the corners where the view
    /// suddenly reaches further, so few rays still give sharp edges.
    /// </summary>
    public sealed class SightFan
    {
        private const float FullTurnDegrees = 360f;
        private const float Half = 0.5f;
        // Just inside the edge of the view, where rounding can't push a ray out of it.
        private const float EdgeInsetDegrees = 0.05f;
        private const float FullExposure = 1f;
        // The small ring it notices behind its back needs little detail.
        private const int RaysBehind = 12;
        private const float CornerJumpMetres = 0.75f;
        private const int CornerSteps = 5;

        private readonly int _rays;
        private readonly List<Vector3> _outline = new List<Vector3>();
        private MutantSenses _senses;
        private Vector3 _eye;

        public SightFan(int rays)
        {
            if (rays < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(rays), rays, "A fan needs at least two rays.");
            }

            _rays = rays;
        }

        /// <summary>The ring found by the last <see cref="Trace"/>, in order; the last point joins up with the first.</summary>
        public IReadOnlyList<Vector3> Outline => _outline;

        /// <summary>Looks around from <paramref name="eye"/>, as far as someone who doesn't hide would be noticed.</summary>
        public void Trace(MutantSenses senses, Vector3 eye)
        {
            _senses = senses ?? throw new ArgumentNullException(nameof(senses));
            _eye = eye;
            _outline.Clear();
            float edge = senses.ViewAngleDegrees * Half;
            Sweep(EdgeInsetDegrees - edge, edge - EdgeInsetDegrees, _rays);
            float behind = edge + EdgeInsetDegrees;
            if (behind < FullTurnDegrees * Half)
            {
                Sweep(behind, FullTurnDegrees - behind, RaysBehind);
            }
        }

        private void Sweep(float fromDegrees, float toDegrees, int rays)
        {
            Ray previous = Cast(fromDegrees);
            _outline.Add(previous.End);
            for (int i = 1; i < rays; i++)
            {
                Ray next = Cast(fromDegrees + ((toDegrees - fromDegrees) * i / (rays - 1)));
                AddCornerBetween(previous, next);
                _outline.Add(next.End);
                previous = next;
            }
        }

        // Halves the gap towards the bearing where the view jumps, and adds the last point on either side of it.
        private void AddCornerBetween(Ray first, Ray second)
        {
            if (MathF.Abs(first.Metres - second.Metres) < CornerJumpMetres)
            {
                return;
            }

            Ray before = first;
            Ray after = second;
            for (int step = 0; step < CornerSteps; step++)
            {
                Ray middle = Cast((before.Degrees + after.Degrees) * Half);
                if (MathF.Abs(middle.Metres - before.Metres) < MathF.Abs(middle.Metres - after.Metres))
                {
                    before = middle;
                }
                else
                {
                    after = middle;
                }
            }

            _outline.Add(before.End);
            _outline.Add(after.End);
        }

        private Ray Cast(float degrees)
        {
            Vector3 end = _senses.SightEnd(_eye, degrees, FullExposure);
            return new Ray(degrees, end, Vector3.Distance(_eye, end));
        }

        private readonly struct Ray
        {
            public Ray(float degrees, Vector3 end, float metres)
            {
                Degrees = degrees;
                End = end;
                Metres = metres;
            }

            /// <summary>Its bearing from straight ahead.</summary>
            public float Degrees { get; }

            public Vector3 End { get; }

            public float Metres { get; }
        }
    }
}
