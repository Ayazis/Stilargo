using System;

namespace Stilargo.Core.Training
{
    /// <summary>
    /// Tunable values for training buildings, loaded from <c>Training.json</c>. Defaults match the shipped file;
    /// every setter validates.
    /// </summary>
    public sealed class TrainingSettings
    {
        public const float DefaultExperiencePerSecond = 1f;
        public const int DefaultMaxTrainingLevel = 5;
        public const float DefaultSlotBonusShareWhileTraining = 0f;

        /// <summary>Experience each stationed soldier gains per second in the house's training skill.</summary>
        public float ExperiencePerSecond { get; private set; } = DefaultExperiencePerSecond;

        /// <summary>Training stops once the skill reaches this level; higher levels need real action.</summary>
        public int MaxTrainingLevel { get; private set; } = DefaultMaxTrainingLevel;

        /// <summary>Share of the garrison slot bonus soldiers keep in a training house: 0 = none, 1 = all.</summary>
        public float SlotBonusShareWhileTraining { get; private set; } = DefaultSlotBonusShareWhileTraining;

        public TrainingSettings WithExperiencePerSecond(float points)
        {
            if (!(points > 0f) || float.IsInfinity(points))
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "Experience per second must be positive and finite.");
            }

            ExperiencePerSecond = points;
            return this;
        }

        public TrainingSettings WithMaxTrainingLevel(int level)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Max training level must be at least 1.");
            }

            MaxTrainingLevel = level;
            return this;
        }

        public TrainingSettings WithSlotBonusShareWhileTraining(float share)
        {
            if (!(share >= 0f && share <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, "Slot bonus share must be in [0, 1].");
            }

            SlotBonusShareWhileTraining = share;
            return this;
        }
    }
}
