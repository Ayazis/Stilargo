using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Copies of materials in another base colour, one per colour, shared by everything that wears it. A property block
    /// per object would do the same, but takes that object out of Unity's batching: each of its draws is then set up alone.
    /// </summary>
    public sealed class TintedMaterials
    {
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        private readonly Dictionary<(Material Original, Color Colour), Material> _copies = new Dictionary<(Material, Color), Material>();

        public int Count => _copies.Count;

        public static bool CanTint(Material material)
        {
            return material != null && material.HasProperty(BaseColour);
        }

        /// <summary><paramref name="original"/> with its base colour multiplied by <paramref name="tint"/>; itself for a tint of one.</summary>
        public Material Multiplied(Material original, Color tint)
        {
            if (!CanTint(original))
            {
                throw new ArgumentException("A tint needs a material with a base colour.", nameof(original));
            }

            Color colour = original.GetColor(BaseColour);
            return InColour(original, new Color(colour.r * tint.r, colour.g * tint.g, colour.b * tint.b, colour.a));
        }

        /// <summary><paramref name="original"/> with <paramref name="colour"/> as its base colour; itself when it has that already.</summary>
        public Material InColour(Material original, Color colour)
        {
            if (!CanTint(original))
            {
                throw new ArgumentException("A colour needs a material with a base colour.", nameof(original));
            }

            if (original.GetColor(BaseColour) == colour)
            {
                return original;
            }

            if (!_copies.TryGetValue((original, colour), out Material copy))
            {
                // The name stays: other code finds a model's slots by their material's name.
                copy = new Material(original) { name = original.name };
                copy.SetColor(BaseColour, colour);
                _copies.Add((original, colour), copy);
            }

            return copy;
        }
    }
}
