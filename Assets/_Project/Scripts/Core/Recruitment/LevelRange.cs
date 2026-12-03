using System;

namespace Stilargo.Core.Recruitment
{
    /// <summary>An inclusive range of skill levels, such as 2 to 4.</summary>
    public readonly struct LevelRange
    {
        public LevelRange(int min, int max)
        {
            if (min < 0 || max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, $"A level range needs 0 <= min <= max, got {min} to {max}.");
            }

            Min = min;
            Max = max;
        }

        public int Min { get; }

        public int Max { get; }

        public int Count => Max - Min + 1;

        public bool Contains(int level)
        {
            return level >= Min && level <= Max;
        }
    }
}
