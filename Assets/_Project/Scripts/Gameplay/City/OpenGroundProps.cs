using System;
using System.Collections.Generic;
using Stilargo.Core.City;

namespace Stilargo.Gameplay.City
{
    /// <summary>The prop kinds <c>OpenGround.json</c> puts on each sort of open ground.</summary>
    internal sealed class OpenGroundProps
    {
        private const string ConfigFileName = "OpenGround.json";

        public OpenGroundProps(OpenGroundSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            Garden = PropKindNames.Parse(settings.GardenProps, ConfigFileName);
            Yard = PropKindNames.Parse(settings.YardProps, ConfigFileName);
            Meadow = PropKindNames.Parse(settings.MeadowProps, ConfigFileName);
            Plaza = PropKindNames.Parse(settings.PlazaProps, ConfigFileName);
        }

        public IReadOnlyList<PropKind> Garden { get; }

        public IReadOnlyList<PropKind> Yard { get; }

        public IReadOnlyList<PropKind> Meadow { get; }

        public IReadOnlyList<PropKind> Plaza { get; }
    }
}
