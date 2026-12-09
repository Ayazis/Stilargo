using System;
using System.Globalization;

namespace Stilargo.Core.Hud
{
    /// <summary>The wording of the building panel's room lines, from the <c>panel</c> section of <c>Interiors.json</c>.</summary>
    public sealed class RoomSearchText
    {
        public const string DefaultSearched = "done";
        public const string DefaultNotSearched = "-";
        public const string DefaultFloorLineFormat = "{0}: {1}";
        public const string DefaultRoomFormat = "{0} {1}";
        public const string DefaultRoomSeparator = " · ";

        public string Searched { get; private set; } = DefaultSearched;

        public string NotSearched { get; private set; } = DefaultNotSearched;

        /// <summary>{0} is the floor name, {1} its rooms.</summary>
        public string FloorLineFormat { get; private set; } = DefaultFloorLineFormat;

        /// <summary>{0} is the room name, {1} its search state.</summary>
        public string RoomFormat { get; private set; } = DefaultRoomFormat;

        public string RoomSeparator { get; private set; } = DefaultRoomSeparator;

        public RoomSearchText WithStates(string searched, string notSearched)
        {
            Searched = RequireText(searched, nameof(searched));
            NotSearched = RequireText(notSearched, nameof(notSearched));
            return this;
        }

        public RoomSearchText WithFormats(string floorLineFormat, string roomFormat, string roomSeparator)
        {
            FloorLineFormat = RequireTwoArgumentFormat(floorLineFormat, nameof(floorLineFormat));
            RoomFormat = RequireTwoArgumentFormat(roomFormat, nameof(roomFormat));
            RoomSeparator = roomSeparator ?? throw new ArgumentNullException(nameof(roomSeparator));
            return this;
        }

        private static string RequireText(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Room search states must not be empty.", name);
            }

            return value;
        }

        private static string RequireTwoArgumentFormat(string format, string name)
        {
            RequireText(format, name);
            try
            {
                string.Format(CultureInfo.InvariantCulture, format, string.Empty, string.Empty);
            }
            catch (FormatException exception)
            {
                throw new ArgumentException($"'{format}' is not a valid format (use {{0}} and {{1}}).", name, exception);
            }

            return format;
        }
    }
}
