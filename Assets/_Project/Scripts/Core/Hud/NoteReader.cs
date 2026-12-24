using System;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>Shows a note a soldier found until the player puts it away or it has been up long enough to read. The game goes on.</summary>
    public sealed class NoteReader
    {
        public const string PutAwayLabel = "Put away";
        private const float SecondsPerCharacter = 0.12f;
        private const float LeastSeconds = 8f;

        private float _secondsLeft;

        public NoteReader(HouseSearch search)
        {
            if (search == null)
            {
                throw new ArgumentNullException(nameof(search));
            }

            search.NoteFound += Open;
        }

        /// <summary>What the note says; empty while none is open.</summary>
        public string Text { get; private set; } = string.Empty;

        public bool IsOpen => Text.Length > 0;

        public void Tick(float seconds)
        {
            if (!IsOpen)
            {
                return;
            }

            _secondsLeft -= seconds;
            if (_secondsLeft <= 0f)
            {
                PutAway();
            }
        }

        public void PutAway()
        {
            Text = string.Empty;
        }

        private void Open(string text)
        {
            Text = text;
            _secondsLeft = Math.Max(LeastSeconds, text.Length * SecondsPerCharacter);
        }
    }
}
