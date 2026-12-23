using System;
using System.Collections.Generic;

namespace Stilargo.Core.Hud
{
    /// <summary>A headed group of graphics menu sliders and buttons; the sliders come first.</summary>
    public sealed class GraphicsMenuSection
    {
        public GraphicsMenuSection(string title, IReadOnlyList<GraphicsMenuItem> items)
            : this(title, Array.Empty<GraphicsMenuSlider>(), items)
        {
        }

        public GraphicsMenuSection(string title, IReadOnlyList<GraphicsMenuSlider> sliders, IReadOnlyList<GraphicsMenuItem> items)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Sliders = sliders ?? throw new ArgumentNullException(nameof(sliders));
            Items = items ?? throw new ArgumentNullException(nameof(items));
        }

        public string Title { get; }

        /// <summary>True when the buttons are as wide as their text and fill rows, instead of one below the other.</summary>
        public bool AreItemsSideBySide { get; private set; }

        public IReadOnlyList<GraphicsMenuSlider> Sliders { get; }

        public IReadOnlyList<GraphicsMenuItem> Items { get; }

        public GraphicsMenuSection WithItemsSideBySide()
        {
            AreItemsSideBySide = true;
            return this;
        }
    }
}
