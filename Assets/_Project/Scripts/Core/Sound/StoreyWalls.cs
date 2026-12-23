using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// One storey's walls laid out flat for sound, which asks for thousands of lines per noise. Positions are in layout cells.
    /// </summary>
    internal sealed class StoreyWalls
    {
        // A door's sound starts on the line of its own wall, which must not count as in the way.
        private const float TouchCells = 0.01f;

        private readonly Wall[] _walls;

        public StoreyWalls(IReadOnlyList<WallPiece> walls)
        {
            _walls = new Wall[walls.Count];
            for (int i = 0; i < _walls.Length; i++)
            {
                _walls[i] = new Wall(walls[i]);
            }
        }

        /// <summary>What stands on a straight line: walls stop a sound, shut doors and windows muffle it.</summary>
        public SoundBarrier Between(Vector2 start, Vector2 end, IDoorways doorways)
        {
            var barrier = SoundBarrier.None;
            for (int i = 0; i < _walls.Length; i++)
            {
                ref readonly Wall wall = ref _walls[i];
                if (!wall.IsCrossedBy(start, end))
                {
                    continue;
                }

                WallPieceKind kind = wall.Piece.Kind;
                if (kind == WallPieceKind.Solid)
                {
                    return SoundBarrier.Solid;
                }

                if (kind == WallPieceKind.Window || doorways.IsShut(wall.Piece))
                {
                    barrier = SoundBarrier.Muffling;
                }
            }

            return barrier;
        }

        private readonly struct Wall
        {
            private readonly bool _isAlongX;
            private readonly float _line;
            private readonly float _from;
            private readonly float _to;

            public Wall(WallPiece piece)
            {
                Piece = piece;
                WallLine line = piece.Line;
                _isAlongX = line.Axis == WallAxis.AlongX;
                _line = _isAlongX ? line.Start.Y : line.Start.X;
                _from = _isAlongX ? line.Start.X : line.Start.Y;
                _to = _from + line.Length;
            }

            public WallPiece Piece { get; }

            public bool IsCrossedBy(Vector2 start, Vector2 end)
            {
                float before = (_isAlongX ? start.Y : start.X) - _line;
                float after = (_isAlongX ? end.Y : end.X) - _line;
                bool isOnOneSide = before * after >= 0f || Math.Abs(before) < TouchCells || Math.Abs(after) < TouchCells;
                if (isOnOneSide)
                {
                    return false;
                }

                float share = before / (before - after);
                float along = _isAlongX ? start.X + ((end.X - start.X) * share) : start.Y + ((end.Y - start.Y) * share);
                return along >= _from && along <= _to;
            }
        }
    }
}
