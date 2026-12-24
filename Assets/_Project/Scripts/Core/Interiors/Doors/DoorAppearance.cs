using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// How a door should look, so the player can read from above how close the mutants are to getting in: the
    /// damaged leaf below a share of health, and barricade boards that come off one by one as the barricade wears.
    /// </summary>
    public static class DoorAppearance
    {
        public static DoorCondition ConditionOf(Door door, DoorSettings settings)
        {
            if (door == null)
            {
                throw new ArgumentNullException(nameof(door));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (door.State == DoorState.Broken)
            {
                return DoorCondition.Broken;
            }

            return door.HealthFraction < settings.DamagedLookBelowHealthShare ? DoorCondition.Damaged : DoorCondition.Whole;
        }

        /// <summary>Boards still up out of <paramref name="boardCount"/>: a scratch takes none off, only a gone barricade takes all.</summary>
        public static int BoardsShown(Door door, int boardCount)
        {
            if (door == null)
            {
                throw new ArgumentNullException(nameof(door));
            }

            if (boardCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(boardCount), boardCount, "Must not be negative.");
            }

            return BoardsShown(door.BarricadeFraction, boardCount);
        }

        /// <summary>The same for any barricade, by the share of it that is left.</summary>
        public static int BoardsShown(float barricadeFraction, int boardCount)
        {
            return (int)Math.Ceiling(barricadeFraction * boardCount);
        }
    }
}
