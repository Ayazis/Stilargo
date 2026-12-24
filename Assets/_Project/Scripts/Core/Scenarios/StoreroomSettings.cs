using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>The pharmacy's locked storeroom with the medicine, from <c>Pharmacy.json</c>. Room numbers count from 1.</summary>
    public sealed class StoreroomSettings
    {
        public const int DefaultRoomNumber = 4;
        public const int DefaultKeyRoomNumber = 3;
        public const float DefaultMedicineNoiseMetres = 45f;

        public StoreroomSettings()
            : this(DefaultRoomNumber, DefaultKeyRoomNumber, DefaultMedicineNoiseMetres)
        {
        }

        public StoreroomSettings(int roomNumber, int keyRoomNumber, float medicineNoiseMetres)
        {
            RoomNumber = RequireNumber(roomNumber, nameof(roomNumber));
            KeyRoomNumber = RequireNumber(keyRoomNumber, nameof(keyRoomNumber));
            if (roomNumber == keyRoomNumber)
            {
                throw new ArgumentException("The key can't lie behind the door it opens.", nameof(keyRoomNumber));
            }

            MedicineNoiseMetres = medicineNoiseMetres > 0f && !float.IsInfinity(medicineNoiseMetres)
                ? medicineNoiseMetres
                : throw new ArgumentOutOfRangeException(nameof(medicineNoiseMetres), medicineNoiseMetres, "Must be positive and finite.");
        }

        public int RoomNumber { get; }

        public int KeyRoomNumber { get; }

        /// <summary>Taking the medicine brings a shelf down: how far mutants hear it.</summary>
        public float MedicineNoiseMetres { get; }

        private static int RequireNumber(int roomNumber, string name)
        {
            return roomNumber >= 1 ? roomNumber : throw new ArgumentOutOfRangeException(name, roomNumber, "Room numbers count from 1.");
        }
    }
}
