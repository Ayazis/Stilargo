using System;
using System.Collections.Generic;
using System.Globalization;
using Stilargo.Core.Capture;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;
using Stilargo.Core.Intel;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// What the building panel shows about the focused building beyond its owner line: the player's capture status,
    /// floors and rooms with their search progress, and its territory lines. Free buildings are told apart from
    /// rival ones only as far as the player's team knows the owner.
    /// </summary>
    public sealed class BuildingReport
    {
        private const string StatusFormat = "Status: {0} · {1} floor(s) · {2} room(s)";

        private readonly ClaimTarget _target;
        private readonly BuildingCapture _capture;
        private readonly TerritoryReport _territory;
        private OwnershipIntel _intel;
        private RoomSearchLines _roomLines = new RoomSearchLines(new RoomSearchText());

        public BuildingReport(ClaimTarget target, BuildingCapture capture, TerritoryReport territory)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _territory = territory ?? throw new ArgumentNullException(nameof(territory));
        }

        public bool HasBuilding => _target.FocusedBuilding != null;

        /// <summary>Tells free buildings from rival ones by what the player's team knows, not by the real owner.</summary>
        public BuildingReport WithOwnershipIntel(OwnershipIntel intel)
        {
            _intel = intel ?? throw new ArgumentNullException(nameof(intel));
            return this;
        }

        /// <summary>The wording of the room lines; defaults until called.</summary>
        public BuildingReport WithRoomSearchText(RoomSearchText text)
        {
            _roomLines = new RoomSearchLines(text);
            return this;
        }

        public string StatusText()
        {
            GarrisonBuilding building = RequireBuilding();
            BuildingSearch search = _capture.SearchOf(building, _target.Team);
            return string.Format(CultureInfo.InvariantCulture, StatusFormat, _capture.StatusOf(building, _target.Team), FloorsWithRooms(_capture.InteriorOf(building)), search.RoomCount);
        }

        public IReadOnlyList<string> RoomLines()
        {
            GarrisonBuilding building = RequireBuilding();
            return _roomLines.Describe(_capture.SearchOf(building, _target.Team), _capture.InteriorOf(building));
        }

        public IReadOnlyList<string> TerritoryLines()
        {
            GarrisonBuilding building = RequireBuilding();
            Team team = _target.Team;
            if (_target.TryGetFocusedRecord(out ClaimedHouse house) && house.IsAlive && house.IsOwnedBy(team))
            {
                return _territory.OwnHouseLines(house, team);
            }

            return IsKnownFree(building) ? _territory.FreeBuildingLines(building, team) : _territory.OtherBuildingLines(building, team);
        }

        private bool IsKnownFree(GarrisonBuilding building)
        {
            if (_intel != null)
            {
                return _intel.TryGetKnownOwner(building, out KnownOwner owner) && owner.IsStanding && owner.Owner == null;
            }

            return !_target.TryGetFocusedRecord(out ClaimedHouse house) || (house.IsAlive && house.IsUnoccupied);
        }

        private static int FloorsWithRooms(BuildingInterior interior)
        {
            int floors = 0;
            foreach (InteriorFloor floor in interior.Floors)
            {
                if (floor.Rooms.Count > 0)
                {
                    floors++;
                }
            }

            return floors;
        }

        private GarrisonBuilding RequireBuilding()
        {
            GarrisonBuilding building = _target.FocusedBuilding;
            if (building == null)
            {
                throw new InvalidOperationException("No building is focused; check HasBuilding first.");
            }

            return building;
        }
    }
}
