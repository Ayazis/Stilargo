using System;
using Stilargo.Core.Interiors;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>floorNames</c> section of <c>Interiors.json</c>. Defaults match a new <see cref="FloorNames"/>.</summary>
    [Serializable]
    public sealed class FloorNamesEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string ground = FloorNames.DefaultGround;
        [SerializeField] private string upperFormat = FloorNames.DefaultUpperFormat;
        [SerializeField] private string towerFormat = FloorNames.DefaultTowerFormat;
        [SerializeField] private string attic = FloorNames.DefaultAttic;
        [SerializeField] private string roof = FloorNames.DefaultRoof;

        public FloorNames ToNames()
        {
            return new FloorNames().WithNames(ground, attic, roof).WithFormats(upperFormat, towerFormat);
        }
    }
}
