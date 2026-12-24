using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>hiddenFinds</c> in <c>Pharmacy.json</c>: a <c>note</c>, an <c>item</c> or <c>rounds</c> in one room.</summary>
    [Serializable]
    public sealed class HiddenFindEntry
    {
        private const string PharmacyName = "Pharmacy";
        private const string StartHouseName = "StartHouse";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string house = StartHouseName;
        [SerializeField] private int floor;
        [SerializeField] private int roomNumber = 1;
        [SerializeField] private string note = string.Empty;
        [SerializeField] private string item = string.Empty;
        [SerializeField] private int rounds;

        public HiddenFind ToFind()
        {
            bool isInPharmacy = house == PharmacyName;
            if (!isInPharmacy && house != StartHouseName)
            {
                throw new ArgumentException($"hiddenFinds: house '{house}' is not {StartHouseName} or {PharmacyName}.");
            }

            if (note.Length > 0)
            {
                return HiddenFind.OfNote(isInPharmacy, floor, roomNumber, note);
            }

            if (item.Length == 0)
            {
                return HiddenFind.OfRounds(isInPharmacy, floor, roomNumber, rounds);
            }

            return Enum.TryParse(item, out PackItem packed) && Enum.IsDefined(typeof(PackItem), packed)
                ? HiddenFind.OfItem(isInPharmacy, floor, roomNumber, packed)
                : throw new ArgumentException($"hiddenFinds: item '{item}' is not one of {string.Join(", ", Enum.GetNames(typeof(PackItem)))}.");
        }
    }
}
