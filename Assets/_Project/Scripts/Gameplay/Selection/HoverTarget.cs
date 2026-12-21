using Stilargo.Core.Selection;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>What the pointer is over: the object to outline and what kind of thing it is.</summary>
    public readonly struct HoverTarget
    {
        public HoverTarget(GameObject look, HoverKind kind)
        {
            Look = look;
            Kind = kind;
        }

        public static HoverTarget Nothing => new HoverTarget(null, HoverKind.None);

        /// <summary>The object whose renderers get the outline; null when <see cref="Kind"/> is none or it has no model.</summary>
        public GameObject Look { get; }

        public HoverKind Kind { get; }
    }
}
