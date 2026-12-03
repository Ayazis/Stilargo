using System;
using Stilargo.Core.Training;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Training.json</c>. Defaults match a new <see cref="TrainingSettings"/>.</summary>
    [Serializable]
    public sealed class TrainingConfig
    {
        public const string FileName = "Training.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float experiencePerSecond = TrainingSettings.DefaultExperiencePerSecond;
        [SerializeField] private int maxTrainingLevel = TrainingSettings.DefaultMaxTrainingLevel;
        [SerializeField] private float slotBonusShareWhileTraining = TrainingSettings.DefaultSlotBonusShareWhileTraining;

        public static TrainingSettings Load()
        {
            return ConfigFile.Read<TrainingConfig>(FileName).ToSettings();
        }

        public TrainingSettings ToSettings()
        {
            try
            {
                return new TrainingSettings()
                    .WithExperiencePerSecond(experiencePerSecond)
                    .WithMaxTrainingLevel(maxTrainingLevel)
                    .WithSlotBonusShareWhileTraining(slotBonusShareWhileTraining);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
