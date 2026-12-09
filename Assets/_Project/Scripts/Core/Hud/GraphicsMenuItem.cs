using System;

namespace Stilargo.Core.Hud
{
    /// <summary>One graphics menu button: its current label and what a click does.</summary>
    public sealed class GraphicsMenuItem
    {
        private readonly Func<string> _label;

        public GraphicsMenuItem(Func<string> label, Action activate)
        {
            _label = label ?? throw new ArgumentNullException(nameof(label));
            Activate = activate ?? throw new ArgumentNullException(nameof(activate));
        }

        public string Label => _label();

        public Action Activate { get; }
    }
}
