using System;
using System.Linq;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of <c>Interiors.json</c>: room kinds, a template per house style or landmark, rooms per floor and the
    /// building panel's wording. Room kinds and templates have no usable defaults, so the file must list them.
    /// </summary>
    [Serializable]
    public sealed class InteriorsConfig
    {
        public const string FileName = "Interiors.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int floorCellsPerRoom = InteriorSettings.DefaultFloorCellsPerRoom;
        [SerializeField] private int minRoomsPerFloor = InteriorSettings.DefaultMinRoomsPerFloor;
        [SerializeField] private int maxRoomsPerFloor = InteriorSettings.DefaultMaxRoomsPerFloor;
        [SerializeField] private int maxTowerFloors = InteriorSettings.DefaultMaxTowerFloors;
        [SerializeField] private string atticRoom = string.Empty;
        [SerializeField] private string towerRoom = string.Empty;
        [SerializeField] private FloorNamesEntry floorNames = new FloorNamesEntry();
        [SerializeField] private RoomPanelEntry panel = new RoomPanelEntry();
        [SerializeField] private RoomKindEntry[] roomKinds = Array.Empty<RoomKindEntry>();
        [SerializeField] private InteriorTemplateEntry[] templates = Array.Empty<InteriorTemplateEntry>();

        public static InteriorsConfig Load()
        {
            return ConfigFile.Read<InteriorsConfig>(FileName);
        }

        public InteriorSettings ToSettings()
        {
            try
            {
                return new InteriorSettings(roomKinds.Select(entry => entry.ToKind()), templates.Select(entry => entry.ToTemplate()))
                    .WithRoomsPerFloor(floorCellsPerRoom, minRoomsPerFloor, maxRoomsPerFloor)
                    .WithTowers(maxTowerFloors, towerRoom)
                    .WithAtticRoom(atticRoom)
                    .WithFloorNames(floorNames.ToNames());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }

        public RoomSearchText ToRoomSearchText()
        {
            try
            {
                return panel.ToText();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
