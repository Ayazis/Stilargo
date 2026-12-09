using System;
using System.Collections.Generic;

namespace Stilargo.Core.Hud
{
    /// <summary>A headed group of graphics menu buttons.</summary>
    public sealed class GraphicsMenuSection
    {
        public GraphicsMenuSection(string title, IReadOnlyList<GraphicsMenuItem> items)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Items = items ?? throw new ArgumentNullException(nameof(items));
        }

        public string Title { get; }

        public IReadOnlyList<GraphicsMenuItem> Items { get; }
    }
}
