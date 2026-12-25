using System;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// The fog of war on screen. Normally the player's: only what the player's side sees. While the AI plays both
    /// sides, both sides' fog together, so the camera shows what either side sees. Only the picture changes; each
    /// side's units still see and shoot by their own grid.
    /// </summary>
    public sealed class ShownFog : IFogView
    {
        private readonly VisibilityGrid _player;
        private readonly VisibilityGrid _rival;
        private VisibilityState[] _rivalStates = Array.Empty<VisibilityState>();
        private bool _hasPlayerRefreshed;
        private bool _hasRivalRefreshed;
        private int _switches;

        public ShownFog(VisibilityGrid player, VisibilityGrid rival)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _rival = rival ?? throw new ArgumentNullException(nameof(rival));
            if (player.Width != rival.Width || player.Height != rival.Height || player.CellSize != rival.CellSize)
            {
                throw new ArgumentException("Both sides' grids must cover the same cells.", nameof(rival));
            }

            _player.Refreshed += OnPlayerRefreshed;
            _rival.Refreshed += OnRivalRefreshed;
        }

        /// <summary>Raised once both sides' grids have refreshed (the fog ticker refreshes them together), or on a switch.</summary>
        public event Action Refreshed;

        public bool IsShowingBothSides { get; private set; }

        public int Width => _player.Width;

        public int Height => _player.Height;

        public float CellSize => _player.CellSize;

        public int Version => _player.Version + _rival.Version + _switches;

        public bool IsFogEnabled => _player.IsFogEnabled && (!IsShowingBothSides || _rival.IsFogEnabled);

        public void ShowBothSides()
        {
            IsShowingBothSides = true;
            _switches++;
            Refreshed?.Invoke();
        }

        public void ShowPlayerSide()
        {
            IsShowingBothSides = false;
            _switches++;
            Refreshed?.Invoke();
        }

        // The states are ordered Unseen < Explored < Visible, so the clearer of the two is the larger.
        public void CopyStatesTo(VisibilityState[] destination)
        {
            _player.CopyStatesTo(destination);
            if (!IsShowingBothSides)
            {
                return;
            }

            if (_rivalStates.Length != destination.Length)
            {
                _rivalStates = new VisibilityState[destination.Length];
            }

            _rival.CopyStatesTo(_rivalStates);
            for (int i = 0; i < destination.Length; i++)
            {
                if (_rivalStates[i] > destination[i])
                {
                    destination[i] = _rivalStates[i];
                }
            }
        }

        public bool IsExploredAround(WorldPoint point)
        {
            return _player.IsExploredAround(point) || (IsShowingBothSides && _rival.IsExploredAround(point));
        }

        public float FarthestExploredDepth(System.Numerics.Vector3 eye, System.Numerics.Vector3 forward)
        {
            float player = _player.FarthestExploredDepth(eye, forward);
            return IsShowingBothSides ? Math.Max(player, _rival.FarthestExploredDepth(eye, forward)) : player;
        }

        public bool IsVisible(WorldPoint position)
        {
            return _player.IsVisible(position) || (IsShowingBothSides && _rival.IsVisible(position));
        }

        private void OnPlayerRefreshed()
        {
            _hasPlayerRefreshed = true;
            RaiseOnceBothRefreshed();
        }

        private void OnRivalRefreshed()
        {
            _hasRivalRefreshed = true;
            RaiseOnceBothRefreshed();
        }

        private void RaiseOnceBothRefreshed()
        {
            if (!_hasPlayerRefreshed || !_hasRivalRefreshed)
            {
                return;
            }

            _hasPlayerRefreshed = false;
            _hasRivalRefreshed = false;
            Refreshed?.Invoke();
        }
    }
}
