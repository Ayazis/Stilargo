using System;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>storeroom</c> part of <c>Pharmacy.json</c>: where the medicine and the key to it are.</summary>
    [Serializable]
    public sealed class PharmacyStoreroomEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int roomNumber = StoreroomSettings.DefaultRoomNumber;
        [SerializeField] private int keyRoomNumber = StoreroomSettings.DefaultKeyRoomNumber;
        [SerializeField] private float medicineNoiseMetres = StoreroomSettings.DefaultMedicineNoiseMetres;

        public StoreroomSettings ToSettings()
        {
            return new StoreroomSettings(roomNumber, keyRoomNumber, medicineNoiseMetres);
        }
    }
}
