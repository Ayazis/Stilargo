using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Difficulties
{
    /// <summary>The difficulties to choose from, in menu order, and the one a new player starts with.</summary>
    public sealed class DifficultyLevels
    {
        private readonly IReadOnlyList<DifficultyLevel> _levels;

        public DifficultyLevels(IEnumerable<DifficultyLevel> levels, string defaultName)
        {
            _levels = (levels ?? throw new ArgumentNullException(nameof(levels))).ToList();
            if (_levels.Select(level => level.Name).Distinct().Count() != _levels.Count)
            {
                throw new ArgumentException("Two difficulties have the same name.", nameof(levels));
            }

            Default = Find(defaultName) ?? throw new ArgumentException($"The default difficulty '{defaultName}' is not in the list.", nameof(defaultName));
        }

        public DifficultyLevel Default { get; }

        /// <summary>Null when there is no such difficulty.</summary>
        public DifficultyLevel Find(string name)
        {
            return _levels.FirstOrDefault(level => level.Name == name);
        }

        /// <summary>The next one in the list; the first again after the last.</summary>
        public DifficultyLevel After(DifficultyLevel level)
        {
            int index = _levels.TakeWhile(other => other != level).Count();
            return _levels[(index + 1) % _levels.Count];
        }
    }
}
