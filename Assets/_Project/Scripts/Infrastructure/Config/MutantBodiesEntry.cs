using System;
using Stilargo.Core.Mutants;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>bodies</c> part of <c>Mutants.json</c>: how long silently felled mutants lie there and how others find them.</summary>
    [Serializable]
    public sealed class MutantBodiesEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float lieSeconds = BodySettings.DefaultLieSeconds;
        [SerializeField] private float sightMetres = BodySettings.DefaultSightMetres;
        [SerializeField] private float wakeReachMetres = BodySettings.DefaultWakeReachMetres;

        public BodySettings ToSettings()
        {
            return new BodySettings().WithLieTime(lieSeconds).WithDiscovery(sightMetres, wakeReachMetres);
        }
    }
}
