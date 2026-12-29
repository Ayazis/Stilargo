using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// The houses that stand as ruins (<c>Tools/Art/build_ruined_street_houses.py</c>). Assigned by
    /// <c>Stilargo → Rebuild Street Ruins</c>.
    /// </summary>
    [Serializable]
    public sealed class RuinedHouseModels
    {
        [SerializeField] private RuinedHouseModel[] _entries = Array.Empty<RuinedHouseModel>();

        public bool IsComplete => _entries.All(entry => entry.Prefab != null);

        /// <summary>The model of each plot whose house stands as a ruin.</summary>
        internal IReadOnlyDictionary<Plot, GameObject> DealTo(CityLayout layout, RuinedHousesSettings where)
        {
            var dealer = new RuinDealer(_entries.Select(entry => entry.Kind).ToList());
            return dealer.Deal(layout, where).ToDictionary(dealt => dealt.Key, dealt => _entries[dealt.Value].Prefab);
        }
    }
}
