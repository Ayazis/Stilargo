using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>One small popup about something a search turned up.</summary>
    public readonly struct FindNotice
    {
        public FindNotice(FoundKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }

        public FoundKind Kind { get; }

        public string Text { get; }
    }
}
