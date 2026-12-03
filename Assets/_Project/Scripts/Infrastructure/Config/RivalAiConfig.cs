using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>RivalAi.json</c>: how the AI rival decides, spends and fights.</summary>
    [Serializable]
    public sealed class RivalAiConfig
    {
        public const string FileName = "RivalAi.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private RivalDecisionsEntry decisions = new RivalDecisionsEntry();
        [SerializeField] private RivalScoresEntry scores = new RivalScoresEntry();
        [SerializeField] private RivalEconomyEntry economy = new RivalEconomyEntry();
        [SerializeField] private RivalTacticsEntry tactics = new RivalTacticsEntry();
        [SerializeField] private RivalTerritoryEntry territory = new RivalTerritoryEntry();

        public static RivalAiConfig Load()
        {
            return ConfigFile.Read<RivalAiConfig>(FileName);
        }

        /// <summary>Adds these values to the rival's settings from <c>Hill.json</c>.</summary>
        public RivalSettings ApplyTo(RivalSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            try
            {
                return settings
                    .WithDecisions(decisions.ToSettings())
                    .WithScores(scores.ToSettings())
                    .WithEconomy(economy.ToSettings())
                    .WithTactics(tactics.ToSettings())
                    .WithTerritory(territory.ToSettings());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
