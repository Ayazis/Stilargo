using System;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// Which ground-floor rooms hold the bandages and the knife when a scenario hides them itself. The knife lies in a
    /// locked cupboard whose key is with the bandages, so the two rooms differ. Room numbers count from 1.
    /// </summary>
    public sealed class FixedFinds
    {
        public FixedFinds(int bandageRoomNumber, int knifeRoomNumber)
        {
            BandageRoomNumber = RequireNumber(bandageRoomNumber, nameof(bandageRoomNumber));
            KnifeRoomNumber = RequireNumber(knifeRoomNumber, nameof(knifeRoomNumber));
            if (bandageRoomNumber == knifeRoomNumber)
            {
                throw new ArgumentException($"The bandages and the knife need different rooms, not both room {knifeRoomNumber}.", nameof(knifeRoomNumber));
            }
        }

        public int BandageRoomNumber { get; }

        public int KnifeRoomNumber { get; }

        private static int RequireNumber(int roomNumber, string name)
        {
            return roomNumber >= 1 ? roomNumber : throw new ArgumentOutOfRangeException(name, roomNumber, "Room numbers count from 1.");
        }
    }
}
