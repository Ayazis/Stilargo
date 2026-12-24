using System;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The planks over one window, which come off as the barricade wears, and the opening to point at.</summary>
    public sealed class WindowBoards
    {
        private readonly HouseWindow _window;
        private readonly IBoardsLook _boards;

        /// <param name="pane">Fills the opening; it is never drawn.</param>
        public WindowBoards(HouseWindow window, IBoardsLook boards, GameObject pane)
        {
            _window = window ?? throw new ArgumentNullException(nameof(window));
            _boards = boards ?? throw new ArgumentNullException(nameof(boards));
            Pane = pane != null ? pane : throw new ArgumentNullException(nameof(pane));

            // Both last the whole match, so this subscription never needs removing.
            window.Changed += Show;
            Show();
        }

        public GameObject Pane { get; }

        private void Show()
        {
            _boards.ShowBoards(DoorAppearance.BoardsShown(_window.BarricadeFraction, _boards.BoardCount));
        }
    }
}
