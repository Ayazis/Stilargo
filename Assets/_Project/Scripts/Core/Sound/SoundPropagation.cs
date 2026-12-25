using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// Spreads a sound from cell to cell. In sight of its origin it runs in straight lines, so in an open room it is a
    /// clean circle. Where a corner is in the way it goes on from that corner, bent, and through a shut door it goes on
    /// muffled; both cost range. Walls stop it.
    /// </summary>
    public sealed class SoundPropagation
    {
        // Loud sounds cover so much ground that a coarser grid does.
        private const float FineGridRadiusMetres = 24f;
        private const float CoarseCellFactor = 2f;

        // A slightly better way round is not worth going over the same cells again.
        private const float WorthwhileGainMetres = 0.05f;

        private static readonly (int Columns, int Rows)[] Neighbours =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)
        };

        private readonly ISoundSpace _space;
        private readonly SoundTravelSettings _settings;
        private readonly SoundWave _wave;
        private readonly Queue<int> _pending = new Queue<int>();

        public SoundPropagation(ISoundSpace space, SoundTravelSettings settings)
        {
            _space = space ?? throw new ArgumentNullException(nameof(space));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _wave = new SoundWave(settings.CornerKeptFraction);
        }

        /// <summary>
        /// Lets a sound out at <paramref name="source"/>. The result is reused by the next call; see <see cref="SoundWave"/>.
        /// </summary>
        public SoundWave Spread(Vector3 source, float radiusMetres, float throughWallsMetres = 0f)
        {
            Begin(source, radiusMetres, throughWallsMetres);
            while (!Continue())
            {
            }

            return _wave;
        }

        /// <summary>What the last sound reached, or has reached so far while <see cref="Continue"/> has work left.</summary>
        public SoundWave Wave => _wave;

        /// <summary>Lets a sound out that <see cref="Continue"/> then spreads, for one that needn't be known at once.</summary>
        public void Begin(Vector3 source, float radiusMetres, float throughWallsMetres = 0f)
        {
            if (!(radiusMetres > 0f) || float.IsInfinity(radiusMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(radiusMetres), radiusMetres, "Must be a positive number.");
            }

            float cellMetres = radiusMetres > FineGridRadiusMetres ? _space.CellMetres * CoarseCellFactor : _space.CellMetres;
            _wave.Begin(source, radiusMetres, throughWallsMetres, new SoundGrid(_space, source, radiusMetres, cellMetres));
            _pending.Clear();
            LetOut(source, radiusMetres);
        }

        /// <summary>Spreads the sound on from one more cell; true once it has got everywhere it goes.</summary>
        public bool Continue()
        {
            if (_pending.Count > 0)
            {
                SpreadFrom(_pending.Dequeue());
            }

            return _pending.Count == 0;
        }

        // A door's sound starts on the line between two rooms, so the cells round the source count as starts too.
        private void LetOut(Vector3 source, float radiusMetres)
        {
            int start = _wave.Grid.IndexOf(source);
            _wave.AddSource(new SoundOrigin(source, new SoundSample(0f, radiusMetres)));
            _wave.Reach(start, SoundWave.SourceId, radiusMetres);
            _pending.Enqueue(start);
            foreach ((int columns, int rows) in Neighbours)
            {
                int cell = _wave.Grid.Neighbour(start, columns, rows);
                Vector3 centre = _wave.Grid.CentreOf(cell);
                if (_space.Between(source, centre) == SoundBarrier.None)
                {
                    TryReach(cell, SoundWave.SourceId, _wave.OriginOf(start).At(centre, _settings.CornerKeptFraction));
                }
            }
        }

        private void SpreadFrom(int cell)
        {
            foreach ((int columns, int rows) in Neighbours)
            {
                int next = _wave.Grid.Neighbour(cell, columns, rows);
                if (next >= 0)
                {
                    Step(cell, next);
                }
            }

            int storey = _wave.Grid.StoreyOf(cell);
            ChangeStorey(cell, storey - 1);
            ChangeStorey(cell, storey + 1);
        }

        private void Step(int cell, int next)
        {
            Vector3 target = _wave.Grid.CentreOf(next);
            SoundOrigin origin = _wave.OriginOf(cell);
            SoundSample direct = origin.At(target, _settings.CornerKeptFraction);

            // Nothing beats the straight way, so when even that is no gain the walls needn't be checked.
            if (!IsGain(next, direct.RangeLeftMetres))
            {
                return;
            }

            if (_space.Between(origin.Position, target) == SoundBarrier.None)
            {
                TryReach(next, _wave.OriginIdOf(cell), direct);
                return;
            }

            Vector3 centre = _wave.Grid.CentreOf(cell);
            SoundBarrier barrier = _space.Between(centre, target);
            if (barrier == SoundBarrier.Solid)
            {
                return;
            }

            SoundOrigin bend = origin.Continue(centre, origin.At(centre, _settings.CornerKeptFraction));
            SoundSample bent = bend.At(target, _settings.CornerKeptFraction);
            if (barrier == SoundBarrier.Muffling)
            {
                GoThrough(next, _wave.OriginIdOf(cell), bend, bent);
            }
            else if (IsGain(next, bent.RangeLeftMetres))
            {
                TryReach(next, _wave.AddOrigin(bend, _wave.OriginIdOf(cell)), bent);
            }
        }

        private void GoThrough(int next, int parentId, SoundOrigin before, SoundSample sample)
        {
            var muffled = new SoundSample(sample.TravelledMetres, sample.RangeLeftMetres * _settings.ShutDoorKeptFraction);
            if (sample.RangeLeftMetres > 0f && IsGain(next, muffled.RangeLeftMetres))
            {
                TryReach(next, _wave.AddOrigin(before.Continue(_wave.Grid.CentreOf(next), muffled), parentId), muffled);
            }
        }

        private void ChangeStorey(int cell, int otherStorey)
        {
            int next = _wave.Grid.OnStorey(cell, otherStorey);
            Vector3 centre = _wave.Grid.CentreOf(cell);
            if (next < 0 || !_space.IsOpenTo(centre, otherStorey))
            {
                return;
            }

            float climb = Math.Abs(_space.HeightOf(otherStorey) - centre.Y);
            SoundSample here = _wave.OriginOf(cell).At(centre, _settings.CornerKeptFraction);
            var there = new SoundSample(here.TravelledMetres + climb, here.RangeLeftMetres - climb);
            if (IsGain(next, there.RangeLeftMetres))
            {
                TryReach(next, _wave.AddOrigin(new SoundOrigin(_wave.Grid.CentreOf(next), there), _wave.OriginIdOf(cell)), there);
            }
        }

        private void TryReach(int cell, int originId, SoundSample sample)
        {
            if (IsGain(cell, sample.RangeLeftMetres))
            {
                _wave.Reach(cell, originId, sample.RangeLeftMetres);
                _pending.Enqueue(cell);
            }
        }

        // The range may end inside a cell, so cells whose middle is just out of range still count.
        private bool IsGain(int cell, float rangeLeftMetres)
        {
            return _wave.HasReached(cell)
                ? rangeLeftMetres > _wave.RangeLeftIn(cell) + WorthwhileGainMetres
                : rangeLeftMetres > -_wave.CellMetres;
        }
    }
}
