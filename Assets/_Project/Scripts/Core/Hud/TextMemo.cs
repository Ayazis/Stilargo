using System;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Builds a HUD line again only when the values it shows change. HUD views ask for their lines every frame (IMGUI
    /// even several times a frame), and formatting a string each time fills the garbage collector for nothing.
    /// </summary>
    /// <typeparam name="TKey">The values the line shows, e.g. a value tuple of numbers.</typeparam>
    public sealed class TextMemo<TKey> where TKey : IEquatable<TKey>
    {
        private readonly Func<TKey, string> _format;
        private TKey _key;
        private string _text;

        public TextMemo(Func<TKey, string> format)
        {
            _format = format ?? throw new ArgumentNullException(nameof(format));
        }

        public string For(TKey key)
        {
            if (_text != null && key.Equals(_key))
            {
                return _text;
            }

            _key = key;
            _text = _format(key);
            return _text;
        }
    }
}
