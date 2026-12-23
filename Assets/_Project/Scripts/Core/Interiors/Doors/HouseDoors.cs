using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// A door in every doorway of a house. Inside doors stand open until
    /// <see cref="ShutInsideDoors"/> shuts the configured share; outside doors start as the settings say, except the
    /// front door, which stands open for the arriving soldiers and swings shut behind them after a short delay.
    /// </summary>
    public sealed class HouseDoors : IDoorways
    {
        private readonly Dictionary<WallPiece, Door> _byDoorway;
        private float _secondsUntilEntranceCloses;

        public HouseDoors(InteriorLayout layout, DoorSettings settings, Func<WallPiece, int, DoorSpot> spotOf)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (spotOf == null)
            {
                throw new ArgumentNullException(nameof(spotOf));
            }

            All = layout.Floors
                .SelectMany(floor => floor.Walls.Where(wall => wall.Kind == WallPieceKind.Door)
                    .Select(doorway => new Door(doorway, floor.Index, spotOf(doorway, floor.Index), settings)))
                .ToList();
            _byDoorway = All.ToDictionary(door => door.Doorway);
            foreach (Door door in All)
            {
                door.Happened += (source, happening) => Happened?.Invoke(source, happening);
            }

            Entrance = _byDoorway.TryGetValue(layout.Entrance, out Door entrance) ? entrance : null;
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

        /// <summary>The front door, or null when the layout's entrance has no door.</summary>
        public Door Entrance { get; }

        public IReadOnlyList<Door> All { get; }

        /// <summary>Shuts the configured share of the inside doors, picked at random; call once before the match starts.</summary>
        public void ShutInsideDoors(IRandomSource random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var inside = All.Where(door => !door.IsOutside).ToList();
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
