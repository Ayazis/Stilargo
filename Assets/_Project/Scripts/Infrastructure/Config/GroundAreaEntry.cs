using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>A rectangle on the map in a config file.</summary>
    [Serializable]
    public sealed class GroundAreaEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float minEastMetres;
        [SerializeField] private float maxEastMetres;
        [SerializeField] private float minNorthMetres;
        [SerializeField] private float maxNorthMetres;

        public GroundRect ToRect()
        {
            return new GroundRect(minEastMetres, minNorthMetres, maxEastMetres, maxNorthMetres);
        }
    }
}
