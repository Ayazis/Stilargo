using System;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>scavenger</c> part of <c>Pharmacy.json</c>: the rival who is after the same medicine.</summary>
    [Serializable]
    public sealed class PharmacyScavengerEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int roomNumber = ScavengerSettings.DefaultRoomNumber;
        [SerializeField] private float meetingMetres = ScavengerSettings.DefaultMeetingMetres;
        [SerializeField] private int tradeSupplies = ScavengerSettings.DefaultTradeSupplies;
        [SerializeField] private float alarmNoiseMetres = ScavengerSettings.DefaultAlarmNoiseMetres;

        public ScavengerSettings ToSettings()
        {
            return new ScavengerSettings().WithMeeting(roomNumber, meetingMetres).WithTerms(tradeSupplies, alarmNoiseMetres);
        }
    }
}
