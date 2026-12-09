using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Interiors
{
    /// <summary>
    /// Derives a building's floors and rooms from its plot: rooms per floor from the floor area, kinds from the
    /// template for its style or landmark, tower floors and an attic on top, then a roof floor holding the roof slots.
    /// Window slots are shared out over the rooms of their storey in slot order, as interiors have no geometry yet.
    /// </summary>
    public sealed class InteriorPlanner
    {
        private readonly InteriorSettings _settings;

        public InteriorPlanner(InteriorSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public BuildingInterior Plan(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            Plot plot = building.Plot;
            InteriorTemplate template = _settings.TemplateFor(plot);
            int storeys = Math.Max(1, plot.Storeys);
            var floors = new List<InteriorFloor>();
            List<GarrisonSlot> windows = building.Slots.Where(slot => slot.Kind == GarrisonSlotKind.Window).ToList();
            for (int storey = 0; storey < storeys; storey++)
            {
                FloorKind kind = storey == 0 ? FloorKind.Ground : FloorKind.Upper;
                FloorPlan plan = storey == 0 ? template.Ground : template.Upper;
                bool isTopStorey = storey == storeys - 1;
                IEnumerable<GarrisonSlot> storeySlots = windows.Where(slot => slot.Storey == storey || (isTopStorey && slot.Storey > storey));
                floors.Add(Floor(_settings.FloorNames.LabelFor(kind, storey), Rooms(plan, RoomsPerFloor(plot)), storeySlots));
            }

            AddTowerFloors(plot, storeys, floors);
            if (template.HasAttic)
            {
                floors.Add(SingleRoomFloor(_settings.FloorNames.LabelFor(FloorKind.Attic, 1), _settings.AtticRoom));
            }

            List<GarrisonSlot> roofSlots = building.Slots.Where(slot => slot.Kind == GarrisonSlotKind.Roof).ToList();
            floors.Add(new InteriorFloor(_settings.FloorNames.LabelFor(FloorKind.Roof, 1), Array.Empty<InteriorRoom>(), roofSlots));
            return new BuildingInterior(floors);
        }

        private int RoomsPerFloor(Plot plot)
        {
            int floorCells = plot.Area.Width * plot.Area.Height;
            int rooms = (int)Math.Ceiling(floorCells / (double)_settings.FloorCellsPerRoom);
            return Math.Min(_settings.MaxRoomsPerFloor, Math.Max(_settings.MinRoomsPerFloor, rooms));
        }

        private List<InteriorRoom> Rooms(FloorPlan plan, int count)
        {
            return Enumerable.Range(0, count).Select(index => new InteriorRoom(_settings.KindOf(plan.KindAt(index)))).ToList();
        }

        private void AddTowerFloors(Plot plot, int storeys, List<InteriorFloor> floors)
        {
            int towerFloors = plot.HasTower ? Math.Min(plot.TowerStoreys - storeys, _settings.MaxTowerFloors) : 0;
            for (int number = 1; number <= towerFloors; number++)
            {
                floors.Add(SingleRoomFloor(_settings.FloorNames.LabelFor(FloorKind.Tower, number), _settings.TowerRoom));
            }
        }

        private InteriorFloor SingleRoomFloor(FloorLabel label, string kindId)
        {
            return new InteriorFloor(label, new[] { new InteriorRoom(_settings.KindOf(kindId)) }, Array.Empty<GarrisonSlot>());
        }

        private static InteriorFloor Floor(FloorLabel label, List<InteriorRoom> rooms, IEnumerable<GarrisonSlot> slots)
        {
            List<GarrisonSlot> slotList = slots.ToList();
            for (int index = 0; index < slotList.Count; index++)
            {
                rooms[index * rooms.Count / slotList.Count].Add(slotList[index]);
            }

            return new InteriorFloor(label, rooms, Array.Empty<GarrisonSlot>());
        }
    }
}
