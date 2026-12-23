using System;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>A stretch of one wall piece with the same room along its whole length on either side.</summary>
    public sealed class WallRun
    {
        public WallRun(WallLine line, LayoutRoom before, LayoutRoom beyond)
        {
            if (before == null && beyond == null)
            {
                throw new ArgumentException($"A wall on {line} has a room on at least one side.");
            }

            Line = line;
            Before = before;
            Beyond = beyond;
        }

        public WallLine Line { get; }

        /// <summary>The room south or west of the wall; null outside the house.</summary>
        public LayoutRoom Before { get; }

        /// <summary>The room north or east of the wall; null outside the house.</summary>
        public LayoutRoom Beyond { get; }
    }
}
