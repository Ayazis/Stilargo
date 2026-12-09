using System;
using System.Globalization;

namespace Stilargo.Core.Interiors
{
    /// <summary>The names floors get in the building panel. Formats take the 1-based number of the floor of that kind.</summary>
    public sealed class FloorNames
    {
        public const string DefaultGround = "Ground";
        public const string DefaultUpperFormat = "Floor {0}";
        public const string DefaultTowerFormat = "Tower {0}";
        public const string DefaultAttic = "Attic";
        public const string DefaultRoof = "Roof";

        public string Ground { get; private set; } = DefaultGround;

        public string UpperFormat { get; private set; } = DefaultUpperFormat;

        public string TowerFormat { get; private set; } = DefaultTowerFormat;

        public string Attic { get; private set; } = DefaultAttic;

        public string Roof { get; private set; } = DefaultRoof;

        public FloorNames WithNames(string ground, string attic, string roof)
        {
            Ground = RequireText(ground, nameof(ground));
            Attic = RequireText(attic, nameof(attic));
            Roof = RequireText(roof, nameof(roof));
            return this;
        }

        public FloorNames WithFormats(string upperFormat, string towerFormat)
        {
            UpperFormat = RequireFormat(upperFormat, nameof(upperFormat));
            TowerFormat = RequireFormat(towerFormat, nameof(towerFormat));
            return this;
        }

        public FloorLabel LabelFor(FloorKind kind, int number)
        {
            return new FloorLabel(kind, NameFor(kind, number));
        }

        private string NameFor(FloorKind kind, int number)
        {
            switch (kind)
            {
                case FloorKind.Ground:
                    return Ground;
                case FloorKind.Upper:
                    return string.Format(CultureInfo.InvariantCulture, UpperFormat, number);
                case FloorKind.Tower:
                    return string.Format(CultureInfo.InvariantCulture, TowerFormat, number);
                case FloorKind.Attic:
                    return Attic;
                case FloorKind.Roof:
                    return Roof;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown floor kind.");
            }
        }

        private static string RequireText(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Floor names must not be empty.", name);
            }

            return value;
        }

        private static string RequireFormat(string format, string name)
        {
            RequireText(format, name);
            try
            {
                string.Format(CultureInfo.InvariantCulture, format, 1);
            }
            catch (FormatException exception)
            {
                throw new ArgumentException($"'{format}' is not a valid floor name format (use {{0}} for the number).", name, exception);
            }

            return format;
        }
    }
}
