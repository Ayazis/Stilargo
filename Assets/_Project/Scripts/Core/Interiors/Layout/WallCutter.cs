using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Cuts a wall line into solid pieces and its openings, in order along the line.</summary>
    public static class WallCutter
    {
        public static List<WallPiece> Cut(WallLine line, IEnumerable<WallOpening> openings)
        {
            if (openings == null)
            {
                throw new ArgumentNullException(nameof(openings));
            }

            var pieces = new List<WallPiece>();
            int position = 0;
            foreach (WallOpening opening in openings.OrderBy(opening => opening.Offset))
            {
                if (opening.Offset < position || opening.End > line.Length)
                {
                    throw new ArgumentException($"Openings on {line} overlap or run past its end.", nameof(openings));
                }

                AddIfAny(pieces, Solid(line, position, opening.Offset));
                pieces.Add(new WallPiece(line.Part(opening.Offset, opening.Width), opening.Kind));
                position = opening.End;
            }

            AddIfAny(pieces, Solid(line, position, line.Length));
            return pieces;
        }

        private static WallPiece Solid(WallLine line, int from, int to)
        {
            return to > from ? new WallPiece(line.Part(from, to - from), WallPieceKind.Solid) : null;
        }

        private static void AddIfAny(List<WallPiece> pieces, WallPiece piece)
        {
            if (piece != null)
            {
                pieces.Add(piece);
            }
        }
    }
}
