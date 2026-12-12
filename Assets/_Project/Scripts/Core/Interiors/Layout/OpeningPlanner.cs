using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Places doors and windows on wall lines. Openings keep a cell of solid wall from every junction (where another
    /// wall meets the line) and from each other, so a doorway never opens into the end of a wall.
    /// </summary>
    public sealed class OpeningPlanner
    {
        private const int Margin = 1;

        private readonly StartHouseSettings _settings;
        private readonly Random _random;

        public OpeningPlanner(StartHouseSettings settings, Random random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>
        /// A door at a random spot on <paramref name="line"/> whose offset passes <paramref name="isClear"/>. Falls back
        /// to touching a junction when no spot keeps a margin; fails when the line has no room for a door at all.
        /// </summary>
        public WallOpening Door(WallLine line, IReadOnlyCollection<int> junctions, Func<int, bool> isClear)
        {
            int width = _settings.DoorWidthCells;
            List<int> offsets = Offsets(line, width, Margin).Where(offset => KeepsClearOf(junctions, new WallOpening(offset, width, WallPieceKind.Door), Margin) && isClear(offset)).ToList();
            if (offsets.Count == 0)
            {
                offsets = Offsets(line, width, 0).Where(offset => KeepsClearOf(junctions, new WallOpening(offset, width, WallPieceKind.Door), 0) && isClear(offset)).ToList();
            }

            if (offsets.Count == 0)
            {
                throw new InvalidOperationException($"No room for a {width}-cell door on the wall {line}; check the room and door sizes in StartHouse.json.");
            }

            return new WallOpening(offsets[_random.Next(offsets.Count)], width, WallPieceKind.Door);
        }

        /// <summary>Windows spread along <paramref name="line"/>, clear of its junctions and of the openings already on it.</summary>
        public List<WallOpening> Windows(WallLine line, IReadOnlyCollection<int> junctions, IReadOnlyList<WallOpening> taken)
        {
            int width = _settings.WindowWidthCells;
            var windows = new List<WallOpening>();
            int offset = Margin;
            while (offset + width + Margin <= line.Length)
            {
                var window = new WallOpening(offset, width, WallPieceKind.Window);
                if (KeepsClearOf(junctions, window, Margin) && !taken.Concat(windows).Any(other => Touches(other, window)))
                {
                    windows.Add(window);
                    offset += width + _settings.WindowSpacingCells;
                    continue;
                }

                offset++;
            }

            return windows;
        }

        private static IEnumerable<int> Offsets(WallLine line, int width, int margin)
        {
            return Enumerable.Range(margin, Math.Max(0, line.Length - width - margin - margin + 1));
        }

        private static bool KeepsClearOf(IReadOnlyCollection<int> junctions, WallOpening opening, int margin)
        {
            return junctions.All(junction => junction <= opening.Offset - margin || junction >= opening.End + margin);
        }

        private static bool Touches(WallOpening a, WallOpening b)
        {
            return a.Offset <= b.End + Margin && b.Offset <= a.End + Margin;
        }
    }
}
