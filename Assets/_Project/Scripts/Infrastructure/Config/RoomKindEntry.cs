using System;
using Stilargo.Core.Interiors;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>roomKinds</c> in <c>Interiors.json</c>.</summary>
    [Serializable]
    public sealed class RoomKindEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string name = string.Empty;
        [SerializeField] private float searchTimeMultiplier = 1f;
        [SerializeField] private float lootChanceMultiplier = 1f;
        [SerializeField] private float lootMoneyMultiplier = 1f;

        public RoomKind ToKind()
        {
            return new RoomKind(id, name)
                .WithSearchTime(searchTimeMultiplier)
                .WithLoot(lootChanceMultiplier, lootMoneyMultiplier);
        }
    }
}
