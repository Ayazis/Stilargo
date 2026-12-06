using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Rendering;

namespace Stilargo.Core.City
{
    /// <summary>
    /// The tints one kind of building material may get (<c>BuildingVariation.json</c> → <c>slots</c>): every material
    /// whose name starts with <see cref="MaterialPrefix"/> (e.g. "Plaster", "Shutter") is multiplied by one of them.
    /// </summary>
    public sealed class TintSlot
    {
        private readonly List<LinearColor> _tints;

        public TintSlot(string materialPrefix, IEnumerable<LinearColor> tints)
        {
            if (string.IsNullOrWhiteSpace(materialPrefix))
            {
                throw new ArgumentException("A tint slot needs a material name prefix.", nameof(materialPrefix));
            }

            _tints = (tints ?? throw new ArgumentNullException(nameof(tints))).ToList();
            if (_tints.Count == 0)
            {
                throw new ArgumentException($"Tint slot '{materialPrefix}' needs at least one tint.", nameof(tints));
            }

            MaterialPrefix = materialPrefix;
        }

        public string MaterialPrefix { get; }

        public IReadOnlyList<LinearColor> Tints => _tints;

        public bool Matches(string materialName)
        {
            return materialName != null && materialName.StartsWith(MaterialPrefix, StringComparison.Ordinal);
        }
    }
}
