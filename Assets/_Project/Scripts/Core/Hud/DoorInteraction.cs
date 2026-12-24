using System;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Core.Hud
{
    /// <summary>Pointing at a door: a left click opens or closes it, a right click works on an outside door's barricade, or, when running or hunted, runs through an open door and slams it.</summary>
    public sealed class DoorInteraction : IHouseInteraction, IPeekable
    {
        private readonly DoorMenu _menu;
        private readonly Door _door;

        public DoorInteraction(DoorMenu menu, Door door)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _door = door ?? throw new ArgumentNullException(nameof(door));
        }

        public IPeekPlace PeekPlace => _menu.PeekPlaceOf(_door);

        public bool IsAvailable => _door.State != DoorState.Broken && _menu.IsShown(_door);

        public bool CanClick => _menu.CanUse(_door);

        public string ClickText
        {
            get
            {
                string peek = _menu.PeekText(_door);
                return peek.Length == 0 ? _menu.UseText(_door) : $"{_menu.UseText(_door)}\n{peek}";
            }
        }

        public bool CanRightClick => _menu.CanRunThrough(_door) || _menu.HasBarricade(_door) && _menu.CanWorkOnBarricade(_door);

        public string DetailText
        {
            get
            {
                if (_menu.CanRunThrough(_door))
                {
                    return "Run through and slam it";
                }

                if (_door.IsLocked)
                {
                    return "Its key must be somewhere in this building.";
                }

                return _menu.HasBarricade(_door) ? _menu.BarricadeText(_door) : string.Empty;
            }
        }

        public Vector3 NoiseOrigin => _door.Spot.Centre;

        public float NoiseMetres => CanClick ? _menu.UseNoiseMetres(_door) : 0f;

        public void Click()
        {
            _menu.Use(_door);
        }

        public bool TryRightClick()
        {
            // A stray second click must not turn into a move order, which would cancel the work.
            if (_menu.IsWorkingOn(_door))
            {
                return true;
            }

            if (!CanRightClick)
            {
                return false;
            }

            if (_menu.CanRunThrough(_door))
            {
                _menu.RunThrough(_door);
                return true;
            }

            _menu.WorkOnBarricade(_door);
            return true;
        }
    }
}
