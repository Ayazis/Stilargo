using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>The rival scavenger in the pharmacy, from <c>Pharmacy.json</c>.</summary>
    public sealed class ScavengerSettings
    {
        public const int DefaultRoomNumber = 2;
        public const float DefaultMeetingMetres = 4f;
        public const int DefaultTradeSupplies = 2;
        public const float DefaultAlarmNoiseMetres = 25f;

        /// <summary>The pharmacy room they search, counted from 1.</summary>
        public int RoomNumber { get; private set; } = DefaultRoomNumber;

        /// <summary>How near a soldier must come before they speak up.</summary>
        public float MeetingMetres { get; private set; } = DefaultMeetingMetres;

        /// <summary>How many things from the pack they want for leaving.</summary>
        public int TradeSupplies { get; private set; } = DefaultTradeSupplies;

        /// <summary>How far their shout carries when the medicine is taken without a word.</summary>
        public float AlarmNoiseMetres { get; private set; } = DefaultAlarmNoiseMetres;

        public ScavengerSettings WithMeeting(int roomNumber, float meetingMetres)
        {
            RoomNumber = roomNumber >= 1 ? roomNumber : throw new ArgumentOutOfRangeException(nameof(roomNumber), roomNumber, "Room numbers count from 1.");
            MeetingMetres = RequirePositive(meetingMetres, nameof(meetingMetres));
            return this;
        }

        public ScavengerSettings WithTerms(int tradeSupplies, float alarmNoiseMetres)
        {
            TradeSupplies = tradeSupplies >= 1 ? tradeSupplies : throw new ArgumentOutOfRangeException(nameof(tradeSupplies), tradeSupplies, "Must be at least one.");
            AlarmNoiseMetres = RequirePositive(alarmNoiseMetres, nameof(alarmNoiseMetres));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }
    }
}
