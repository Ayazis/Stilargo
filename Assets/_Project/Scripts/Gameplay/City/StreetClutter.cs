using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>Puts the planned clutter (barrels, crates, planters…) on the pavement by house fronts.</summary>
    public static class StreetClutter
    {
        private const string ConfigFileName = "StreetDetail.json";

        public static void Place(StreetDetailPlan plan, IReadOnlyList<string> kindNames, PropModels models, Transform parent)
        {
            if (plan == null || kindNames == null || models == null)
            {
                throw new ArgumentNullException(plan == null ? nameof(plan) : kindNames == null ? nameof(kindNames) : nameof(models));
            }

            PropKind[] kinds = PropKindNames.Parse(kindNames, ConfigFileName);
            var props = new PropFactory(parent);
            foreach (StreetDetailSpot spot in plan.Clutter)
            {
                props.Model(models[kinds[spot.Variant]], new Vector3(spot.X, 0f, spot.Z), Quaternion.Euler(0f, spot.YawDegrees, 0f));
            }
        }
    }
}
