using System;
using System.Numerics;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>Pointing at a drawer, cupboard, pack or wood pile in the soldier's room: a left click walks there or opens it.</summary>
    public sealed class ContainerInteraction : IHouseInteraction
    {
        private readonly RoomSearchMenu _menu;
        private readonly SearchContainer _item;

        public ContainerInteraction(RoomSearchMenu menu, SearchContainer item)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _item = item ?? throw new ArgumentNullException(nameof(item));
        }

        public bool IsAvailable => !_item.IsEmpty && _menu.CanSee(_item);

        public bool CanClick => _menu.CanSearch(_item);

        public string ClickText => _menu.ButtonText(_item);

        public bool CanRightClick => false;

        public string DetailText => _menu.DetailText(_item);

        public Vector3 NoiseOrigin => _menu.NoiseOrigin(_item);

        public float NoiseMetres => CanClick && !_item.IsOpen && _menu.CanOpen(_item) ? _item.NoiseMetres : 0f;

        public void Click()
        {
            _menu.Interact(_item);
        }

        public bool TryRightClick()
        {
            return false;
        }
    }
}
