using System;

namespace Stilargo.Core.Boats
{
    /// <summary>
    /// How high the feet are on the way from the street into the moored rowing boat and out on the other side: down the
    /// quay steps, over the stone landing and the bow, over the seats and along the floor. Measured from the middle of the
    /// boat along its length; both ends are the same. Keep in step with <c>Tools/Art/build_quay.py</c> and
    /// <c>build_rowing_boat.py</c>.
    /// </summary>
    public static class BoatGangway
    {
        /// <summary>From the middle of the moored boat to the face of the quay.</summary>
        public const float QuayMetres = 3.2f;

        /// <summary>How far the steps are cut into the street, from the face of the quay.</summary>
        public const float StepsMetres = 1.92f;
        public const float StepsWidthMetres = 2.2f;

        /// <summary>Where people wait on the street, clear of the steps.</summary>
        public const float LandingInsetMetres = 2.7f;

        /// <summary>From the middle of the moored boat to where people wait.</summary>
        public const float LandingMetres = QuayMetres + LandingInsetMetres;

        /// <summary>
        /// Between people side by side on the quay. Each takes up a metre, and two sent to one spot keep each other from it.
        /// </summary>
        public const float WaitingApartMetres = 1.1f;

        /// <summary>Beyond this someone stands on stone, that doesn't move with the water.</summary>
        public const float HullEndMetres = 2.05f;

        public const float FloorMetres = 0.06f;
        public const float SeatMetres = 0.32f;

        /// <summary>From one seat to the next; the middle one is in the middle of the boat.</summary>
        public const float SeatSpacingMetres = 1.15f;

        private const float StreetMetres = 1.2f;
        private const float StoneLandingMetres = 0.06f;

        // Distance from the middle and height above the water, in metres. The bow is stepped on, like the seats.
        private static readonly (float Along, float Height)[] Profile =
        {
            (0f, SeatMetres),
            (0.12f, SeatMetres),
            (0.36f, FloorMetres),
            (0.8f, FloorMetres),
            (1.03f, SeatMetres),
            (1.27f, SeatMetres),
            (1.5f, 0.2f),
            (1.9f, 0.54f),
            (HullEndMetres, 0.54f),
            (2.4f, StoneLandingMetres),
            (QuayMetres + 0.3f, StoneLandingMetres),
            (QuayMetres + StepsMetres, StreetMetres),
            (LandingMetres, StreetMetres),
        };

        /// <summary>
        /// Where the numbered one of those waiting stands, from where one alone would: as many side by side as the boat takes,
        /// the first in the middle, and the others in rows behind them.
        /// </summary>
        public static (float AsideMetres, float InlandMetres) WaitingPlace(int number)
        {
            if (number < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "People are counted from zero.");
            }

            int inRow = number % BoatTrip.MostRiders;
            int side = inRow % 2 == 0 ? -1 : 1;
            return (side * ((inRow + 1) / 2) * WaitingApartMetres, number / BoatTrip.MostRiders * WaitingApartMetres);
        }

        /// <summary>The height of the feet above the water while walking there.</summary>
        public static float HeightAt(float alongMetres)
        {
            float distance = Math.Abs(alongMetres);
            for (int index = 1; index < Profile.Length; index++)
            {
                (float along, float height) = Profile[index];
                if (distance <= along)
                {
                    (float before, float from) = Profile[index - 1];
                    return from + ((height - from) * ((distance - before) / (along - before)));
                }
            }

            return StreetMetres;
        }
    }
}
