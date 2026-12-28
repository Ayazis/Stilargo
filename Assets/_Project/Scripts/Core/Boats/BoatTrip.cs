using System;
using System.Linq;

namespace Stilargo.Core.Boats
{
    /// <summary>
    /// One crossing from getting in to getting out: when each of the party walks, sits and gets up again, and when the boat
    /// is rowed. Whoever sits in the middle rows. A boat that only has to be fetched is under way all the time.
    /// </summary>
    public sealed class BoatTrip
    {
        public const int MostRiders = 3;

        private const float WalkMetresPerSecond = 1.4f;
        private const float SecondsBetweenRiders = 1.1f;
        private const float SitSeconds = 0.8f;
        private const float TakeOarsSeconds = 0.8f;
        private const float LeastRowingSeconds = 3f;

        private readonly BoatSeat[] _seats;
        private readonly float _seconds;
        private readonly float _boarded;
        private readonly float _landed;

        /// <param name="riders">How many are going, up to <see cref="MostRiders"/>.</param>
        public BoatTrip(int riders, float seconds)
        {
            if (riders < 0 || riders > MostRiders)
            {
                throw new ArgumentOutOfRangeException(nameof(riders), riders, $"The boat takes at most {MostRiders}.");
            }

            _seats = SeatsFor(riders);
            _seconds = seconds;
            _boarded = _seats.Length == 0 ? 0f : _seats.Select((seat, order) => Boarded(seat, order)).Max();
            _landed = _seconds - (_seats.Length == 0 ? 0f : _seats.Select((seat, order) => TimeAshore(seat, order)).Max());
            if (_landed - _boarded < LeastRowingSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, $"{riders} riders need at least {_boarded + (_seconds - _landed) + LeastRowingSeconds:0.#} s to get in, cross and get out.");
            }
        }

        /// <summary>Throws when so many riders can't get in, cross and get out in that time.</summary>
        public static void RequireTimeFor(int riders, float seconds)
        {
            _ = new BoatTrip(riders, seconds);
        }

        /// <summary>How far the boat is over the water, 0 to 1.</summary>
        public float Sailed(float seconds)
        {
            return Eased((seconds - _boarded) / (_landed - _boarded));
        }

        /// <summary>How far the oars have been taken out of the boat, 0 to 1.</summary>
        public float OarsOut(float seconds)
        {
            return _seats.Length == 0 ? 0f : Eased(Math.Min(seconds - _boarded, _landed - seconds) / TakeOarsSeconds);
        }

        /// <summary>The seconds since the first stroke; zero before it.</summary>
        public float RowedSeconds(float seconds)
        {
            return Math.Clamp(seconds, _boarded, _landed) - _boarded;
        }

        public BoatSeat SeatOf(int rider)
        {
            return _seats[rider];
        }

        /// <param name="rider">In the order they get in.</param>
        public RiderMotion MotionOf(int rider, float seconds)
        {
            BoatSeat seat = _seats[rider];
            float sitting = Boarded(seat, rider) - SitSeconds;
            if (seconds < sitting)
            {
                return Walk((-BoatGangway.LandingMetres, seat.StandingMetres), seconds - (rider * SecondsBetweenRiders));
            }

            float rising = _landed + (rider * SecondsBetweenRiders);
            if (seconds < rising + SitSeconds)
            {
                return Sit(seat, Math.Min(seconds - sitting, rising + SitSeconds - seconds), seat.IsRower && OarsOut(seconds) > 0f);
            }

            return Walk((seat.StandingMetres, BoatGangway.LandingMetres), seconds - rising - SitSeconds);
        }

        private static RiderMotion Sit(BoatSeat seat, float seconds, bool isRowing)
        {
            float share = Eased(seconds / SitSeconds);
            float along = seat.StandingMetres + ((seat.AlongMetres - seat.StandingMetres) * share);
            return new RiderMotion(along, BoatGangway.FloorMetres, seat.Facing).Seated(share, isRowing);
        }

        private static RiderMotion Walk((float From, float To) way, float seconds)
        {
            float walked = Math.Clamp(seconds * WalkMetresPerSecond, 0f, way.To - way.From);
            float along = way.From + walked;
            var motion = new RiderMotion(along, BoatGangway.HeightAt(along), 1);
            return walked > 0f && along < way.To ? motion.Walking(WalkMetresPerSecond) : motion;
        }

        private static float Boarded(BoatSeat seat, int order)
        {
            return (order * SecondsBetweenRiders) + ((seat.StandingMetres + BoatGangway.LandingMetres) / WalkMetresPerSecond) + SitSeconds;
        }

        private static float TimeAshore(BoatSeat seat, int order)
        {
            return (order * SecondsBetweenRiders) + SitSeconds + ((BoatGangway.LandingMetres - seat.StandingMetres) / WalkMetresPerSecond);
        }

        // Whoever gets in first goes furthest, and is first out again, so nobody has to pass someone who sits.
        private static BoatSeat[] SeatsFor(int riders)
        {
            switch (riders)
            {
                case 0:
                    return Array.Empty<BoatSeat>();
                case 1:
                    return new[] { BoatSeat.Rower };
                case 2:
                    return new[] { BoatSeat.Bow, BoatSeat.Rower };
                default:
                    return new[] { BoatSeat.Bow, BoatSeat.Rower, BoatSeat.Stern };
            }
        }

        private static float Eased(float share)
        {
            float clamped = Math.Clamp(share, 0f, 1f);
            return clamped * clamped * (3f - (2f * clamped));
        }
    }
}
