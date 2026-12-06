using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>Puts the planned clutter (barrels, crates, planters…) on the pavement by house fronts.</summary>
    public static class StreetClutter
    {
        public static void Place(StreetDetailPlan plan, IReadOnlyList<string> kindNames, PropModels models, Transform parent)
        {
            if (plan == null || kindNames == null || models == null)
            {
                throw new ArgumentNullException(plan == null ? nameof(plan) : kindNames == null ? nameof(kindNames) : nameof(models));
            }

            PropKind[] kinds = KindsOf(kindNames);
            var props = new PropFactory(parent);
            foreach (StreetDetailSpot spot in plan.Clutter)
            {
                props.Model(models[kinds[spot.Variant]], new Vector3(spot.X, 0f, spot.Z), Quaternion.Euler(0f, spot.YawDegrees, 0f));
            }
        }

        private static PropKind[] KindsOf(IReadOnlyList<string> names)
        {
            var kinds = new PropKind[names.Count];
            for (int i = 0; i < names.Count; i++)
            {
                if (!Enum.TryParse(names[i], false, out kinds[i]))
                {
                    throw new InvalidOperationException($"StreetDetail.json: '{names[i]}' is not a prop kind. Use one of: {string.Join(", ", Enum.GetNames(typeof(PropKind)))}.");
                }
            }

            return kinds;
        }
    }
}
