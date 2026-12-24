using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.Remains
{
    /// <summary>What a century of neglect left lying about the town, loaded from <c>Remains.json</c>.</summary>
    public sealed class RemainsSettings
    {
        public const float DefaultClearanceMetres = 12f;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>How far remains stay from where soldiers come in and from the houses they can walk into.</summary>
        public float ClearanceMetres { get; private set; } = DefaultClearanceMetres;

        public IReadOnlyList<RemainsGroup> Groups { get; private set; } = Array.Empty<RemainsGroup>();

        public RemainsSettings Disabled()
        {
            IsEnabled = false;
            return this;
        }

        public RemainsSettings WithClearance(float metres)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, "Must be zero or a positive number.");
            }

            ClearanceMetres = metres;
            return this;
        }

        public RemainsSettings WithGroups(IEnumerable<RemainsGroup> groups)
        {
            RemainsGroup[] list = (groups ?? throw new ArgumentNullException(nameof(groups))).ToArray();
            if (list.Select(group => group.Name).Distinct(StringComparer.Ordinal).Count() != list.Length)
            {
                throw new ArgumentException("Every group of remains needs a name of its own.", nameof(groups));
            }

            Groups = list;
            return this;
        }
    }
}
