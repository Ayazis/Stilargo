using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>One object to highlight this frame: its renderers, whether it gets the outline, and how white its flash is.</summary>
    public readonly struct HighlightDraw
    {
        public HighlightDraw(Renderer[] renderers, float outline, float fill)
        {
            Renderers = renderers;
            Outline = outline;
            Fill = fill;
        }

        public Renderer[] Renderers { get; }

        /// <summary>1 for the hovered object, which gets the outline; 0 for one that only flashes.</summary>
        public float Outline { get; }

        /// <summary>How white the object is drawn over, 0 to 1.</summary>
        public float Fill { get; }
    }
}
