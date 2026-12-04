using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The focused building: its owner line, the player's capture status, floors with each room's search progress,
    /// and its block, connection and landmark lines. Hidden while no building is clicked or garrisoned.
    /// </summary>
    internal sealed class BuildingPanel : VisualElement
    {
        private const string LineBreak = "\n";

        private readonly FortifyMenu _menu;
        private readonly BuildingReport _report;
        private readonly Label _owner;
        private readonly Label _status;
        private readonly Label _rooms;
        private readonly Label _territory;

        public BuildingPanel(HudStyle style, FortifyMenu menu, BuildingReport report)
        {
            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _report = report ?? throw new ArgumentNullException(nameof(report));
            _owner = style.CreateLabel(string.Empty);
            _status = style.CreateLabel(string.Empty);
            _rooms = style.CreateSmallLabel(string.Empty);
            _territory = style.CreateSmallLabel(string.Empty);
            Add(_owner);
            Add(_status);
            Add(_rooms);
            Add(_territory);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            bool hasBuilding = _report.HasBuilding;
            HudStyle.SetVisible(parent, hasBuilding);
            if (!hasBuilding)
            {
                return;
            }

            _owner.text = _menu.BuildingInfoText();
            _status.text = _report.StatusText();
            _rooms.text = Lines(_report.RoomLines());
            _territory.text = Lines(_report.TerritoryLines());
        }

        private static string Lines(IReadOnlyList<string> lines)
        {
            return string.Join(LineBreak, lines);
        }
    }
}
