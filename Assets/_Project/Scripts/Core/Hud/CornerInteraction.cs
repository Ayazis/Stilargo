using System;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Core.Hud
{
    /// <summary>Pointing at a corner of a house: only says that it can be peeked round.</summary>
    public sealed class CornerInteraction : IHouseInteraction, IPeekable
    {
        private const string Invitation = "Peek round the corner";

        private readonly PeekMenu _menu;

        public CornerInteraction(PeekMenu menu, CornerPeek corner)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            PeekPlace = corner ?? throw new ArgumentNullException(nameof(corner));
        }

        public IPeekPlace PeekPlace { get; }

        public bool IsAvailable => _menu.CanPeek(PeekPlace);

        public bool CanClick => false;

        public string ClickText => _menu.TextFor(PeekPlace, Invitation);

        public bool CanRightClick => false;

        public string DetailText => string.Empty;

        public Vector3 NoiseOrigin => PeekPlace.Centre;

        public float NoiseMetres => 0f;

        public void Click()
        {
            // A corner has no left-click action; CanClick says so.
        }

        public bool TryRightClick()
        {
            return false;
        }
    }
}
