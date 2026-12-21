using System;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The opening of the match, while the soldiers search the start house and nothing about the town matters yet. It
    /// ends for good once a soldier steps outside or the player owns a building.
    /// </summary>
    public sealed class FirstHousePhase
    {
        private readonly Func<bool> _isEveryoneInside;
        private readonly Func<bool> _ownsBuilding;

        public FirstHousePhase(Func<bool> isEveryoneInside, Func<bool> ownsBuilding)
        {
            _isEveryoneInside = isEveryoneInside ?? throw new ArgumentNullException(nameof(isEveryoneInside));
            _ownsBuilding = ownsBuilding ?? throw new ArgumentNullException(nameof(ownsBuilding));
            IsActive = true;
            Tick();
        }

        public bool IsActive { get; private set; }

        /// <summary>For a match that doesn't start in a house.</summary>
        public static FirstHousePhase Over()
        {
            return new FirstHousePhase(() => false, () => false);
        }

        /// <summary>Checks whether the phase has ended; call regularly.</summary>
        public void Tick()
        {
            IsActive = IsActive && _isEveryoneInside() && !_ownsBuilding();
        }
    }
}
