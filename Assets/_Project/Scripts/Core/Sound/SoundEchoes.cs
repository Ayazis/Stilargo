using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// Bounces a sound off the nearest walls, the way light mirrors: an echo runs in straight lines from the source's
    /// mirror image behind the wall. Only for the drawing. The sound itself always gets to a place in the same room
    /// sooner and stronger than its echo, so nobody hears further because of one.
    /// </summary>
    public sealed class SoundEchoes
    {
        private const int MaxWalls = 4;

        // The echo off a wall right behind the source can't be told from the sound itself.
        private const float NearestWallMetres = 0.4f;
        private const float InsideWallMetres = 0.05f;
        private const float Half = 0.5f;

        private readonly ISoundSpace _space;
        private readonly float _keptFraction;
        private readonly List<Wall> _walls = new List<Wall>();
        private readonly HashSet<(int Wall, int Cell)> _lit = new HashSet<(int Wall, int Cell)>();
        private readonly List<SoundEcho> _echoes = new List<SoundEcho>();

        public SoundEchoes(ISoundSpace space, float keptFraction)
        {
            _space = space ?? throw new ArgumentNullException(nameof(space));
            _keptFraction = keptFraction;
        }

        /// <summary>The echoes of a sound; the list is reused by the next call.</summary>
        public IReadOnlyList<SoundEcho> Trace(SoundWave wave)
        {
            _walls.Clear();
            _lit.Clear();
            _echoes.Clear();
            if (_keptFraction <= 0f)
            {
                return _echoes;
            }

            FindWalls(wave);
            for (int count = 0; count < MaxWalls; count++)
            {
                int nearest = NearestUnusedWall();
                if (nearest < 0)
                {
                    break;
                }

                BounceOff(wave, nearest);
                _walls[nearest] = _walls[nearest].AsUsed();
            }

            return _echoes;
        }

        // A wall in plain sight of the source stands where the straight sound got into a cell but not into the next.
        private void FindWalls(SoundWave wave)
        {
            for (int cell = 0; cell < wave.CellCount; cell++)
            {
                int index = wave.IndexIn(cell);
                if (wave.OriginIdOf(index) == SoundWave.SourceId && wave.RangeLeftIn(index) > 0f)
                {
                    LookForWall(wave, index, 1, 0);
                    LookForWall(wave, index, -1, 0);
                    LookForWall(wave, index, 0, 1);
                    LookForWall(wave, index, 0, -1);
                }
            }
        }

        private void LookForWall(SoundWave wave, int index, int columns, int rows)
        {
            int next = wave.Grid.Neighbour(index, columns, rows);
            if (next < 0 || (wave.HasReached(next) && wave.OriginIdOf(next) == SoundWave.SourceId))
            {
                return;
            }

            Vector3 centre = wave.Grid.CentreOf(index);
            if (_space.Between(centre, wave.Grid.CentreOf(next)) == SoundBarrier.None)
            {
                return;
            }

            var facing = new Vector3(columns, 0f, rows);
            float distance = Vector3.Dot(centre - wave.Source, facing) + (wave.CellMetres * Half);
            if (distance >= NearestWallMetres && distance < wave.RadiusMetres)
            {
                _lit.Add((WallAt(facing, distance), index));
            }
        }

        private int WallAt(Vector3 facing, float distance)
        {
            for (int i = 0; i < _walls.Count; i++)
            {
                if (_walls[i].Facing == facing && MathF.Abs(_walls[i].DistanceMetres - distance) < InsideWallMetres)
                {
                    return i;
                }
            }

            _walls.Add(new Wall(facing, distance, false));
            return _walls.Count - 1;
        }

        private int NearestUnusedWall()
        {
            int nearest = -1;
            for (int i = 0; i < _walls.Count; i++)
            {
                if (!_walls[i].IsUsed && (nearest < 0 || _walls[i].DistanceMetres < _walls[nearest].DistanceMetres))
                {
                    nearest = i;
                }
            }

            return nearest;
        }

        private void BounceOff(SoundWave wave, int wallId)
        {
            Wall wall = _walls[wallId];
            Vector3 image = wave.Source + (wall.Facing * (wall.DistanceMetres * 2f));
            float range = wall.DistanceMetres + ((wave.RadiusMetres - wall.DistanceMetres) * _keptFraction);
            var mirrored = new SoundOrigin(image, new SoundSample(0f, range));
            for (int cell = 0; cell < wave.CellCount; cell++)
            {
                int index = wave.IndexIn(cell);
                Vector3 centre = wave.Grid.CentreOf(index);
                if (wave.OriginIdOf(index) == SoundWave.SourceId
                    && Vector3.Distance(image, centre) < range
                    && ComesBackTo(wave, wallId, image, centre))
                {
                    _echoes.Add(new SoundEcho(centre, mirrored));
                }
            }
        }

        private bool ComesBackTo(SoundWave wave, int wallId, Vector3 image, Vector3 point)
        {
            Wall wall = _walls[wallId];
            float behindWall = wall.DistanceMetres;
            float inFront = behindWall - Vector3.Dot(point - wave.Source, wall.Facing);
            if (inFront <= 0f)
            {
                return false;
            }

            Vector3 bounce = Vector3.Lerp(image, point, behindWall / (behindWall + inFront)) - (wall.Facing * InsideWallMetres);
            return _lit.Contains((wallId, wave.Grid.IndexOf(bounce))) && _space.Between(bounce, point) == SoundBarrier.None;
        }

        /// <summary>A flat wall, by the way the sound runs into it and how far from the source.</summary>
        private readonly struct Wall
        {
            public Wall(Vector3 facing, float distanceMetres, bool isUsed)
            {
                Facing = facing;
                DistanceMetres = distanceMetres;
                IsUsed = isUsed;
            }

            public Vector3 Facing { get; }

            public float DistanceMetres { get; }

            public bool IsUsed { get; }

            public Wall AsUsed()
            {
                return new Wall(Facing, DistanceMetres, true);
            }
        }
    }
}
