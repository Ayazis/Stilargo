using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Injuries
{
    /// <summary>Who can give first aid to a downed teammate, and how much it slows the bleeding.</summary>
    public sealed class FirstAidRule
    {
        private const float NoHelp = 1f;

        private readonly InjurySettings _settings;

        public FirstAidRule(InjurySettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>The bleed rate when nobody helps.</summary>
        public static float Unaided => NoHelp;

        public bool IsInReach(Vector3 medic, Vector3 patient)
        {
            return GroundDistance.Between(medic, patient) <= _settings.FirstAidRangeMetres;
        }

        /// <summary>Bleed rate while a medic with this Medical level helps; better medics slow it more.</summary>
        public float BleedMultiplierFor(int medicalLevel)
        {
            if (medicalLevel < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(medicalLevel), medicalLevel, "Medical level must not be negative.");
            }

            float rate = _settings.FirstAidBleedMultiplier - (medicalLevel * _settings.FirstAidBleedReductionPerMedicalLevel);
            return Math.Max(_settings.MinFirstAidBleedMultiplier, rate);
        }
    }
}
