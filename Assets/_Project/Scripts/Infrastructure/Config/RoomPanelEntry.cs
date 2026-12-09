using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>panel</c> section of <c>Interiors.json</c>. Defaults match a new <see cref="RoomSearchText"/>.</summary>
    [Serializable]
    public sealed class RoomPanelEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string searched = RoomSearchText.DefaultSearched;
        [SerializeField] private string notSearched = RoomSearchText.DefaultNotSearched;
        [SerializeField] private string floorLineFormat = RoomSearchText.DefaultFloorLineFormat;
        [SerializeField] private string roomFormat = RoomSearchText.DefaultRoomFormat;
        [SerializeField] private string roomSeparator = RoomSearchText.DefaultRoomSeparator;

        public RoomSearchText ToText()
        {
            return new RoomSearchText().WithStates(searched, notSearched).WithFormats(floorLineFormat, roomFormat, roomSeparator);
        }
    }
}
