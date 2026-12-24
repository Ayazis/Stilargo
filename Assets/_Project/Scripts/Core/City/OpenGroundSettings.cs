using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// What stands on the town's open ground, loaded from <c>OpenGround.json</c>. In the abandoned town nothing that
    /// needs people is left; the lists name prop kinds, and a kind named twice turns up twice as often.
    /// </summary>
    public sealed class OpenGroundSettings
    {
        /// <summary>Placed once each per garden, in this order, after its fruit trees.</summary>
        public IReadOnlyList<string> GardenProps { get; private set; } = new[] { "ParkBench", "Shrub", "Shrub" };

        /// <summary>Scattered at random over farmyards and workshop yards.</summary>
        public IReadOnlyList<string> YardProps { get; private set; } = new[] { "Shrub", "WildflowerClump" };

        /// <summary>Scattered at random over meadows and over fields nobody farms.</summary>
        public IReadOnlyList<string> MeadowProps { get; private set; } = new[] { "WildflowerClump", "WildflowerClump", "RockA", "RockB", "Shrub" };

        /// <summary>Placed in turn over a square.</summary>
        public IReadOnlyList<string> PlazaProps { get; private set; } = new[] { "PlaneTree", "StoneBench", "StreetLamp", "PlaneTree", "StoneBench" };

        /// <summary>Whether fields grow wheat and vegetables; otherwise they are meadow.</summary>
        public bool AreFieldsFarmed { get; private set; }

        /// <summary>Whether market squares have stalls; they block the way.</summary>
        public bool AreMarketStallsUp { get; private set; }

        public bool AreCafeTerracesOpen { get; private set; }

        public OpenGroundSettings WithPlotProps(IEnumerable<string> garden, IEnumerable<string> yard, IEnumerable<string> meadow)
        {
            GardenProps = Listed(garden, nameof(garden));
            YardProps = Listed(yard, nameof(yard));
            MeadowProps = Listed(meadow, nameof(meadow));
            return this;
        }

        public OpenGroundSettings WithPlazaProps(IEnumerable<string> plaza)
        {
            PlazaProps = Listed(plaza, nameof(plaza));
            return this;
        }

        public OpenGroundSettings WithDailyLife(bool areFieldsFarmed, bool areMarketStallsUp, bool areCafeTerracesOpen)
        {
            AreFieldsFarmed = areFieldsFarmed;
            AreMarketStallsUp = areMarketStallsUp;
            AreCafeTerracesOpen = areCafeTerracesOpen;
            return this;
        }

        private static string[] Listed(IEnumerable<string> names, string list)
        {
            string[] kinds = (names ?? throw new ArgumentNullException(list)).ToArray();
            if (kinds.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Every prop needs a name.", list);
            }

            return kinds;
        }
    }
}
