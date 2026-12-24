using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Gameplay.City
{
    /// <summary>Turns the prop names of a config file into <see cref="PropKind"/>s.</summary>
    internal static class PropKindNames
    {
        public static PropKind[] Parse(IEnumerable<string> names, string fileName)
        {
            return names.Select(name => Parse(name, fileName)).ToArray();
        }

        private static PropKind Parse(string name, string fileName)
        {
            if (!Enum.TryParse(name, false, out PropKind kind) || !Enum.IsDefined(typeof(PropKind), kind))
            {
                throw new InvalidOperationException($"{fileName}: '{name}' is not a prop kind. Use one of: {string.Join(", ", Enum.GetNames(typeof(PropKind)))}.");
            }

            return kind;
        }
    }
}
