namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The <c>territory</c> section of <c>RivalAi.json</c>: how the rival values buildings and plays for the larger
    /// territory share against the match timer.
    /// </summary>
    public sealed class RivalTerritorySettings
    {
        public const float DefaultBlockValue = 0.3f;
        public const float DefaultConnectionValue = 0.25f;
        public const float DefaultCornerValue = 0.15f;
        public const float DefaultLandmarkValue = 0.3f;
        public const float DefaultDistancePenaltyPerMetre = 0.004f;
        public const float DefaultDangerPenaltyPerEnemy = 0.15f;
        public const float DefaultLateMatchShare = 0.67f;
        public const float DefaultBehindBoost = 0.5f;
        public const float DefaultAheadBoost = 0.4f;
        public const float DefaultHoldHillRadiusMetres = 80f;
        public const int DefaultTrainingMinHouses = 3;

        /// <summary>Added for how much of its block the building would complete (all of it = the full value).</summary>
        public float BlockValue { get; private set; } = DefaultBlockValue;

        /// <summary>Added when the building lies in or next to a block where the rival already holds a house.</summary>
        public float ConnectionValue { get; private set; } = DefaultConnectionValue;

        /// <summary>Added for a building on a block corner, which watches two streets.</summary>
        public float CornerValue { get; private set; } = DefaultCornerValue;

        /// <summary>Added for a church, school or tavern, whose perks go to the owner.</summary>
        public float LandmarkValue { get; private set; } = DefaultLandmarkValue;

        /// <summary>Taken off per metre from the rival's nearest house (or home).</summary>
        public float DistancePenaltyPerMetre { get; private set; } = DefaultDistancePenaltyPerMetre;

        /// <summary>Taken off per known enemy soldier or mutant near the building.</summary>
        public float DangerPenaltyPerEnemy { get; private set; } = DefaultDangerPenaltyPerEnemy;

        /// <summary>The share of the match time after which the timer starts to weigh in.</summary>
        public float LateMatchShare { get; private set; } = DefaultLateMatchShare;

        /// <summary>Raids and confiscations are wanted this much more (at the very end) while the rival is behind.</summary>
        public float BehindBoost { get; private set; } = DefaultBehindBoost;

        /// <summary>Defending is wanted this much more (at the very end) while the rival is ahead.</summary>
        public float AheadBoost { get; private set; } = DefaultAheadBoost;

        /// <summary>The rival only bothers with the hill when it lies this close to its home.</summary>
        public float HoldHillRadiusMetres { get; private set; } = DefaultHoldHillRadiusMetres;

        /// <summary>From this many houses on, the rival sets its safest rear house to train soldiers.</summary>
        public int TrainingMinHouses { get; private set; } = DefaultTrainingMinHouses;

        public RivalTerritorySettings WithValues(float blockValue, float connectionValue, float cornerValue)
        {
            BlockValue = RivalSettingGuard.NotNegative(blockValue, nameof(blockValue));
            ConnectionValue = RivalSettingGuard.NotNegative(connectionValue, nameof(connectionValue));
            CornerValue = RivalSettingGuard.NotNegative(cornerValue, nameof(cornerValue));
            return this;
        }

        public RivalTerritorySettings WithLandmarkValue(float landmarkValue)
        {
            LandmarkValue = RivalSettingGuard.NotNegative(landmarkValue, nameof(landmarkValue));
            return this;
        }

        public RivalTerritorySettings WithPenalties(float perMetre, float perEnemy)
        {
            DistancePenaltyPerMetre = RivalSettingGuard.NotNegative(perMetre, nameof(perMetre));
            DangerPenaltyPerEnemy = RivalSettingGuard.NotNegative(perEnemy, nameof(perEnemy));
            return this;
        }

        public RivalTerritorySettings WithTimerPlay(float lateMatchShare, float behindBoost, float aheadBoost)
        {
            LateMatchShare = RivalSettingGuard.Fraction(lateMatchShare, nameof(lateMatchShare));
            BehindBoost = RivalSettingGuard.NotNegative(behindBoost, nameof(behindBoost));
            AheadBoost = RivalSettingGuard.NotNegative(aheadBoost, nameof(aheadBoost));
            return this;
        }

        public RivalTerritorySettings WithHillRadius(float metres)
        {
            HoldHillRadiusMetres = RivalSettingGuard.NotNegative(metres, nameof(metres));
            return this;
        }

        public RivalTerritorySettings WithTrainingMinHouses(int houses)
        {
            TrainingMinHouses = RivalSettingGuard.AtLeast(houses, 1, nameof(houses));
            return this;
        }
    }
}
