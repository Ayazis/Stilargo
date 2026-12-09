using System;

namespace Stilargo.Core.Interiors
{
    /// <summary>A floor's kind and the name the building panel shows for it.</summary>
    public readonly struct FloorLabel
    {
        public FloorLabel(FloorKind kind, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A floor needs a name.", nameof(name));
            }

            Kind = kind;
            Name = name;
        }

        public FloorKind Kind { get; }

        public string Name { get; }
    }
}
