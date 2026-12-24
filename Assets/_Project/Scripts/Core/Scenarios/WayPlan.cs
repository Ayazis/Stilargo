using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.City;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// Lays out the open ground between two houses: thickets left and right of the straight line in turn, so there is
    /// always one to reach next, and beats for patrols in the gaps between them. Points are world X and Z.
    /// </summary>
    public sealed class WayPlan
    {
        private const float Half = 0.5f;

        // Off the line by this share of its length, so a thicket covers the line itself but leaves a way round it.
        private const float OffLineShare = 0.35f;

        private readonly WaySettings _settings;
        private readonly Vector2 _from;
        private readonly Vector2 _ahead;
        private readonly float _start;
        private readonly float _end;

        public WayPlan(WaySettings settings, Vector2 from, Vector2 to)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            float metres = Vector2.Distance(from, to);
            _from = from;
            _ahead = metres > 0f ? (to - from) / metres : throw new ArgumentException("A way needs two different ends.", nameof(to));
            _start = settings.ClearOfHousesMetres;
            _end = metres - settings.ClearOfHousesMetres;
        }

        // Thickets stand square to the map, across whichever way the line mostly goes.
        private bool IsNorthward => MathF.Abs(_ahead.Y) >= MathF.Abs(_ahead.X);

        public IReadOnlyList<GroundRect> Thickets()
        {
            var thickets = new List<GroundRect>();
            float side = 1f;
            for (float along = _start; along <= _end; along += _settings.ThicketSpacingMetres)
            {
                Vector2 centre = PointAt(along) + (Across * (side * _settings.ThicketLengthMetres * OffLineShare));
                thickets.Add(RectAround(centre));
                side = -side;
            }

            return thickets;
        }

        /// <summary>Both ends of each patrol's beat, in the middle of the gaps between thickets.</summary>
        public IReadOnlyList<(Vector2 From, Vector2 To)> Patrols()
        {
            var beats = new List<(Vector2, Vector2)>();
            for (int patrol = 0; patrol < _settings.PatrolCount && _end > _start; patrol++)
            {
                float along = _start + ((_end - _start) * (patrol + Half) / _settings.PatrolCount);
                float gap = MathF.Floor((along - _start) / _settings.ThicketSpacingMetres) + Half;
                Vector2 middle = PointAt(MathF.Min(_end, _start + (gap * _settings.ThicketSpacingMetres)));
                Vector2 reach = Across * (_settings.PatrolBeatMetres * Half);
                beats.Add((middle - reach, middle + reach));
            }

            return beats;
        }

        private Vector2 Across => IsNorthward ? Vector2.UnitX : Vector2.UnitY;

        private Vector2 PointAt(float along)
        {
            return _from + (_ahead * along);
        }

        private GroundRect RectAround(Vector2 centre)
        {
            Vector2 half = (Across * _settings.ThicketLengthMetres * Half) + ((Vector2.One - Across) * _settings.ThicketDepthMetres * Half);
            return new GroundRect(centre.X - half.X, centre.Y - half.Y, centre.X + half.X, centre.Y + half.Y);
        }
    }
}
