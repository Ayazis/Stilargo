using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors
{
    /// <summary>
    /// Tunable values for building interiors, loaded from <c>Interiors.json</c>. The parameterless constructor gives a
    /// plain fallback (numbered rooms of one kind); the shipped file defines the real room kinds and templates.
    /// </summary>
    public sealed class InteriorSettings
    {
        public const string DefaultTemplateKey = "Default";
        public const int DefaultFloorCellsPerRoom = 4;
        public const int DefaultMinRoomsPerFloor = 1;
        public const int DefaultMaxRoomsPerFloor = 6;
        public const int DefaultMaxTowerFloors = 2;

        private readonly Dictionary<string, RoomKind> _kinds;
        private readonly Dictionary<string, InteriorTemplate> _templates;

        public InteriorSettings()
            : this(new[] { new RoomKind(RoomKind.DefaultId, RoomKind.DefaultId) }, new[] { new InteriorTemplate(DefaultTemplateKey) })
        {
        }

        public InteriorSettings(IEnumerable<RoomKind> kinds, IEnumerable<InteriorTemplate> templates)
        {
            _kinds = ToUniqueMap(kinds ?? throw new ArgumentNullException(nameof(kinds)), kind => kind.Id, "room kind");
            _templates = ToUniqueMap(templates ?? throw new ArgumentNullException(nameof(templates)), template => template.Key, "interior template");
            if (!_templates.ContainsKey(DefaultTemplateKey))
            {
                throw new ArgumentException($"Interior templates need one with key '{DefaultTemplateKey}'.", nameof(templates));
            }

            foreach (string id in _templates.Values.SelectMany(template => template.KindIds))
            {
                RequireKind(id);
            }

            AtticRoom = TowerRoom = _kinds.Keys.First();
        }

        public int FloorCellsPerRoom { get; private set; } = DefaultFloorCellsPerRoom;

        public int MinRoomsPerFloor { get; private set; } = DefaultMinRoomsPerFloor;

        public int MaxRoomsPerFloor { get; private set; } = DefaultMaxRoomsPerFloor;

        /// <summary>Tower storeys above the main roof count as one-room floors, up to this many.</summary>
        public int MaxTowerFloors { get; private set; } = DefaultMaxTowerFloors;

        /// <summary>Room kind id of the single attic room.</summary>
        public string AtticRoom { get; private set; }

        /// <summary>Room kind id of the single room on each tower floor.</summary>
        public string TowerRoom { get; private set; }

        public FloorNames FloorNames { get; private set; } = new FloorNames();

        public IReadOnlyCollection<RoomKind> Kinds => _kinds.Values;

        public InteriorSettings WithRoomsPerFloor(int floorCellsPerRoom, int minRooms, int maxRooms)
        {
            if (floorCellsPerRoom < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(floorCellsPerRoom), floorCellsPerRoom, "Floor cells per room must be at least 1.");
            }

            if (minRooms < 1 || maxRooms < minRooms)
            {
                throw new ArgumentOutOfRangeException(nameof(minRooms), minRooms, "Rooms per floor need 1 <= min <= max.");
            }

            FloorCellsPerRoom = floorCellsPerRoom;
            MinRoomsPerFloor = minRooms;
            MaxRoomsPerFloor = maxRooms;
            return this;
        }

        public InteriorSettings WithTowers(int maxTowerFloors, string towerRoom)
        {
            if (maxTowerFloors < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTowerFloors), maxTowerFloors, "Max tower floors must be zero or more.");
            }

            MaxTowerFloors = maxTowerFloors;
            TowerRoom = RequireKind(towerRoom).Id;
            return this;
        }

        public InteriorSettings WithAtticRoom(string atticRoom)
        {
            AtticRoom = RequireKind(atticRoom).Id;
            return this;
        }

        public InteriorSettings WithFloorNames(FloorNames names)
        {
            FloorNames = names ?? throw new ArgumentNullException(nameof(names));
            return this;
        }

        public RoomKind KindOf(string id)
        {
            return RequireKind(id);
        }

        /// <summary>The template with this key; fails when there is none, so a misspelt key in a config file shows up.</summary>
        public InteriorTemplate TemplateNamed(string key)
        {
            if (key == null || !_templates.TryGetValue(key, out InteriorTemplate template))
            {
                throw new ArgumentException($"There is no interior template '{key}'.", nameof(key));
            }

            return template;
        }

        /// <summary>Landmarks use the template named after their use, houses the one named after their style.</summary>
        public InteriorTemplate TemplateFor(Plot plot)
        {
            if (plot == null)
            {
                throw new ArgumentNullException(nameof(plot));
            }

            string key = plot.Use == PlotUse.House ? plot.Style.ToString() : plot.Use.ToString();
            return _templates.TryGetValue(key, out InteriorTemplate template) ? template : _templates[DefaultTemplateKey];
        }

        private RoomKind RequireKind(string id)
        {
            if (id == null || !_kinds.TryGetValue(id, out RoomKind kind))
            {
                throw new ArgumentException($"Unknown room kind '{id}'. Known kinds: {string.Join(", ", _kinds.Keys)}.");
            }

            return kind;
        }

        private static Dictionary<string, T> ToUniqueMap<T>(IEnumerable<T> items, Func<T, string> keyOf, string what)
        {
            var map = new Dictionary<string, T>();
            foreach (T item in items)
            {
                if (item == null)
                {
                    throw new ArgumentException($"A {what} must not be null.");
                }

                if (map.ContainsKey(keyOf(item)))
                {
                    throw new ArgumentException($"The {what} '{keyOf(item)}' is defined twice.");
                }

                map.Add(keyOf(item), item);
            }

            if (map.Count == 0)
            {
                throw new ArgumentException($"At least one {what} is needed.");
            }

            return map;
        }
    }
}
