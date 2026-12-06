using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// The material slots of foliage cards: alpha-cut quads that each carry a whole sprig of leaves
    /// (<c>Tools/Art/build_trees.py</c>, <c>make_leaf_cards.py</c>) or a clump of wheat stalks
    /// (<c>build_countryside.py</c>, <c>make_wheat_cards.py</c>).
    /// </summary>
    public static class FoliageCards
    {
        public const string LeafSlot = "LeafCard";
        public const string LightLeafSlot = "LeafCardLight";
        public const string PineSlot = "PineCard";
        public const string WheatSlot = "WheatCard";

        private static readonly HashSet<string> Slots = new HashSet<string> { LeafSlot, LightLeafSlot, PineSlot, WheatSlot };

        /// <summary>True when the renderer draws any leaf cards.</summary>
        public static bool AreDrawnBy(Renderer renderer)
        {
            return renderer.sharedMaterials.Any(material => material != null && Slots.Contains(material.name));
        }
    }
}
