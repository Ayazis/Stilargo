using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Hud
{
    /// <summary>One line on how far a team is with capturing a building: its status, the search and what blocks the claim.</summary>
    public sealed class CaptureReport
    {
        private const string NotStartedFormat = "{0}. Garrison units in it to search it.";
        private const string AwaitingOrderFormat = "{0}. Press Search to clear it room by room.";
        private const string SearchingFormat = "{0}. Searched {1} / {2} rooms ({3}%).";
        private const string PausedFormat = "{0}. Searched {1} / {2} rooms. Garrison units to go on.";
        private const string EnemiesInsideFormat = "{0}. Enemies inside: clear them out first.";
        private const string SearchedFormat = "{0}. Searched. Garrison units in it to claim it.";
        private const string WholePercent = "0";

        private readonly BuildingCapture _capture;

        public CaptureReport(BuildingCapture capture)
        {
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }

        public string Describe(GarrisonBuilding building, Team team)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            BuildingStatus status = _capture.StatusOf(building, team);
            BuildingSearch search = _capture.SearchOf(building, team);
            bool hasUnitsInside = _capture.UnitsInside(building, team) > 0;
            if (hasUnitsInside && _capture.HasEnemiesInside(building, team))
            {
                return string.Format(EnemiesInsideFormat, status);
            }

            if (search.IsComplete)
            {
                return string.Format(SearchedFormat, status);
            }

            if (hasUnitsInside && _capture.AwaitsSearchOrder(building, team))
            {
                return string.Format(AwaitingOrderFormat, status);
            }

            if (!search.HasStarted)
            {
                return string.Format(NotStartedFormat, status);
            }

            string format = hasUnitsInside ? SearchingFormat : PausedFormat;
            return string.Format(format, status, search.RoomsSearched, search.RoomCount, (search.Fraction * 100f).ToString(WholePercent, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
