using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// A door in every doorway of the houses that can be walked into, the start house first. Inside doors stand open until
    /// <see cref="ShutInsideDoors"/> shuts the configured share; outside doors start as the settings say, except the start
    /// house's front door, which stands open for the arriving soldiers and swings shut behind them after a short delay.
    /// </summary>
    public sealed class HouseDoors : IDoorways
    {
        private readonly Dictionary<WallPiece, Door> _byDoorway;
        private readonly Dictionary<InteriorLayout, List<Door>> _byHouse;
        private readonly InteriorLayout _startHouse;
        private float _secondsUntilEntranceCloses;

        public HouseDoors(InteriorLayout layout, DoorSettings settings, Func<WallPiece, int, DoorSpot> spotOf)
            : this(new[] { new DoorSite(layout, spotOf) }, settings)
        {
        }

        /// <param name="houses">The houses to hang doors in; the match starts in the first.</param>
        /// <param name="settings">How strong the doors are and how they start.</param>
        public HouseDoors(IReadOnlyList<DoorSite> houses, DoorSettings settings)
        {
            if (houses == null || houses.Count == 0)
            {
                throw new ArgumentException("Doors need at least one house.", nameof(houses));
            }

            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _startHouse = houses[0].Layout;
            _byHouse = houses.ToDictionary(house => house.Layout, house => DoorsIn(house, settings));
            All = houses.SelectMany(house => _byHouse[house.Layout]).ToList();
            _byDoorway = All.ToDictionary(door => door.Doorway);
            foreach (Door door in All)
            {
                door.Happened += (source, happening) => Happened?.Invoke(source, happening);
            }

            Entrance = _byDoorway.TryGetValue(_startHouse.Entrance, out Door entrance) ? entrance : null;
            _secondsUntilEntranceCloses = settings.EntranceCloseDelaySeconds;
            foreach (Door door in All.Where(door => door.IsOutside && settings.OutsideDoorsStart == DoorState.Closed))
            {
                if (door != Entrance || _secondsUntilEntranceCloses <= 0f)
                {
                    door.TryClose();
                }
            }
        }

        /// <summary>Any door's happenings, for sounds that don't care which door it was.</summary>
        public event Action<Door, DoorHappening> Happened;

        public DoorSettings Settings { get; }

        /// <summary>The start house's front door, or null when its layout's entrance has no door.</summary>
        public Door Entrance { get; }

        public IReadOnlyList<Door> All { get; }

        /// <summary>The doors of one house.</summary>
        public IReadOnlyList<Door> Of(InteriorLayout house)
        {
            return _byHouse[house ?? throw new ArgumentNullException(nameof(house))];
        }

        /// <summary>The inside doors of one ground-floor room; room numbers count from 1.</summary>
        public IReadOnlyList<Door> InsideDoorsOf(InteriorLayout house, int roomNumber)
        {
            GridRect room = house.Ground.Rooms[roomNumber - 1].Area;
            return Of(house).Where(door => !door.IsOutside && door.Floor == 0 && door.Doorway.Line.Borders(room)).ToList();
        }

        /// <summary>Does the same for the start house.</summary>
        public void ShutInsideDoors(IRandomSource random)
        {
            ShutInsideDoors(_startHouse, random);
        }

        /// <summary>
        /// Shuts the configured share of one house's inside doors, picked at random; call once per house before the match
        /// starts, each with its own random source, so no house changes the doors of another.
        /// </summary>
        public void ShutInsideDoors(InteriorLayout house, IRandomSource random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var inside = Of(house).Where(door => !door.IsOutside).ToList();
            int shutCount = (int)Math.Round(inside.Count * Settings.InsideDoorsStartClosedShare, MidpointRounding.AwayFromZero);
            foreach (Door door in inside.OrderBy(_ => random.NextFloat()).Take(shutCount))
            {
                door.TryClose();
            }
        }

        /// <summary>Counts down to the front door swinging shut; call every frame.</summary>
        public void Tick(float seconds)
        {
            if (_secondsUntilEntranceCloses <= 0f)
            {
                return;
            }

            _secondsUntilEntranceCloses -= seconds;
            if (_secondsUntilEntranceCloses <= 0f && Entrance != null && Settings.OutsideDoorsStart == DoorState.Closed)
            {
                Entrance.TryClose();
            }
        }

        private static List<Door> DoorsIn(DoorSite house, DoorSettings settings)
        {
            return house.Layout.Floors
                .SelectMany(floor => floor.Walls.Where(wall => wall.Kind == WallPieceKind.Door)
                    .Select(doorway => new Door(doorway, floor.Index, house.SpotOf(doorway, floor.Index), settings)))
                .ToList();
        }

        public bool IsShut(WallPiece doorway)
        {
            return _byDoorway.TryGetValue(doorway, out Door door) && door.IsShut;
        }

        /// <summary>The nearest shut door within <paramref name="reachMetres"/> of <paramref name="point"/> on its floor, or null.</summary>
        public Door NearestShut(Vector3 point, int floor, float reachMetres)
        {
            Door nearest = null;
            float best = reachMetres;
            foreach (Door door in All)
            {
                float distance = door.Spot.GroundDistanceTo(point);
                if (door.IsShut && door.Floor == floor && distance <= best)
                {
                    nearest = door;
                    best = distance;
                }
            }

            return nearest;
        }
    }
}
