using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Fixed graphics choices for a measuring run: it starts from these instead of the player's own, and leaves the
    /// player's saved ones untouched.
    /// </summary>
    public sealed class PinnedGraphicsChoices : IGraphicsChoicesStore
    {
        private readonly GraphicsChoices _choices;

        public PinnedGraphicsChoices(GraphicsChoices choices)
        {
            _choices = choices ?? throw new ArgumentNullException(nameof(choices));
        }

        public bool TryLoad(out GraphicsChoices choices)
        {
            choices = _choices;
            return true;
        }

        public void Save(GraphicsChoices choices)
        {
        }
    }
}
