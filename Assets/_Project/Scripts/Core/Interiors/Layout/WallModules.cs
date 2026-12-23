using System;
using System.Collections.Generic;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Fills a stretch of wall with wall models of a few fixed lengths, so every model stands at its true size. The
    /// lengths are 4, 3, 2 and 1 layout cells; the single cell is only used for a stretch of one cell.
    /// </summary>
    public static class WallModules
    {
        public const int LongestCells = 4;

        /// <summary>The module lengths in cells, in order along the stretch; together exactly <paramref name="lengthCells"/>.</summary>
        public static IReadOnlyList<int> Fill(int lengthCells)
        {
            if (lengthCells < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(lengthCells), lengthCells, "A wall stretch is at least one cell long.");
            }

            var modules = new List<int>();
            int left = lengthCells;
            while (left > 0)
            {
                // Five cells split as 3 + 2, because 4 + 1 would leave a sliver.
                int next = left == LongestCells + 1 ? LongestCells - 1 : Math.Min(left, LongestCells);
                modules.Add(next);
                left -= next;
            }

            return modules;
        }
    }
}
