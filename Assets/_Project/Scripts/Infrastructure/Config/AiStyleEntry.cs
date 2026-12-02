using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>styles</c> in <c>AiProfiles.json</c>: multipliers on the base AI values; 1 keeps them.</summary>
    [Serializable]
    public sealed class AiStyleEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private float scavenge = 1f;
        [SerializeField] private float claimHouse = 1f;
        [SerializeField] private float confiscate = 1f;
        [SerializeField] private float raid = 1f;
        [SerializeField] private float scout = 1f;
        [SerializeField] private float contestHill = 1f;
        [SerializeField] private float defendHouse = 1f;
        [SerializeField] private float regroup = 1f;
        [SerializeField] private float attackRatio = 1f;

        public AiStyle ToStyle()
        {
            try
            {
                return new AiStyle(name)
                    .WithEconomy(scavenge, claimHouse, confiscate)
                    .WithAttack(raid, scout, contestHill)
                    .WithDefence(defendHouse, regroup, attackRatio);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"style '{name}': {exception.Message}", exception);
            }
        }
    }
}
